import { BookOpen, Building2, Hash, LayoutDashboard, Network, Settings as SettingsIcon } from 'lucide-react'
import type { AdminNavItem } from '@platform/core'
import { TENANT_ROUTES } from '@platform/core'
import { ORG_ROUTES } from '@platform/orgs'

export const mainNav: AdminNavItem[] = [
  { id: 'home', label: 'Trang chủ', icon: LayoutDashboard, path: '/' },
  { id: 'tenant', label: 'Tenant', icon: Building2, path: TENANT_ROUTES.list },
  { id: 'org', label: 'Tổ chức', icon: Building2, path: ORG_ROUTES.list },
  { id: 'org-structure', label: 'Cơ cấu tổ chức', icon: Network, path: '/org-structure' },
  { id: 'catalog', label: 'Danh mục', icon: BookOpen, path: '/catalogs' },
  { id: 'numbering', label: 'Sinh số', icon: Hash, path: '/numbering' },
  { id: 'setting', label: 'Cài đặt', icon: SettingsIcon, path: '/settings' },
]

export const secondaryNav: AdminNavItem[] = [
  { id: 'org-profile', label: 'Hồ sơ tổ chức', icon: Building2, path: ORG_ROUTES.profile },
]
