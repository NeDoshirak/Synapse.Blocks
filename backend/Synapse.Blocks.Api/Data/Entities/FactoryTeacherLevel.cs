using Synapse.Blocks.Api.Auth;

namespace Synapse.Blocks.Api.Data.Entities;

public sealed class FactoryTeacherLevel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string OwnerId { get; set; } = "";
    public ApplicationUser Owner { get; set; } = null!;
    public string? SeedKey { get; set; }
    public string Title { get; set; } = "";
    public Guid? CurrentVersionId { get; set; }
    public FactoryLevelVersionEntity? CurrentVersion { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<FactoryLevelVersionEntity> Versions { get; set; } = [];
}
