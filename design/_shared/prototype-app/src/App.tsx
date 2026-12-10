import { Navigate, Route, Routes } from 'react-router-dom'
import { AdminLayout, PageHeader, TENANT_ROUTES } from '@platform/core'
import { ORG_ROUTES } from '@platform/orgs'
import { mainNav, secondaryNav } from './app/navigation'
import { NavigateBridges } from './app/NavigateBridges'
import { TenantCreateRoute, TenantDetailRoute, TenantEditRoute, TenantListRoute } from './pages/TenantRoutes'
import { OrgListRoute } from './pages/OrgPrototypePage'
import { OrgProfilePrototypePage } from './pages/OrgProfilePrototypePage'
import { OrgStructurePrototypePage } from './pages/OrgStructurePrototypePage'
import { SettingPrototypePage } from './pages/SettingPrototypePage'
import { CatalogPrototypePage } from './pages/CatalogPrototypePage'
import { NumberingPrototypePage } from './pages/NumberingPrototypePage'

function HomePage() {
  return (
    <PageHeader
      title="Platform Prototype"
      description="React thật, component thật của @platform/core — chọn module ở sidebar để xem prototype."
    />
  )
}

export default function App() {
  return (
    <>
      <NavigateBridges />
      <Routes>
        <Route element={<AdminLayout mainNav={mainNav} secondaryNav={secondaryNav} logoTitle="Platform" />}>
          <Route index element={<HomePage />} />
          <Route path={TENANT_ROUTES.list} element={<TenantListRoute />} />
          <Route path={TENANT_ROUTES.create} element={<TenantCreateRoute />} />
          <Route path={TENANT_ROUTES.detail} element={<TenantDetailRoute />} />
          <Route path={TENANT_ROUTES.edit} element={<TenantEditRoute />} />
          <Route path={ORG_ROUTES.list} element={<OrgListRoute />} />
          <Route path={ORG_ROUTES.profile} element={<OrgProfilePrototypePage />} />
          <Route path="/org-structure" element={<OrgStructurePrototypePage />} />
          <Route path="/settings" element={<SettingPrototypePage />} />
          <Route path="/catalogs" element={<CatalogPrototypePage />} />
          <Route path="/numbering" element={<NumberingPrototypePage />} />
        </Route>
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </>
  )
}
