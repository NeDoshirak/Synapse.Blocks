using System.Net;
using System.Text.Json;
using Synapse.Blocks.Evaluation;
using Synapse.Blocks.Models;

namespace Synapse.Blocks.Api.Students;

public sealed class ProgramEvaluatorClient(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public async Task<IReadOnlyList<EvaluationResult>> RunAsync(BlockProgram program, LevelDefinition definition, CancellationToken ct)
    {
        // The runner only needs the tests. Keep large tutorial media out of the internal request.
        var request = new EvaluationRequest(program, new LevelDefinition { Tests = definition.Tests });
        try
        {
            using var response = await http.PostAsJsonAsync("evaluate", request, ct);
            if (response.StatusCode == HttpStatusCode.UnprocessableEntity)
            {
                var errors = await response.Content.ReadFromJsonAsync<EvaluationErrors>(JsonOptions, ct);
                if (errors?.Errors is { Count: > 0 }) throw new ProgramEvaluationValidationException(errors.Errors);
            }
            if (response.StatusCode == HttpStatusCode.RequestEntityTooLarge) throw new ProgramEvaluationSizeException();

            response.EnsureSuccessStatusCode();
            var results = await response.Content.ReadFromJsonAsync<List<EvaluationResult>>(JsonOptions, ct);
            if (results is null || results.Any(r => r is null)
                || !results.Select(r => r.TestId).SequenceEqual(definition.Tests.Select(t => t.Id)))
                throw new JsonException("The evaluator response does not match the pinned tests.");
            return results;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {
            throw new EvaluatorUnavailableException(ex);
        }
    }
}

public sealed class EvaluatorUnavailableException(Exception inner)
    : Exception("Program evaluation is temporarily unavailable.", inner);
