using Microsoft.EntityFrameworkCore;
using Platform.Authorization.EntityFramework.Persistence;

namespace Sample.Persistence;

/// <summary>
/// Context identity của tenant (bảng <c>identity.*</c> trên cùng CSDL với <see cref="SampleTenantDbContext"/>).
/// Tách riêng để kết nối trỏ <b>tenant gốc của tài khoản</b> (claim tenant trong token) kể cả khi phiên đã đổi sang
/// tenant con — ADR 2026-11-19 realm-scope-lock D2.1. Không có migration riêng: schema do <see cref="SampleTenantDbContext"/> quản.
/// </summary>
public sealed class SampleIdentityDbContext(DbContextOptions<SampleIdentityDbContext> options)
    : IdentityDbContextBase(options);
