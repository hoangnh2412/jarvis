import { useMutation } from '@tanstack/react-query'
import { Eye, EyeOff, Lock, User } from 'lucide-react'
import { type FormEvent, type ReactNode, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { getErrorMessage, notify } from '@platform/core'
import { DEFAULT_IDENTITY_ROUTES } from '../routes'
import { getInstallPolicyErrors, installSystem, type SystemInstallError } from '../services/install'
import type { LoginBranding } from './LoginPage'

const inputClass = (hasError: boolean) =>
  `h-10 w-full rounded-md border bg-white pl-9 pr-3 text-sm text-slate-800 outline-none transition-colors placeholder:text-slate-400 disabled:cursor-not-allowed disabled:bg-slate-50 disabled:text-slate-400 ${
    hasError ? 'border-red-500 focus:border-red-500' : 'border-slate-300 focus:border-teal-600'
  }`

export type SystemInstallPageProps = {
  platformLoginPath?: string
  branding?: LoginBranding
  content?: ReactNode | ((ctx: SystemInstallPageContext) => ReactNode)
}

export type SystemInstallPageContext = {
  userName: string
  displayName: string
  password: string
  confirmPassword: string
  showPassword: boolean
  setShowPassword: (show: boolean) => void
  errors: {
    userName?: string
    displayName?: string
    password?: string
    confirmPassword?: string
    general?: string
    policyErrors?: string[]
  }
  isLoading: boolean
  alreadyInstalled: boolean
  handleSubmit: (e: FormEvent) => void
  setUserName: (v: string) => void
  setDisplayName: (v: string) => void
  setPassword: (v: string) => void
  setConfirmPassword: (v: string) => void
  platformLoginPath: string
}

export function SystemInstallPage({
  platformLoginPath = DEFAULT_IDENTITY_ROUTES.platformLogin,
  branding,
  content,
}: SystemInstallPageProps) {
  const navigate = useNavigate()
  const [userName, setUserName] = useState('')
  const [displayName, setDisplayName] = useState('')
  const [password, setPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [alreadyInstalled, setAlreadyInstalled] = useState(false)
  const [errors, setErrors] = useState<SystemInstallPageContext['errors']>({})

  const installMutation = useMutation({
    mutationFn: installSystem,
    onSuccess: () => {
      notify.success('Cài đặt hệ thống thành công. Đăng nhập bằng tài khoản vừa tạo.')
      navigate(platformLoginPath, { replace: true })
    },
    onError: (err: SystemInstallError) => {
      if (!(err instanceof Error) && err.status === 409) {
        setAlreadyInstalled(true)
      }
      setErrors({
        general: getErrorMessage(err, 'Có lỗi xảy ra khi cài đặt hệ thống.'),
        policyErrors: getInstallPolicyErrors(err),
      })
    },
  })

  const isLoading = installMutation.isPending

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault()
    setAlreadyInstalled(false)
    const nextErrors: SystemInstallPageContext['errors'] = {}
    const trimmedUser = userName.trim()
    if (!trimmedUser) {
      nextErrors.userName = 'Vui lòng nhập tên đăng nhập'
    } else if (trimmedUser.length < 3) {
      nextErrors.userName = 'Tên đăng nhập cần có ít nhất 3 ký tự.'
    }
    if (!password) {
      nextErrors.password = 'Vui lòng nhập mật khẩu'
    } else if (password.length < 8) {
      nextErrors.password = 'Mật khẩu cần ít nhất 8 ký tự.'
    }
    if (!confirmPassword) {
      nextErrors.confirmPassword = 'Vui lòng xác nhận mật khẩu'
    } else if (password !== confirmPassword) {
      nextErrors.confirmPassword = 'Mật khẩu xác nhận không khớp.'
    }
    if (Object.keys(nextErrors).length > 0) {
      setErrors(nextErrors)
      return
    }
    setErrors({})
    installMutation.mutate({
      userName: trimmedUser,
      password,
      displayName: displayName.trim() || undefined,
    })
  }

  if (content) {
    const ctx: SystemInstallPageContext = {
      userName,
      displayName,
      password,
      confirmPassword,
      showPassword,
      setShowPassword,
      errors,
      isLoading,
      alreadyInstalled,
      handleSubmit,
      setUserName,
      setDisplayName,
      setPassword,
      setConfirmPassword,
      platformLoginPath,
    }
    const resolved = typeof content === 'function' ? content(ctx) : content
    return <>{resolved}</>
  }

  const title = branding?.title ?? 'Cài đặt hệ thống'
  const subtitle =
    branding?.subtitle ?? 'Tạo tài khoản quản trị nền tảng (chỉ thực hiện một lần khi triển khai mới).'

  return (
    <div className="h-full min-h-0 overflow-y-auto bg-slate-100 font-sans text-sm text-slate-800">
      <main className="h-screen min-h-0 overflow-hidden">
        <div className="grid h-full min-h-0 grid-cols-[minmax(0,2fr)_minmax(360px,1fr)] overflow-hidden bg-white shadow-lg max-[820px]:grid-cols-1">
          <aside
            className="relative flex min-h-full items-start bg-slate-200 bg-cover bg-center p-12 before:absolute before:inset-0 before:bg-black/20 before:content-[''] max-[820px]:min-h-[210px] max-[820px]:p-8"
            style={
              branding?.backgroundImageUrl
                ? { backgroundImage: `url(${branding.backgroundImageUrl})` }
                : undefined
            }
          >
            <SecureSectionBackgroundFallback label={branding?.backgroundLabel} />
          </aside>

          <section className="flex min-h-0 flex-col justify-center overflow-y-auto px-8 py-10 sm:px-10">
            <div className="mx-auto w-full max-w-md">
              {branding?.logoUrl ? (
                <img
                  src={branding.logoUrl}
                  alt={branding.logoAlt ?? 'Logo'}
                  className="mb-6 h-10 w-auto object-contain"
                />
              ) : null}
              <h1 className="text-2xl font-bold tracking-tight text-slate-900">{title}</h1>
              <p className="mt-2 text-slate-600">{subtitle}</p>

              {errors.general && (
                <div
                  className={`mt-6 rounded-md border px-3 py-2 text-sm ${
                    alreadyInstalled
                      ? 'border-amber-200 bg-amber-50 text-amber-900'
                      : 'border-red-200 bg-red-50 text-red-800'
                  }`}
                  role="alert"
                >
                  <p>{errors.general}</p>
                  {alreadyInstalled && (
                    <p className="mt-2">
                      <Link to={platformLoginPath} className="font-semibold text-teal-700 hover:underline">
                        Đến đăng nhập nền tảng
                      </Link>
                    </p>
                  )}
                </div>
              )}

              <form className="mt-8 flex flex-col gap-4" onSubmit={handleSubmit} noValidate>
                <div className="flex flex-col gap-1.5">
                  <label htmlFor="install-username" className="text-sm font-semibold text-slate-800">
                    Tên đăng nhập
                  </label>
                  <div className="relative flex items-center">
                    <span className="pointer-events-none absolute left-3 text-slate-400">
                      <User className="size-4" aria-hidden="true" />
                    </span>
                    <input
                      id="install-username"
                      type="text"
                      value={userName}
                      onChange={(e) => {
                        setUserName(e.target.value)
                        if (errors.userName) setErrors((prev) => ({ ...prev, userName: undefined }))
                      }}
                      placeholder="Nhập tên đăng nhập"
                      className={inputClass(Boolean(errors.userName))}
                      disabled={isLoading}
                      autoComplete="username"
                    />
                  </div>
                  {errors.userName && <p className="text-sm text-red-600">{errors.userName}</p>}
                </div>

                <div className="flex flex-col gap-1.5">
                  <label htmlFor="install-display-name" className="text-sm font-semibold text-slate-800">
                    Họ tên hiển thị <span className="font-normal text-slate-500">(tùy chọn)</span>
                  </label>
                  <input
                    id="install-display-name"
                    type="text"
                    value={displayName}
                    onChange={(e) => {
                      setDisplayName(e.target.value)
                      if (errors.displayName) setErrors((prev) => ({ ...prev, displayName: undefined }))
                    }}
                    placeholder="Nhập họ tên"
                    className="h-10 w-full rounded-md border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none transition-colors placeholder:text-slate-400 focus:border-teal-600 disabled:cursor-not-allowed disabled:bg-slate-50"
                    disabled={isLoading}
                    autoComplete="name"
                  />
                </div>

                <div className="flex flex-col gap-1.5">
                  <label htmlFor="install-password" className="text-sm font-semibold text-slate-800">
                    Mật khẩu
                  </label>
                  <div className="relative flex items-center">
                    <span className="pointer-events-none absolute left-3 text-slate-400">
                      <Lock className="size-4" aria-hidden="true" />
                    </span>
                    <input
                      id="install-password"
                      type={showPassword ? 'text' : 'password'}
                      value={password}
                      onChange={(e) => {
                        setPassword(e.target.value)
                        if (errors.password) setErrors((prev) => ({ ...prev, password: undefined, policyErrors: undefined }))
                      }}
                      placeholder="Nhập mật khẩu"
                      className={`${inputClass(Boolean(errors.password || errors.policyErrors?.length))} pr-10`}
                      disabled={isLoading}
                      autoComplete="new-password"
                    />
                    <button
                      type="button"
                      onClick={() => setShowPassword((prev) => !prev)}
                      className="absolute right-3 text-slate-400 transition-colors hover:text-slate-700 focus:outline-none"
                      aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                    >
                      {showPassword ? (
                        <EyeOff className="size-4" aria-hidden="true" />
                      ) : (
                        <Eye className="size-4" aria-hidden="true" />
                      )}
                    </button>
                  </div>
                  {errors.password && <p className="text-sm text-red-600">{errors.password}</p>}
                  {errors.policyErrors?.length ? (
                    <ul className="list-inside list-disc text-sm text-red-600">
                      {errors.policyErrors.map((line) => (
                        <li key={line}>{line}</li>
                      ))}
                    </ul>
                  ) : null}
                </div>

                <div className="flex flex-col gap-1.5">
                  <label htmlFor="install-confirm-password" className="text-sm font-semibold text-slate-800">
                    Xác nhận mật khẩu
                  </label>
                  <input
                    id="install-confirm-password"
                    type={showPassword ? 'text' : 'password'}
                    value={confirmPassword}
                    onChange={(e) => {
                      setConfirmPassword(e.target.value)
                      if (errors.confirmPassword) {
                        setErrors((prev) => ({ ...prev, confirmPassword: undefined }))
                      }
                    }}
                    placeholder="Nhập lại mật khẩu"
                    className="h-10 w-full rounded-md border border-slate-300 bg-white px-3 text-sm text-slate-800 outline-none transition-colors placeholder:text-slate-400 focus:border-teal-600 disabled:cursor-not-allowed disabled:bg-slate-50"
                    disabled={isLoading}
                    autoComplete="new-password"
                  />
                  {errors.confirmPassword && (
                    <p className="text-sm text-red-600">{errors.confirmPassword}</p>
                  )}
                </div>

                <button
                  type="submit"
                  disabled={isLoading}
                  className="mt-2 flex h-11 w-full items-center justify-center gap-2 rounded-lg bg-teal-700 text-base font-semibold text-white shadow-sm transition-all hover:bg-teal-800 focus:outline-none focus-visible:ring-2 focus-visible:ring-teal-600 focus-visible:ring-offset-2 disabled:cursor-not-allowed disabled:opacity-85"
                >
                  {isLoading ? (branding?.loadingIndicator ?? 'Đang cài đặt…') : 'Cài đặt hệ thống'}
                </button>
              </form>

              <p className="mt-6 text-center text-sm text-slate-500">
                Đã cài đặt xong?{' '}
                <Link to={platformLoginPath} className="text-teal-700 hover:underline">
                  Đăng nhập nền tảng
                </Link>
              </p>
            </div>
          </section>
        </div>
      </main>
    </div>
  )
}

function SecureSectionBackgroundFallback({ label }: { label?: string }) {
  if (label) {
    return (
      <p className="relative z-10 max-w-lg text-lg font-medium text-white drop-shadow-sm">{label}</p>
    )
  }
  return (
    <div className="relative z-10 max-w-lg space-y-2 text-white drop-shadow-sm">
      <p className="text-lg font-semibold">Khởi tạo nền tảng</p>
      <p className="text-sm text-white/90">
        Bước này tạo user quản trị đầu tiên trên Master DB và chỉ chạy khi hệ thống chưa có người dùng.
      </p>
    </div>
  )
}

export default SystemInstallPage
