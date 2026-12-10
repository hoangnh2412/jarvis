using Microsoft.EntityFrameworkCore.Migrations.Operations;
using MasterMigration = Sample.Migrations.Master.RealmScopeLock;
using TenantMigration = Sample.Migrations.Tenant.RealmScopeLock;

namespace UnitTest.Infrastructure;

/// <summary>
/// ADR 2026-11-19 realm-scope-lock D3, D4 (migration Sample): Org lên Master, khoá 2 mức thay <c>IsActive</c>
/// mà không mở khoá ngầm tenant đang vô hiệu hoá; rollback map ngược.
/// </summary>
public sealed class RealmScopeLockMigrationTests
{
    [Fact(DisplayName = "Master Up: thêm LockLevel → chuyển IsActive=false thành khoá đọc-ghi → bỏ IsActive; tạo bảng org có LockLevel")]
    public void Master_up_preserves_inactive_tenants_as_read_write_locked()
    {
        var operations = new MasterMigration().UpOperations;

        var addLock = IndexOf<AddColumnOperation>(operations, op => op.Table == "tenant" && op.Name == "LockLevel");
        var mapData = IndexOf<SqlOperation>(operations, op =>
            op.Sql.Contains("\"LockLevel\" = 2", StringComparison.Ordinal)
            && op.Sql.Contains("NOT \"IsActive\"", StringComparison.Ordinal));
        var dropActive = IndexOf<DropColumnOperation>(operations, op => op.Table == "tenant" && op.Name == "IsActive");

        Assert.True(addLock < mapData && mapData < dropActive, $"order add={addLock} map={mapData} drop={dropActive}");
        var org = Assert.Single(operations.OfType<CreateTableOperation>(), op => op.Name == "org");
        Assert.Contains(org.Columns, column => column.Name == "LockLevel");
        Assert.DoesNotContain(org.Columns, column => column.Name == "IsActive");
        Assert.Contains(org.Columns, column => column.Name == "TenantId");
    }

    [Fact(DisplayName = "Master Down: thêm IsActive (mặc định true) → khoá đọc-ghi thành vô hiệu hoá → bỏ LockLevel")]
    public void Master_down_maps_lock_back_to_is_active()
    {
        var operations = new MasterMigration().DownOperations;

        var addActive = IndexOf<AddColumnOperation>(operations, op => op.Table == "tenant" && op.Name == "IsActive");
        var mapData = IndexOf<SqlOperation>(operations, op => op.Sql.Contains("\"IsActive\" = (\"LockLevel\" <> 2)", StringComparison.Ordinal));
        var dropLock = IndexOf<DropColumnOperation>(operations, op => op.Table == "tenant" && op.Name == "LockLevel");

        Assert.True(addActive < mapData && mapData < dropLock, $"order add={addActive} map={mapData} drop={dropLock}");
        Assert.Equal(true, ((AddColumnOperation)operations[addActive]).DefaultValue);
        Assert.Contains(operations.OfType<DropTableOperation>(), op => op.Name == "org");
    }

    [Fact(DisplayName = "Tenant Up: bỏ bảng org khỏi CSDL tenant, thêm org_profile (hồ sơ Org của App)")]
    public void Tenant_up_moves_org_out_and_adds_org_profile()
    {
        var operations = new TenantMigration().UpOperations;

        Assert.Contains(operations.OfType<DropTableOperation>(), op => op.Name == "org");
        var profile = Assert.Single(operations.OfType<CreateTableOperation>(), op => op.Name == "org_profile");
        Assert.Contains(profile.Columns, column => column.Name == "OwnerType");
        Assert.Contains(profile.Columns, column => column.Name == "OwnerId");
    }

    private static int IndexOf<TOperation>(IReadOnlyList<MigrationOperation> operations, Func<TOperation, bool> match)
        where TOperation : MigrationOperation
    {
        for (var index = 0; index < operations.Count; index++)
        {
            if (operations[index] is TOperation typed && match(typed))
                return index;
        }

        Assert.Fail($"Không thấy {typeof(TOperation).Name} khớp điều kiện.");
        return -1;
    }
}
