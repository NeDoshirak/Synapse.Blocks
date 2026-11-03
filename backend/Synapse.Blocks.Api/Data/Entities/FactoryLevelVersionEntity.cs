namespace Synapse.Blocks.Api.Data.Entities;

public sealed class FactoryLevelVersionEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FactoryLevelId { get; set; }
    public FactoryTeacherLevel FactoryLevel { get; set; } = null!;
    public int Version { get; set; }
    public string Title { get; set; } = "";
    public string DefinitionJson { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
