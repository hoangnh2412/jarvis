namespace Platform.Catalog;

/// <summary>
/// Entity cho bảng catalog_item — mục trong nhóm danh mục.
/// Scope: System (tenant_id=null, org_id=null), Tenant, hoặc Org.
/// </summary>
public class CatalogItemEntity
{
    public Guid Id { get; set; }

    public string GroupCode { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>NULL = System scope.</summary>
    public Guid? TenantId { get; set; }

    /// <summary>NULL = System/Tenant scope.</summary>
    public Guid? OrgId { get; set; }

    /// <summary>Inter-group: trỏ item ở group cha (CAT-BR-019).</summary>
    public Guid? ParentItemId { get; set; }

    /// <summary>Intra-group: trỏ item cha cùng group (CAT-BR-020).</summary>
    public Guid? ParentInGroupItemId { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsHidden { get; set; }

    /// <summary>Mục hệ thống không xoá được (CAT-BR-032).</summary>
    public bool IsSystem { get; set; }

    /// <summary>JSONB stored as string.</summary>
    public string? Metadata { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }
}
