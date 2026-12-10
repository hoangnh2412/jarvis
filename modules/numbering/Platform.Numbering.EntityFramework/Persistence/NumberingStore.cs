using Microsoft.EntityFrameworkCore;
using Platform.DDD.Domain.Repositories;
using Platform.Numbering.Persistence;

namespace Platform.Numbering.EntityFramework.Persistence;

/// <summary>EF store cho Numbering — CRUD qua IRepository, atomic increment qua raw SQL.</summary>
internal sealed class NumberingStore<TUnitOfWork>(TUnitOfWork unitOfWork) : INumberingStore
    where TUnitOfWork : class, IUnitOfWork
{
    // ─── Template ─────────────────────────────────────────

    public async Task<NumberingTemplateEntity?> GetTemplateByKeyAsync(
        Guid tenantId, Guid orgId, string key, CancellationToken ct = default)
    {
        var repo = await TemplateRepoAsync(ct).ConfigureAwait(false);
        return await repo.GetQuery()
            .FirstOrDefaultAsync(e => e.Key == key, ct)
            .ConfigureAwait(false);
    }

    public async Task<NumberingTemplateEntity?> GetTemplateByIdAsync(Guid id, CancellationToken ct = default)
    {
        var repo = await TemplateRepoAsync(ct).ConfigureAwait(false);
        return await repo.GetByIdAsync(e => e.Id == id, ct).ConfigureAwait(false);
    }

    public async Task<(IReadOnlyList<NumberingTemplateEntity> Items, int TotalCount)> ListTemplatesAsync(
        Guid tenantId, Guid orgId, string? search, bool? isActive, int page, int size, CancellationToken ct = default)
    {
        var repo = await TemplateRepoAsync(ct).ConfigureAwait(false);
        var query = repo.GetQuery().AsNoTracking();

        if (isActive.HasValue)
            query = query.Where(e => e.IsActive == isActive.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(e => e.Key.Contains(term) || e.Description.Contains(term));
        }

        var totalCount = await query.CountAsync(ct).ConfigureAwait(false);
        var items = await query
            .OrderBy(e => e.Key)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return (items, totalCount);
    }

    public async Task<NumberingTemplateEntity> AddTemplateAsync(NumberingTemplateEntity entity, CancellationToken ct = default)
    {
        var repo = await TemplateRepoAsync(ct).ConfigureAwait(false);
        await repo.InsertAsync(entity, ct).ConfigureAwait(false);
        return entity;
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        unitOfWork.SaveChangesAsync(ct);

    // ─── Sequence ─────────────────────────────────────────

    public async Task<long> IncrementAndGetAsync(
        Guid templateId, Guid tenantId, Guid orgId,
        string periodKey, string partitionKey, int step,
        string? stateJson, CancellationToken ct = default)
    {
        var db = await DbContextAsync(ct).ConfigureAwait(false);
        var newId = Guid.NewGuid();
        var initState = stateJson ?? "{}";
        var hasNewState = stateJson is not null;

        // PostgreSQL INSERT ON CONFLICT — atomic row-level lock
        var counter = await db.Database
            .SqlQuery<long>(
                $"""
                INSERT INTO numbering.numbering_sequences
                    ("Id", "TemplateId", "TenantId", "OrgId", "PeriodKey", "PartitionKey", "Counter", "State", "LastGeneratedAt")
                VALUES
                    ({newId}, {templateId}, {tenantId}, {orgId}, {periodKey}, {partitionKey}, {step}, {initState}, NOW() AT TIME ZONE 'UTC')
                ON CONFLICT ("TemplateId", "PeriodKey", "PartitionKey")
                DO UPDATE SET
                    "Counter" = numbering.numbering_sequences."Counter" + {step},
                    "State" = CASE WHEN {hasNewState} THEN {initState} ELSE numbering.numbering_sequences."State" END,
                    "LastGeneratedAt" = NOW() AT TIME ZONE 'UTC'
                RETURNING "Counter"
                """)
            .FirstAsync(ct)
            .ConfigureAwait(false);

        return counter;
    }

    public async Task<IReadOnlyList<NumberingSequenceEntity>> ListSequencesAsync(Guid templateId, CancellationToken ct = default)
    {
        var repo = await SequenceRepoAsync(ct).ConfigureAwait(false);
        return await repo.GetQuery()
            .AsNoTracking()
            .Where(e => e.TemplateId == templateId)
            .OrderByDescending(e => e.LastGeneratedAt)
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<NumberingSequenceEntity?> GetSequenceAsync(
        Guid templateId, string periodKey, string partitionKey, CancellationToken ct = default)
    {
        var repo = await SequenceRepoAsync(ct).ConfigureAwait(false);
        return await repo.GetQuery()
            .FirstOrDefaultAsync(e =>
                e.TemplateId == templateId &&
                e.PeriodKey == periodKey &&
                e.PartitionKey == partitionKey, ct)
            .ConfigureAwait(false);
    }

    public async Task SetCounterAsync(Guid sequenceId, long value, CancellationToken ct = default)
    {
        var repo = await SequenceRepoAsync(ct).ConfigureAwait(false);
        var entity = await repo.GetByIdAsync(e => e.Id == sequenceId, ct).ConfigureAwait(false);
        if (entity is not null)
        {
            entity.Counter = value;
            await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
        }
    }

    // ─── History ──────────────────────────────────────────

    public async Task AddHistoryAsync(NumberingHistoryEntity entity, CancellationToken ct = default)
    {
        var repo = await HistoryRepoAsync(ct).ConfigureAwait(false);
        await repo.InsertAsync(entity, ct).ConfigureAwait(false);
        await unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<(IReadOnlyList<NumberingHistoryEntity> Items, int TotalCount)> ListHistoryAsync(
        Guid templateId, string? status, string? dateFrom, string? dateTo, int page, int size, CancellationToken ct = default)
    {
        var repo = await HistoryRepoAsync(ct).ConfigureAwait(false);
        var query = repo.GetQuery().AsNoTracking()
            .Where(e => e.TemplateId == templateId);

        if (status == "active") query = query.Where(e => !e.IsDeleted);
        else if (status == "deleted") query = query.Where(e => e.IsDeleted);

        if (!string.IsNullOrWhiteSpace(dateFrom) && DateTime.TryParse(dateFrom, out var from))
            query = query.Where(e => e.GeneratedAt >= from);

        if (!string.IsNullOrWhiteSpace(dateTo) && DateTime.TryParse(dateTo, out var to))
            query = query.Where(e => e.GeneratedAt <= to.Date.AddDays(1));

        var totalCount = await query.CountAsync(ct).ConfigureAwait(false);
        var items = await query
            .OrderByDescending(e => e.GeneratedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<NumberingHistoryEntity>> FindByContextAsync(
        Guid templateId, string field, string value, CancellationToken ct = default)
    {
        var db = await DbContextAsync(ct).ConfigureAwait(false);

        // PostgreSQL JSON query: ContextJson::jsonb ->> 'field' = 'value'
        return await db.Set<NumberingHistoryEntity>()
            .FromSqlInterpolated(
                $"""
                SELECT * FROM numbering.numbering_history
                WHERE "TemplateId" = {templateId}
                  AND "IsDeleted" = false
                  AND "ContextJson"::jsonb ->> {field} = {value}
                """)
            .AsNoTracking()
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<NumberingHistoryEntity?> GetHistoryByIdAsync(long id, CancellationToken ct = default)
    {
        var repo = await HistoryRepoAsync(ct).ConfigureAwait(false);
        return await repo.GetByIdAsync(e => e.Id == id, ct).ConfigureAwait(false);
    }

    // ─── Helpers ──────────────────────────────────────────

    private async Task<IRepository<NumberingTemplateEntity>> TemplateRepoAsync(CancellationToken ct) =>
        await unitOfWork.GetRepositoryAsync<IRepository<NumberingTemplateEntity>>(ct).ConfigureAwait(false);

    private async Task<IRepository<NumberingSequenceEntity>> SequenceRepoAsync(CancellationToken ct) =>
        await unitOfWork.GetRepositoryAsync<IRepository<NumberingSequenceEntity>>(ct).ConfigureAwait(false);

    private async Task<IRepository<NumberingHistoryEntity>> HistoryRepoAsync(CancellationToken ct) =>
        await unitOfWork.GetRepositoryAsync<IRepository<NumberingHistoryEntity>>(ct).ConfigureAwait(false);

    private async Task<DbContext> DbContextAsync(CancellationToken ct)
    {
        var storage = await unitOfWork.GetDbContextAsync(ct).ConfigureAwait(false);
        return (DbContext)storage;
    }
}
