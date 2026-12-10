using Platform.Tenants.Models;

namespace Platform.Orgs.Api.Models;

public sealed class CreateOrgHttpRequest
{
    /// <summary>Bắt buộc trên Platform khi không gửi query <c>tenantId</c>.</summary>
    public Guid? TenantId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public Guid? ParentId { get; set; }

    public CatalogAdminAccountInput? InitialAdmin { get; set; }
}

public sealed class UpdateOrgHttpRequest
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
}

/// <summary>Body tạo Org từ site App — không có <c>TenantId</c> (ambient từ JWT, ADR realm-scope-lock D2).</summary>
public sealed class CreateOrgAppHttpRequest
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public Guid? ParentId { get; set; }

    /// <summary>BR-004: tạo Org luôn kèm admin đầu tiên.</summary>
    public CatalogAdminAccountInput? InitialAdmin { get; set; }
}
