using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Platform.Authentication.Identity.Domain;
using Platform.Authorization.Abstractions;
using Platform.Authorization.EntityFramework.Persistence;
using Platform.Authorization.EntityFramework.Services;
using Platform.Authorization.Services;
using Platform.Authorization.Operands;
using UnitTest.Authorization.Helpers;
using Xunit;

namespace UnitTest.Authorization;

/// <summary>
/// DEC-ARC-007: System role handling in AuthorizationEngine + DataScopeFilter.
/// Admin → RBAC pass ALL, ABAC bypass.
/// TenantAdmin → RBAC pass ALL, ABAC = SameTenant.
/// OrgAdmin → RBAC pass ALL, ABAC = SameOrg.
/// </summary>
public sealed class SystemRoleEngineTests
{
    private static readonly Guid OrgA = Guid.Parse("00000000-0000-0000-0000-0000000000a1");
    private static readonly Guid OrgB = Guid.Parse("00000000-0000-0000-0000-0000000000b2");
    private static readonly Guid DeptAcc = Guid.Parse("00000000-0000-0000-0000-0000000000ac");
    private static readonly Guid Tenant1 = Guid.Parse("00000000-0000-0000-0000-00000000071a");
    private static readonly Guid Tenant2 = Guid.Parse("00000000-0000-0000-0000-00000000072b");

    private sealed record Expense(Guid OrgId, Guid DepartmentId, decimal Amount);
    private sealed record Customer(Guid? TenantId, Guid? OrgId, Guid DepartmentId, Guid CreatedBy);

    private static async Task<(InMemoryTestDbContext Ctx, IAuthorizationEngine Engine, DataScopeFilter Filter)> CreateAsync()
    {
        var ctx = new InMemoryTestDbContext(new DbContextOptionsBuilder<InMemoryTestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        await ctx.SeedWithBusinessAsync();

        var operands = TestOperands.Registry();
        var permProvider = new PermissionProvider(ctx);
        var policyProvider = new PolicyProvider(ctx);
        var evaluator = new PolicyEvaluator(new OperandResolver(ctx, operands), operands);
        var sysRoleProvider = new SystemRoleProvider(ctx);

        var engine = new AuthorizationEngine(permProvider, policyProvider, evaluator, sysRoleProvider);
        var filter = new DataScopeFilter(permProvider, policyProvider, evaluator, new OperandResolver(ctx, operands), operands, sysRoleProvider);
        return (ctx, engine, filter);
    }

    private static Guid AddSystemRole(InMemoryTestDbContext ctx, string name, int roleLevel)
    {
        var roleId = Guid.NewGuid();
        ctx.Roles.Add(new Role
        {
            Id = roleId,
            Name = name,
            NormalizedName = name,
            DisplayName = name,
            RoleLevel = roleLevel,
            IsSystemRole = true,
        });
        return roleId;
    }

    private static Guid AddBusinessRole(InMemoryTestDbContext ctx, string[] permissions, string[] policyCodes)
    {
        var roleId = Guid.NewGuid();
        ctx.Roles.Add(new Role
        {
            Id = roleId,
            Name = "BUSINESS_" + Guid.NewGuid().ToString("N")[..8],
            NormalizedName = "BUSINESS",
            RoleLevel = 100,
            IsSystemRole = false,
        });
        foreach (var permission in permissions)
            ctx.RoleClaims.Add(new IdentityRoleClaim<Guid> { RoleId = roleId, ClaimType = "Permission", ClaimValue = permission });
        foreach (var code in policyCodes)
            ctx.RoleClaims.Add(new IdentityRoleClaim<Guid> { RoleId = roleId, ClaimType = "Policy", ClaimValue = code });
        return roleId;
    }

    private static async Task<Guid> AddUserAsync(
        InMemoryTestDbContext ctx,
        Guid[] roleIds,
        Guid? orgId,
        Guid departmentId,
        Guid? tenantId = null)
    {
        var userId = Guid.NewGuid();
        foreach (var roleId in roleIds)
            ctx.UserRoles.Add(new IdentityUserRole<Guid> { UserId = userId, RoleId = roleId });

        ctx.Users.Add(new User { Id = userId, UserName = $"u-{userId:N}", TenantId = tenantId ?? Tenant1, OrgId = orgId });

        var claims = ctx.UserClaims;
        claims.Add(new IdentityUserClaim<Guid> { UserId = userId, ClaimType = "DepartmentId", ClaimValue = departmentId.ToString() });

        await ctx.SaveChangesAsync();
        return userId;
    }

    // ─── Admin ───

    [Fact(DisplayName = "DEC-ARC-007: Admin → HasPermission returns true for any permission")]
    public async Task Admin_HasPermission_AnyPermission_ReturnsTrue()
    {
        var (ctx, engine, _) = await CreateAsync();
        var adminRole = ctx.Roles.First(r => r.NormalizedName == "ADMIN");
        var userId = await AddUserAsync(ctx, [adminRole.Id], OrgA, DeptAcc);

        Assert.True(await engine.HasPermissionAsync(userId, "Expense.View"));
        Assert.True(await engine.HasPermissionAsync(userId, "Any.Permission.That.DoesNot.Exist"));
        Assert.True(await engine.HasPermissionAsync(userId, "*"));
    }

    [Fact(DisplayName = "DEC-ARC-007: Admin → ABAC bypass — sees any org, any tenant")]
    public async Task Admin_Abac_Bypass()
    {
        var (ctx, engine, _) = await CreateAsync();
        var adminRole = ctx.Roles.First(r => r.NormalizedName == "ADMIN");
        var userId = await AddUserAsync(ctx, [adminRole.Id], OrgA, DeptAcc);

        var otherOrg = await engine.EvaluatePoliciesAsync(userId, "Expense.View", new Expense(OrgB, DeptAcc, 999_999_999m));
        Assert.True(otherOrg.IsAllowed);
        Assert.Equal("SYSTEM_ADMIN_BYPASS", otherOrg.PolicyCode);
    }

    [Fact(DisplayName = "DEC-ARC-007: Admin → AuthorizeAsync true even for other tenant's resource")]
    public async Task Admin_Authorize_CrossTenant()
    {
        var (ctx, engine, _) = await CreateAsync();
        var adminRole = ctx.Roles.First(r => r.NormalizedName == "ADMIN");
        var userId = await AddUserAsync(ctx, [adminRole.Id], OrgA, DeptAcc);

        Assert.True(await engine.AuthorizeAsync(userId, "Expense.Approve", new Customer(Tenant2, OrgB, DeptAcc, Guid.NewGuid())));
    }

    [Fact(DisplayName = "DEC-ARC-007: Admin → DataScopeFilter returns null (no filter)")]
    public async Task Admin_DataScope_NullPredicate()
    {
        var (ctx, _, filter) = await CreateAsync();
        var adminRole = ctx.Roles.First(r => r.NormalizedName == "ADMIN");
        var userId = await AddUserAsync(ctx, [adminRole.Id], OrgA, DeptAcc);

        var predicate = await filter.GetScopePredicateAsync<Customer>(userId, "Expense.View");
        Assert.Null(predicate);
    }

    // ─── TenantAdmin ───

    [Fact(DisplayName = "DEC-ARC-007: TenantAdmin → HasPermission true for any permission")]
    public async Task TenantAdmin_HasPermission_AnyPermission_ReturnsTrue()
    {
        var (ctx, engine, _) = await CreateAsync();
        var taRole = ctx.Roles.First(r => r.NormalizedName == "TENANT_ADMIN");
        var userId = await AddUserAsync(ctx, [taRole.Id], OrgA, DeptAcc);

        Assert.True(await engine.HasPermissionAsync(userId, "Expense.View"));
        Assert.True(await engine.HasPermissionAsync(userId, "Any.Other"));
    }

    [Fact(DisplayName = "DEC-ARC-007: TenantAdmin → ABAC = SameTenant — same tenant allowed")]
    public async Task TenantAdmin_Abac_SameTenant_Allowed()
    {
        var (ctx, engine, _) = await CreateAsync();
        var taRole = ctx.Roles.First(r => r.NormalizedName == "TENANT_ADMIN");
        var userId = await AddUserAsync(ctx, [taRole.Id], OrgA, DeptAcc);

        var result = await engine.EvaluatePoliciesAsync(userId, "Expense.View", new Customer(Tenant1, OrgB, DeptAcc, Guid.NewGuid()));
        Assert.True(result.IsAllowed);
        Assert.Equal("SAME_TENANT", result.PolicyCode);
    }

    [Fact(DisplayName = "DEC-ARC-007: TenantAdmin → ABAC = SameTenant — other tenant denied")]
    public async Task TenantAdmin_Abac_OtherTenant_Denied()
    {
        var (ctx, engine, _) = await CreateAsync();
        var taRole = ctx.Roles.First(r => r.NormalizedName == "TENANT_ADMIN");
        var userId = await AddUserAsync(ctx, [taRole.Id], OrgA, DeptAcc);

        var result = await engine.EvaluatePoliciesAsync(userId, "Expense.View", new Customer(Tenant2, OrgA, DeptAcc, Guid.NewGuid()));
        Assert.False(result.IsAllowed);
    }

    [Fact(DisplayName = "DEC-ARC-007: TenantAdmin → DataScopeFilter predicate filters by TenantId")]
    public async Task TenantAdmin_DataScope_FiltersByTenant()
    {
        var (ctx, _, filter) = await CreateAsync();
        var taRole = ctx.Roles.First(r => r.NormalizedName == "TENANT_ADMIN");
        var userId = await AddUserAsync(ctx, [taRole.Id], OrgA, DeptAcc);

        var predicate = await filter.GetScopePredicateAsync<Customer>(userId, "Expense.View");
        Assert.NotNull(predicate);

        var compiled = predicate.Compile();
        Assert.True(compiled(new Customer(Tenant1, OrgA, DeptAcc, Guid.NewGuid())));
        Assert.False(compiled(new Customer(Tenant2, OrgA, DeptAcc, Guid.NewGuid())));
    }

    // ─── OrgAdmin ───

    [Fact(DisplayName = "DEC-ARC-007: OrgAdmin → HasPermission true for any permission")]
    public async Task OrgAdmin_HasPermission_AnyPermission_ReturnsTrue()
    {
        var (ctx, engine, _) = await CreateAsync();
        var oaRole = ctx.Roles.First(r => r.NormalizedName == "ORG_ADMIN");
        var userId = await AddUserAsync(ctx, [oaRole.Id], OrgA, DeptAcc);

        Assert.True(await engine.HasPermissionAsync(userId, "Expense.View"));
        Assert.True(await engine.HasPermissionAsync(userId, "Any.Other"));
    }

    [Fact(DisplayName = "DEC-ARC-007: OrgAdmin → ABAC = SameOrg — same org allowed")]
    public async Task OrgAdmin_Abac_SameOrg_Allowed()
    {
        var (ctx, engine, _) = await CreateAsync();
        var oaRole = ctx.Roles.First(r => r.NormalizedName == "ORG_ADMIN");
        var userId = await AddUserAsync(ctx, [oaRole.Id], OrgA, DeptAcc);

        var result = await engine.EvaluatePoliciesAsync(userId, "Expense.View", new Customer(Tenant1, OrgA, DeptAcc, Guid.NewGuid()));
        Assert.True(result.IsAllowed);
        Assert.Equal("SAME_ORG", result.PolicyCode);
    }

    [Fact(DisplayName = "DEC-ARC-007: OrgAdmin → ABAC = SameOrg — other org denied")]
    public async Task OrgAdmin_Abac_OtherOrg_Denied()
    {
        var (ctx, engine, _) = await CreateAsync();
        var oaRole = ctx.Roles.First(r => r.NormalizedName == "ORG_ADMIN");
        var userId = await AddUserAsync(ctx, [oaRole.Id], OrgA, DeptAcc);

        var result = await engine.EvaluatePoliciesAsync(userId, "Expense.View", new Customer(Tenant1, OrgB, DeptAcc, Guid.NewGuid()));
        Assert.False(result.IsAllowed);
    }

    [Fact(DisplayName = "DEC-ARC-007: OrgAdmin → DataScopeFilter predicate filters by OrgId")]
    public async Task OrgAdmin_DataScope_FiltersByOrg()
    {
        var (ctx, _, filter) = await CreateAsync();
        var oaRole = ctx.Roles.First(r => r.NormalizedName == "ORG_ADMIN");
        var userId = await AddUserAsync(ctx, [oaRole.Id], OrgA, DeptAcc);

        var predicate = await filter.GetScopePredicateAsync<Customer>(userId, "Expense.View");
        Assert.NotNull(predicate);

        var compiled = predicate.Compile();
        Assert.True(compiled(new Customer(Tenant1, OrgA, DeptAcc, Guid.NewGuid())));
        Assert.False(compiled(new Customer(Tenant1, OrgB, DeptAcc, Guid.NewGuid())));
    }

    // ─── Priority ───

    [Fact(DisplayName = "DEC-ARC-007: User with both Admin + TenantAdmin → Admin wins (bypass)")]
    public async Task Priority_AdminWins_OverTenantAdmin()
    {
        var (ctx, engine, _) = await CreateAsync();
        var adminRole = ctx.Roles.First(r => r.NormalizedName == "ADMIN");
        var taRole = ctx.Roles.First(r => r.NormalizedName == "TENANT_ADMIN");
        var userId = await AddUserAsync(ctx, [adminRole.Id, taRole.Id], OrgA, DeptAcc);

        var result = await engine.EvaluatePoliciesAsync(userId, "Expense.View", new Customer(Tenant2, OrgB, DeptAcc, Guid.NewGuid()));
        Assert.True(result.IsAllowed);
        Assert.Equal("SYSTEM_ADMIN_BYPASS", result.PolicyCode);
    }

    [Fact(DisplayName = "DEC-ARC-007: User with TenantAdmin + OrgAdmin → TenantAdmin wins")]
    public async Task Priority_TenantAdminWins_OverOrgAdmin()
    {
        var (ctx, engine, _) = await CreateAsync();
        var taRole = ctx.Roles.First(r => r.NormalizedName == "TENANT_ADMIN");
        var oaRole = ctx.Roles.First(r => r.NormalizedName == "ORG_ADMIN");
        var userId = await AddUserAsync(ctx, [taRole.Id, oaRole.Id], OrgA, DeptAcc);

        // TenantAdmin scope: same tenant allowed even if different org
        var result = await engine.EvaluatePoliciesAsync(userId, "Expense.View", new Customer(Tenant1, OrgB, DeptAcc, Guid.NewGuid()));
        Assert.True(result.IsAllowed);
        Assert.Equal("SAME_TENANT", result.PolicyCode);
    }

    // ─── Business role (no system role) ───

    [Fact(DisplayName = "DEC-ARC-007: Business role (no system role) → standard RBAC/ABAC")]
    public async Task BusinessRole_StandardBehavior()
    {
        var (ctx, engine, _) = await CreateAsync();
        var role = AddBusinessRole(ctx, ["Expense.Approve"], ["SAME_ORG", "APPROVE_LIMIT"]);
        var userId = Guid.NewGuid();
        ctx.UserRoles.Add(new IdentityUserRole<Guid> { UserId = userId, RoleId = role });
        ctx.Users.Add(new User { Id = userId, UserName = $"u-{userId:N}", TenantId = Tenant1, OrgId = OrgA });
        ctx.UserClaims.Add(new IdentityUserClaim<Guid> { UserId = userId, ClaimType = "DepartmentId", ClaimValue = DeptAcc.ToString() });
        ctx.UserClaims.Add(new IdentityUserClaim<Guid> { UserId = userId, ClaimType = "ApproveLimit", ClaimValue = "10000000" });
        await ctx.SaveChangesAsync();

        // Has specific permission
        Assert.True(await engine.HasPermissionAsync(userId, "Expense.Approve"));
        // Does not have permission not assigned
        Assert.False(await engine.HasPermissionAsync(userId, "Expense.View"));

        // ABAC applies normally
        var sameOrg = await engine.EvaluatePoliciesAsync(userId, "Expense.Approve", new Expense(OrgA, DeptAcc, 8_000_000m));
        Assert.True(sameOrg.IsAllowed);
        var otherOrg = await engine.EvaluatePoliciesAsync(userId, "Expense.Approve", new Expense(OrgB, DeptAcc, 1_000_000m));
        Assert.False(otherOrg.IsAllowed);
    }

    // ─── SystemRoleProvider ───

    [Fact(DisplayName = "DEC-ARC-007: SystemRoleProvider resolves highest system role")]
    public async Task SystemRoleProvider_ResolvesHighest()
    {
        var ctx = new InMemoryTestDbContext(new DbContextOptionsBuilder<InMemoryTestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        await ctx.SeedWithBusinessAsync();

        var provider = new SystemRoleProvider(ctx);

        // Admin
        var adminRole = ctx.Roles.First(r => r.NormalizedName == "ADMIN");
        var adminUser = Guid.NewGuid();
        ctx.UserRoles.Add(new IdentityUserRole<Guid> { UserId = adminUser, RoleId = adminRole.Id });
        await ctx.SaveChangesAsync();
        Assert.Equal(SystemRoleKind.Admin, await provider.GetSystemRoleAsync(adminUser));

        // TenantAdmin
        var taRole = ctx.Roles.First(r => r.NormalizedName == "TENANT_ADMIN");
        var taUser = Guid.NewGuid();
        ctx.UserRoles.Add(new IdentityUserRole<Guid> { UserId = taUser, RoleId = taRole.Id });
        await ctx.SaveChangesAsync();
        Assert.Equal(SystemRoleKind.TenantAdmin, await provider.GetSystemRoleAsync(taUser));

        // OrgAdmin
        var oaRole = ctx.Roles.First(r => r.NormalizedName == "ORG_ADMIN");
        var oaUser = Guid.NewGuid();
        ctx.UserRoles.Add(new IdentityUserRole<Guid> { UserId = oaUser, RoleId = oaRole.Id });
        await ctx.SaveChangesAsync();
        Assert.Equal(SystemRoleKind.OrgAdmin, await provider.GetSystemRoleAsync(oaUser));

        // No system role
        var bizUser = Guid.NewGuid();
        var bizRole = ctx.Roles.First(r => !r.IsSystemRole);
        ctx.UserRoles.Add(new IdentityUserRole<Guid> { UserId = bizUser, RoleId = bizRole.Id });
        await ctx.SaveChangesAsync();
        Assert.Equal(SystemRoleKind.None, await provider.GetSystemRoleAsync(bizUser));

        // No roles at all
        Assert.Equal(SystemRoleKind.None, await provider.GetSystemRoleAsync(Guid.NewGuid()));
    }

    // ─── AuthorizeAsync integration ───

    [Fact(DisplayName = "DEC-ARC-007: Admin AuthorizeAsync without resource returns true")]
    public async Task Admin_AuthorizeAsync_NoResource_ReturnsTrue()
    {
        var (ctx, engine, _) = await CreateAsync();
        var adminRole = ctx.Roles.First(r => r.NormalizedName == "ADMIN");
        var userId = await AddUserAsync(ctx, [adminRole.Id], OrgA, DeptAcc);

        Assert.True(await engine.AuthorizeAsync(userId, "Any.Permission"));
    }

    [Fact(DisplayName = "DEC-ARC-007: OrgAdmin AuthorizeAsync same org returns true")]
    public async Task OrgAdmin_AuthorizeAsync_SameOrg_ReturnsTrue()
    {
        var (ctx, engine, _) = await CreateAsync();
        var oaRole = ctx.Roles.First(r => r.NormalizedName == "ORG_ADMIN");
        var userId = await AddUserAsync(ctx, [oaRole.Id], OrgA, DeptAcc);

        Assert.True(await engine.AuthorizeAsync(userId, "Expense.Approve", new Customer(Tenant1, OrgA, DeptAcc, Guid.NewGuid())));
        Assert.False(await engine.AuthorizeAsync(userId, "Expense.Approve", new Customer(Tenant1, OrgB, DeptAcc, Guid.NewGuid())));
    }
}