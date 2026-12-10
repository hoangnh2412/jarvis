using Platform.Tenants.Authorization;
using Microsoft.AspNetCore.Authorization;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Platform.DDD.Domain.Repositories;
using Sample.Entities;
using Sample.Persistence;
using Sample.Services;
using Platform.Authentication.Realms;

namespace Sample.Controllers;

/// <summary>
/// Sample CRUD against Master <c>Tenant</c> via <c>Platform.ORM.EntityFramework</c>
/// (<see cref="ISampleMasterUnitOfWork"/> + <see cref="IRepository{TEntity}"/>).
/// </summary>
[ApiController]
// Demo ORM thao tác bảng tenant trên Master ⇒ chỉ site Platform (ADR 2026-11-19 realm-scope-lock D1, D3).
[Route("api/v{version:apiVersion}/platform/demo/orm/ef/tenants")]
[Authorize(Policy = PlatformTenantPermissions.Manage)]
[ApiVersion("1.0")]
public class EntityFrameworkController(ISampleMasterUnitOfWork uow) : PlatformApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListAsync(CancellationToken cancellationToken)
    {
        var repo = await uow.GetRepositoryAsync<IRepository<Tenant>>(cancellationToken)
            .ConfigureAwait(false);
        var items = await repo.GetQuery()
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var repo = await uow.GetRepositoryAsync<IRepository<Tenant>>(cancellationToken)
            .ConfigureAwait(false);
        var item = await repo.GetByIdAsync(x => x.Id == id, cancellationToken)
            .ConfigureAwait(false);

        return Ok(SampleRequestGuard.RequireFound(item));
    }

    [HttpPost]
    public async Task<IActionResult> CreateAsync(
        [FromBody] TenantWriteRequest request,
        CancellationToken cancellationToken)
    {
        var connectionString = SampleRequestGuard.RequireConnectionString(request.ConnectionString);

        var repo = await uow.GetRepositoryAsync<IRepository<Tenant>>(cancellationToken)
            .ConfigureAwait(false);

        var tenant = await repo.InsertAsync(new Tenant
        {
            Id = request.Id ?? Guid.NewGuid(),
            ConnectionString = connectionString
        }, cancellationToken).ConfigureAwait(false);

        await uow.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return CreatedAtAction(nameof(GetByIdAsync), new { id = tenant.Id, version = "1.0" }, tenant);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateAsync(
        Guid id,
        [FromBody] TenantWriteRequest request,
        CancellationToken cancellationToken)
    {
        var connectionString = SampleRequestGuard.RequireConnectionString(request.ConnectionString);

        var repo = await uow.GetRepositoryAsync<IRepository<Tenant>>(cancellationToken)
            .ConfigureAwait(false);
        var tenant = SampleRequestGuard.RequireFound(await repo.GetByIdAsync(x => x.Id == id, cancellationToken)
            .ConfigureAwait(false));

        tenant.ConnectionString = connectionString;
        await repo.UpdateAsync(tenant, cancellationToken).ConfigureAwait(false);
        await uow.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Ok(tenant);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var repo = await uow.GetRepositoryAsync<IRepository<Tenant>>(cancellationToken)
            .ConfigureAwait(false);
        var tenant = SampleRequestGuard.RequireFound(await repo.GetByIdAsync(x => x.Id == id, cancellationToken)
            .ConfigureAwait(false));

        await repo.DeleteAsync(tenant, cancellationToken).ConfigureAwait(false);
        await uow.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return NoContent();
    }
}
