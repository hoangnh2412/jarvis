using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.OrgStructure.Models;
using Platform.OrgStructure.Persistence;
using Platform.OrgStructure.Templates;
using Platform.Orgs.Abstractions;

namespace Platform.OrgStructure.Services;

public sealed class OrgStructureManager<TUnit, TLegalEntity> : IOrgStructureManager
    where TUnit : class, IOrganizationalUnitEntity
    where TLegalEntity : class, ILegalEntityEntity
{
    private readonly IOrgStructureStore<TUnit, TLegalEntity> _store;
    private readonly IOrgCatalog _orgs;

    public OrgStructureManager(
        IOrgStructureStore<TUnit, TLegalEntity> store,
        IOrgCatalog orgs)
    {
        _store = store;
        _orgs = orgs;
    }

    public async Task<OrganizationalUnitDescriptor> CreateUnitAsync(
        CreateOrganizationalUnitInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        await _orgs.ValidateForAssignmentAsync(input.OrgId, input.TenantId, cancellationToken).ConfigureAwait(false);

        var code = NormalizeCode(input.Code);
        var name = NormalizeRequired(input.Name, OrgStructureLimits.NameMaxLength);
        ValidateUnitTypeCatalogItemId(input.UnitTypeCatalogItemId);
        var units = await _store.ListUnitsAsync(input.OrgId, cancellationToken).ConfigureAwait(false);
        if (units.Any(unit => unit.Code == code))
            throw new ConflictException(OrgStructureErrorCode.CodeAlreadyExists);

        var parent = await RequireParentAsync(units, input.ParentId, input.OrgId, cancellationToken).ConfigureAwait(false);

        var entity = Create<TUnit>();
        entity.OrgId = input.OrgId;
        entity.TenantId = input.TenantId;
        entity.ParentId = parent?.Id;
        entity.Code = code;
        entity.Name = name;
        entity.UnitTypeCatalogItemId = input.UnitTypeCatalogItemId;
        entity.SortOrder = input.SortOrder;
        entity.IsActive = true;
        entity.BusinessProfileId = input.BusinessProfileId;
        entity.Path = BuildPath(parent?.Path, code);

        await _store.AddUnitAsync(entity, cancellationToken).ConfigureAwait(false);
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ToUnit(entity);
    }

    public async Task<OrganizationalUnitDescriptor> UpdateUnitAsync(
        Guid id,
        UpdateOrganizationalUnitInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        var entity = await FindUnitRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        var code = NormalizeCode(input.Code);
        var name = NormalizeRequired(input.Name, OrgStructureLimits.NameMaxLength);
        ValidateUnitTypeCatalogItemId(input.UnitTypeCatalogItemId);
        var units = await _store.ListUnitsAsync(entity.OrgId, cancellationToken).ConfigureAwait(false);
        if (units.Any(unit => unit.Id != id && unit.Code == code))
            throw new ConflictException(OrgStructureErrorCode.CodeAlreadyExists);

        var parentPath = entity.ParentId is null
            ? null
            : units.First(unit => unit.Id == entity.ParentId).Path;
        var newPath = BuildPath(parentPath, code);
        RewritePaths(units, entity, newPath);
        entity.Code = code;
        entity.Name = name;
        entity.UnitTypeCatalogItemId = input.UnitTypeCatalogItemId;
        entity.SortOrder = input.SortOrder;
        entity.BusinessProfileId = input.BusinessProfileId;
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ToUnit(entity);
    }

    public async Task<OrganizationalUnitDescriptor> MoveUnitAsync(
        Guid id,
        Guid? parentId,
        CancellationToken cancellationToken = default)
    {
        var entity = await FindUnitRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        var units = await _store.ListUnitsAsync(entity.OrgId, cancellationToken).ConfigureAwait(false);
        if (parentId == id)
            throw new BadRequestException(OrgStructureErrorCode.InvalidParent);

        TUnit? parent = null;
        if (parentId is Guid parentValue)
        {
            parent = units.FirstOrDefault(unit => unit.Id == parentValue)
                ?? await _store.FindUnitAsync(parentValue, cancellationToken).ConfigureAwait(false)
                ?? throw new NotFoundException(OrgStructureErrorCode.NotFound);
            if (parent.OrgId != entity.OrgId)
                throw new BadRequestException(OrgStructureErrorCode.InvalidParent);
            if (!parent.IsActive)
                throw new ConflictException(OrgStructureErrorCode.ParentInactive);
            if (parent.Path == entity.Path || parent.Path.StartsWith(entity.Path + "/", StringComparison.Ordinal))
                throw new BadRequestException(OrgStructureErrorCode.InvalidParent);
        }

        RewritePaths(units, entity, BuildPath(parent?.Path, entity.Code));
        entity.ParentId = parent?.Id;
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ToUnit(entity);
    }

    public async Task<OrganizationalUnitDescriptor> SetUnitActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var entity = await FindUnitRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        if (isActive && entity.ParentId is Guid parentId)
        {
            var parent = await FindUnitRequiredAsync(parentId, cancellationToken).ConfigureAwait(false);
            if (!parent.IsActive)
                throw new ConflictException(OrgStructureErrorCode.ParentInactive);
        }

        entity.IsActive = isActive;
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ToUnit(entity);
    }

    public async Task<OrganizationalUnitDescriptor> GetUnitAsync(Guid id, CancellationToken cancellationToken = default) =>
        ToUnit(await FindUnitRequiredAsync(id, cancellationToken).ConfigureAwait(false));

    public async Task<IReadOnlyList<OrganizationalUnitDescriptor>> ListUnitsAsync(
        ListOrganizationalUnitsQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var units = await _store.ListUnitsAsync(query.OrgId, cancellationToken).ConfigureAwait(false);
        IEnumerable<TUnit> rows = units;
        if (query.UnitTypeCatalogItemId is Guid unitTypeId && unitTypeId != Guid.Empty)
        {
            rows = rows.Where(unit => unit.UnitTypeCatalogItemId == unitTypeId);
        }

        if (query.BusinessProfileId is Guid legalEntityId)
            rows = rows.Where(unit => unit.BusinessProfileId == legalEntityId);
        if (query.IsActive is bool active)
            rows = rows.Where(unit => unit.IsActive == active);

        return OrderUnitsForList(rows).Select(ToUnit).ToArray();
    }

    public async Task<IReadOnlyList<OrganizationalUnitDescriptor>> GetDescendantsAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var entity = await FindUnitRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        var units = await _store.ListUnitsAsync(entity.OrgId, cancellationToken).ConfigureAwait(false);
        var prefix = entity.Path + "/";
        return units
            .Where(unit => unit.Path.StartsWith(prefix, StringComparison.Ordinal))
            .OrderBy(unit => unit.Path, StringComparer.Ordinal)
            .Select(ToUnit)
            .ToArray();
    }

    public async Task<LegalEntityDescriptor> CreateLegalEntityAsync(
        CreateLegalEntityInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        var code = NormalizeCode(input.Code);
        var name = NormalizeRequired(input.Name, OrgStructureLimits.NameMaxLength);
        var taxId = NormalizeOptional(input.TaxId, OrgStructureLimits.TaxIdMaxLength);
        var rows = await _store.ListLegalEntitiesAsync(input.OrgId, cancellationToken).ConfigureAwait(false);
        if (rows.Any(row => row.Code == code))
            throw new ConflictException(OrgStructureErrorCode.CodeAlreadyExists);

        var entity = Create<TLegalEntity>();
        entity.OrgId = input.OrgId;
        entity.Code = code;
        entity.Name = name;
        entity.TaxId = taxId;
        entity.IsActive = true;
        await _store.AddLegalEntityAsync(entity, cancellationToken).ConfigureAwait(false);
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ToLegal(entity);
    }

    public async Task<LegalEntityDescriptor> UpdateLegalEntityAsync(
        Guid id,
        UpdateLegalEntityInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        var entity = await FindLegalRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        var code = NormalizeCode(input.Code);
        var rows = await _store.ListLegalEntitiesAsync(entity.OrgId, cancellationToken).ConfigureAwait(false);
        if (rows.Any(row => row.Id != id && row.Code == code))
            throw new ConflictException(OrgStructureErrorCode.CodeAlreadyExists);

        entity.Code = code;
        entity.Name = NormalizeRequired(input.Name, OrgStructureLimits.NameMaxLength);
        entity.TaxId = NormalizeOptional(input.TaxId, OrgStructureLimits.TaxIdMaxLength);
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ToLegal(entity);
    }

    public async Task<LegalEntityDescriptor> SetLegalEntityActiveAsync(
        Guid id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var entity = await FindLegalRequiredAsync(id, cancellationToken).ConfigureAwait(false);
        if (!isActive)
        {
            var units = await _store.ListUnitsAsync(entity.OrgId, cancellationToken).ConfigureAwait(false);
            if (units.Any(unit => unit.IsActive && unit.BusinessProfileId == id))
                throw new ConflictException(OrgStructureErrorCode.InvalidLegalEntity);
        }

        entity.IsActive = isActive;
        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ToLegal(entity);
    }

    public async Task<IReadOnlyList<LegalEntityDescriptor>> ListLegalEntitiesAsync(
        Guid orgId,
        CancellationToken cancellationToken = default)
    {
        var rows = await _store.ListLegalEntitiesAsync(orgId, cancellationToken).ConfigureAwait(false);
        return rows.OrderBy(row => row.Code, StringComparer.Ordinal).Select(ToLegal).ToArray();
    }

    public OrgStructureTemplatePreview PreviewTemplate(string templateCode, string rootName)
    {
        try
        {
            if (string.Equals(templateCode, OrgStructureLimits.SimpleCompanyTemplate, StringComparison.Ordinal))
                return SimpleCompanyTemplate.Preview(rootName);
            if (string.Equals(templateCode, OrgStructureLimits.CorporationTemplate, StringComparison.Ordinal))
                return CorporationTemplate.Preview(rootName);
            if (string.Equals(templateCode, OrgStructureLimits.HoldingGroupTemplate, StringComparison.Ordinal))
                return HoldingGroupTemplate.Preview(rootName);

            throw new BadRequestException(OrgStructureErrorCode.InvalidInput);
        }
        catch (ArgumentException)
        {
            throw new BadRequestException(OrgStructureErrorCode.InvalidInput);
        }
    }

    public async Task<IReadOnlyList<OrganizationalUnitDescriptor>> ApplyTemplateAsync(
        ApplyOrgStructureTemplateInput input,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!input.Confirmed)
            throw new BadRequestException(OrgStructureErrorCode.InvalidInput);

        await _orgs.ValidateForAssignmentAsync(input.OrgId, input.TenantId, cancellationToken).ConfigureAwait(false);
        var preview = PreviewTemplate(input.TemplateCode, input.RootName);
        if (!SamePreview(preview.Nodes, input.Nodes))
            throw new BadRequestException(OrgStructureErrorCode.InvalidInput);

        var existing = await _store.ListUnitsAsync(input.OrgId, cancellationToken).ConfigureAwait(false);
        if (existing.Count > 0)
            throw new ConflictException(OrgStructureErrorCode.TemplateNotEmpty);

        var unitTypeMap = input.UnitTypeCodeToIdMap
            ?? throw new BadRequestException(OrgStructureErrorCode.InvalidInput);
        var created = new List<TUnit>(preview.Nodes.Count);
        foreach (var node in preview.Nodes)
        {
            if (!unitTypeMap.TryGetValue(node.UnitType, out var unitTypeCatalogItemId) || unitTypeCatalogItemId == Guid.Empty)
                throw new BadRequestException(OrgStructureErrorCode.InvalidInput);
            var parent = node.ParentCode is null
                ? null
                : created.First(unit => unit.Code == node.ParentCode);
            var entity = Create<TUnit>();
            entity.OrgId = input.OrgId;
            entity.TenantId = input.TenantId;
            entity.ParentId = parent?.Id;
            entity.Code = node.Code;
            entity.Name = node.Name;
            entity.UnitTypeCatalogItemId = unitTypeCatalogItemId;
            entity.SortOrder = 0;
            entity.IsActive = true;
            entity.Path = node.Path;
            await _store.AddUnitAsync(entity, cancellationToken).ConfigureAwait(false);
            created.Add(entity);
        }

        await _store.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return created.Select(ToUnit).ToArray();
    }

    private async Task<TUnit?> RequireParentAsync(
        IReadOnlyList<TUnit> units,
        Guid? parentId,
        Guid orgId,
        CancellationToken cancellationToken)
    {
        if (parentId is not Guid value)
            return null;

        var parent = units.FirstOrDefault(unit => unit.Id == value)
            ?? await FindUnitRequiredAsync(value, cancellationToken).ConfigureAwait(false);
        if (parent.OrgId != orgId)
            throw new BadRequestException(OrgStructureErrorCode.InvalidParent);
        if (!parent.IsActive)
            throw new ConflictException(OrgStructureErrorCode.ParentInactive);
        return parent;
    }

    private async Task<TUnit> FindUnitRequiredAsync(Guid id, CancellationToken cancellationToken) =>
        await _store.FindUnitAsync(id, cancellationToken).ConfigureAwait(false)
        ?? throw new NotFoundException(OrgStructureErrorCode.NotFound);

    private async Task<TLegalEntity> FindLegalRequiredAsync(Guid id, CancellationToken cancellationToken) =>
        await _store.FindLegalEntityAsync(id, cancellationToken).ConfigureAwait(false)
        ?? throw new NotFoundException(OrgStructureErrorCode.NotFound);

    private static void RewritePaths(IReadOnlyList<TUnit> units, TUnit node, string newPath)
    {
        var oldPath = node.Path;
        if (string.Equals(oldPath, newPath, StringComparison.Ordinal))
            return;

        foreach (var unit in units)
        {
            if (unit.Id == node.Id || oldPath.Length == 0)
                continue;
            if (unit.Path.StartsWith(oldPath + "/", StringComparison.Ordinal))
                unit.Path = newPath + unit.Path[oldPath.Length..];
        }

        node.Path = newPath;
    }

    private static string BuildPath(string? parentPath, string code)
    {
        var path = string.IsNullOrEmpty(parentPath) ? "/" + code : parentPath + "/" + code;
        if (path.Length > OrgStructureLimits.PathMaxLength)
            throw new BadRequestException(OrgStructureErrorCode.InvalidInput);
        return path;
    }

    private static bool SamePreview(
        IReadOnlyList<OrgStructureTemplateNode> expected,
        IReadOnlyList<OrgStructureTemplateNode> actual)
    {
        if (actual is null || expected.Count != actual.Count)
            return false;

        var left = expected.OrderBy(node => node.Code, StringComparer.Ordinal).ToArray();
        var right = actual.OrderBy(node => node.Code, StringComparer.Ordinal).ToArray();
        for (var index = 0; index < left.Length; index++)
        {
            if (left[index] != right[index])
                return false;
        }

        return true;
    }

    private static T Create<T>()
        where T : class
    {
        var entity = (T)Activator.CreateInstance(typeof(T))!;
        if (entity is IOrganizationalUnitEntity unit)
            unit.Id = Guid.NewGuid();
        else if (entity is ILegalEntityEntity legal)
            legal.Id = Guid.NewGuid();
        return entity;
    }

    private static string NormalizeCode(string? value)
    {
        var normalized = OrgStructureLimits.NormalizeCode(value ?? string.Empty);
        if (normalized.Length == 0 || normalized.Length > OrgStructureLimits.CodeMaxLength)
            throw new BadRequestException(OrgStructureErrorCode.InvalidInput);
        return normalized;
    }

    private static string NormalizeRequired(string? value, int maxLength)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > maxLength)
            throw new BadRequestException(OrgStructureErrorCode.InvalidInput);
        return trimmed;
    }

    private static string? NormalizeOptional(string? value, int maxLength)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
            return null;
        if (trimmed.Length > maxLength)
            throw new BadRequestException(OrgStructureErrorCode.InvalidInput);
        return trimmed;
    }

    private static void ValidateUnitTypeCatalogItemId(Guid value)
    {
        if (value == Guid.Empty)
            throw new BadRequestException(OrgStructureErrorCode.InvalidInput);
    }

    private static IReadOnlyList<TUnit> OrderUnitsForList(IEnumerable<TUnit> rows)
    {
        var list = rows.ToList();
        if (list.Count == 0)
            return list;

        var byParent = list.ToLookup(unit => unit.ParentId);
        var ordered = new List<TUnit>(list.Count);
        var visited = new HashSet<Guid>();

        void Walk(Guid? parentId)
        {
            foreach (var unit in byParent[parentId]
                         .OrderBy(unit => unit.SortOrder)
                         .ThenBy(unit => unit.Name, StringComparer.Ordinal))
            {
                if (!visited.Add(unit.Id))
                    continue;
                ordered.Add(unit);
                Walk(unit.Id);
            }
        }

        Walk(null);
        foreach (var unit in list)
        {
            if (visited.Add(unit.Id))
                ordered.Add(unit);
        }

        return ordered;
    }

    private static OrganizationalUnitDescriptor ToUnit(TUnit entity) => new()
    {
        Id = entity.Id,
        OrgId = entity.OrgId,
        TenantId = entity.TenantId,
        ParentId = entity.ParentId,
        Code = entity.Code,
        Name = entity.Name,
        UnitTypeCatalogItemId = entity.UnitTypeCatalogItemId,
        SortOrder = entity.SortOrder,
        IsActive = entity.IsActive,
        BusinessProfileId = entity.BusinessProfileId,
        Path = entity.Path,
    };

    private static LegalEntityDescriptor ToLegal(TLegalEntity entity) => new()
    {
        Id = entity.Id,
        OrgId = entity.OrgId,
        Code = entity.Code,
        Name = entity.Name,
        TaxId = entity.TaxId,
        IsActive = entity.IsActive,
    };
}