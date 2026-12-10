using Platform.DDD.Domain.Shared.Messaging;

namespace Platform.Modules.Account.Commands;

/// <summary>BR-014: admin buộc đăng xuất tất cả phiên của user.</summary>
public sealed record ForceLogoutCommand : ICommand
{
    public required Guid UserId { get; init; }
}
