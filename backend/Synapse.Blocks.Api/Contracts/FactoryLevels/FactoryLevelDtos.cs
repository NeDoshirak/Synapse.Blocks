using Synapse.Blocks.Models;

namespace Synapse.Blocks.Api.Contracts.FactoryLevels;

public sealed record FactoryTeacherLevelDto(Guid Id, string Title, Guid CurrentVersionId, FactoryLevelDefinition Definition, int Version);
public sealed record FactoryLevelVersionDto(Guid Id, Guid FactoryLevelId, int Version, string Title, DateTimeOffset CreatedAt);
