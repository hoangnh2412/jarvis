import { Navigate } from 'react-router-dom'
import { ACCOUNT_ROUTES } from '@platform/core'
import { DEFAULT_IDENTITY_ROUTES, LoginPage } from '@platform/identity'
import { isAuthenticated } from './accessToken'
import { shellHomePath } from '../routing/ShellAdminLayout'

export type SampleIdentityLoginPageProps = {
  realm: 'app' | 'platform'
}

/**
 * Cổng đăng nhập identity (app tenant/org hoặc platform Master).
 * Chỉ tự về trang chủ khi đã có phiên của chính `realm` này — phiên realm kia không tính.
 */
export function SampleIdentityLoginPage({ realm }: SampleIdentityLoginPageProps) {
  if (isAuthenticated(realm)) {
    return <Navigate to={shellHomePath(realm)} replace />
  }

  return (
    <LoginPage
      realm={realm}
      redirectTo={shellHomePath(realm)}
      appLoginPath={DEFAULT_IDENTITY_ROUTES.appLogin}
      platformLoginPath={DEFAULT_IDENTITY_ROUTES.platformLogin}
      forgotPasswordPath={ACCOUNT_ROUTES.forgotPassword}
    />
  )
}

export function SampleAppLoginPage() {
  return <SampleIdentityLoginPage realm="app" />
}

export function SamplePlatformLoginPage() {
  return <SampleIdentityLoginPage realm="platform" />
}
