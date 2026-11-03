using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Synapse.Blocks.Api.Contracts.Cases;
using Synapse.Blocks.Api.Contracts.Students;
using Synapse.Blocks.Api.Data;
using Synapse.Blocks.Api.Data.Entities;
using Synapse.Blocks.Models;
using Synapse.Blocks.Services;

namespace Synapse.Blocks.Api.Students;

public sealed class FactoryEvaluationService(AppDbContext db, AttemptService attempts, FactorySimulator simulator)
{
    public const int MaxRequestBytes = 256 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public async Task<FactoryEvaluationDto?> EvaluateAsync(
        TeacherCase sharedCase,
        string continuationToken,
        Guid attemptId,
        Guid factoryLevelVersionId,
        FactoryPlan? plan,
        CancellationToken cancellationToken = default)
    {
        if (plan is null) throw new FactoryEvaluationValidationException(["A factory plan is required."]);
        if (JsonSerializer.SerializeToUtf8Bytes(plan).Length > MaxRequestBytes)
            throw new FactoryEvaluationSizeException();

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtext({0}))", [attemptId.ToString()], cancellationToken);
        var attempt = await attempts.FindAttemptAsync(sharedCase.Id, attemptId, continuationToken, cancellationToken);
        if (attempt is null) return null;

        var step = attempt.Steps.SingleOrDefault(item => item.Kind == CaseContentItem.FactoryKind
            && item.FactoryLevelVersionId == factoryLevelVersionId);
        if (step is null) return null;
        if (!step.Completed && attempt.ProgressionMode == CaseProgressionMode.Sequential)
        {
            var nextStep = attempt.Steps.OrderBy(item => item.Order).FirstOrDefault(item => !item.Completed);
            if (nextStep?.Id != step.Id) throw new AttemptProgressConflictException();
        }

        var version = await db.FactoryLevelVersions.SingleOrDefaultAsync(item => item.Id == factoryLevelVersionId, cancellationToken);
        if (version is null) return null;
        var definition = JsonSerializer.Deserialize<FactoryLevelDefinition>(version.DefinitionJson, JsonOptions)
            ?? throw new InvalidOperationException("Factory level definition snapshot is invalid.");
        var validationErrors = simulator.Validate(definition, plan);
        if (validationErrors.Count != 0) throw new FactoryEvaluationValidationException(validationErrors);

        var simulation = simulator.Run(definition, plan);
        if (simulation.Passed)
        {
            step.Completed = true;
            step.CompletedAt ??= DateTimeOffset.UtcNow;
        }
        if (attempt.Steps.Count > 0 && attempt.Steps.All(item => item.Completed))
        {
            attempt.Status = "Completed";
            attempt.CompletedAt ??= DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new FactoryEvaluationDto(simulation.Passed, simulation.Status, simulation.DeliveredCount,
            simulation.TargetCount, simulation.TicksRun, attempt.Status == "Completed");
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}

public sealed class FactoryEvaluationSizeException() : Exception("Factory plan exceeds configured limits.");
public sealed class FactoryEvaluationValidationException(IReadOnlyList<string> errors) : Exception("Factory plan is invalid.")
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
