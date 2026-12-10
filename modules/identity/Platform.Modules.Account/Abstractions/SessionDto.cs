namespace Platform.Modules.Account.Abstractions;

/// <summary>DTO phiên đăng nhập cho API (BR-013: user xem phiên).</summary>
public sealed record SessionDto
{
    public required Guid Id { get; init; }
    public required string Realm { get; init; }
    public string? DeviceInfo { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
    public required DateTime ExpiresAtUtc { get; init; }
    public required bool IsCurrent { get; init; }
}
