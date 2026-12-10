using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Platform.DDD.Domain.Shared.Enums;
using Platform.Tenants;
using Platform.Tenants.Authorization;
using Platform.Tenants.Api.Models;
using Platform.Tenants.Models;
using Platform.Tenants.Services;
using Platform.Authentication.Realms;

namespace Platform.Tenants.Api.Controllers;

/// <summary>CRUD catalog tenant trên Master (<c>/platform/tenants</c>). Không có API xoá — khoá thay (ADR 2026-11-19 D4).</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/platform/tenants")]
[Authorize(Policy = PlatformTenantPermissions.View)]
public sealed class PlatformTenantController(
    ITenantManager tenants,
    IPlatformCatalogAdminProvisioner? adminProvisioner = null) : PlatformApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(
        [FromQuery] CatalogLockLevel? lockLevel,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var items = await tenants
            .ListAsync(new ListTenantsQuery { LockLevel = lockLevel, Search = search }, cancellationToken)
            .ConfigureAwait(false);
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var tenant = await tenants.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(TenantRequestGuard.RequireFound(tenant));
    }

    [HttpGet("by-code/{code}")]
    public async Task<IActionResult> GetByCodeAsync(string code, CancellationToken cancellationToken)
    {
        var tenant = await tenants.GetByCodeAsync(code, cancellationToken).ConfigureAwait(false);
        return Ok(TenantRequestGuard.RequireFound(tenant));
    }

    [HttpGet("{id:guid}/subtree")]
    public async Task<IActionResult> ListSubtreeAsync(Guid id, CancellationToken cancellationToken)
    {
        var items = await tenants.ListSubtreeAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(items);
    }

    [HttpGet("{id:guid}/connection")]
    [Authorize(Policy = PlatformTenantPermissions.Connection)]
    public async Task<IActionResult> GetConnectionStringAsync(Guid id, CancellationToken cancellationToken)
    {
        var connectionString = await tenants.GetConnectionStringAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(new { connectionString });
    }

    [HttpPost]
    [Authorize(Policy = PlatformTenantPermissions.Create)]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateTenantHttpRequest request,
        CancellationToken cancellationToken)
    {
        var initialAdmin = TenantRequestGuard.RequireInitialAdmin(request.InitialAdmin);
        var created = await tenants.CreateAsync(new CreateTenantInput
        {
            Code = request.Code,
            Name = request.Name,
            ConnectionString = null,
            ParentId = request.ParentId,
            InitialAdmin = initialAdmin,
        }, cancellationToken).ConfigureAwait(false);

        if (adminProvisioner is not null)
        {
            var admin = await adminProvisioner
                .ProvisionTenantAdminAsync(created.Id, initialAdmin, cancellationToken)
                .ConfigureAwait(false);
            return Ok(new { tenant = created, initialAdmin = admin });
        }

        return Ok(created);
    }

    [HttpPut("{id:guid}/connection")]
    [Authorize(Policy = PlatformTenantPermissions.Connection)]
    public async Task<IActionResult> SetConnectionAsync(
        Guid id,
        [FromBody] SetTenantConnectionHttpRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await tenants
            .SetConnectionStringOnceAsync(id, request.ConnectionString, cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PlatformTenantPermissions.Update)]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateTenantHttpRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await tenants.UpdateAsync(id, new UpdateTenantInput
        {
            Code = request.Code,
            Name = request.Name,
            ConnectionString = null,
        }, cancellationToken).ConfigureAwait(false);
        return Ok(updated);
    }

    /// <summary>Đặt mức khoá riêng; body <c>{ "level": "none" | "write" | "readWrite" }</c>. Trả descriptor mới.</summary>
    [HttpPatch("{id:guid}/lock")]
    [Authorize(Policy = PlatformTenantPermissions.Delete)]
    public async Task<IActionResult> SetLockAsync(
        Guid id,
        [FromBody] SetCatalogLockHttpRequest request,
        CancellationToken cancellationToken)
    {
        var level = TenantRequestGuard.RequireLockLevel(request.Level);
        var updated = await tenants.SetLockAsync(id, level, cancellationToken).ConfigureAwait(false);
        return Ok(updated);
    }

    [HttpPut("{id:guid}/parent")]
    [Authorize(Policy = PlatformTenantPermissions.Update)]
    public async Task<IActionResult> SetParentAsync(
        Guid id,
        [FromBody] SetTenantParentHttpRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await tenants.SetParentAsync(id, request.ParentId, cancellationToken).ConfigureAwait(false);
        return Ok(updated);
    }
}