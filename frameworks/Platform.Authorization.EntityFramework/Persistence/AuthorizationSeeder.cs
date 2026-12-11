namespace Platform.Authorization.EntityFramework.Persistence;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Platform.Authentication.Identity.Domain;
using Platform.Authorization.Domain;
using Platform.Authorization.Services;

/// <summary>
/// Seed role và policy vào cơ sở dữ liệu.
/// Platform chỉ seed role quản trị (ADMIN / TENANT_ADMIN / ORG_ADMIN) và policy dùng operand chung;
/// role / policy nghiệp vụ do sản phẩm đóng góp (ADR V5).
/// </summary>
public static class AuthorizationSeeder
{
    /// <summary>
    /// Mặc định của platform trước tiên, sau đó là các đóng góp theo thứ tự đăng ký.
    /// </summary>
    public static AuthorizationSeedCatalog BuildCatalog(IEnumerable<Action<AuthorizationSeedCatalog>> contributions)
    {
        var catalog = new AuthorizationSeedCatalog().AddPlatformDefaults();
        foreach (var configure in contributions)
            configure(catalog);
        return catalog;
    }

    public static AuthorizationSeedCatalog BuildCatalog(params Action<AuthorizationSeedCatalog>[] contributions) =>
        BuildCatalog((IEnumerable<Action<AuthorizationSeedCatalog>>)contributions);

    /// <summary>
    /// Chỉ seed mặc định của platform.
    /// </summary>
    public static Task SeedAsync(this IdentityDbContextBase context, CancellationToken cancellationToken = default) =>
        context.SeedAsync(BuildCatalog(), validator: null, cancellationToken);

    /// <summary>
    /// Seed <paramref name="catalog"/>: chỉ thêm role (theo NormalizedName) và policy (theo Code) chưa có,
    /// không ghi đè bản ghi đã tồn tại. Khi có <paramref name="validator"/>, mọi rule phải dùng operand
    /// đã đăng ký — nếu không sẽ ném lỗi trước khi ghi (thay vì để policy fail-closed lúc chạy).
    /// </summary>
    public static async Task SeedAsync(
        this IdentityDbContextBase context,
        AuthorizationSeedCatalog catalog,
        OperandValidator? validator,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        if (validator != null)
            EnsureRulesValid(catalog, validator);

        var existingRoles = (await context.Roles
                .Select(r => r.NormalizedName)
                .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);
        var existingPolicies = (await context.Policies
                .Select(p => p.Code)
                .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);

        await context.Roles.AddRangeAsync(
            catalog.Roles.Where(r => !existingRoles.Contains(r.NormalizedName!)), cancellationToken);
        await context.Policies.AddRangeAsync(
            catalog.Policies.Where(p => !existingPolicies.Contains(p.Code)), cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureRulesValid(AuthorizationSeedCatalog catalog, OperandValidator validator)
    {
        var errors = catalog.Policies
            .SelectMany(p => p.Rules.OrderBy(r => r.Order).Select(r => (Policy: p, Rule: r)))
            .Select(x => (x.Policy, x.Rule, Result: validator.ValidateRule(x.Rule.LeftOperand, x.Rule.Operator, x.Rule.RightOperand)))
            .Where(x => !x.Result.IsValid)
            .Select(x => $"{x.Policy.Code}#{x.Rule.Order}: {x.Result.ErrorMessage}")
            .ToList();

        if (errors.Count > 0)
            throw new InvalidOperationException(
                "Seed phân quyền chứa rule không hợp lệ: " + string.Join("; ", errors));
    }

    /// <summary>
    /// Role quản trị và policy chỉ dùng operand mặc định của platform.
    /// GUID cố định từ <see cref="AuthorizationSeedConstants"/> (DEC-ARC-007) —
    /// migration SQL đã insert; runtime seed chỉ là fallback.
    /// </summary>
    public static AuthorizationSeedCatalog AddPlatformDefaults(this AuthorizationSeedCatalog catalog)
    {
        catalog
            .AddRole(NewSystemRole(AuthorizationSeedConstants.AdminRoleId, "ADMIN", "Admin", 1000))
            .AddRole(NewSystemRole(AuthorizationSeedConstants.TenantAdminRoleId, "TENANT_ADMIN", "TenantAdmin", 900))
            .AddRole(NewSystemRole(AuthorizationSeedConstants.OrgAdminRoleId, "ORG_ADMIN", "OrgAdmin", 800));

        // Giữ mã policy VNA đang lưu vì các GUID cố định đã tồn tại trong DB.
        catalog
            .AddPolicy(NewSystemPolicy(
                AuthorizationSeedConstants.SameTenantPolicyId,
                "P_SAME_TENANT",
                "Cùng tenant",
                new PolicyRule
                {
                    Id = AuthorizationSeedConstants.SameTenantRuleId,
                    Order = 1,
                    LeftOperand = "Resource.TenantId",
                    Operator = "==",
                    RightOperand = "User.TenantId",
                }))
            .AddPolicy(NewSystemPolicy(
                AuthorizationSeedConstants.SameOrgPolicyId,
                "P_SAME_ORG",
                "Cùng đơn vị",
                new PolicyRule
                {
                    Id = AuthorizationSeedConstants.SameOrgRuleId,
                    Order = 1,
                    LeftOperand = "Resource.OrgId",
                    Operator = "==",
                    RightOperand = "User.OrgId",
                }))
            .AddPolicy(NewSystemPolicy(
                AuthorizationSeedConstants.OwnerOnlyPolicyId,
                "P_OWNER_ONLY",
                "Chỉ của mình",
                new PolicyRule
                {
                    Id = AuthorizationSeedConstants.OwnerOnlyRuleId,
                    Order = 1,
                    LeftOperand = "Resource.CreatedBy",
                    Operator = "==",
                    RightOperand = "User.Id",
                }));

        return catalog;
    }

    private static Role NewSystemRole(Guid id, string normalizedName, string displayName, int roleLevel) =>
        new()
        {
            Id = id,
            Name = normalizedName,
            NormalizedName = normalizedName,
            DisplayName = displayName,
            RoleLevel = roleLevel,
            IsSystemRole = true,
        };

    private static Policy NewSystemPolicy(Guid policyId, string code, string name, params PolicyRule[] rules)
    {
        return new Policy
        {
            Id = policyId,
            Code = code,
            Name = name,
            ResourceType = null,
            Action = null,
            IsSystemPolicy = true,
            Rules = rules
                .Select(rule =>
                {
                    rule.PolicyId = policyId;
                    return rule;
                })
                .ToList(),
        };
    }
}