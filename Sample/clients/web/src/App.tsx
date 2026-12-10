/**
 * Host SPA — shell App (tenant) vs Platform (master).
 */

import { useState, type ReactNode } from 'react'
import { Navigate, Route, Routes, useParams } from 'react-router-dom'
import {
  ACCOUNT_ROUTES,
  ForgotPasswordPage,
  RegisterPage,
  getErrorMessage,
  notify,
  fetchOrThrow,
} from '@platform/core'
import { DEFAULT_IDENTITY_ROUTES, SystemInstallPage } from '@platform/identity'
import { getAccessToken } from './auth'
import { SampleAppLoginPage, SamplePlatformLoginPage } from './auth/SampleIdentityLoginPage'
import { RequireShellAuth } from './auth/RequireShellAuth'
import {
  CRAFT_PDF_ROUTES,
  CraftPdfEditorPage,
  CraftPdfTemplateListPage,
} from './features/craftPdf'
import { shellPath } from './routing/shellPaths'
import { ShellAdminLayout } from './routing/ShellAdminLayout'
import { AppNavigateBridges, PlatformNavigateBridges } from './routing/ShellNavigateBridges'
import { LegacyRouteRedirects } from './routing/LegacyRouteRedirects'
import { renderAppShellRoutes, renderPlatformShellRoutes } from './routing/sampleShellRoutes'
import { APP_SHELL, PLATFORM_SHELL } from './routing/shellPaths'

async function sendDemoNotification() {
  const token = getAccessToken('app')
  await fetchOrThrow('/api/v1/notify-demo/me', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
    body: JSON.stringify({
      type: 'demo',
      title: 'Thông báo demo',
      body: `Gửi lúc ${new Date().toLocaleTimeString('vi-VN')}`,
      data: { actionUrl: '/app/notifications-demo' },
    }),
  })

}

function NotificationDemoPage() {
  const [sending, setSending] = useState(false)

  const handleSend = async () => {
    setSending(true)
    try {
      await sendDemoNotification()
      notify.success('Đã gửi thông báo demo — xem chuông góc phải.')
    } catch (error) {
      notify.error(getErrorMessage(error, 'Gửi thông báo demo thất bại.'))
    } finally {
      setSending(false)
    }
  }

  return (
    <div className="rounded-xl border border-slate-200 bg-white p-6 shadow-sm">
      <h1 className="m-0 text-xl font-semibold text-slate-900">
        Notification Demo
      </h1>
      <p className="mt-2 text-sm text-slate-600">
        Mở chuông để xem inbox; bấm nút bên dưới để gửi thông báo demo.
      </p>
      <button
        type="button"
        className="mt-4 rounded-lg bg-teal-600 px-4 py-2 text-sm font-semibold text-white hover:bg-teal-700 disabled:opacity-60"
        disabled={sending}
        onClick={() => void handleSend()}
      >
        {sending ? 'Đang gửi…' : 'Gửi thông báo demo'}
      </button>
    </div>
  )
}

function CraftPdfEditorRoute() {
  const { id = '' } = useParams()
  return <CraftPdfEditorPage templateId={id} />
}

function ShellGate({
  shell,
  bridges,
}: {
  shell: 'app' | 'platform'
  bridges: ReactNode
}) {
  return (
    <RequireShellAuth shell={shell}>
      {bridges}
      <ShellAdminLayout shell={shell} />
    </RequireShellAuth>
  )
}

export default function App() {
  return (
    <>
      <LegacyRouteRedirects />
      <Routes>
        <Route
          path={DEFAULT_IDENTITY_ROUTES.appLogin}
          element={<SampleAppLoginPage />}
        />
        <Route
          path={DEFAULT_IDENTITY_ROUTES.platformLogin}
          element={<SamplePlatformLoginPage />}
        />
        <Route
          path={DEFAULT_IDENTITY_ROUTES.systemInstall}
          element={<SystemInstallPage />}
        />
        <Route
          path={ACCOUNT_ROUTES.login}
          element={<Navigate to={DEFAULT_IDENTITY_ROUTES.appLogin} replace />}
        />
        <Route path={ACCOUNT_ROUTES.register} element={<RegisterPage />} />
        <Route
          path={ACCOUNT_ROUTES.forgotPassword}
          element={<ForgotPasswordPage />}
        />

        <Route
          path="/"
          element={<Navigate to={shellPath('app', '/dashboard')} replace />}
        />

        <Route
          path={`${APP_SHELL}/*`}
          element={(
            <ShellGate
              shell="app"
              bridges={<AppNavigateBridges />}
            />
          )}
        >
          {renderAppShellRoutes(<NotificationDemoPage />)}
        </Route>

        <Route
          path={`${PLATFORM_SHELL}/*`}
          element={(
            <ShellGate
              shell="platform"
              bridges={<PlatformNavigateBridges />}
            />
          )}
        >
          {renderPlatformShellRoutes()}
        </Route>

        <Route
          path={shellPath('app', CRAFT_PDF_ROUTES.list)}
          element={(
            <RequireShellAuth shell="app">
              <CraftPdfTemplateListPage />
            </RequireShellAuth>
          )}
        />
        <Route
          path={shellPath('app', CRAFT_PDF_ROUTES.editor)}
          element={(
            <RequireShellAuth shell="app">
              <CraftPdfEditorRoute />
            </RequireShellAuth>
          )}
        />

        <Route path="*" element={<Navigate to={shellPath('app', '/dashboard')} replace />} />
      </Routes>
    </>
  )
}
