export type IdentityRouteSet = {
  users: string
  userCreate: string
  userEdit: (id: string) => string
  roles: string
  policyScopes: string
  platformUsers: string
  appLogin: string
  platformLogin: string
  systemInstall: string
}

export const DEFAULT_IDENTITY_ROUTES: IdentityRouteSet = {
  users: '/system/users',
  userCreate: '/system/users/create',
  userEdit: (id: string) => `/system/users/edit/${id}`,
  roles: '/system/roles',
  policyScopes: '/system/policy-scopes',
  platformUsers: '/platform/users',
  appLogin: '/app/login',
  platformLogin: '/platform/login',
  systemInstall: '/system/install',
}

export type IdentityMenuItem = {
  path: string
  label: string
  permission: string | string[]
}

export function identityMenuItems(routes: IdentityRouteSet = DEFAULT_IDENTITY_ROUTES): IdentityMenuItem[] {
  return [
    { path: routes.users, label: 'Người dùng', permission: 'System.User.Manage' },
    { path: routes.roles, label: 'Vai trò', permission: 'System.Role.Manage' },
    { path: routes.policyScopes, label: 'Phạm vi truy cập', permission: 'System.Role.Manage' },
    { path: routes.platformUsers, label: 'Người dùng nền tảng', permission: PLATFORM_MENU_PERMISSIONS.user },
  ]
}

/** Menu identity trên shell Platform (user / role / phạm vi nền tảng). */
export function platformIdentityMenuItems(routes: IdentityRouteSet = DEFAULT_IDENTITY_ROUTES): IdentityMenuItem[] {
  return [
    { path: routes.platformUsers, label: 'Người dùng nền tảng', permission: PLATFORM_MENU_PERMISSIONS.user },
    { path: routes.roles, label: 'Vai trò', permission: PLATFORM_MENU_PERMISSIONS.role },
    { path: routes.policyScopes, label: 'Phạm vi truy cập', permission: PLATFORM_MENU_PERMISSIONS.policyScope },
  ]
}

/** Menu shell Platform (catalog + identity nền tảng). `*.Manage` chỉ mở menu; thao tác dùng CRUD tương ứng. */
export const PLATFORM_MENU_PERMISSIONS = {
  tenant: 'Platform.Tenant.Manage',
  org: 'Platform.Org.Manage',
  user: 'Platform.User.Manage',
  role: 'Platform.Role.Manage',
  policyScope: 'Platform.PolicyScope.Manage',
} as const

export const PLATFORM_API_PERMISSIONS = {
  user: {
    view: 'Platform.User.View',
    create: 'Platform.User.Create',
    update: 'Platform.User.Update',
    delete: 'Platform.User.Delete',
  },
  role: {
    view: 'Platform.Role.View',
    create: 'Platform.Role.Create',
    update: 'Platform.Role.Update',
    delete: 'Platform.Role.Delete',
  },
  policyScope: {
    view: 'Platform.PolicyScope.View',
    create: 'Platform.PolicyScope.Create',
    update: 'Platform.PolicyScope.Update',
    delete: 'Platform.PolicyScope.Delete',
  },
} as const
