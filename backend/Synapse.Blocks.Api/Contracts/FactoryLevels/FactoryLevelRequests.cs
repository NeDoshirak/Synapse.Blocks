using Synapse.Blocks.Models;

namespace Synapse.Blocks.Api.Contracts.FactoryLevels;

public sealed record CreateFactoryLevelRequest(FactoryLevelDefinition Definition);
public sealed record UpdateFactoryLevelRequest(Guid ExpectedVersionId, FactoryLevelDefinition Definition);
