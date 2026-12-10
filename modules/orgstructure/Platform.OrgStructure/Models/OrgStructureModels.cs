namespace Platform.OrgStructure.Models;

public sealed class OrganizationalUnitDescriptor
{
    public Guid Id { get; init; }

    public Guid OrgId { get; init; }

    public Guid TenantId { get; init; }

    public Guid? ParentId { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public Guid UnitTypeCatalogItemId { get; init; }

    public int SortOrder { get; init; }

    public bool IsActive { get; init; }

    public Guid? BusinessProfileId { get; init; }

    public string Path { get; init; } = string.Empty;
}

public sealed class LegalEntityDescriptor
{
    public Guid Id { get; init; }

    public Guid OrgId { get; init; }

    public string Code { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string? TaxId { get; init; }

    public bool IsActive { get; init; }
}

public sealed record CreateOrganizationalUnitInput(
    Guid OrgId,
    Guid TenantId,
    string Code,
    string Name,
    Guid UnitTypeCatalogItemId,
    Guid? ParentId,
    int SortOrder,
    Guid? BusinessProfileId);

public sealed record UpdateOrganizationalUnitInput(
    string Code,
    string Name,
    Guid UnitTypeCatalogItemId,
    int SortOrder,
    Guid? BusinessProfileId);

public sealed record ListOrganizationalUnitsQuery(
    Guid OrgId,
    Guid? UnitTypeCatalogItemId,
    Guid? BusinessProfileId,
    bool? IsActive);

public sealed record CreateLegalEntityInput(Guid OrgId, string Code, string Name, string? TaxId);

public sealed record UpdateLegalEntityInput(string Code, string Name, string? TaxId);

public sealed record OrgStructureTemplateNode(
    string Code,
    string Name,
    string UnitType,
    string? ParentCode,
    string Path);

public sealed record OrgStructureTemplatePreview(
    string TemplateCode,
    string RootName,
    IReadOnlyList<OrgStructureTemplateNode> Nodes);

public sealed record ApplyOrgStructureTemplateInput(
    Guid OrgId,
    Guid TenantId,
    string TemplateCode,
    string RootName,
    bool Confirmed,
    IReadOnlyList<OrgStructureTemplateNode> Nodes,
    IReadOnlyDictionary<string, Guid>? UnitTypeCodeToIdMap = null);