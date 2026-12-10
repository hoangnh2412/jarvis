using Platform.Tenants.Authorization;
using Microsoft.AspNetCore.Authorization;
using Asp.Versioning;
using Platform.DDD.Domain.DataStorages;
using Platform.DDD.Domain.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Sample.Entities;
using Sample.Multitenancy;
using Sample.Persistence;
using Sample.Services;
using Platform.Authentication.Realms;

namespace Sample.Controllers;

[ApiController]
[ApiVersion("1.0")]
[ApiVersion("2.0")]
// Demo ORM thao tác bảng tenant trên Master ⇒ chỉ site Platform (ADR 2026-11-19 realm-scope-lock D1, D3).
[Route("api/v{version:apiVersion}/platform/demo/tests/ef-multitenancy")]
[Authorize(Policy = PlatformTenantPermissions.Manage)]
public class MultitenancyEfTestController : PlatformApiControllerBase
{
    [HttpGet("http/master")]
    [MapToApiVersion(2.0)]
    public async Task<IActionResult> ListMasterTenantsAsync(
        [FromServices] ISampleMasterUnitOfWork uowMaster,
        CancellationToken cancellationToken)
    {
        var repoTenant = await uowMaster.GetRepositoryAsync<IRepository<Tenant>>(cancellationToken);
        var beforeGet = await repoTenant
            .GetQuery()
            .ToListAsync(cancellationToken);

        var tenant = await repoTenant.GetByIdAsync(x => x.Id == Guid.Parse("dd348565-5d31-46bb-aef7-aa7f0c4a1866"), cancellationToken);
        if (tenant == null)
        {
            tenant = await repoTenant.InsertAsync(new Tenant
            {
                Id = Guid.Parse("dd348565-5d31-46bb-aef7-aa7f0c4a1866"),
                ConnectionString = "Test Tenant " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            }, cancellationToken);
        }
        else
        {
            tenant.ConnectionString = "Test Tenant " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }

        await uowMaster.SaveChangesAsync(cancellationToken);

        var afterGet = await repoTenant
            .GetQuery()
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            Before = beforeGet,
            Tenant = tenant,
            After = afterGet
        });
    }

    [HttpGet("http/master-tenant")]
    [MapToApiVersion(2.0)]
    public async Task<IActionResult> QueryMasterDbAsync(
        [FromServices] ISampleMasterUnitOfWork uowMaster,
        [FromServices] ISampleTenantUnitOfWork uowTenant,
        [FromServices] ITenantIdResolverFactory tenantIdResolverFactory,
        CancellationToken cancellationToken)
    {
        var tenantId = SampleRequestGuard.RequireTenantHeader(
            await tenantIdResolverFactory.GetTenantIdAsync(cancellationToken).ConfigureAwait(false));

        await uowTenant.SwitchDbContextAsync(tenantId, cancellationToken).ConfigureAwait(false);

        var repoTenant = await uowMaster.GetRepositoryAsync<IRepository<Tenant>>(cancellationToken);
        var tenants = await repoTenant.GetQuery().ToListAsync(cancellationToken: cancellationToken);

        var repoStudent = await uowTenant.GetRepositoryAsync<IRepository<Student>>(cancellationToken);
        var beforeGet = await repoStudent.GetQuery().ToListAsync(cancellationToken: cancellationToken);

        var studentId = Guid.NewGuid();
        var student = await repoStudent.GetByIdAsync(x => x.Id == studentId, cancellationToken);
        if (student == null)
        {
            student = await repoStudent.InsertAsync(new Student
            {
                Id = studentId,
                Name = "Test Student",
                TenantId = tenantId,
            }, cancellationToken);
        }
        else
        {
            student.Name = "Test Student " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        }
        await uowTenant.SaveChangesAsync(cancellationToken);

        var afterGet = await repoStudent.GetQuery().ToListAsync(cancellationToken: cancellationToken);

        return Ok(new
        {
            Tenants = tenants,
            Before = beforeGet,
            Student = student,
            After = afterGet
        });
    }

    [HttpGet("job/master-tenant")]
    [MapToApiVersion(2.0)]
    public async Task<IActionResult> RunBackgroundJobWithTenantIdAsync(
        [FromServices] IServiceScopeFactory scopeFactory,
        [FromServices] MultitenancyEfJobRunner jobRunner,
        [FromHeader(Name = "X-Tenant-Id")] Guid tenantId,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var result = await jobRunner
            .RunMasterTenantWithTenantIdAsync(scope.ServiceProvider, tenantId, cancellationToken)
            .ConfigureAwait(false);

        return Ok(result);
    }

    [HttpGet("job/master")]
    [MapToApiVersion(2.0)]
    public async Task<IActionResult> RunBackgroundJobWithoutTenantIdAsync(
        [FromServices] IServiceScopeFactory scopeFactory,
        [FromServices] MultitenancyEfJobRunner jobRunner,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var result = await jobRunner
            .RunMasterWithoutTenantAsync(scope.ServiceProvider, cancellationToken)
            .ConfigureAwait(false);

        return Ok(result);
    }
}
