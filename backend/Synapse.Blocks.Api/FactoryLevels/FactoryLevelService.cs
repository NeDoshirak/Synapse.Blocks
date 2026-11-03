using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Synapse.Blocks.Api.Auth;
using Synapse.Blocks.Api.Contracts.FactoryLevels;
using Synapse.Blocks.Api.Data;
using Synapse.Blocks.Api.Data.Entities;
using Synapse.Blocks.Models;

namespace Synapse.Blocks.Api.FactoryLevels;

public sealed class FactoryLevelService(AppDbContext db, FactoryLevelDefinitionValidator validator)
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public async Task<IReadOnlyList<FactoryTeacherLevelDto>> ListAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        await EnsureStarterLevelsAsync(ownerId, cancellationToken);
        var levels = await db.FactoryTeacherLevels.AsNoTracking()
            .Include(level => level.CurrentVersion)
            .Where(level => level.OwnerId == ownerId)
            .OrderBy(level => level.Title)
            .ToListAsync(cancellationToken);
        return levels.Select(ToDto).ToArray();
    }

    public async Task<FactoryTeacherLevelDto?> GetAsync(string ownerId, Guid levelId, CancellationToken cancellationToken = default)
    {
        var level = await db.FactoryTeacherLevels.AsNoTracking()
            .Include(item => item.CurrentVersion)
            .FirstOrDefaultAsync(item => item.Id == levelId && item.OwnerId == ownerId, cancellationToken);
        return level is null ? null : ToDto(level);
    }

    public async Task<FactoryTeacherLevelDto> CreateAsync(string ownerId, FactoryLevelDefinition definition, CancellationToken cancellationToken = default)
    {
        Validate(definition);
        definition.Title = definition.Title.Trim();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var level = new FactoryTeacherLevel { OwnerId = ownerId, Title = definition.Title };
        db.FactoryTeacherLevels.Add(level);
        await db.SaveChangesAsync(cancellationToken);
        var version = new FactoryLevelVersionEntity
        {
            FactoryLevelId = level.Id,
            Version = 1,
            Title = level.Title,
            DefinitionJson = JsonSerializer.Serialize(definition, JsonOptions)
        };
        db.FactoryLevelVersions.Add(version);
        await db.SaveChangesAsync(cancellationToken);
        level.CurrentVersionId = version.Id;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        level.CurrentVersion = version;
        return ToDto(level);
    }

    public async Task<FactoryTeacherLevelDto?> UpdateAsync(
        string ownerId,
        Guid levelId,
        Guid expectedVersionId,
        FactoryLevelDefinition definition,
        CancellationToken cancellationToken = default)
    {
        Validate(definition);
        definition.Title = definition.Title.Trim();
        var level = await db.FactoryTeacherLevels
            .Include(item => item.CurrentVersion)
            .Include(item => item.Versions)
            .FirstOrDefaultAsync(item => item.Id == levelId && item.OwnerId == ownerId, cancellationToken);
        if (level is null) return null;
        if (level.CurrentVersionId != expectedVersionId) throw new FactoryLevelVersionConflictException();

        var version = new FactoryLevelVersionEntity
        {
            FactoryLevelId = level.Id,
            Version = level.Versions.Count == 0 ? 1 : level.Versions.Max(item => item.Version) + 1,
            Title = definition.Title,
            DefinitionJson = JsonSerializer.Serialize(definition, JsonOptions)
        };
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.FactoryLevelVersions.Add(version);
        level.Title = definition.Title;
        level.UpdatedAt = DateTimeOffset.UtcNow;
        level.CurrentVersionId = version.Id;
        level.CurrentVersion = version;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException) { throw new FactoryLevelVersionConflictException(); }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
        {
            throw new FactoryLevelVersionConflictException();
        }
        return ToDto(level);
    }

    public async Task<IReadOnlyList<FactoryLevelVersionDto>?> GetVersionsAsync(string ownerId, Guid levelId, CancellationToken cancellationToken = default)
    {
        var owned = await db.FactoryTeacherLevels.AnyAsync(item => item.Id == levelId && item.OwnerId == ownerId, cancellationToken);
        if (!owned) return null;
        return await db.FactoryLevelVersions.AsNoTracking()
            .Where(version => version.FactoryLevelId == levelId)
            .OrderByDescending(version => version.Version)
            .Select(version => new FactoryLevelVersionDto(version.Id, version.FactoryLevelId, version.Version, version.Title, version.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    private void Validate(FactoryLevelDefinition definition)
    {
        var errors = validator.Validate(definition);
        if (errors.Count != 0) throw new FactoryLevelDefinitionValidationException(errors);
    }

    private async Task EnsureStarterLevelsAsync(string ownerId, CancellationToken cancellationToken)
    {
        var json = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "factory-levels.json"), cancellationToken);
        var definitions = JsonSerializer.Deserialize<List<FactoryLevelDefinition>>(json, JsonOptions)
            ?? throw new InvalidOperationException("Starter factory level catalog could not be read.");
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtext({0}))", [$"factory:{ownerId}"], cancellationToken);
        var existingLevels = await db.FactoryTeacherLevels.AsNoTracking()
            .Where(item => item.OwnerId == ownerId)
            .Select(item => new { item.Title, item.SeedKey })
            .ToListAsync(cancellationToken);
        var existingSeedKeys = existingLevels.Where(level => level.SeedKey is not null)
            .Select(level => level.SeedKey!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var hasExistingCatalog = existingLevels.Count > 0;
        var hasEarlierStarterLevel = Enumerable.Range(1, 4)
            .Any(order => existingSeedKeys.Contains(StarterSeedKey(order)));
        var missingDefinitions = definitions.Where(definition => !hasExistingCatalog
            ? true
            : hasEarlierStarterLevel && definition.Order > 4 && !existingSeedKeys.Contains(StarterSeedKey(definition.Order))).ToArray();
        if (missingDefinitions.Length == 0)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var owner = await db.Users.SingleOrDefaultAsync(user => user.Id == ownerId, cancellationToken)
            ?? throw new UnauthorizedAccessException("An authenticated user is required.");
        var levels = missingDefinitions.Select(definition =>
        {
            definition.Id = Guid.NewGuid();
            var level = new FactoryTeacherLevel
            {
                OwnerId = ownerId,
                SeedKey = StarterSeedKey(definition.Order),
                Title = definition.Title.Trim()
            };
            var version = new FactoryLevelVersionEntity
            {
                FactoryLevel = level,
                Version = 1,
                Title = level.Title,
                DefinitionJson = JsonSerializer.Serialize(definition, JsonOptions)
            };
            level.Versions.Add(version);
            return level;
        }).ToArray();
        db.FactoryTeacherLevels.AddRange(levels);
        await db.SaveChangesAsync(cancellationToken);
        foreach (var level in levels) level.CurrentVersionId = level.Versions[0].Id;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static FactoryTeacherLevelDto ToDto(FactoryTeacherLevel level)
    {
        var current = level.CurrentVersion ?? throw new InvalidOperationException("Factory level has no current version.");
        var definition = JsonSerializer.Deserialize<FactoryLevelDefinition>(current.DefinitionJson, JsonOptions)
            ?? throw new InvalidOperationException("Factory level definition snapshot is invalid.");
        return new(level.Id, level.Title, current.Id, definition, current.Version);
    }

    private static string StarterSeedKey(int order) => $"factory-starter-{order}";

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}

public sealed class FactoryLevelDefinitionValidationException(IReadOnlyDictionary<string, string[]> errors) : Exception("Factory level definition is invalid.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class FactoryLevelVersionConflictException() : Exception("The factory level was changed by another request.");
