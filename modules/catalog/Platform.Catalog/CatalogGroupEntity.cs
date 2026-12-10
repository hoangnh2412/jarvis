namespace Platform.Catalog;

/// <summary>
/// Entity cho bảng catalog_group — nhóm danh mục.
/// Scope: System (tenant_id=null, org_id=null), Tenant, hoặc Org.
/// </summary>
public class CatalogGroupEntity
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>NULL = System scope.</summary>
    public Guid? TenantId { get; set; }

    /// <summary>NULL = System/Tenant scope.</summary>
    public Guid? OrgId { get; set; }

    /// <summary>Inter-group: code của group cha (1 cấp — CAT-BR-019).</summary>
    public string? ParentGroupCode { get; set; }

    public int SortOrder { get; set; }

    /// <summary>Nhóm hệ thống không xoá được (CAT-BR-032).</summary>
    public bool IsSystem { get; set; }

    /// <summary>JSONB stored as string.</summary>
    public string? Metadata { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }
}
