using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.Authentication;
using Platform.Catalog.Contracts;
using Platform.DDD.Domain.Services;

namespace Platform.Catalog.Api.Controllers;

/// <summary>
/// Catalog API — single controller for both Platform and App scopes (SAD §4).
/// <list type="bullet">
///   <item>Platform admin (realm=platform): scope = System (tenantId=null, orgId=null).</item>
///   <item>Tenant admin (realm=app, no org): scope = Tenant.</item>
///   <item>Org admin (realm=app, with org): scope = Org.</item>
/// </list>
/// Scope is implicit from the authenticated session — request body never carries scope fields.
/// Lock check is handled by <c>MultiOrgMiddleware</c> / <c>ReadOnlyRequestFilter</c> (SAD §10).
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/catalogs")]
[Authorize]
public sealed class CatalogController(
    ICatalogReader reader,
    ICatalogWriter writer,
    ICurrentTenantAccessor currentTenant,
    ICurrentOrgAccessor currentOrg) : ControllerBase
{
    // ───────────────────── Scope helpers ─────────────────────

    /// <summary>
    /// Resolve scope from the current session.
    /// Platform admin → System (null, null); App → ambient tenant/org.
    /// </summary>
    private (Guid? TenantId, Guid? OrgId) ResolveScope()
    {
        if (AccessTokenRealm.IsPlatform(HttpContext))
            return (null, null);

        return (currentTenant.TenantId, currentOrg.OrgId);
    }

    // ───────────────────── Groups ─────────────────────

    /// <summary>List effective groups for the current scope (SAD §4.1).</summary>
    [HttpGet]
    public async Task<IActionResult> ListGroups(CancellationToken cancellationToken)
    {
        var (tenantId, orgId) = ResolveScope();
        var groups = await reader.ListEffectiveGroupsAsync(tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);
        return Ok(groups);
    }

    /// <summary>Create a new catalog group at the current scope.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateGroup(
        [FromBody] CreateGroupRequest request,
        CancellationToken cancellationToken)
    {
        var (tenantId, orgId) = ResolveScope();
        var entity = await writer.CreateGroupAsync(new CreateCatalogGroupInput
        {
            Code = request.Code,
            Name = request.Name,
            TenantId = tenantId,
            OrgId = orgId,
            ParentGroupCode = request.ParentGroupCode,
            SortOrder = request.SortOrder,
            Metadata = request.Metadata,
        }, cancellationToken).ConfigureAwait(false);

        return Ok(entity);
    }

    /// <summary>Update a catalog group at the current scope (name, sortOrder, metadata).</summary>
    [HttpPut("{groupCode}")]
    public async Task<IActionResult> UpdateGroup(
        string groupCode,
        [FromBody] UpdateGroupRequest request,
        CancellationToken cancellationToken)
    {
        var (tenantId, orgId) = ResolveScope();
        var entity = await writer.UpdateGroupAsync(new UpdateCatalogGroupInput
        {
            Code = groupCode,
            TenantId = tenantId,
            OrgId = orgId,
            Name = request.Name,
            SortOrder = request.SortOrder,
            Metadata = request.Metadata,
        }, cancellationToken).ConfigureAwait(false);

        return Ok(entity);
    }

    // ───────────────────── Items ─────────────────────

    /// <summary>List effective items for a group at the current scope (SAD §4.1, §5).</summary>
    [HttpGet("{groupCode}/items")]
    public async Task<IActionResult> ListItems(
        string groupCode,
        CancellationToken cancellationToken)
    {
        var (tenantId, orgId) = ResolveScope();
        var items = await reader.ListEffectiveItemsAsync(groupCode, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);
        return Ok(items);
    }

    /// <summary>Create a new catalog item in a group at the current scope.</summary>
    [HttpPost("{groupCode}/items")]
    public async Task<IActionResult> CreateItem(
        string groupCode,
        [FromBody] CreateItemRequest request,
        CancellationToken cancellationToken)
    {
        var (tenantId, orgId) = ResolveScope();
        var entity = await writer.CreateItemAsync(new CreateCatalogItemInput
        {
            GroupCode = groupCode,
            Code = request.Code,
            Name = request.Name,
            TenantId = tenantId,
            OrgId = orgId,
            ParentItemId = request.ParentItemId,
            ParentInGroupItemId = request.ParentInGroupItemId,
            SortOrder = request.SortOrder,
            Metadata = request.Metadata,
        }, cancellationToken).ConfigureAwait(false);

        return Ok(entity);
    }

    /// <summary>Update a catalog item at the current scope.</summary>
    [HttpPut("{groupCode}/items/{code}")]
    public async Task<IActionResult> UpdateItem(
        string groupCode,
        string code,
        [FromBody] UpdateItemRequest request,
        CancellationToken cancellationToken)
    {
        var (tenantId, orgId) = ResolveScope();
        var entity = await writer.UpdateItemAsync(new UpdateCatalogItemInput
        {
            GroupCode = groupCode,
            Code = code,
            TenantId = tenantId,
            OrgId = orgId,
            Name = request.Name,
            ParentItemId = request.ParentItemId,
            ParentInGroupItemId = request.ParentInGroupItemId,
            SortOrder = request.SortOrder,
            IsActive = request.IsActive,
            Metadata = request.Metadata,
        }, cancellationToken).ConfigureAwait(false);

        return Ok(entity);
    }

    /// <summary>Soft-delete a catalog item at the current scope (CAT-BR-013).</summary>
    [HttpDelete("{groupCode}/items/{code}")]
    public async Task<IActionResult> DeleteItem(
        string groupCode,
        string code,
        CancellationToken cancellationToken)
    {
        var (tenantId, orgId) = ResolveScope();
        await writer.DeleteItemAsync(groupCode, code, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);
        return Ok();
    }

    // ───────────────────── Item actions ─────────────────────

    /// <summary>Override (shadow) an item from a broader scope at the current scope.</summary>
    [HttpPost("{groupCode}/items/{code}/override")]
    public async Task<IActionResult> OverrideItem(
        string groupCode,
        string code,
        [FromBody] OverrideItemRequest request,
        CancellationToken cancellationToken)
    {
        var (tenantId, orgId) = ResolveScope();
        var entity = await writer.OverrideItemAsync(new OverrideCatalogItemInput
        {
            GroupCode = groupCode,
            Code = code,
            TenantId = tenantId,
            OrgId = orgId,
            Name = request.Name,
            ParentInGroupItemId = request.ParentInGroupItemId,
            SortOrder = request.SortOrder,
            IsActive = request.IsActive,
            Metadata = request.Metadata,
        }, cancellationToken).ConfigureAwait(false);

        return Ok(entity);
    }

    /// <summary>Revert an override — soft-delete the shadow row, restoring the base item.</summary>
    [HttpDelete("{groupCode}/items/{code}/override")]
    public async Task<IActionResult> RevertOverride(
        string groupCode,
        string code,
        CancellationToken cancellationToken)
    {
        var (tenantId, orgId) = ResolveScope();
        await writer.RevertOverrideAsync(groupCode, code, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);
        return Ok();
    }

    /// <summary>Hide an item at the current scope (CAT-BR-015: no children allowed).</summary>
    [HttpPost("{groupCode}/items/{code}/hide")]
    public async Task<IActionResult> HideItem(
        string groupCode,
        string code,
        CancellationToken cancellationToken)
    {
        var (tenantId, orgId) = ResolveScope();
        await writer.HideItemAsync(groupCode, code, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);
        return Ok();
    }

    /// <summary>Deactivate an item at the current scope.</summary>
    [HttpPost("{groupCode}/items/{code}/deactivate")]
    public async Task<IActionResult> DeactivateItem(
        string groupCode,
        string code,
        CancellationToken cancellationToken)
    {
        var (tenantId, orgId) = ResolveScope();
        await writer.DeactivateItemAsync(groupCode, code, tenantId, orgId, cancellationToken)
            .ConfigureAwait(false);
        return Ok();
    }
}