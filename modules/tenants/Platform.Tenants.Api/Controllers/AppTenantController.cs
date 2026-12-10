using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Platform.Authentication.Realms;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Tenants;
using Platform.Tenants.Api.Models;
using Platform.Tenants.Models;
using Platform.Tenants.Services;

namespace Platform.Tenants.Api.Controllers;

/// <summary>
/// Tenant cho site App (<c>/app/tenants</c>) — ADR 2026-11-19 realm-scope-lock D3:
/// chỉ tenant trong cây của tenant đang làm việc, không trả connection string.
/// BR-010: quản trị tenant tự tạo chi nhánh / Org trong nhánh mình.
/// BR-014: quản trị tenant tự khoá chi nhánh con trong nhánh mình.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/app/tenants")]
public sealed class AppTenantController(
    ITenantManager tenants,
    ITenantScopeTree tenantTree,
    ICurrentTenant<TenantCatalogProfile> currentTenant,
    IPlatformCatalogAdminProvisioner adminProvisioner) : AppApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(
        [FromQuery] CatalogLockLevel? lockLevel,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var workingTenant = await RequireWorkingTenantAsync(cancellationToken).ConfigureAwait(false);
        var subtree = await tenants.ListSubtreeAsync(workingTenant, cancellationToken).ConfigureAwait(false);
        var filtered = subtree.AsEnumerable();
        if (lockLevel is CatalogLockLevel level)
            filtered = filtered.Where(t => t.LockLevel == level);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            filtered = filtered.Where(t =>
                t.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
                || t.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return Ok(filtered.Select(AppTenantDto.From).ToArray());
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var tenant = await tenants.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(await RequireInTreeAsync(tenant, cancellationToken).ConfigureAwait(false));
    }

    [HttpGet("by-code/{code}")]
    public async Task<IActionResult> GetByCodeAsync(string code, CancellationToken cancellationToken)
    {
        var tenant = await tenants.GetByCodeAsync(code, cancellationToken).ConfigureAwait(false);
        return Ok(await RequireInTreeAsync(tenant, cancellationToken).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}/subtree")]
    public async Task<IActionResult> ListSubtreeAsync(Guid id, CancellationToken cancellationToken)
    {
        var root = await tenants.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        await RequireInTreeAsync(root, cancellationToken).ConfigureAwait(false);
        var items = await tenants.ListSubtreeAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(items.Select(AppTenantDto.From).ToArray());
    }

    /// <summary>BR-010: quản trị tenant tự tạo chi nhánh trong nhánh mình. Cha mặc định = tenant đang làm việc.</summary>
    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] CreateTenantInput input,
        CancellationToken cancellationToken)
    {
        TenantRequestGuard.RequireInitialAdmin(input.InitialAdmin);

        var workingTenantId = await RequireWorkingTenantAsync(cancellationToken).ConfigureAwait(false);
        var parentId = input.ParentId ?? workingTenantId;

        // BR-010: cha phải nằm trong nhánh của tenant đang làm việc.
        if (!await tenantTree.IsSameOrDescendantAsync(workingTenantId, parentId, cancellationToken).ConfigureAwait(false))
            throw new ForbiddenException(TenantErrorCode.OutsideBranch);

        var actualInput = new CreateTenantInput
        {
            Code = input.Code,
            Name = input.Name,
            ConnectionString = input.ConnectionString,
            ParentId = parentId,
            InitialAdmin = input.InitialAdmin,
        };

        var created = await tenants.CreateAsync(actualInput, cancellationToken).ConfigureAwait(false);
        var adminResult = await adminProvisioner.ProvisionTenantAdminAsync(
            created.Id,
            input.InitialAdmin!,
            cancellationToken).ConfigureAwait(false);

        return Ok(new { tenant = AppTenantDto.From(created), initialAdmin = adminResult });
    }

    /// <summary>BR-014: quản trị tenant tự khoá chi nhánh con trong nhánh mình (không khoá chính mình).</summary>
    [HttpPatch("{id:guid}/lock")]
    public async Task<IActionResult> SetLockAsync(
        Guid id,
        [FromBody] SetCatalogLockHttpRequest request,
        CancellationToken cancellationToken)
    {
        var level = TenantRequestGuard.RequireLockLevel(request.Level);
        var workingTenantId = await RequireWorkingTenantAsync(cancellationToken).ConfigureAwait(false);

        // BR-014: chỉ khoá được con trong nhánh, không khoá chính mình.
        if (id == workingTenantId)
            throw new ForbiddenException(TenantErrorCode.OutsideBranch);
        if (!await tenantTree.IsSameOrDescendantAsync(workingTenantId, id, cancellationToken).ConfigureAwait(false))
            throw new ForbiddenException(TenantErrorCode.OutsideBranch);

        var updated = await tenants.SetLockAsync(id, level, cancellationToken).ConfigureAwait(false);
        return Ok(AppTenantDto.From(updated));
    }

    private async Task<Guid> RequireWorkingTenantAsync(CancellationToken cancellationToken)
    {
        var tenantId = await currentTenant.GetIdAsync(cancellationToken).ConfigureAwait(false);
        if (tenantId is not Guid id || id == Guid.Empty)
            throw new NotFoundException(TenantErrorCode.NotFound);

        return id;
    }

    /// <summary>Tenant ngoài cây trả 404 như không tồn tại — không lộ tenant khác.</summary>
    private async Task<AppTenantDto> RequireInTreeAsync(TenantDescriptor? tenant, CancellationToken cancellationToken)
    {
        var workingTenant = await RequireWorkingTenantAsync(cancellationToken).ConfigureAwait(false);
        var inTree = tenant is not null
            && await tenantTree.IsSameOrDescendantAsync(workingTenant, tenant.Id, cancellationToken).ConfigureAwait(false);
        if (!inTree)
            throw new NotFoundException(TenantErrorCode.NotFound);

        return AppTenantDto.From(tenant!);
    }
}
