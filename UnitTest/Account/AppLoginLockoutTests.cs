namespace UnitTest.Account;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Moq;
using Platform.Authentication.Identity.Domain;
using Platform.Authentication.Jwt;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.DDD.Domain.Services;
using Platform.DDD.Domain.Shared.Enums;
using Platform.DDD.Domain.Shared.ExceptionHandling;
using Platform.Modules.Account;
using Platform.Modules.Account.Commands;
using Platform.Modules.Account.Services;
using Platform.Multitenancy;
using Platform.Orgs.Abstractions;
using Platform.Tenants.Models;
using Platform.Tenants.Services;

public sealed class AppLoginLockoutTests
{
    private const string SigningKey = "Sample-Test-DevSigningKey-32bit!";

    [Fact(DisplayName = "F02: lockout triggers after MaxFailedAccessAttempts")]
    public async Task Lockout_after_max_failures()
    {
        var t = Guid.NewGuid(); var o = Guid.NewGuid();
        await using var db = MakeDb();
        await Seed(db, t, o, true);
        var h = Handler(db, t, o, 3);
        for (int i = 0; i < 2; i++)
            Assert.Equal(AccountErrorCode.InvalidCredentials, (await Assert.ThrowsAsync<BusinessException>(() => h.HandleAsync(Cmd(t, o, "wrong"), default))).Code);
        Assert.Equal(AccountErrorCode.AccountLocked, (await Assert.ThrowsAsync<BusinessException>(() => h.HandleAsync(Cmd(t, o, "wrong"), default))).Code);
    }

    [Fact(DisplayName = "F02: success resets counter")]
    public async Task Resets_on_success()
    {
        var t = Guid.NewGuid(); var o = Guid.NewGuid();
        await using var db = MakeDb();
        var u = await Seed(db, t, o, true);
        var h = Handler(db, t, o, 5);
        await Assert.ThrowsAsync<BusinessException>(() => h.HandleAsync(Cmd(t, o, "wrong"), default));
        await h.HandleAsync(Cmd(t, o), default);
        Assert.Equal(0, (await db.Users.FindAsync(u.Id))!.AccessFailedCount);
    }

    [Fact(DisplayName = "F02: no lockout when disabled")]
    public async Task No_lockout_when_disabled()
    {
        var t = Guid.NewGuid(); var o = Guid.NewGuid();
        await using var db = MakeDb();
        await Seed(db, t, o, false);
        var h = Handler(db, t, o, 2);
        for (int i = 0; i < 3; i++)
            Assert.Equal(AccountErrorCode.InvalidCredentials, (await Assert.ThrowsAsync<BusinessException>(() => h.HandleAsync(Cmd(t, o, "wrong"), default))).Code);
    }

    static AppLoginCommand Cmd(Guid t, Guid o, string pw = "correct-password") => new() { TenantId = t, OrgId = o, UserName = "sampleuser", Password = pw };

    static AppLoginCommandHandler Handler(Db db, Guid tid, Guid oid, int max = 5)
    {
        var tn = new Mock<ITenantManager>(); tn.Setup(m => m.GetByIdAsync(tid, It.IsAny<CancellationToken>())).ReturnsAsync(new TenantDescriptor { Id = tid, Code = "T", Name = "T" });
        var or = new Mock<IOrgCatalog>(); or.Setup(m => m.GetAsync(oid, tid, It.IsAny<CancellationToken>())).ReturnsAsync(new OrgDescriptor { Id = oid, TenantId = tid, Code = "O", Name = "O" });
        var st = new Mock<IAppIdentityStore>(); st.Setup(s => s.DbContext).Returns(db);
        var op = Options.Create(new IdentityOptions { Lockout = { MaxFailedAccessAttempts = max, DefaultLockoutTimeSpan = TimeSpan.FromMinutes(30) } });
        var j = new AuthenticationJwtOption { IssuerSigningKeys = [SigningKey] };
        var mo = new Mock<IOptionsMonitor<AuthenticationJwtOption>>(); mo.Setup(m => m.Get("Bearer")).Returns(j);
        return new(
            tn.Object, or.Object, st.Object, new PasswordHasher<User>(),
            new AccountAccessTokenIssuer(mo.Object, new ConfigurationBuilder().AddInMemoryCollection().Build()),
            new LR(), new CurrentTenantAccessor(), op,
            IdentityMockHelpers.NoHttpContext(), IdentityMockHelpers.SessionOptions());
    }

    static Db MakeDb() => new(new DbContextOptionsBuilder<Db>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    static async Task<User> Seed(Db db, Guid t, Guid o, bool lockoutEnabled)
    {
        var u = new User { Id = Guid.NewGuid(), UserName = "sampleuser", NormalizedUserName = "SAMPLEUSER", TenantId = t, OrgId = o, LockoutEnabled = lockoutEnabled };
        u.PasswordHash = new PasswordHasher<User>().HashPassword(u, "correct-password");
        db.Users.Add(u); await db.SaveChangesAsync(); return u;
    }

    sealed class LR : ICatalogLockReader { public Task<CatalogLockState> GetAsync(Guid t, Guid? o, CancellationToken c = default) => Task.FromResult(new CatalogLockState(CatalogLockLevel.None, CatalogLockLevel.None)); }
    sealed class Db(DbContextOptions<Db> o) : IdentityDbContextBase(o);
}
