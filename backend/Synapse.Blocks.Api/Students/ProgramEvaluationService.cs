using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Synapse.Blocks.Api.Contracts.Cases;
using Synapse.Blocks.Api.Contracts.Students;
using Synapse.Blocks.Api.Data;
using Synapse.Blocks.Api.Data.Entities;
using Synapse.Blocks.Evaluation;
using Synapse.Blocks.Models;
using Synapse.Blocks.Services;

namespace Synapse.Blocks.Api.Students;

public sealed class ProgramEvaluationService(AppDbContext db, AttemptService attempts, BlockProgramRunner runner, ProgramEvaluatorClient evaluator)
{
    public const int MaxRequestBytes = EvaluationLimits.MaxProgramBytes;
    public const int MaxNodes = EvaluationLimits.MaxNodes;
    public const int MaxConnections = EvaluationLimits.MaxConnections;

    public async Task<LevelEvaluationDto?> EvaluateAsync(
        TeacherCase sharedCase,
        string continuationToken,
        Guid attemptId,
        Guid levelVersionId,
        BlockProgram? program,
        CancellationToken cancellationToken = default)
    {
        if (program?.Nodes is null || program.Connections is null) throw new ProgramEvaluationValidationException(["A block program is required."]);
        if (JsonSerializer.SerializeToUtf8Bytes(program).Length > MaxRequestBytes
            || program.Nodes.Count > MaxNodes || program.Connections.Count > MaxConnections)
            throw new ProgramEvaluationSizeException();
        var validationErrors = runner.Validate(program);
        if (validationErrors.Count != 0) throw new ProgramEvaluationValidationException(validationErrors);

        var snapshot = await attempts.FindAttemptAsync(sharedCase.Id, attemptId, continuationToken, cancellationToken, tracking: false);
        if (snapshot is null || !CanEvaluate(snapshot, levelVersionId)) return null;
        var definitionJson = await db.LevelVersions.Where(item => item.Id == levelVersionId)
            .Select(item => item.DefinitionJson).SingleOrDefaultAsync(cancellationToken);
        if (definitionJson is null) return null;
        var definition = JsonSerializer.Deserialize<LevelDefinition>(definitionJson, JsonOptions)
            ?? throw new InvalidOperationException("Level definition snapshot is invalid.");

        // Run against the immutable version before taking a database lock or changing progress.
        var runResults = await evaluator.RunAsync(program, definition, cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtext({0}))", [attemptId.ToString()], cancellationToken);
        var attempt = await attempts.FindAttemptAsync(sharedCase.Id, attemptId, continuationToken, cancellationToken);
        if (attempt is null || !CanEvaluate(attempt, levelVersionId)) return null;
        var orderedVersionIds = JsonSerializer.Deserialize<List<Guid>>(attempt.LevelVersionIdsJson) ?? [];
        var completedIds = attempt.LevelResults.Where(item => item.Completed).Select(item => item.LevelVersionId).ToHashSet();
        var levelStep = attempt.Steps.SingleOrDefault(step => step.Kind == "level" && step.LevelVersionId == levelVersionId);
        var passed = runResults.Count == definition.Tests.Count && runResults.All(result => result.Passed);
        var result = attempt.LevelResults.SingleOrDefault(item => item.LevelVersionId == levelVersionId);
        if (result is null)
        {
            result = new AttemptLevelResult { AttemptId = attemptId, LevelVersionId = levelVersionId, Completed = passed, CompletedAt = passed ? DateTimeOffset.UtcNow : null };
            db.AttemptLevelResults.Add(result);
        }
        else
        {
            result.Completed |= passed;
            result.CompletedAt ??= passed ? DateTimeOffset.UtcNow : null;
            result.LastSubmittedAt = DateTimeOffset.UtcNow;
        }

        if (passed && levelStep is not null)
        {
            levelStep.Completed = true;
            levelStep.CompletedAt ??= DateTimeOffset.UtcNow;
        }

        if (passed) completedIds.Add(levelVersionId);
        var isComplete = attempt.Steps.Count > 0
            ? attempt.Steps.All(step => step.Completed)
            : orderedVersionIds.All(completedIds.Contains);
        if (isComplete)
        {
            attempt.Status = "Completed";
            attempt.CompletedAt ??= DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var publicResults = definition.Tests
            .Select((test, index) => (Test: test, Run: runResults[index]))
            .Where(item => !item.Test.Hidden)
            .Select(item => new PublicTestResultDto(item.Test.Id, item.Test.Name, item.Run.Passed,
                item.Test.Input, item.Test.ExpectedOutput, item.Run.Actual, item.Run.Error))
            .ToArray();
        return new LevelEvaluationDto(passed, publicResults, orderedVersionIds.Where(completedIds.Contains).ToArray(), attempt.Status == "Completed");
    }

    private static bool CanEvaluate(Attempt attempt, Guid versionId)
    {
        var versions = JsonSerializer.Deserialize<List<Guid>>(attempt.LevelVersionIdsJson) ?? [];
        if (!versions.Contains(versionId)) return false;
        if (attempt.Steps.Count > 0)
        {
            var step = attempt.Steps.SingleOrDefault(s => s.Kind == "level" && s.LevelVersionId == versionId);
            if (step is null) return false;
            if (!step.Completed && attempt.ProgressionMode == CaseProgressionMode.Sequential
                && attempt.Steps.OrderBy(s => s.Order).First(s => !s.Completed).Id != step.Id)
                throw new AttemptProgressConflictException();
        }
        else
        {
            var completed = attempt.LevelResults.Where(r => r.Completed).Select(r => r.LevelVersionId).ToHashSet();
            if (versions.TakeWhile(id => id != versionId).Any(id => !completed.Contains(id)))
                throw new AttemptProgressConflictException();
        }
        return true;
    }

    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}

public sealed class ProgramEvaluationSizeException() : Exception("Evaluation request exceeds configured limits.");
public sealed class ProgramEvaluationValidationException(IReadOnlyList<string> errors) : Exception("Program is invalid.")
{
    public IReadOnlyList<string> Errors { get; } = errors;
}
public sealed class AttemptProgressConflictException() : Exception("Complete the next unlocked step in order.");
