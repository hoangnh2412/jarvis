using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Orgs.Services;
using Platform.Tenants.Services;

namespace UnitTest.TenantCatalog;

/// <summary>ADR 2026-11-19 realm-scope-lock D4: body khoá thiếu hoặc sai miền → 400 `99400`; giá trị hợp lệ đi qua.</summary>
public sealed class CatalogLockGuardTests
{
    public static TheoryData<CatalogLockLevel?> InvalidLevels => new() { null, (CatalogLockLevel)7, (CatalogLockLevel)(-1) };

    [Theory(DisplayName = "Tenant: thiếu / ngoài miền → 99400")]
    [MemberData(nameof(InvalidLevels))]
    public void Tenant_guard_rejects_missing_or_undefined(CatalogLockLevel? level)
    {
        var error = Assert.Throws<BadRequestException>(() => TenantRequestGuard.RequireLockLevel(level));

        Assert.Equal(BaseErrorCode.BadRequest, error.Code);
    }

    [Theory(DisplayName = "Org: thiếu / ngoài miền → 99400")]
    [MemberData(nameof(InvalidLevels))]
    public void Org_guard_rejects_missing_or_undefined(CatalogLockLevel? level)
    {
        var error = Assert.Throws<BadRequestException>(() => OrgRequestGuard.RequireLockLevel(level));

        Assert.Equal(BaseErrorCode.BadRequest, error.Code);
    }

    [Theory(DisplayName = "Ba mức hợp lệ đi qua")]
    [InlineData(CatalogLockLevel.None)]
    [InlineData(CatalogLockLevel.Write)]
    [InlineData(CatalogLockLevel.ReadWrite)]
    public void Guards_accept_defined_levels(CatalogLockLevel level)
    {
        Assert.Equal(level, TenantRequestGuard.RequireLockLevel(level));
        Assert.Equal(level, OrgRequestGuard.RequireLockLevel(level));
    }
}
