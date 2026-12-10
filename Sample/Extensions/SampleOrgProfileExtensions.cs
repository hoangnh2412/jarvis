using Microsoft.EntityFrameworkCore;
using Platform.Modules.BusinessProfile.Api.Extensions;
using Platform.Modules.BusinessProfile.EntityFramework;
using Sample.Persistence;

namespace Sample.Extensions;

/// <summary>Hồ sơ Org của App (<c>/app/org-profile</c>) — bảng <c>org_profile</c> nằm ở CSDL tenant (ADR 2026-11-19 D5).</summary>
public static class SampleBusinessProfileExtensions
{
    public static WebApplicationBuilder AddSampleBusinessProfile(this WebApplicationBuilder builder)
    {
        builder.Services.AddBusinessProfileEntityFramework<SampleBusinessProfileDbContextProvider>();
        builder.Services.AddBusinessProfileApi();
        return builder;
    }

    private sealed class SampleBusinessProfileDbContextProvider(SampleTenantDbContext db) : IBusinessProfileDbContextProvider
    {
        public DbContext DbContext { get; } = db;
    }
}
