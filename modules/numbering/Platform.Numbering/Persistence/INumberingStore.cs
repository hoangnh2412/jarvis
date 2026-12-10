using Platform.DDD.Domain.Entities;
using Platform.Numbering.Enums;

namespace Platform.Numbering.Persistence;

/// <summary>Internal store — EF satellite implement.</summary>
public interface INumberingStore
{
    // Template
    Task<NumberingTemplateEntity?> GetTemplateByKeyAsync(Guid tenantId, Guid orgId, string key, CancellationToken ct = default);
    Task<NumberingTemplateEntity?> GetTemplateByIdAsync(Guid id, CancellationToken ct = default);
    Task<(IReadOnlyList<NumberingTemplateEntity> Items, int TotalCount)> ListTemplatesAsync(Guid tenantId, Guid orgId, string? search, bool? isActive, int page, int size, CancellationToken ct = default);
    Task<NumberingTemplateEntity> AddTemplateAsync(NumberingTemplateEntity entity, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);

    // Sequence — atomic
    Task<long> IncrementAndGetAsync(Guid templateId, Guid tenantId, Guid orgId, string periodKey, string partitionKey, int step, string? stateJson, CancellationToken ct = default);
    Task<IReadOnlyList<NumberingSequenceEntity>> ListSequencesAsync(Guid templateId, CancellationToken ct = default);
    Task<NumberingSequenceEntity?> GetSequenceAsync(Guid templateId, string periodKey, string partitionKey, CancellationToken ct = default);
    Task SetCounterAsync(Guid sequenceId, long value, CancellationToken ct = default);

    // History
    Task AddHistoryAsync(NumberingHistoryEntity entity, CancellationToken ct = default);
    Task<(IReadOnlyList<NumberingHistoryEntity> Items, int TotalCount)> ListHistoryAsync(Guid templateId, string? status, string? dateFrom, string? dateTo, int page, int size, CancellationToken ct = default);
    Task<IReadOnlyList<NumberingHistoryEntity>> FindByContextAsync(Guid templateId, string field, string value, CancellationToken ct = default);
    Task<NumberingHistoryEntity?> GetHistoryByIdAsync(long id, CancellationToken ct = default);
}

/// <summary>Entity mẫu số.</summary>
public class NumberingTemplateEntity : IEntity<Guid>
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public Guid OrgId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public ResetCycle ResetCycle { get; set; }
    public int Step { get; set; } = 1;
    public bool HistoryEnabled { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
}

/// <summary>Entity chuỗi đang chạy.</summary>
public class NumberingSequenceEntity : IEntity<Guid>
{
    public Guid Id { get; set; }
    public Guid TemplateId { get; set; }
    public Guid TenantId { get; set; }
    public Guid OrgId { get; set; }
    public string PeriodKey { get; set; } = string.Empty;
    public string PartitionKey { get; set; } = string.Empty;
    public long Counter { get; set; }
    public string State { get; set; } = "{}";
    public DateTime? LastGeneratedAt { get; set; }
}

/// <summary>Entity lịch sử sinh số (append-only, soft delete).</summary>
public class NumberingHistoryEntity : IEntity<long>
{
    public long Id { get; set; }
    public Guid TemplateId { get; set; }
    public Guid TenantId { get; set; }
    public Guid OrgId { get; set; }
    public string PeriodKey { get; set; } = string.Empty;
    public string PartitionKey { get; set; } = string.Empty;
    public long Counter { get; set; }
    public string FormattedValue { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public string ContextJson { get; set; } = "{}";
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
}
