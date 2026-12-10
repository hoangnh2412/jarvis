using Platform.DDD.Domain.Shared.Enums;

namespace Platform.Orgs.Models;

/// <summary>Bộ lọc list Org trong tenant đang làm việc.</summary>
public sealed class ListOrgsQuery
{
    /// <summary>Lọc theo mức khoá riêng của org.</summary>
    public CatalogLockLevel? LockLevel { get; set; }

    public string? Search { get; set; }
}
