using System.Text.Json;
using System.Text.Json.Serialization;
using Synapse.Blocks.Evaluation;
using Synapse.Blocks.Services;

namespace Synapse.Blocks.Evaluator;

public sealed class EvaluatorProgram
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 6 * 1024 * 1024);
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddSingleton<BlockProgramRunner>();
        builder.Services.AddHealthChecks();
        var app = builder.Build();
        app.MapHealthChecks("/health/ready");
        app.MapPost("/evaluate", Evaluate);
        app.Run();
    }

    private static IResult Evaluate(EvaluationRequest request, BlockProgramRunner runner, CancellationToken ct)
    {
        var program = request.Program;
        if (program?.Nodes is null || program.Connections is null || request.Definition?.Tests is not { Count: > 0 and <= 500 } tests
            || tests.Any(test => test is null || test.Input is null || test.ExpectedOutput is null || test.Name is null))
            return Results.UnprocessableEntity(new EvaluationErrors(["A program and between 1 and 500 tests are required."]));
        if (program.Nodes.Count > EvaluationLimits.MaxNodes || program.Connections.Count > EvaluationLimits.MaxConnections
            || JsonSerializer.SerializeToUtf8Bytes(program).Length > EvaluationLimits.MaxProgramBytes)
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);

        var errors = runner.Validate(program);
        if (errors.Count > 0) return Results.UnprocessableEntity(new EvaluationErrors(errors));

        var results = runner.RunAll(program, request.Definition, ct)
            .Select(r => new EvaluationResult(r.TestId, r.Name, r.Passed, r.Input, r.Expected, r.Actual, r.Error));
        return Results.Ok(results);
    }
}
