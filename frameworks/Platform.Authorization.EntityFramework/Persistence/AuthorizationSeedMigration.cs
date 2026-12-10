namespace Platform.Authorization.EntityFramework.Persistence;

using Microsoft.EntityFrameworkCore;

/// <summary>
/// SQL migration cho seed data he thong (DEC-ARC-007).
/// Chay mot lan khi deploy — INSERT ... ON CONFLICT DO NOTHING (idempotent).
/// Host goi <see cref="ApplySeedMigrationAsync"/> sau khi schema identity da migrate.
/// </summary>
public static class AuthorizationSeedMigration
{
    /// <summary>
    /// Chay SQL INSERT idempotent cho 3 role he thong, 8 policy, cac rule, va ADMIN wildcard claim.
    /// An toan goi nhieu lan — ON CONFLICT DO NOTHING.
    /// </summary>
    public static async Task ApplySeedMigrationAsync(
        this IdentityDbContextBase context,
        CancellationToken cancellationToken = default)
    {
        var sql = BuildSeedSql();
        await context.Database.ExecuteSqlRawAsync(sql, cancellationToken).ConfigureAwait(false);
    }

    internal static string BuildSeedSql()
    {
        const string ts = "2025-01-01 00:00:00";

        var adminId = AuthorizationSeedConstants.AdminRoleId;
        var tenantAdminId = AuthorizationSeedConstants.TenantAdminRoleId;
        var orgAdminId = AuthorizationSeedConstants.OrgAdminRoleId;

        var sameTenantPid = AuthorizationSeedConstants.SameTenantPolicyId;
        var sameOrgPid = AuthorizationSeedConstants.SameOrgPolicyId;
        var ownerOnlyPid = AuthorizationSeedConstants.OwnerOnlyPolicyId;
        var sameOuPid = AuthorizationSeedConstants.SameOrganizationalUnitPolicyId;
        var samePosPid = AuthorizationSeedConstants.SamePositionPolicyId;
        var sameLePid = AuthorizationSeedConstants.SameLegalEntityPolicyId;
        var withinOuPid = AuthorizationSeedConstants.WithinOuSubtreePolicyId;
        var approvePid = AuthorizationSeedConstants.ApprovalLimitPolicyId;

        var sameTenantRid = AuthorizationSeedConstants.SameTenantRuleId;
        var sameOrgRid = AuthorizationSeedConstants.SameOrgRuleId;
        var ownerOnlyRid = AuthorizationSeedConstants.OwnerOnlyRuleId;
        var sameOuRid = AuthorizationSeedConstants.SameOrganizationalUnitRuleId;
        var samePosRid = AuthorizationSeedConstants.SamePositionRuleId;
        var sameLeRid = AuthorizationSeedConstants.SameLegalEntityRuleId;
        var withinOuRid = AuthorizationSeedConstants.WithinOuSubtreeRuleId;
        var approveRid = AuthorizationSeedConstants.ApprovalLimitRuleId;

        // ConcurrencyStamp co dinh — khong thay doi moi lan chay
        const string cs1 = "a0000000-0000-0000-0000-000000000001";
        const string cs2 = "a0000000-0000-0000-0000-000000000002";
        const string cs3 = "a0000000-0000-0000-0000-000000000003";

        return $"""
-- ============================================================
-- Authorization Seed Migration (DEC-ARC-007)
-- Idempotent: ON CONFLICT DO NOTHING / NOT EXISTS
-- ============================================================

-- 1. System Roles
INSERT INTO identity."AspNetRoles"
    ("Id", "Name", "NormalizedName", "ConcurrencyStamp", "RoleLevel", "IsSystemRole", "DisplayName", "CreatedAt")
VALUES
    ('{adminId}', 'ADMIN', 'ADMIN', '{cs1}', 1000, true, 'Admin', TIMESTAMP '{ts}'),
    ('{tenantAdminId}', 'TENANT_ADMIN', 'TENANT_ADMIN', '{cs2}', 900, true, 'TenantAdmin', TIMESTAMP '{ts}'),
    ('{orgAdminId}', 'ORG_ADMIN', 'ORG_ADMIN', '{cs3}', 800, true, 'OrgAdmin', TIMESTAMP '{ts}')
ON CONFLICT ("NormalizedName") DO NOTHING;

-- 2. Policies
INSERT INTO identity.policies
    ("Id", "Code", "Name", "ResourceType", "Action", "IsSystemPolicy", "CreatedAt", "UpdatedAt")
VALUES
    ('{sameTenantPid}', 'SAME_TENANT', 'Cung tenant', NULL, NULL, true, TIMESTAMP '{ts}', TIMESTAMP '{ts}'),
    ('{sameOrgPid}', 'SAME_ORG', 'Cung don vi', NULL, NULL, true, TIMESTAMP '{ts}', TIMESTAMP '{ts}'),
    ('{ownerOnlyPid}', 'OWNER_ONLY', 'Chi cua minh', NULL, NULL, true, TIMESTAMP '{ts}', TIMESTAMP '{ts}'),
    ('{sameOuPid}', 'SAME_ORGANIZATIONAL_UNIT', 'Cung don vi to chuc', NULL, NULL, true, TIMESTAMP '{ts}', TIMESTAMP '{ts}'),
    ('{samePosPid}', 'SAME_POSITION', 'Cung vi tri', NULL, NULL, true, TIMESTAMP '{ts}', TIMESTAMP '{ts}'),
    ('{sameLePid}', 'SAME_LEGAL_ENTITY', 'Cung phap nhan', NULL, NULL, true, TIMESTAMP '{ts}', TIMESTAMP '{ts}'),
    ('{withinOuPid}', 'WITHIN_OU_SUBTREE', 'Trong nhanh don vi', NULL, NULL, true, TIMESTAMP '{ts}', TIMESTAMP '{ts}'),
    ('{approvePid}', 'APPROVE_LIMIT', 'Han muc duyet', NULL, NULL, true, TIMESTAMP '{ts}', TIMESTAMP '{ts}')
ON CONFLICT ("Code") DO NOTHING;

-- 3. Policy Rules
INSERT INTO identity.policy_rules
    ("Id", "PolicyId", "Order", "LeftOperand", "Operator", "RightOperand", "CreatedAt")
VALUES
    ('{sameTenantRid}', '{sameTenantPid}', 1, 'Resource.TenantId', '==', 'User.TenantId', TIMESTAMP '{ts}'),
    ('{sameOrgRid}', '{sameOrgPid}', 1, 'Resource.OrgId', '==', 'User.OrgId', TIMESTAMP '{ts}'),
    ('{ownerOnlyRid}', '{ownerOnlyPid}', 1, 'Resource.CreatedBy', '==', 'User.Id', TIMESTAMP '{ts}'),
    ('{sameOuRid}', '{sameOuPid}', 1, 'Resource.OrganizationalUnitId', '==', 'User.OrganizationalUnitId', TIMESTAMP '{ts}'),
    ('{samePosRid}', '{samePosPid}', 1, 'Resource.PositionId', '==', 'User.PositionId', TIMESTAMP '{ts}'),
    ('{sameLeRid}', '{sameLePid}', 1, 'Resource.BusinessProfileId', '==', 'User.BusinessProfileId', TIMESTAMP '{ts}'),
    ('{withinOuRid}', '{withinOuPid}', 1, 'Resource.OrganizationalUnitPath', 'StartsWith', 'User.OrganizationalUnitPath', TIMESTAMP '{ts}'),
    ('{approveRid}', '{approvePid}', 1, 'Resource.Amount', '<=', 'User.ApproveLimit', TIMESTAMP '{ts}')
ON CONFLICT ("Id") DO NOTHING;

-- 4. ADMIN wildcard permission claim
INSERT INTO identity."AspNetRoleClaims" ("RoleId", "ClaimType", "ClaimValue")
SELECT r."Id", 'Permission', '*'
FROM identity."AspNetRoles" r
WHERE r."NormalizedName" = 'ADMIN'
  AND NOT EXISTS (
      SELECT 1 FROM identity."AspNetRoleClaims" rc
      WHERE rc."RoleId" = r."Id"
        AND rc."ClaimType" = 'Permission'
        AND rc."ClaimValue" = '*'
  );
""";
    }
}
