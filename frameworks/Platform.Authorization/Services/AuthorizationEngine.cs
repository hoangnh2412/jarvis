namespace Platform.Authorization.Services;

using Platform.Authorization.Abstractions;
using Platform.Authorization.Domain;

/// <summary>
/// Công cụ ủy quyền chính điều phối kiểm tra RBAC + ABAC.
/// Hỗ trợ system roles (DEC-ARC-007): Admin bypass toàn bộ,
/// TenantAdmin/OrgAdmin RBAC auto pass + ABAC cố định (SameTenant/SameOrg).
/// </summary>
public sealed class AuthorizationEngine : IAuthorizationEngine
{
    private readonly IPermissionProvider _permissionProvider;
    private readonly IPolicyProvider _policyProvider;
    private readonly IPolicyEvaluator _policyEvaluator;
    private readonly ISystemRoleProvider? _systemRoleProvider;

    public AuthorizationEngine(
        IPermissionProvider permissionProvider,
        IPolicyProvider policyProvider,
        IPolicyEvaluator policyEvaluator,
        ISystemRoleProvider? systemRoleProvider = null)
    {
        _permissionProvider = permissionProvider ?? throw new ArgumentNullException(nameof(permissionProvider));
        _policyProvider = policyProvider ?? throw new ArgumentNullException(nameof(policyProvider));
        _policyEvaluator = policyEvaluator ?? throw new ArgumentNullException(nameof(policyEvaluator));
        _systemRoleProvider = systemRoleProvider;
    }

    public async Task<bool> HasPermissionAsync(
        Guid userId,
        string permission,
        CancellationToken cancellationToken = default)
    {
        // DEC-ARC-007: system role → RBAC auto pass ALL permissions.
        if (_systemRoleProvider is not null)
        {
            var systemRole = await _systemRoleProvider.GetSystemRoleAsync(userId, cancellationToken);
            if (systemRole != SystemRoleKind.None)
                return true;
        }

        return await _permissionProvider.HasPermissionAsync(userId, permission, cancellationToken);
    }

    public async Task<AccessDecision> EvaluatePoliciesAsync(
        Guid userId,
        string permission,
        object resource,
        CancellationToken cancellationToken = default)
    {
        // DEC-ARC-007: system role handling trước logic thông thường.
        if (_systemRoleProvider is not null)
        {
            var systemRole = await _systemRoleProvider.GetSystemRoleAsync(userId, cancellationToken);
            if (systemRole != SystemRoleKind.None)
                return await EvaluateSystemRoleAbacAsync(userId, systemRole, resource, cancellationToken);
        }

        var permissionsByRole = await _permissionProvider.GetPermissionsByRoleAsync(userId, cancellationToken);
        var grantingRoles = permissionsByRole
            .Where(r => PermissionMatcher.Grants(r.Value, permission))
            .ToList();

        if (grantingRoles.Count == 0)
        {
            return AccessDecision.Deny("Người dùng không có quyền hạn yêu cầu");
        }

        // ADR Q7: wildcard bỏ qua ABAC. TenantAdmin/OrgAdmin nếu cũng mang wildcard thì policy scope bị bỏ qua (V1, chưa chốt).
        var wildcard = grantingRoles
            .SelectMany(r => r.Value)
            .FirstOrDefault(PermissionMatcher.IsWildcard);
        if (wildcard is not null)
            return AccessDecision.Allow(policyCode: wildcard);

        // ADR D11/Q8: các chính sách được AND'ed trong một vai trò; các vai trò cấp quyền được OR'ed.
        // Các vai trò không cấp quyền không đóng góp đường dẫn.
        var anyPolicyAssigned = false;
        string? unresolvedReason = null;
        foreach (var (roleId, _) in grantingRoles)
        {
            List<Policy> policies;
            try
            {
                policies = (await _policyProvider.GetPoliciesByRoleAsync(roleId, cancellationToken)).ToList();
            }
            catch (UnresolvedPolicyException ex)
            {
                // Vai trò được cấu hình sai: đường dẫn của nó không thành công; các vai trò khác vẫn có thể vượt qua.
                unresolvedReason = ex.Message;
                continue;
            }

            if (policies.Count == 0)
            {
                continue;
            }

            anyPolicyAssigned = true;
            if (await AllPoliciesPassAsync(userId, policies, resource, cancellationToken))
            {
                return AccessDecision.Allow(string.Join("+", policies.Select(p => p.Code)));
            }
        }

        if (unresolvedReason != null)
        {
            return AccessDecision.Deny(unresolvedReason);
        }

        return anyPolicyAssigned
            ? AccessDecision.Deny("Không có đường dẫn vai trò nào thỏa mãn tất cả các chính sách của nó")
            : AccessDecision.Deny("Không có chính sách được gán cho người dùng");
    }

    /// <summary>
    /// DEC-ARC-007: Đánh giá ABAC cho system role.
    /// Admin → bypass hoàn toàn.
    /// TenantAdmin → đánh giá chính sách SAME_TENANT.
    /// OrgAdmin → đánh giá chính sách SAME_ORG.
    /// </summary>
    private async Task<AccessDecision> EvaluateSystemRoleAbacAsync(
        Guid userId,
        SystemRoleKind role,
        object resource,
        CancellationToken cancellationToken)
    {
        if (role == SystemRoleKind.Admin)
            return AccessDecision.Allow(policyCode: "SYSTEM_ADMIN_BYPASS");

        // TenantAdmin → SAME_TENANT, OrgAdmin → SAME_ORG.
        var policyCode = role == SystemRoleKind.TenantAdmin ? "P_SAME_TENANT" : "P_SAME_ORG";
        var policy = await _policyProvider.GetPolicyByCodeAsync(policyCode, cancellationToken);
        if (policy is null)
            return AccessDecision.Deny($"Chính sách hệ thống '{policyCode}' chưa được seed");

        var passed = await _policyEvaluator.EvaluateAsync(userId, policy, resource, cancellationToken);
        return passed
            ? AccessDecision.Allow(policyCode: policyCode)
            : AccessDecision.Deny($"System role {role}: tài nguyên ngoài phạm vi {policyCode}", policyCode);
    }

    private async Task<bool> AllPoliciesPassAsync(
        Guid userId,
        IEnumerable<Policy> policies,
        object resource,
        CancellationToken cancellationToken)
    {
        foreach (var policy in policies)
        {
            if (!await _policyEvaluator.EvaluateAsync(userId, policy, resource, cancellationToken))
            {
                return false;
            }
        }

        return true;
    }

    public async Task<bool> AuthorizeAsync(
        Guid userId,
        string permission,
        object? resource = null,
        CancellationToken cancellationToken = default)
    {
        // DEC-ARC-007: system role → RBAC auto pass + ABAC theo level.
        if (_systemRoleProvider is not null)
        {
            var systemRole = await _systemRoleProvider.GetSystemRoleAsync(userId, cancellationToken);
            if (systemRole != SystemRoleKind.None)
            {
                // RBAC auto pass cho mọi system role.
                if (resource == null)
                    return true;

                var result = await EvaluateSystemRoleAbacAsync(userId, systemRole, resource, cancellationToken);
                return result.IsAllowed;
            }
        }

        // Kiểm tra chỉ RBAC
        if (!await _permissionProvider.HasPermissionAsync(userId, permission, cancellationToken))
        {
            return false;
        }

        // Nếu không có tài nguyên, chỉ RBAC là đủ
        if (resource == null)
        {
            return true;
        }

        // Đánh giá ABAC
        var result2 = await EvaluatePoliciesAsync(userId, permission, resource, cancellationToken);
        return result2.IsAllowed;
    }
}