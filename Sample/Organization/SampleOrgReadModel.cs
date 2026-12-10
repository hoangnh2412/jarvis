using Platform.DDD.Domain.Shared.Enums;
using Platform.Orgs.Mapping;

namespace Sample.Organization;

/// <summary>Read model admin Sample — gồm cột host.</summary>
public sealed class SampleOrgDetail
{
    public Guid Id { get; init; }

    public Guid TenantId { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    /// <summary>Mức khoá riêng của org (mức thật xem <c>OrgDescriptor.EffectiveLockLevel</c>).</summary>
    public CatalogLockLevel LockLevel { get; init; }

    public string? TaxCode { get; init; }
}

public sealed class SampleOrgReadMapper : IOrgCatalogReadMapper<Sample.Entities.Org, SampleOrgDetail>
{
    public SampleOrgDetail Map(Sample.Entities.Org entity) =>
        new()
        {
            Id = entity.Id,
            TenantId = entity.TenantId,
            Code = entity.Code,
            Name = entity.Name,
            LockLevel = entity.LockLevel,
            TaxCode = entity.TaxCode,
        };
}
