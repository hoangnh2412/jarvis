namespace Platform.DDD.Domain.Shared.Enums;

/// <summary>Phép tính trên <see cref="CatalogLockLevel"/>: khoá cha lan xuống con, mức thật là mức cao nhất trên chuỗi.</summary>
public static class CatalogLock
{
    /// <summary>Mức cao hơn trong hai mức.</summary>
    public static CatalogLockLevel Max(CatalogLockLevel first, CatalogLockLevel second) =>
        first >= second ? first : second;

    /// <summary>Giá trị thuộc enum (chặn số lạ ép kiểu vào).</summary>
    public static bool IsDefined(CatalogLockLevel level) => Enum.IsDefined(level);
}
