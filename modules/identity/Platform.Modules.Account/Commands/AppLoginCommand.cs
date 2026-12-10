using Platform.DDD.Domain.Shared.Messaging;

namespace Platform.Modules.Account.Commands;

/// <summary>
/// Đăng nhập tầng App (ADR 2026-11-19 realm-scope-lock D2): tenant và org do API xác định từ request
/// (tenant: domain → <c>X-Tenant-Id</c> → query; org: <c>X-Org-Id</c>), rồi tìm user trên identity store của tenant.
/// </summary>
public sealed record AppLoginCommand : ICommand
{
    public Guid? TenantId { get; init; }

    public Guid? OrgId { get; init; }

    public required string UserName { get; init; }

    public required string Password { get; init; }
}
