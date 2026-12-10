using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Platform.DDD.Domain.Shared.Enums;

/// <summary>
/// Mức khoá của Tenant / Org trong catalog (ADR 2026-11-19 realm-scope-lock D4).
/// Trên dây là chuỗi camelCase <c>"none" | "write" | "readWrite"</c>, không nhận số.
/// Mức khoá thật (hiệu lực) = mức cao nhất trên chuỗi cha — xem <see cref="CatalogLock.Max(CatalogLockLevel, CatalogLockLevel)"/>.
/// </summary>
[JsonConverter(typeof(StringEnumConverter), typeof(CamelCaseNamingStrategy), new object[0], false)]
public enum CatalogLockLevel
{
    /// <summary>Không khoá — dùng bình thường.</summary>
    None = 0,

    /// <summary>Khoá ghi — đăng nhập được, chỉ đọc.</summary>
    Write = 1,

    /// <summary>Khoá đọc-ghi — không đăng nhập được.</summary>
    ReadWrite = 2,
}
