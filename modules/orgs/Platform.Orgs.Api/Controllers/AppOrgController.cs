using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Orgs.Api.Models;
using Platform.Orgs.Models;
using Platform.Orgs.Services;
using Platform.Authentication.Realms;
using Platform.Tenants.Models;
using Platform.Tenants.Services;

namespace Platform.Orgs.Api.Controllers;

/// <summary>
/// Catalog Org cho site App (<c>/app/orgs</c>) — ADR 2026-11-19 realm-scope-lock D2, D3.
/// Đọc: danh sách org visible theo ambient tenant.
/// Ghi (ORG-AC-026..034): quản trị tenant tạo / sửa / khoá Org trong nhánh tenant đang làm việc.
/// </summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/app/orgs")]
[ApiController]
public sealed class AppOrgController(
    IOrgManager orgManager,
    IPlatformCatalogAdminProvisioner? adminProvisioner = null) : AppApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(
        [FromQuery] CatalogLockLevel? lockLevel,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var items = await orgManager
            .ListAsync(new ListOrgsQuery { LockLevel = lockLevel, Search = search }, cancellationToken)
            .ConfigureAwait(false);
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var org = await orgManager.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(OrgRequestGuard.RequireFound(org));
    }

    [HttpGet("by-code/{code}")]
    public async Task<IActionResult> GetByCodeAsync(string code, CancellationToken cancellationToken)
    {
        var org = await orgManager.GetByCodeAsync(code, cancellationToken).ConfigureAwait(false);
        return Ok(OrgRequestGuard.RequireFound(org));
    }

    /// <summary>
    /// ORG-AC-026: quản trị tenant tạo Org trong tenant đang làm việc (ambient từ JWT).
    /// BR-004: kèm admin đầu tiên. ORG-AC-028: Org cha phải cùng tenant (kiểm trong OrgManager).
    /// Middleware D2 TH2 chặn header X-Tenant-Id ngoài nhánh → ORG-AC-027.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateOrgAppHttpRequest request,
        CancellationToken cancellationToken)
    {
        var initialAdmin = OrgRequestGuard.RequireInitialAdmin(request.InitialAdmin);

        // IOrgManager.CreateAsync dùng ambient tenant (ICurrentTenant) — không cần TenantId trong body.
        var created = await orgManager
            .CreateAsync(new CreateOrgInput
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

    /// <summary>
    /// ORG-AC-029: quản trị tenant sửa tên Org trong nhánh mình.
    /// ORG-AC-030: Org ngoài ambient tenant → 404 (implicit scope check qua IOrgManager.UpdateAsync).
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] UpdateOrgHttpRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await orgManager
            .UpdateAsync(id, new UpdateOrgInput { Code = request.Code, Name = request.Name }, cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }

    /// <summary>
    /// ORG-AC-031/032: khoá Org trong nhánh tenant; body <c>{ "level": "none" | "write" | "readWrite" }</c>.
    /// ORG-AC-033: Org ngoài ambient tenant → 404 (implicit scope check qua IOrgManager.SetLockAsync).
    /// </summary>
    [HttpPatch("{id:guid}/lock")]
    public async Task<IActionResult> SetLockAsync(
        Guid id,
        [FromBody] SetCatalogLockHttpRequest request,
        CancellationToken cancellationToken)
    {
        var level = OrgRequestGuard.RequireLockLevel(request.Level);
        var updated = await orgManager
            .SetLockAsync(id, level, cancellationToken)
            .ConfigureAwait(false);
        return Ok(updated);
    }
}
