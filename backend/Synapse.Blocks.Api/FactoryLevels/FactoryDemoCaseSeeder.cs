using Microsoft.EntityFrameworkCore;
using Synapse.Blocks.Api.Cases;
using Synapse.Blocks.Api.Contracts.Cases;
using Synapse.Blocks.Api.Data;

namespace Synapse.Blocks.Api.FactoryLevels;

public sealed class FactoryDemoCaseSeeder(AppDbContext db, FactoryLevelService factoryLevels, CaseService cases)
{
    public const string DemoCaseTitle = "Инженерный факультет: производственные цепочки";
    private const string AdvancedDemoCaseTitle = "Инженерный факультет: маршруты и оборудование";
    private const string MainSeedKey = "factory-demo-main";
    private const string AdvancedSeedKey = "factory-demo-advanced";

    public async Task EnsureAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        var levels = await factoryLevels.ListAsync(ownerId, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtext({0}))", [$"factory-demo-case:{ownerId}"], cancellationToken);

        var existingDemo = await db.TeacherCases.AsNoTracking()
            .Include(item => item.Sections)
            .ThenInclude(section => section.Items)
            .Where(item => item.OwnerId == ownerId && (item.SeedKey == MainSeedKey || item.Title == DemoCaseTitle))
            .OrderBy(item => item.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (existingDemo is not null)
        {
            var legacyMissionCount = existingDemo.Sections.SelectMany(section => section.Items)
                .Count(item => item.Kind == "factory");
            var advancedExists = await db.TeacherCases.AnyAsync(item => item.OwnerId == ownerId
                && (item.SeedKey == AdvancedSeedKey || item.Title == AdvancedDemoCaseTitle), cancellationToken);
            if (existingDemo.SeedKey is null)
            {
                var trackedDemo = await db.TeacherCases.SingleAsync(item => item.Id == existingDemo.Id, cancellationToken);
                trackedDemo.SeedKey = MainSeedKey;
                await db.SaveChangesAsync(cancellationToken);
            }

            if (legacyMissionCount == 4 && !advancedExists)
            {
                var advancedLevels = await db.FactoryTeacherLevels.AsNoTracking()
                    .Where(level => level.OwnerId == ownerId && level.CurrentVersionId != null
                        && (level.SeedKey == "factory-starter-5" || level.SeedKey == "factory-starter-6"))
                    .OrderBy(level => level.SeedKey)
                    .Select(level => new { level.Title, level.CurrentVersionId })
                    .ToArrayAsync(cancellationToken);
                if (advancedLevels.Length == 2)
                {
                    var advancedContent = advancedLevels.Select(level => new CaseContentItemInput(
                        "factory", null, null, level.Title, level.CurrentVersionId)).ToArray();
                    var advancedId = await CreateSeededCaseAsync(ownerId, AdvancedSeedKey, new CreateCaseRequest(
                    CaseService.OrderedLevels,
                    AdvancedDemoCaseTitle,
                    "Две дополнительные задачи: разделение и соединение потоков, затем производство многокомпонентного устройства.",
                    [new CaseSectionInput("Новые маршруты и станки", advancedContent)],
                    CaseProgressionMode.Sequential), cancellationToken);
                    await cases.PublishAsync(ownerId, advancedId, cancellationToken);
                }
            }
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        var content = levels.OrderBy(level => level.Definition.Order).Select(level => new CaseContentItemInput(
            "factory", null, null, level.Title, level.CurrentVersionId)).ToArray();
        var createdId = await CreateSeededCaseAsync(ownerId, MainSeedKey, new CreateCaseRequest(
            CaseService.OrderedLevels,
            DemoCaseTitle,
            "Шесть заданий инженерного факультета: добыча и обработка сырья, маршрутизация потоков и сборка деталей.",
            [new CaseSectionInput("Цех производственных систем", content)],
            CaseProgressionMode.Sequential), cancellationToken);
        await cases.PublishAsync(ownerId, createdId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<Guid> CreateSeededCaseAsync(string ownerId, string seedKey, CreateCaseRequest request, CancellationToken cancellationToken)
    {
        var created = await cases.CreateAsync(ownerId, request, cancellationToken);
        var entity = await db.TeacherCases.SingleAsync(item => item.Id == created.Id && item.OwnerId == ownerId, cancellationToken);
        entity.SeedKey = seedKey;
        await db.SaveChangesAsync(cancellationToken);
        return created.Id;
    }
}
