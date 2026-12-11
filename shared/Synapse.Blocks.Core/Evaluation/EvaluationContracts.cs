using Synapse.Blocks.Models;

namespace Synapse.Blocks.Evaluation;

public sealed record EvaluationRequest(BlockProgram Program, LevelDefinition Definition);

public sealed record EvaluationResult(Guid TestId, string Name, bool Passed, string Input, string Expected,
    string Actual, string Error);

public sealed record EvaluationErrors(IReadOnlyList<string> Errors);

public static class EvaluationLimits
{
    public const int MaxProgramBytes = 256 * 1024;
    public const int MaxNodes = 500;
    public const int MaxConnections = 1000;
}
