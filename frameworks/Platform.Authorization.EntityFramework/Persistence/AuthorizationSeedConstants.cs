namespace Platform.Authorization.EntityFramework.Persistence;

/// <summary>
/// GUID co dinh cho seed data he thong (DEC-ARC-007).
/// Dung trong EF migration InsertData va trong runtime seed fallback.
/// Gia tri giong nhau moi moi truong — khong dung Guid.NewGuid().
/// </summary>
public static class AuthorizationSeedConstants
{
    // -- Roles --
    public static readonly Guid AdminRoleId = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid TenantAdminRoleId = Guid.Parse("10000000-0000-0000-0000-000000000002");
    public static readonly Guid OrgAdminRoleId = Guid.Parse("10000000-0000-0000-0000-000000000003");

    // -- Policies (platform defaults) --
    public static readonly Guid SameTenantPolicyId = Guid.Parse("20000000-0000-0000-0000-000000000001");
    public static readonly Guid SameOrgPolicyId = Guid.Parse("20000000-0000-0000-0000-000000000002");
    public static readonly Guid OwnerOnlyPolicyId = Guid.Parse("20000000-0000-0000-0000-000000000004");

    // -- Policies (org-structure) --
    public static readonly Guid ApprovalLimitPolicyId = Guid.Parse("20000000-0000-0000-0000-000000000006");
    public static readonly Guid SameOrganizationalUnitPolicyId = Guid.Parse("20000000-0000-0000-0000-000000000007");
    public static readonly Guid SameLegalEntityPolicyId = Guid.Parse("20000000-0000-0000-0000-000000000008");
    public static readonly Guid WithinOuSubtreePolicyId = Guid.Parse("20000000-0000-0000-0000-000000000009");
    public static readonly Guid SamePositionPolicyId = Guid.Parse("20000000-0000-0000-0000-00000000000a");

    // -- Policy Rules (platform defaults) --
    public static readonly Guid SameTenantRuleId = Guid.Parse("21000000-0000-0000-0000-000000000001");
    public static readonly Guid SameOrgRuleId = Guid.Parse("21000000-0000-0000-0000-000000000002");
    public static readonly Guid OwnerOnlyRuleId = Guid.Parse("21000000-0000-0000-0000-000000000004");

    // -- Policy Rules (org-structure) --
    public static readonly Guid ApprovalLimitRuleId = Guid.Parse("21000000-0000-0000-0000-000000000006");
    public static readonly Guid SameOrganizationalUnitRuleId = Guid.Parse("21000000-0000-0000-0000-000000000007");
    public static readonly Guid SameLegalEntityRuleId = Guid.Parse("21000000-0000-0000-0000-000000000008");
    public static readonly Guid WithinOuSubtreeRuleId = Guid.Parse("21000000-0000-0000-0000-000000000009");
    public static readonly Guid SamePositionRuleId = Guid.Parse("21000000-0000-0000-0000-00000000000a");
}
