using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Platform.OrgStructure;
using Platform.OrgStructure.Models;
using Platform.OrgStructure.Services;
using Platform.Authentication.Realms;
namespace Platform.OrgStructure.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/org-structure")]
public sealed class OrgStructureController(
    IOrgStructureManager structure,
    ILegalEntityProfileService legalEntityProfiles,
    IOrgUnitMemberService unitMembers,
    IOrgStructureWorkingScope workingScope,
    IOrgUserScopeService userScopes) : AppApiControllerBase
{
    [HttpGet("abac-filter")]
    public IActionResult AbacFilter([FromServices] IOptions<OrgStructureOptions> options) =>
        Ok(new { filterAbacByOrgStructure = options.Value.FilterABACByOrgStructure });

    [HttpGet("units")]
    public async Task<IActionResult> ListUnits(
        [FromQuery] Guid? unitTypeCatalogItemId,
        [FromQuery] Guid? legalEntityId,
        [FromQuery] bool? isActive,
        CancellationToken cancellationToken)
    {
        var scope = await workingScope.RequireAsync(cancellationToken).ConfigureAwait(false);
        var items = await structure.ListUnitsAsync(
            new ListOrganizationalUnitsQuery(scope.OrgId, unitTypeCatalogItemId, legalEntityId, isActive),
            cancellationToken).ConfigureAwait(false);
        return Ok(items);
    }

    [HttpGet("units/{id:guid}/descendants")]
    public async Task<IActionResult> Descendants(Guid id, CancellationToken cancellationToken) =>
        Ok(await structure.GetDescendantsAsync(id, cancellationToken).ConfigureAwait(false));

    [HttpPost("units")]
    public async Task<IActionResult> CreateUnit([FromBody] CreateUnitBody body, CancellationToken cancellationToken)
    {
        var scope = await workingScope.RequireAsync(cancellationToken).ConfigureAwait(false);
        var created = await structure.CreateUnitAsync(new CreateOrganizationalUnitInput(
            scope.OrgId,
            scope.TenantId,
            body.Code ?? string.Empty,
            body.Name ?? string.Empty,
            body.UnitTypeCatalogItemId ?? Guid.Empty,
            body.ParentId,
            body.SortOrder,
            body.BusinessProfileId), cancellationToken).ConfigureAwait(false);
        return Ok(created);
    }

    [HttpPut("units/{id:guid}")]
    public async Task<IActionResult> UpdateUnit(Guid id, [FromBody] UpdateUnitBody body, CancellationToken cancellationToken)
    {
        var updated = await structure.UpdateUnitAsync(id, new UpdateOrganizationalUnitInput(
            body.Code ?? string.Empty,
            body.Name ?? string.Empty,
            body.UnitTypeCatalogItemId ?? Guid.Empty,
            body.SortOrder,
            body.BusinessProfileId), cancellationToken).ConfigureAwait(false);
        return Ok(updated);
    }

    [HttpPut("units/{id:guid}/parent")]
    public async Task<IActionResult> MoveUnit(Guid id, [FromBody] MoveUnitBody body, CancellationToken cancellationToken) =>
        Ok(await structure.MoveUnitAsync(id, body.ParentId, cancellationToken).ConfigureAwait(false));

    [HttpPatch("units/{id:guid}/active")]
    public async Task<IActionResult> SetUnitActive(Guid id, [FromBody] ActiveBody body, CancellationToken cancellationToken) =>
        Ok(await structure.SetUnitActiveAsync(id, body.IsActive, cancellationToken).ConfigureAwait(false));

    [HttpGet("legal-entities")]
    public async Task<IActionResult> ListLegalEntities(CancellationToken cancellationToken)
    {
        var scope = await workingScope.RequireAsync(cancellationToken).ConfigureAwait(false);
        return Ok(await legalEntityProfiles.ListAsync(scope.OrgId, cancellationToken).ConfigureAwait(false));
    }

    [HttpPost("legal-entities")]
    public async Task<IActionResult> CreateLegalEntity([FromBody] LegalEntityBody body, CancellationToken cancellationToken)
    {
        var scope = await workingScope.RequireAsync(cancellationToken).ConfigureAwait(false);
        var created = await structure.CreateLegalEntityAsync(
            new CreateLegalEntityInput(scope.OrgId, body.Code ?? string.Empty, body.Name ?? string.Empty, body.TaxId),
            cancellationToken).ConfigureAwait(false);
        await legalEntityProfiles.SaveProfileAsync(created.Id, body.Profile, cancellationToken).ConfigureAwait(false);
        return Ok(await legalEntityProfiles.GetAsync(created.Id, cancellationToken).ConfigureAwait(false));
    }

    [HttpPut("legal-entities/{id:guid}")]
    public async Task<IActionResult> UpdateLegalEntity(Guid id, [FromBody] LegalEntityBody body, CancellationToken cancellationToken)
    {
        await structure.UpdateLegalEntityAsync(
            id,
            new UpdateLegalEntityInput(body.Code ?? string.Empty, body.Name ?? string.Empty, body.TaxId),
            cancellationToken).ConfigureAwait(false);
        await legalEntityProfiles.SaveProfileAsync(id, body.Profile, cancellationToken).ConfigureAwait(false);
        return Ok(await legalEntityProfiles.GetAsync(id, cancellationToken).ConfigureAwait(false));
    }

    [HttpPatch("legal-entities/{id:guid}/active")]
    public async Task<IActionResult> SetLegalEntityActive(Guid id, [FromBody] ActiveBody body, CancellationToken cancellationToken)
    {
        await structure.SetLegalEntityActiveAsync(id, body.IsActive, cancellationToken).ConfigureAwait(false);
        return Ok(await legalEntityProfiles.GetAsync(id, cancellationToken).ConfigureAwait(false));
    }

    [HttpGet("templates/{templateCode}/preview")]
    public IActionResult Preview(string templateCode, [FromQuery] string rootName) =>
        Ok(structure.PreviewTemplate(templateCode, rootName));

    [HttpPost("templates/apply")]
    public async Task<IActionResult> Apply([FromBody] ApplyTemplateBody body, CancellationToken cancellationToken)
    {
        var scope = await workingScope.RequireAsync(cancellationToken).ConfigureAwait(false);
        var nodes = (body.Nodes ?? []).Select(node => new OrgStructureTemplateNode(
            node.Code,
            node.Name,
            node.UnitType,
            node.ParentCode,
            node.Path)).ToArray();
        var written = await structure.ApplyTemplateAsync(new ApplyOrgStructureTemplateInput(
            scope.OrgId,
            scope.TenantId,
            body.TemplateCode ?? string.Empty,
            body.RootName ?? string.Empty,
            body.Confirmed,
            nodes), cancellationToken).ConfigureAwait(false);
        return Ok(written);
    }

    [HttpGet("units/member-summary")]
    public async Task<IActionResult> UnitMemberSummary(CancellationToken cancellationToken)
    {
        var scope = await workingScope.RequireAsync(cancellationToken).ConfigureAwait(false);
        return Ok(await unitMembers.CountByOrgAsync(scope.OrgId, cancellationToken).ConfigureAwait(false));
    }

    [HttpGet("units/{unitId:guid}/members")]
    public async Task<IActionResult> ListUnitMembers(Guid unitId, CancellationToken cancellationToken)
    {
        var scope = await workingScope.RequireAsync(cancellationToken).ConfigureAwait(false);
        return Ok(await unitMembers.ListByUnitAsync(scope.OrgId, unitId, cancellationToken)
            .ConfigureAwait(false));
    }

    [HttpPost("units/{unitId:guid}/members")]
    public async Task<IActionResult> CreateUnitMember(
        Guid unitId,
        [FromBody] UnitMemberBody body,
        CancellationToken cancellationToken)
    {
        var scope = await workingScope.RequireAsync(cancellationToken).ConfigureAwait(false);
        var created = await unitMembers.CreateAsync(
            scope.OrgId,
            unitId,
            new OrgUnitMemberCreateInput(
                body.UserId,
                body.JobPositionId,
                body.JobGradeId,
                body.JobTitleId),
            cancellationToken).ConfigureAwait(false);
        await userScopes.SyncMemberClaimsAsync(
                scope.OrgId,
                body.UserId,
                unitId,
                body.JobPositionId,
                cancellationToken)
            .ConfigureAwait(false);
        return Ok(created);
    }

    [HttpPut("unit-members/{id:guid}")]
    public async Task<IActionResult> UpdateUnitMember(
        Guid id,
        [FromBody] UnitMemberUpdateBody body,
        CancellationToken cancellationToken)
    {
        var updated = await unitMembers.UpdateAsync(
            id,
            new OrgUnitMemberUpdateInput(
                body.JobPositionId,
                body.JobGradeId,
                body.JobTitleId),
            cancellationToken).ConfigureAwait(false);
        var scope = await workingScope.FindAsync(cancellationToken).ConfigureAwait(false);
        if (scope is not null)
        {
            await userScopes.SyncMemberClaimsAsync(
                    scope.Value.OrgId,
                    updated.UserId,
                    updated.OrganizationalUnitId,
                    updated.JobPositionId,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return Ok(updated);
    }

    [HttpPatch("unit-members/{id:guid}/active")]
    public async Task<IActionResult> SetUnitMemberActive(
        Guid id,
        [FromBody] ActiveBody body,
        CancellationToken cancellationToken) =>
        Ok(await unitMembers.SetActiveAsync(id, body.IsActive, cancellationToken).ConfigureAwait(false));

    [HttpPut("users/{userId:guid}/scope")]
    public async Task<IActionResult> SetUserScope(
        Guid userId,
        [FromBody] UserScopeBody body,
        CancellationToken cancellationToken)
    {
        var scope = await workingScope.RequireAsync(cancellationToken).ConfigureAwait(false);
        return Ok(await userScopes.SetUserScopeAsync(scope.OrgId, userId, body.OrganizationalUnitId, cancellationToken)
            .ConfigureAwait(false));
    }

    public sealed class CreateUnitBody
    {
        public string? Code { get; set; }
        public string? Name { get; set; }
        public Guid? UnitTypeCatalogItemId { get; set; }
        public Guid? ParentId { get; set; }
        public int SortOrder { get; set; }
        public Guid? BusinessProfileId { get; set; }
    }

    public sealed class UpdateUnitBody
    {
        public string? Code { get; set; }
        public string? Name { get; set; }
        public Guid? UnitTypeCatalogItemId { get; set; }
        public int SortOrder { get; set; }
        public Guid? BusinessProfileId { get; set; }
    }

    public sealed class MoveUnitBody
    {
        public Guid? ParentId { get; set; }
    }

    public sealed class LegalEntityBody
    {
        public string? Code { get; set; }

        public string? Name { get; set; }

        public string? TaxId { get; set; }

        public LegalEntityProfilePayload? Profile { get; set; }
    }

    public sealed class ActiveBody
    {
        public bool IsActive { get; set; }
    }

    public sealed class UserScopeBody
    {
        public Guid? OrganizationalUnitId { get; set; }
    }

    public sealed class UnitMemberBody
    {
        public Guid UserId { get; set; }

        public Guid JobPositionId { get; set; }

        public Guid JobGradeId { get; set; }

        public Guid? JobTitleId { get; set; }
    }

    public sealed class UnitMemberUpdateBody
    {
        public Guid JobPositionId { get; set; }

        public Guid JobGradeId { get; set; }

        public Guid? JobTitleId { get; set; }
    }

    public sealed class ApplyTemplateBody
    {
        public string? TemplateCode { get; set; }
        public string? RootName { get; set; }
        public bool Confirmed { get; set; }
        public TemplateNodeBody[]? Nodes { get; set; }
    }

    public sealed class TemplateNodeBody
    {
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string UnitType { get; set; } = string.Empty;
        public string? ParentCode { get; set; }
        public string Path { get; set; } = string.Empty;
    }
}