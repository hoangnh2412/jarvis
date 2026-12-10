using Microsoft.EntityFrameworkCore;
using Platform.Authentication;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.BusinessProfile;
using Platform.Modules.BusinessProfile.EntityFramework;
using Platform.MultiOrg;
using Platform.Multitenancy;

namespace UnitTest.BusinessProfile;

/// <summary>
/// ADR 2026-11-19 realm-scope-lock D5 (kế hoạch B4): trường lõi vượt trần → 400 <c>98704</c> nêu đúng trường,
/// không để lỗi rơi xuống CSDL; trần EF và trần kiểm đầu vào là một nguồn (<see cref="BusinessProfileLimits"/>).
/// </summary>
public sealed class BusinessProfileLimitsTests : IDisposable
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid OrgId = Guid.NewGuid();
    private static readonly BusinessProfileOwner Owner = new(BusinessProfileOwnerType.Org, OrgId);

    private readonly CurrentTenantAccessor _tenants = new();
    private readonly CurrentOrgAccessor _orgs = new();
    private readonly IDisposable _tenantScope;
    private readonly IDisposable _orgScope;

    public BusinessProfileLimitsTests()
    {
        _tenantScope = _tenants.BeginScope(TenantId);
        _orgScope = _orgs.BeginScope(OrgId);
    }

    public void Dispose()
    {
        _orgScope.Dispose();
        _tenantScope.Dispose();
    }

    [Fact(DisplayName = "Phone 31 ký tự → 400 98704 nêu trường phone, store không được gọi")]
    public async Task Too_long_field_is_rejected_before_store()
    {
        var store = new RecordingStore();
        var service = new BusinessProfileService(store, [], _tenants, _orgs, new StubCurrentUser());
        var core = new BusinessProfileContent { TaxCode = "0123456789", Phone = new string('9', BusinessProfileLimits.PhoneMaxLength + 1) };

        var error = await Assert.ThrowsAsync<BadRequestException>(() => service.SaveAsync(Owner, core));

        Assert.Equal(BusinessProfileErrorCode.FieldTooLong, error.Code);
        Assert.Contains("phone", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact(DisplayName = "Đúng trần thì lưu được")]
    public async Task Field_at_limit_is_saved()
    {
        var store = new RecordingStore();
        var service = new BusinessProfileService(store, [], _tenants, _orgs, new StubCurrentUser());
        var core = new BusinessProfileContent { TaxCode = "0123456789", Phone = new string('9', BusinessProfileLimits.PhoneMaxLength) };

        await service.SaveAsync(Owner, core);

        Assert.Equal(1, store.SaveCount);
    }

    [Fact(DisplayName = "TaxCode trống → 400 98705")]
    public async Task TaxCode_required_rejects_empty()
    {
        var store = new RecordingStore();
        var service = new BusinessProfileService(store, [], _tenants, _orgs, new StubCurrentUser());
        var core = new BusinessProfileContent { TaxCode = "" };

        var error = await Assert.ThrowsAsync<BadRequestException>(() => service.SaveAsync(Owner, core));

        Assert.Equal(BusinessProfileErrorCode.TaxCodeRequired, error.Code);
        Assert.Equal(0, store.SaveCount);
    }

    [Fact(DisplayName = "Trần EF (HasMaxLength) khớp BusinessProfileLimits từng trường")]
    public void Ef_max_lengths_match_limits()
    {
        using var db = new ProbeContext(new DbContextOptionsBuilder<ProbeContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        var entity = db.Model.FindEntityType(typeof(BusinessProfileEntity))!;

        foreach (var (field, maxLength, _) in BusinessProfileLimits.Fields)
        {
            var property = entity.FindProperty(char.ToUpperInvariant(field[0]) + field[1..])!;
            Assert.Equal(maxLength, property.GetMaxLength());
        }
    }

    private sealed class ProbeContext(DbContextOptions options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.ApplyBusinessProfileModel("public");
    }

    private sealed class RecordingStore : IBusinessProfileStore
    {
        public int SaveCount { get; private set; }

        public Task<BusinessProfileContent?> GetAsync(BusinessProfileOwner owner, CancellationToken cancellationToken = default) =>
            Task.FromResult<BusinessProfileContent?>(null);

        public Task SaveAsync(BusinessProfileOwner owner, BusinessProfileContent content, Guid tenantId, Guid? orgId, Guid userId, CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.CompletedTask;
        }

        public Task<bool> ExistsTaxCodeAsync(Guid tenantId, Guid? orgId, string taxCode, BusinessProfileOwner? excludeOwner, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);
    }

    private sealed class StubCurrentUser : ICurrentUser<CurrentUserInfo>
    {
        private static readonly Guid TestUserId = Guid.NewGuid();

        public Task<CurrentUserInfo?> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<CurrentUserInfo?>(new CurrentUserInfo { UserId = TestUserId });
    }
}