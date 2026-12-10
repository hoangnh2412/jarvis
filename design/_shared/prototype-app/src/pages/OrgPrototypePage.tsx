import { OrgListPage } from '@platform/orgs'

/**
 * Prototype module ORG — `OrgListPage` gộp danh sách + dialog tạo/sửa/khoá trong cùng một page
 * (không tách route như Tenant). `platformCatalog` bật dropdown chọn tenant chủ khi tạo (surface
 * Platform) — dữ liệu tenant lấy qua `callListOrgTenantCatalog`, cũng đi qua mock HTTP.
 */
export function OrgListRoute() {
  return <OrgListPage locale="vi" canManage platformCatalog />
}
