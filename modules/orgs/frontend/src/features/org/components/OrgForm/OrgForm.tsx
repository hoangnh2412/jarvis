import type { ReactNode } from 'react'
import { Controller, type Control, type FieldErrors, type UseFormRegister } from 'react-hook-form'
import { InputText, PasswordInput } from '@platform/core'
import type { OrgTenantOption } from '../../services/tenantCatalog'
import type { Org } from '../../types'
import type { OrgFormData } from '../../validation'
import { fieldInputClass, fieldInputInvalidClass } from '../fieldStyles'

export type OrgFormAdminLabels = {
  title: string
  hint: string
  username: string
  displayName: string
  email: string
  emailHint: string
  password: string
}

export type OrgFormProps = {
  register: UseFormRegister<OrgFormData>
  control: Control<OrgFormData>
  errors: FieldErrors<OrgFormData>
  codeLabel: string
  nameLabel: string
  /** Mã Org không đổi sau khi tạo (backend 98309 `CodeImmutable`) — `true` khi `formMode === 'edit'`. */
  codeReadOnly?: boolean
  codePlaceholder?: string
  namePlaceholder?: string
  tenantLabel?: string
  tenantPlaceholder?: string
  tenants?: OrgTenantOption[]
  tenantReadOnly?: boolean
  /** Org cha cùng tenant — chỉ lúc tạo (DEC-ARC-009). Không truyền thì ẩn ô chọn. */
  parentLabel?: string
  parentNoneLabel?: string
  parentHint?: string
  parents?: Pick<Org, 'id' | 'code' | 'name'>[]
  parentReadOnly?: boolean
  /** Khối tài khoản quản trị ban đầu (`ORG_ADMIN`) — chỉ lúc tạo; `PUT` không nhận. */
  admin?: OrgFormAdminLabels
}

function Field({
  label,
  error,
  hint,
  children,
}: {
  label: string
  error?: string
  hint?: string
  children: ReactNode
}) {
  return (
    <label className="flex flex-col gap-1.5">
      <span className="text-sm font-medium text-slate-700">{label}</span>
      {children}
      {error ? <span className="text-xs text-red-600">{error}</span> : null}
      {!error && hint ? <span className="text-xs text-slate-500">{hint}</span> : null}
    </label>
  )
}

export function OrgForm({
  register,
  control,
  errors,
  codeLabel,
  nameLabel,
  codeReadOnly,
  codePlaceholder,
  namePlaceholder,
  tenantLabel,
  tenantPlaceholder,
  tenants,
  tenantReadOnly,
  parentLabel,
  parentNoneLabel,
  parentHint,
  parents,
  parentReadOnly,
  admin,
}: OrgFormProps) {
  const showTenant = Boolean(tenantLabel && tenants && tenants.length > 0)
  const showParent = Boolean(parentLabel && parents)

  return (
    <div className="flex flex-col gap-4">
      {showTenant ? (
        <Field label={tenantLabel!} error={errors.tenantId?.message}>
          <select
            {...register('tenantId')}
            disabled={tenantReadOnly}
            className={errors.tenantId ? fieldInputInvalidClass : fieldInputClass}
          >
            <option value="">{tenantPlaceholder ?? '—'}</option>
            {tenants!.map((tenant) => (
              <option key={tenant.id} value={tenant.id}>
                {tenant.code} — {tenant.name}
              </option>
            ))}
          </select>
        </Field>
      ) : null}
      {showParent ? (
        <Field label={parentLabel!} error={errors.parentId?.message} hint={parentReadOnly ? undefined : parentHint}>
          <select
            {...register('parentId')}
            disabled={parentReadOnly}
            className={errors.parentId ? fieldInputInvalidClass : fieldInputClass}
          >
            <option value="">{parentNoneLabel ?? '—'}</option>
            {parents!.map((org) => (
              <option key={org.id} value={org.id}>
                {org.code} — {org.name}
              </option>
            ))}
          </select>
        </Field>
      ) : null}
      <Field label={codeLabel} error={errors.code?.message}>
        <InputText
          {...register('code')}
          id="org-code"
          unstyled
          autoComplete="off"
          disabled={codeReadOnly}
          className={errors.code ? fieldInputInvalidClass : fieldInputClass}
          placeholder={codePlaceholder}
        />
      </Field>
      <Field label={nameLabel} error={errors.name?.message}>
        <InputText
          {...register('name')}
          id="org-name"
          unstyled
          className={errors.name ? fieldInputInvalidClass : fieldInputClass}
          placeholder={namePlaceholder}
        />
      </Field>

      {admin ? (
        <fieldset className="flex flex-col gap-4 rounded-xl border border-slate-200 p-4">
          <legend className="px-1 text-sm font-semibold text-slate-900">{admin.title}</legend>
          <p className="m-0 text-xs text-slate-500">{admin.hint}</p>
          <Field label={admin.username} error={errors.initialAdmin?.username?.message}>
            <InputText
              {...register('initialAdmin.username')}
              id="org-admin-username"
              unstyled
              autoComplete="off"
              className={errors.initialAdmin?.username ? fieldInputInvalidClass : fieldInputClass}
            />
          </Field>
          <Field label={admin.displayName} error={errors.initialAdmin?.displayName?.message}>
            <InputText
              {...register('initialAdmin.displayName', {
                setValueAs: (value: string) => (value?.trim() ? value.trim() : null),
              })}
              unstyled
              className={errors.initialAdmin?.displayName ? fieldInputInvalidClass : fieldInputClass}
            />
          </Field>
          <Field label={admin.email} error={errors.initialAdmin?.email?.message} hint={admin.emailHint}>
            <InputText
              {...register('initialAdmin.email')}
              unstyled
              type="email"
              autoComplete="off"
              className={errors.initialAdmin?.email ? fieldInputInvalidClass : fieldInputClass}
            />
          </Field>
          <Field label={admin.password} error={errors.initialAdmin?.password?.message}>
            <Controller
              name="initialAdmin.password"
              control={control}
              render={({ field }) => (
                <PasswordInput
                  id="org-admin-password"
                  name={field.name}
                  autoComplete="new-password"
                  invalid={Boolean(errors.initialAdmin?.password)}
                  value={field.value ?? ''}
                  onBlur={field.onBlur}
                  onValueChange={(event) => field.onChange(event.value ?? '')}
                />
              )}
            />
          </Field>
        </fieldset>
      ) : null}
    </div>
  )
}
