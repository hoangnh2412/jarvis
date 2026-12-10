using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.DDD.Domain.Shared.Enums;
using Platform.Orgs.Authorization;
using Platform.Orgs;
using Platform.Orgs.Abstractions;
using Platform.Orgs.Api.Models;
using Platform.Orgs.Models;
using Platform.Orgs.Services;
using Platform.Tenants.Models;
using Platform.Tenants.Services;
using Platform.Authentication.Realms;

namespace Platform.Orgs.Api.Controllers;

/// <summary>
/// Catalog Org trên Master (<c>/platform/orgs</c>) — ADR 2026-11-19 realm-scope-lock D3.
/// Org Id duy nhất toàn catalog nên <c>{id}</c> không nhận tenant; tạo mới nhận <c>tenantId</c> trong body.
/// Không có API xoá — khoá thay (D4).
/// </summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/platform/orgs")]
[ApiController]
[Authorize(Policy = PlatformOrgPermissions.View)]
public sealed class PlatformOrgController(
    IOrgManager orgManager,
    IPlatformCatalogAdminProvisioner? adminProvisioner = null) : PlatformApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(
        [FromQuery] CatalogLockLevel? lockLevel,
        [FromQuery] string? search,
        [FromQuery] Guid? tenantId,
        CancellationToken cancellationToken)
    {
        var items = await orgManager
            .ListCatalogAsync(new ListOrgsQuery { LockLevel = lockLevel, Search = search }, tenantId, cancellationToken)
            .ConfigureAwait(false);
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var org = await orgManager.GetCatalogByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(OrgRequestGuard.RequireFound(org));
    }

    [HttpGet("by-code/{code}")]
    public async Task<IActionResult> GetByCodeAsync(
        string code,
        [FromQuery] Guid tenantId,
        CancellationToken cancellationToken)
    {
        var org = await orgManager.GetByCodeInTenantAsync(tenantId, code, cancellationToken).ConfigureAwait(false);
        return Ok(OrgRequestGuard.RequireFound(org));
    }

    [HttpPost]
    [Authorize(Policy = PlatformOrgPermissions.Create)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateOrgHttpRequest request,
        CancellationToken cancellationToken)
    {
        var initialAdmin = OrgRequestGuard.RequireInitialAdmin(request.InitialAdmin);
        var created = await orgManager
            .CreateInTenantAsync(request.TenantId ?? Guid.Empty, new CreateOrgInput
            {
                Code = request.Code,
                Name = request.Name,
                ParentId = request.ParentId,
                InitialAdmin = initialAdmin,
            }, cancellationToken)
            .ConfigureAwait(false);

        if (adminProvisioner is not null)
        {
            var admin = await adminProvisioner
                .ProvisionOrgAdminAsync(created.TenantId, created.Id, initialAdmin, cancellationToken)
                .ConfigureAwait(false);
            return Ok(new { org = created, initialAdmin = admin });
        }

        return Ok(created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PlatformOrgPermissions.Update)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateOrgHttpRequest request,
        CancellationToken cancellationToken)
    {
        var org = await RequireOrgAsync(id, cancellationToken).ConfigureAwait(false);
        var updated = await orgManager
            .UpdateInTenantAsync(org.TenantId, id, new UpdateOrgInput { Code = request.Code, Name = request.Name }, cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }

    /// <summary>Đặt mức khoá riêng; body <c>{ "level": "none" | "write" | "readWrite" }</c>. Trả descriptor mới.</summary>
    [HttpPatch("{id:guid}/lock")]
    [Authorize(Policy = PlatformOrgPermissions.Delete)]
    public async Task<IActionResult> SetLockAsync(
        Guid id,
        [FromBody] SetCatalogLockHttpRequest request,
        CancellationToken cancellationToken)
    {
        var level = OrgRequestGuard.RequireLockLevel(request.Level);
        var org = await RequireOrgAsync(id, cancellationToken).ConfigureAwait(false);
        var updated = await orgManager
            .SetLockInTenantAsync(org.TenantId, id, level, cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }

    private async Task<OrgDescriptor> RequireOrgAsync(Guid id, CancellationToken cancellationToken) =>
        OrgRequestGuard.RequireFound(await orgManager.GetCatalogByIdAsync(id, cancellationToken).ConfigureAwait(false));
}