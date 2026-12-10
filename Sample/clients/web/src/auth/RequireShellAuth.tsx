import type { ReactNode } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { isAuthenticated } from './accessToken'
import { loginPathForShell, type ShellId } from '../routing/shellPaths'

type RequireShellAuthProps = {
  shell: ShellId
  children: ReactNode
}

/** Chỉ xét phiên của realm `shell`. Chưa có thì về trang đăng nhập của chính shell đó, không sang realm khác. */
export function RequireShellAuth({ shell, children }: RequireShellAuthProps) {
  const location = useLocation()

  if (!isAuthenticated(shell)) {
    return (
      <Navigate
        to={loginPathForShell(shell)}
        replace
        state={{ from: location.pathname }}
      />
    )
  }

  return children
}
