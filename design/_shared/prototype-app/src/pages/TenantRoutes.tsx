import { useParams } from 'react-router-dom'
import { TenantDetailPage, TenantFormPage, TenantListPage } from '@platform/core'

/**
 * Prototype module TEN — dùng nguyên `TenantListPage`/`TenantFormPage`/`TenantDetailPage` của kit ở
 * chế độ mặc định (không controlled props): mọi gọi API đi qua axios thật, bị chặn bởi
 * `src/mocks/platformHttpMock.ts`. `useRoutes` mặc định `true` ⇒ điều hướng qua `navigateTenant`
 * (nối với router ở `App.tsx` bằng `configureTenantNavigate`) — nên route ở đây PHẢI khớp đúng
 * `TENANT_ROUTES` của kit (`/tenants`, `/tenants/create`, `/tenants/:id`, `/tenants/:id/edit`).
 */
export function TenantListRoute() {
  return <TenantListPage withQueryBuilder={false} />
}

export function TenantCreateRoute() {
  return <TenantFormPage mode="create" />
}

export function TenantDetailRoute() {
  const { id = '' } = useParams()
  return <TenantDetailPage tenantId={id} />
}

export function TenantEditRoute() {
  const { id = '' } = useParams()
  return <TenantFormPage mode="edit" tenantId={id} />
}
