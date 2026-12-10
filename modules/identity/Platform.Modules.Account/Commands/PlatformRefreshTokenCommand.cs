using Platform.DDD.Domain.Shared.Messaging;

namespace Platform.Modules.Account.Commands;

/// <summary>Làm mới phiên Platform bằng refresh token (BR-011).</summary>
public sealed record PlatformRefreshTokenCommand : ICommand
{
    public required string RefreshToken { get; init; }
}
