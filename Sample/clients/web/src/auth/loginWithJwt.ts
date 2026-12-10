import { fetchOrThrow, type LoginResult } from '@platform/core'

type TokenPayload = {
  accessToken?: string
  refreshToken?: string
  AccessToken?: string
  RefreshToken?: string
}

type TokenBody = TokenPayload & {
  data?: TokenPayload
}

function readTokens(body: TokenBody | null) {
  const payload = body?.data ?? body
  return {
    accessToken: payload?.accessToken || payload?.AccessToken || '',
    refreshToken: payload?.refreshToken || payload?.RefreshToken || '',
  }
}

/**
 * Đăng nhập App: `POST /api/v1/app/account/login`.
 * Tenant gửi qua header `X-Tenant-Id`, org qua `X-Org-Id` (Guid); body chỉ `userName`, `password`
 * (ADR realm-scope-lock D2). Trường form `email` là username.
 */
export async function loginWithJwt(payload: {
  email: string
  password: string
  tenantId: string
  orgId: string
}): Promise<LoginResult> {
  const headers: Record<string, string> = { 'Content-Type': 'application/json' }
  const tenantId = payload.tenantId.trim()
  const orgId = payload.orgId.trim()
  if (tenantId) headers['X-Tenant-Id'] = tenantId
  if (orgId) headers['X-Org-Id'] = orgId

  const response = await fetchOrThrow('/api/v1/app/account/login', {
    method: 'POST',
    headers,
    body: JSON.stringify({
      userName: payload.email.trim(),
      password: payload.password,
    }),
  })

  const body = (await response.json().catch(() => null)) as TokenBody | null

  const tokens = readTokens(body)
  if (!tokens.accessToken || !tokens.refreshToken) {
    throw new Error('Server không trả access token.')
  }

  const username = payload.email.trim()
  return {
    user: {
      id: username,
      email: username.includes('@') ? username : `${username}@local`,
      fullName: username,
    },
    tokens,
  }
}
