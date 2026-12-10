import { useEffect, useRef, useState, type FormEventHandler, type ReactNode } from 'react'
import type {
  Control,
  FieldErrors,
  UseFormHandleSubmit,
  UseFormRegister,
} from 'react-hook-form'
import { notify } from '../../../../common/Toaster'
import { getErrorMessage } from '../../../../lib/getErrorMessage'
import { handleAction, type ActionProps } from '../../../../lib/handleAction'
import { TenantForm, type TenantParentOption } from '../../components/TenantForm'
import { TenantPageShell } from '../../components/TenantPageShell'
import { useTenantForm } from '../../hooks'
import { getTenantMessages, type TenantLocale } from '../../localization'
import { getTenantListPath, navigateTenant } from '../../routes'
import {
  callCreateTenant,
  callGetTenant,
  callGetTenantList,
  callUpdateTenant,
} from '../../services'
import { Card } from 'primereact/card'
import {
  resolveTenantContent,
  type TenantSlotContent,
} from '../../utils'
import { unwrapTenant, unwrapTenantListResult } from '../../utils/apiData'
import {
  tenantFormDefaultValues,
  type TenantFormData,
} from '../../validation'

export type TenantFormPageContentContext = {
  mode: 'create' | 'edit'
  tenantId?: string
  register: UseFormRegister<TenantFormData>
  control: Control<TenantFormData>
  errors: FieldErrors<TenantFormData>
  isSubmitting: boolean
  handleSubmit: UseFormHandleSubmit<TenantFormData>
  /** Handler gắn vào <form onSubmit> — đã validate + toast */
  submit: FormEventHandler<HTMLFormElement>
  onCancel?: () => void
  DefaultContent: ReactNode
}

export type TenantFormPageProps = {
  mode?: 'create' | 'edit'
  /** Bắt buộc khi `mode="edit"` và dùng API mặc định */
  tenantId?: string
  /**
   * Giá trị form do host nạp sẵn. Khi `mode="edit"` mà không truyền, page tự nạp qua `callGetTenant(tenantId)`.
   * Host giữ tham chiếu ổn định.
   */
  defaultValues?: Partial<TenantFormData>
  onCancel?: () => void
  /**
   * `false` = không navigate về list khi cancel / sau save (nếu không truyền onCancel).
   * @default true
   */
  useRoutes?: boolean
  title?: string
  description?: string
  submitLabel?: string
  cancelLabel?: string
  locale?: TenantLocale
  className?: string
  /** Hiển thị khối upload tài liệu trên form tenant */
  showAttachments?: boolean
  /** Action callback kiểu jQuery ajax. `callback.onSubmit` thay create/update API. */
  callback?: ActionProps<
    { data: TenantFormData; mode: 'create' | 'edit' },
    TenantFormData
  >
  content?: TenantSlotContent<TenantFormPageContentContext>
  withShell?: boolean
}

export function TenantFormPage({
  mode = 'create',
  tenantId,
  defaultValues,
  onCancel,
  useRoutes = true,
  title,
  description,
  submitLabel,
  cancelLabel,
  locale = 'vi',
  className,
  showAttachments = true,
  callback,
  content,
  withShell = true,
}: TenantFormPageProps) {
  const messages = getTenantMessages(locale).form
  const isEdit = mode === 'edit'
  const loadSeq = useRef(0)
  const parentsSeq = useRef(0)
  const [parents, setParents] = useState<TenantParentOption[]>([])

  const {
    register,
    control,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useTenantForm({ defaultValues, mode })

  useEffect(() => {
    reset({
      ...tenantFormDefaultValues,
      ...defaultValues,
    })
  }, [defaultValues, reset])

  // Sửa mà host không nạp sẵn: tự nạp bản ghi hiện tại. Bộ đếm chặn response cũ khi tenantId đổi nhanh.
  useEffect(() => {
    if (!isEdit || !tenantId || defaultValues) return
    const seq = loadSeq.current + 1
    loadSeq.current = seq
    void (async () => {
      try {
        const tenant = unwrapTenant(await callGetTenant(tenantId))
        if (seq !== loadSeq.current) return
        reset({
          ...tenantFormDefaultValues,
          code: tenant.code,
          name: tenant.name,
          parentId: tenant.parentId ?? null,
        })
      } catch (error) {
        if (seq !== loadSeq.current) return
        notify.error(getErrorMessage(error, messages.loadError))
      }
    })()
  }, [isEdit, tenantId, defaultValues, reset, messages.loadError])

  // Tạo mới: nạp danh sách tenant để chọn cha. Sửa không đổi cha nên không nạp. Bộ đếm chặn response cũ.
  useEffect(() => {
    if (isEdit) return
    const seq = parentsSeq.current + 1
    parentsSeq.current = seq
    void (async () => {
      try {
        const result = unwrapTenantListResult(await callGetTenantList())
        if (seq !== parentsSeq.current) return
        setParents(
          result.items.map(({ id, code, name }) => ({ id, code, name })),
        )
      } catch (error) {
        if (seq !== parentsSeq.current) return
        notify.error(getErrorMessage(error, messages.parentLoadError))
      }
    })()
  }, [isEdit, messages.parentLoadError])

  const defaultSubmit = async (data: TenantFormData) => {
    if (isEdit) {
      if (!tenantId) {
        throw new Error('Thiếu tenantId khi cập nhật tenant')
      }
      // PUT /platform/tenants/{id} không đổi tenant cha — không gửi parentId.
      await callUpdateTenant(tenantId, {
        code: data.code,
        name: data.name,
      })
    } else {
      const displayName = data.initialAdmin.displayName?.trim()
      await callCreateTenant({
        code: data.code,
        name: data.name,
        parentId: data.parentId ?? null,
        initialAdmin: {
          username: data.initialAdmin.username.trim(),
          email: data.initialAdmin.email.trim(),
          password: data.initialAdmin.password.trim(),
          displayName: displayName ? displayName : null,
        },
      })
    }
  }

  const submit = handleSubmit(async (data) => {
    try {
      const outcome = await handleAction({
        ctx: { data, mode },
        callback,
        defaultSubmit,
        getPayload: ({ data: payload }) => payload,
        onSuccess: async () => {
          if (useRoutes) navigateTenant(getTenantListPath())
        },
      })
      if (outcome.status === 'cancelled') return
      notify.success(isEdit ? messages.updateSuccess : messages.saveSuccess)
    } catch (error) {
      notify.error(getErrorMessage(error, messages.saveError))
    }
  })

  const handleCancel =
    onCancel ??
    (useRoutes ? () => navigateTenant(getTenantListPath()) : undefined)

  const defaultFields = (
    <Card.Root className="mx-auto w-full max-w-8xl overflow-hidden rounded-xl border border-line bg-white shadow-sm">
      <Card.Body className="p-5 sm:p-6">
        <TenantForm
          register={register}
          control={control}
          errors={errors}
          showAttachments={showAttachments}
          parentReadOnly={isEdit}
          parents={parents}
          showInitialAdmin={!isEdit}
          locale={locale}
        />
      </Card.Body>
    </Card.Root>
  )

  const contentCtx: TenantFormPageContentContext = {
    mode,
    tenantId,
    register,
    control,
    errors,
    isSubmitting,
    handleSubmit,
    submit,
    onCancel: handleCancel,
    DefaultContent: defaultFields,
  }

  const resolved = resolveTenantContent(content, contentCtx, defaultFields)

  if (!withShell) {
    return <>{resolved}</>
  }

  return (
    <TenantPageShell
      asForm
      title={title ?? (isEdit ? messages.editTitle : messages.createTitle)}
      description={
        description ??
        (isEdit ? messages.editDescription : messages.createDescription)
      }
      submitLabel={
        submitLabel ?? (isEdit ? messages.editSubmit : messages.createSubmit)
      }
      cancelLabel={cancelLabel}
      submittingLabel={messages.submitting}
      isSubmitting={isSubmitting}
      onSubmit={submit}
      onCancel={handleCancel}
      className={className}
    >
      {resolved}
    </TenantPageShell>
  )
}
