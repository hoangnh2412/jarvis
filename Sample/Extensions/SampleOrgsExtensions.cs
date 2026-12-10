using Microsoft.Extensions.DependencyInjection.Extensions;
using Platform.Modules.IdentityAdmin.Services;
using Platform.MultiOrg;
using Platform.Multitenancy;
using Platform.Orgs.Api.Extensions;
using Platform.Orgs.EntityFramework.Extensions;
using Platform.Orgs.Extensions;
using Platform.Orgs.Services;
using Platform.Tenants.Services;
using Sample.Organization;
using Sample.Persistence;

namespace Sample.Extensions;

/// <summary>Đăng ký catalog Org trên Master (ADR 2026-11-19 D3). Cột <c>TaxCode</c> map trong <c>SampleMasterDbContext</c>.</summary>
public static class SampleOrgsExtensions
{
    public static WebApplicationBuilder AddSampleOrgs(this WebApplicationBuilder builder)
    {
        builder.AddCurrentOrg<OrgCatalogOrgProfile>();

        builder.AddPlatformOrgs<Sample.Entities.Org, CurrentTenantInfo>()
            .UseEntityFramework<Sample.Entities.Org, CurrentTenantInfo, ISampleMasterUnitOfWork>()
            .UseHooks<SampleOrgCatalogHooks>()
            .UseReadModel<SampleOrgDetail, SampleOrgReadMapper>()
            .UseAsCurrentOrgStore()
            .UseHttpApi();

        // Chuyển sang tenant con (D2.1): site App thấy org của tenant đang làm việc và mọi tenant con để chọn phạm vi.
        builder.Services.Replace(ServiceDescriptor.Scoped<IOrgTenantVisibility, SubtreeOrgTenantVisibility>());

        // Tạo tenant / org kèm tài khoản quản trị TENANT_ADMIN / ORG_ADMIN (D3, DEC-ARC-009).
        builder.Services.TryAddScoped<TenantBusinessRoleCopy>();
        builder.Services.TryAddScoped<IPlatformCatalogAdminProvisioner, PlatformCatalogAdminProvisioner>();

        return builder;
    }
}
