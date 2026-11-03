using System.Text.Json;
using Synapse.Blocks.Models;
using Synapse.Blocks.Services;

namespace Synapse.Blocks.Api.FactoryLevels;

public sealed class FactoryLevelDefinitionValidator(FactorySimulator simulator)
{
    public const int MaxSerializedBytes = 1024 * 1024;

    public IReadOnlyDictionary<string, string[]> Validate(FactoryLevelDefinition? definition)
    {
        if (definition is null)
            return new Dictionary<string, string[]> { ["definition"] = ["A factory level definition is required."] };

        var errors = new Dictionary<string, string[]>();
        var simulationErrors = simulator.Validate(definition, new FactoryPlan());
        if (simulationErrors.Count > 0) errors["definition"] = simulationErrors.ToArray();
        try
        {
            if (JsonSerializer.SerializeToUtf8Bytes(definition).Length > MaxSerializedBytes)
                errors["definition"] = ["The serialized factory level definition cannot exceed 1 MiB."];
        }
        catch (JsonException)
        {
            errors["definition"] = ["The factory level definition could not be serialized."];
        }
        return errors;
    }
}
