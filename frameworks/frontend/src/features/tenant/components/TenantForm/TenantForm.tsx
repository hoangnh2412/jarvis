import type { Control, FieldErrors, UseFormRegister } from 'react-hook-form'
import { Controller } from 'react-hook-form'
import { InputText } from 'primereact/inputtext'
import { Label } from 'primereact/label'
import { Message } from 'primereact/message'
import PasswordInput from '../../../../common/PasswordInput'
import { KitFileUpload } from '../../../../common/KitFileUpload'
import { fieldInputClass, fieldInputInvalidClass } from '../fieldStyles'
import { getTenantMessages, type TenantLocale } from '../../localization'
import type { Tenant } from '../../types'
import type { TenantFormData } from '../../validation'

/** Tenant cha chọn được — chỉ cần id, mã, tên. */
export type TenantParentOption = Pick<Tenant, 'id' | 'code' | 'name'>

export type TenantFormProps = {
  register: UseFormRegister<TenantFormData>
  control: Control<TenantFormData>
  errors: FieldErrors<TenantFormData>
  /** Hiển thị khối upload tài liệu (UI — chưa gửi API tenant) */
  showAttachments?: boolean
  /** Ô tenant cha chỉ đọc — dùng khi sửa: `PUT /platform/tenants/{id}` không đổi cha. */
  parentReadOnly?: boolean
  /** Danh sách tenant chọn làm cha (`GET /platform/tenants`). Rỗng = chỉ có "không có". */
  parents?: readonly TenantParentOption[]
  /** Tài khoản admin khởi tạo — chỉ lúc tạo. `PUT` không nhận field này. */
  showInitialAdmin?: boolean
  locale?: TenantLocale
}

function FieldError({ message }: { message?: string }) {
  if (!message) return null
  return (
    <Message.Root severity="error" className="mt-1.5 border-0 bg-transparent p-0">
      <Message.Content>
        <Message.Text className="text-sm text-red-600">{message}</Message.Text>
      </Message.Content>
    </Message.Root>
  )
}

export function TenantForm({
  register,
  control,
  errors,
  showAttachments = true,
  parentReadOnly = false,
  parents = [],
  showInitialAdmin = false,
  locale = 'vi',
}: TenantFormProps) {
  const messages = getTenantMessages(locale).form
  return (
    <div className="flex flex-col gap-4">
      <div>
        <Label
          htmlFor="tenant-code"
          className="mb-1.5 block text-sm font-medium text-slate-700"
        >
          Mã tenant <span className="text-red-500">*</span>
        </Label>
        <InputText
          id="tenant-code"
          placeholder="vd. acme"
          unstyled
          className={errors.code ? fieldInputInvalidClass : fieldInputClass}
          {...register('code')}
        />
        {errors.code?.message && (
          <Message.Root severity="error" className="mt-1.5 border-0 bg-transparent p-0">
            <Message.Content>
              <Message.Text className="text-sm text-red-600">
                {errors.code.message}
              </Message.Text>
            </Message.Content>
          </Message.Root>
        )}
      </div>

      <div>
        <Label
          htmlFor="tenant-name"
          className="mb-1.5 block text-sm font-medium text-slate-700"
        >
          Tên tenant <span className="text-red-500">*</span>
        </Label>
        <InputText
          id="tenant-name"
          placeholder="vd. Acme Corporation"
          unstyled
          className={errors.name ? fieldInputInvalidClass : fieldInputClass}
          {...register('name')}
        />
        {errors.name?.message && (
          <Message.Root severity="error" className="mt-1.5 border-0 bg-transparent p-0">
            <Message.Content>
              <Message.Text className="text-sm text-red-600">
                {errors.name.message}
              </Message.Text>
            </Message.Content>
          </Message.Root>
        )}
      </div>

      <div>
        <Label
          htmlFor="tenant-parent"
          className="mb-1.5 block text-sm font-medium text-slate-700"
        >
          {messages.parent}
        </Label>
        {/* Controller thay register: <select> cần value '' khi parentId null; body POST vẫn uuid | null. */}
        <Controller
          name="parentId"
          control={control}
          render={({ field }) => {
            const value = field.value ?? ''
            // Khi sửa, cha có thể không nằm trong danh sách đã nạp — vẫn hiện id để không mất thông tin.
            const missing = value !== '' && !parents.some((parent) => parent.id === value)
            return (
              <select
                id="tenant-parent"
                name={field.name}
                value={value}
                disabled={parentReadOnly}
                aria-readonly={parentReadOnly || undefined}
                className={errors.parentId ? fieldInputInvalidClass : fieldInputClass}
                onBlur={field.onBlur}
                onChange={(event) => field.onChange(event.target.value || null)}
              >
                <option value="">{messages.parentNone}</option>
                {missing ? <option value={value}>{value}</option> : null}
                {parents.map((parent) => (
                  <option key={parent.id} value={parent.id}>
                    {parent.code} — {parent.name}
                  </option>
                ))}
              </select>
            )
          }}
        />
        {parentReadOnly ? (
          <p className="mt-1.5 text-xs text-slate-500">{messages.parentHint}</p>
        ) : null}
        {errors.parentId?.message && (
          <Message.Root severity="error" className="mt-1.5 border-0 bg-transparent p-0">
            <Message.Content>
              <Message.Text className="text-sm text-red-600">
                {errors.parentId.message}
              </Message.Text>
            </Message.Content>
          </Message.Root>
        )}
      </div>

      {showInitialAdmin ? (
        <fieldset className="flex flex-col gap-4 rounded-xl border border-slate-200 p-4">
          <legend className="px-1 text-sm font-semibold text-slate-900">
            Tài khoản quản trị ban đầu
          </legend>

          <div>
            <Label
              htmlFor="tenant-admin-username"
              className="mb-1.5 block text-sm font-medium text-slate-700"
            >
              Tên đăng nhập <span className="text-red-500">*</span>
            </Label>
            <InputText
              id="tenant-admin-username"
              autoComplete="username"
              placeholder="vd. acme.admin"
              unstyled
              className={
                errors.initialAdmin?.username ? fieldInputInvalidClass : fieldInputClass
              }
              {...register('initialAdmin.username')}
            />
            <FieldError message={errors.initialAdmin?.username?.message} />
          </div>

          <div>
            <Label
              htmlFor="tenant-admin-display-name"
              className="mb-1.5 block text-sm font-medium text-slate-700"
            >
              Họ tên
            </Label>
            <InputText
              id="tenant-admin-display-name"
              placeholder="Để trống nếu không có"
              unstyled
              className={
                errors.initialAdmin?.displayName
                  ? fieldInputInvalidClass
                  : fieldInputClass
              }
              {...register('initialAdmin.displayName', {
                setValueAs: (value: string) => (value?.trim() ? value.trim() : null),
              })}
            />
            <FieldError message={errors.initialAdmin?.displayName?.message} />
          </div>

          <div>
            <Label
              htmlFor="tenant-admin-email"
              className="mb-1.5 block text-sm font-medium text-slate-700"
            >
              Email
            </Label>
            <InputText
              id="tenant-admin-email"
              type="email"
              autoComplete="email"
              placeholder="Trống thì hệ thống gán {username}@catalog.local"
              unstyled
              className={
                errors.initialAdmin?.email ? fieldInputInvalidClass : fieldInputClass
              }
              {...register('initialAdmin.email')}
            />
            <FieldError message={errors.initialAdmin?.email?.message} />
          </div>

          <div>
            <Label
              htmlFor="tenant-admin-password"
              className="mb-1.5 block text-sm font-medium text-slate-700"
            >
              Mật khẩu <span className="text-red-500">*</span>
            </Label>
            <Controller
              name="initialAdmin.password"
              control={control}
              render={({ field }) => (
                <PasswordInput
                  id="tenant-admin-password"
                  name={field.name}
                  autoComplete="new-password"
                  invalid={Boolean(errors.initialAdmin?.password)}
                  value={field.value ?? ''}
                  onBlur={field.onBlur}
                  onValueChange={(event) => field.onChange(event.value ?? '')}
                />
              )}
            />
            <FieldError message={errors.initialAdmin?.password?.message} />
          </div>
        </fieldset>
      ) : null}

      {showAttachments ? (
        <KitFileUpload
          id="tenant-attachments"
          label="Tài liệu đính kèm"
          accept="image/*"
          multiple
          fileLimit={5}
          maxFileSize={10 * 1024 * 1024}
          customUpload
          showUploadButton={false}
          uploadHandler={() => {
            /* UI demo — nối API tenant sau */
          }}
        />
      ) : null}
    </div>
  )
}
