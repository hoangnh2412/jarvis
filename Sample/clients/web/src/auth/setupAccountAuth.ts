import type { AxiosError, InternalAxiosRequestConfig } from 'axios'
import { accountHttp, configurePlatformHttp, platformHttp, toHttpError } from '@platform/core'
import { clearAccessToken, getAccessToken, isAccessTokenExpired } from './accessToken'
import { isPublicLoginPath } from './loginPaths'
import { currentAccessRealm } from './realm'
import { loginPathForShell } from '../routing/shellPaths'
import { refreshAccessToken } from './refreshAccessToken'

let configured = false

type RetriableConfig = InternalAxiosRequestConfig & { __retried?: boolean }

/** Hết phiên: xoá token của realm đang mở (realm kia giữ nguyên) rồi về trang đăng nhập của chính realm đó. */
function redirectToLogin() {
  const realm = currentAccessRealm()
  clearAccessToken(realm)
  if (!isPublicLoginPath(window.location.pathname)) {
    window.location.assign(loginPathForShell(realm))
  }
}

/** Chỉ realm App có refresh token; Platform hết hạn thì đăng nhập lại. */
function refreshForCurrentRealm(): Promise<string | null> {
  return currentAccessRealm() === 'app' ? refreshAccessToken() : Promise.resolve(null)
}

/** Gắn Bearer JWT của realm theo URL hiện tại và đổi token App khi access token hết hạn. */
export function setupSampleAccountAuth() {
  if (configured) return
  configured = true

  configurePlatformHttp({
    tryRefresh: refreshForCurrentRealm,
    onUnauthorized: redirectToLogin,
  })

  for (const instance of [platformHttp, accountHttp]) {
    instance.interceptors.request.use(async (config) => {
      const realm = currentAccessRealm()
      let token = getAccessToken(realm)
      if (token && realm === 'app' && isAccessTokenExpired(token)) {
        token = await refreshAccessToken()
      }
      if (token) {
        config.headers.Authorization = `Bearer ${token}`
      }
      return config
    })

    instance.interceptors.response.use(
      (response) => response,
      async (error: AxiosError) => {
        const config = error.config as RetriableConfig | undefined
        const url = String(config?.url ?? '')
        const isAuthCall = url.includes('account/login') || url.includes('account/refresh')
        if (error.response?.status !== 401 || !config || config.__retried || isAuthCall) {
          return Promise.reject(error)
        }

        config.__retried = true
        const nextToken = await refreshForCurrentRealm()
        if (!nextToken) {
          redirectToLogin()
          return Promise.reject(await toHttpError(error))
        }

        config.headers.Authorization = `Bearer ${nextToken}`
        return instance.request(config)
      },
    )
  }
}
