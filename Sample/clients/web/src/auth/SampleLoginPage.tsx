import { useCallback, useState } from 'react'
import { Navigate } from 'react-router-dom'
import { LoginPage } from '@platform/core'
import { isAuthenticated, setAccessToken, setRefreshToken } from './accessToken'
import { LoginScopeFields } from './LoginScopeFields'
import { loginWithJwt } from './loginWithJwt'
import { setLoginScope } from './loginScope'

export function SampleLoginPage() {
  const [tenantId, setTenantId] = useState('')
  const [orgId, setOrgId] = useState('')
  const [tenantError, setTenantError] = useState<string>()
  const [orgError, setOrgError] = useState<string>()

  const handleTenantChange = useCallback((nextTenantId: string) => {
    setTenantId(nextTenantId)
    setOrgId('')
    setTenantError(undefined)
    setOrgError(undefined)
  }, [])

  const handleOrgChange = useCallback((nextOrgId: string) => {
    setOrgId(nextOrgId)
    setOrgError(undefined)
  }, [])

  if (isAuthenticated('app')) {
    return <Navigate to="/" replace />
  }

  return (
    <LoginPage
      content={({ DefaultContent }) => (
        <>
          <LoginScopeFields
            tenantId={tenantId}
            orgId={orgId}
            tenantError={tenantError}
            orgError={orgError}
            onTenantChange={handleTenantChange}
            onOrgChange={handleOrgChange}
          />
          {DefaultContent}
        </>
      )}
      callback={{
        onSubmit: async (payload) => {
          const nextTenantError = tenantId ? undefined : 'Vui lòng chọn tenant'
          const nextOrgError = orgId ? undefined : 'Vui lòng chọn tổ chức'
          setTenantError(nextTenantError)
          setOrgError(nextOrgError)
          if (nextTenantError) throw new Error(nextTenantError)
          if (nextOrgError) throw new Error(nextOrgError)

          setLoginScope({ tenantId, orgId })
          const result = await loginWithJwt({
            email: payload.email,
            password: payload.password,
            tenantId,
            orgId,
          })
          const token = result.tokens?.accessToken
          const refreshToken = result.tokens?.refreshToken
          if (!token || !refreshToken) {
            throw new Error('Server không trả access token.')
          }
          setAccessToken(token, 'app')
          setRefreshToken(refreshToken, 'app')
          return result
        },
      }}
    />
  )
}
