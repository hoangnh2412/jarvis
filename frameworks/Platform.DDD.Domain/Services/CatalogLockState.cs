using Platform.DDD.Domain.Shared.Enums;

namespace Platform.DDD.Domain.Services;

/// <summary>Mức khoá thật đã tách nguồn để chọn đúng mã lỗi.</summary>
/// <param name="Tenant">Mức cao nhất trên chuỗi tenant gốc … tenant.</param>
/// <param name="Org">Mức cao nhất trên chuỗi org gốc … org (chưa gộp tenant).</param>
public readonly record struct CatalogLockState(CatalogLockLevel Tenant, CatalogLockLevel Org)
{
    /// <summary>Mức khoá thật của phạm vi = mức cao nhất của tenant và org.</summary>
    public CatalogLockLevel Effective => CatalogLock.Max(Tenant, Org);
}
