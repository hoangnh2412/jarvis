import {
  useCallback,
  useEffect,
  useRef,
  useState,
  type FormEvent,
  type ReactNode,
} from 'react'
import { Save } from 'lucide-react'
import {
  Button,
  getErrorMessage,
  handleAction,
  notify,
  type ActionProps,
} from '@platform/core'
import { OrgPageShell, getOrgMessages, type OrgLocale } from '@platform/orgs'
import { btnPrimaryClass, fieldInputClass, labelClass } from './fieldStyles'
import { callGetOrgProfile, callSaveOrgProfile } from './services'
import {
  ORG_PROFILE_LIMITS,
  type OrgProfile,
  type OrgProfileCore,
  type OrgProfileExtensionSlot,
  type SaveOrgProfilePayload,
} from './types'
import {
  emptyOrgProfileCore,
  resolveOrgContent,
  toOrgProfile,
  unwrapOrgBody,
  type OrgSlotContent,
} from './utils'

/* Bộ đếm request chỉ đọc trong callback async (reload), không trong render. */
/* eslint-disable react-hooks/refs */

type CoreTextField = Exclude<keyof OrgProfileCore, 'useIdentityCard' | 'legalRepGender'>
type ExtensionValues = Record<string, Record<string, unknown>>

/** Giá trị khởi tạo khối mở rộng: chỉ lấy key/field đã khai, thiếu thì rỗng (checkbox = false). */
function extensionInitial(
  slots: readonly OrgProfileExtensionSlot[],
  loaded: OrgProfile['extensions'],
): ExtensionValues {
  const values: ExtensionValues = {}
  for (const slot of slots) {
    const current = loaded[slot.key] ?? {}
    const record: Record<string, unknown> = {}
    for (const field of slot.fields) {
      record[field.name] = current[field.name] ?? (field.type === 'checkbox' ? false : '')
    }
    values[slot.key] = record
  }
  return values
}

export type OrgProfilePageContentContext = {
  /** Hồ sơ đã nạp (mã, tên org chỉ đọc); `null` khi đang tải hoặc tải lỗi */
  profile: OrgProfile | null
  /** Giá trị lõi đang sửa */
  core: OrgProfileCore
  /** Giá trị khối mở rộng đang sửa — theo `extensions[key]` */
  extensionValues: ExtensionValues
  loading: boolean
  saving: boolean
  readOnly: boolean
  setCoreField: <K extends keyof OrgProfileCore>(name: K, value: OrgProfileCore[K]) => void
  setExtensionField: (slotKey: string, name: string, value: unknown) => void
  reload: () => Promise<void>
  /** Lưu qua `PUT /app/org-profile` (hoặc `callback.save.onSubmit`) */
  save: () => Promise<void>
  DefaultContent: ReactNode
}

export type OrgProfilePageProps = {
  locale?: OrgLocale
  title?: string
  description?: string
  className?: string
  headerActions?: ReactNode
  /** Khối mở rộng của sản phẩm — render sau phần lõi, lưu vào `extensions[key]`. Host giữ tham chiếu ổn định. */
  extensions?: OrgProfileExtensionSlot[]
  /** `true` = chỉ xem: mọi ô disabled, nút Lưu disabled, không gọi PUT. */
  readOnly?: boolean
  /**
   * Action callback kiểu jQuery ajax. `callback.save.onSubmit` thay `PUT /app/org-profile`.
   * Không có thao tác tạo — lần lưu đầu backend tự tạo hồ sơ (ADR realm-scope-lock D5).
   */
  callback?: {
    save?: ActionProps<{ data: SaveOrgProfilePayload }, SaveOrgProfilePayload, OrgProfile>
  }
  content?: OrgSlotContent<OrgProfilePageContentContext>
  withShell?: boolean
}

/** Hằng module-level: default `[]` inline tạo mảng mới mỗi render → `reload` đổi identity → nạp vô hạn. */
const NO_EXTENSIONS: OrgProfileExtensionSlot[] = []

/** Hồ sơ của Org đang làm việc (shell App): xem và sửa phần lõi; mã, tên org chỉ đọc. */
export function OrgProfilePage({
  locale = 'vi',
  title,
  description,
  className,
  headerActions,
  extensions = NO_EXTENSIONS,
  readOnly = false,
  callback,
  content,
  withShell = true,
}: OrgProfilePageProps) {
  const messages = getOrgMessages(locale).profile
  const loadSeq = useRef(0)

  const [profile, setProfile] = useState<OrgProfile | null>(null)
  const [core, setCore] = useState<OrgProfileCore>({ ...emptyOrgProfileCore })
  const [extensionValues, setExtensionValues] = useState<ExtensionValues>({})
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)

  const reload = useCallback(async () => {
    const seq = loadSeq.current + 1
    loadSeq.current = seq
    setLoading(true)
    try {
      const response = await callGetOrgProfile()
      if (seq !== loadSeq.current) return
      const loaded = toOrgProfile(unwrapOrgBody<unknown>(response.data, messages.loadError))
      setProfile(loaded)
      setCore(loaded.core)
      setExtensionValues(extensionInitial(extensions, loaded.extensions))
    } catch (error) {
      if (seq !== loadSeq.current) return
      setProfile(null)
      notify.error(getErrorMessage(error, messages.loadError))
    } finally {
      if (seq === loadSeq.current) setLoading(false)
    }
  }, [messages.loadError, extensions])

  useEffect(() => {
    // setState nằm trong reload — đúng hợp đồng nạp dữ liệu của page.
    // eslint-disable-next-line react-hooks/set-state-in-effect
    void reload()
  }, [reload])

  const setCoreField = <K extends keyof OrgProfileCore>(name: K, value: OrgProfileCore[K]) => {
    setCore((current) => ({ ...current, [name]: value }))
  }

  const setExtensionField = (slotKey: string, name: string, value: unknown) => {
    setExtensionValues((current) => ({
      ...current,
      [slotKey]: { ...(current[slotKey] ?? {}), [name]: value },
    }))
  }

  const save = async () => {
    // Chỉ xem: không gọi PUT dù nút bị bấm qua content slot.
    if (readOnly || !profile || saving) return
    setSaving(true)
    try {
      const outcome = await handleAction({
        // Không có slot: extensions rỗng ⇒ backend không đụng khối mở rộng nào. Có slot: chỉ gửi key đã khai.
        ctx: { data: { core, extensions: extensionValues } },
        callback: callback?.save,
        defaultSubmit: async (payload) => {
          const response = await callSaveOrgProfile(payload)
          return toOrgProfile(unwrapOrgBody<unknown>(response.data, messages.saveError))
        },
        getPayload: ({ data }) => data,
        onSuccess: (_ctx, saved) => {
          setProfile(saved)
          setCore(saved.core)
          setExtensionValues(extensionInitial(extensions, saved.extensions))
        },
      })
      if (outcome.status === 'cancelled') return
      notify.success(messages.saveSuccess)
    } catch (error) {
      notify.error(getErrorMessage(error, messages.saveError))
    } finally {
      setSaving(false)
    }
  }

  const onSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    void save()
  }

  const canSave = !readOnly && Boolean(profile) && !loading && !saving
  const fieldsDisabled = readOnly || !profile

  const textField = (
    name: CoreTextField,
    label: string,
    type: 'text' | 'email' | 'tel' | 'date' = 'text',
  ) => (
    <label className="block">
      <span className={labelClass}>{label}</span>
      <input
        className={fieldInputClass}
        type={type}
        value={core[name]}
        // Trần khớp backend BusinessProfileLimits (98704) — chặn sớm ở UI.
        maxLength={ORG_PROFILE_LIMITS[name]}
        disabled={fieldsDisabled}
        onChange={(event) => setCoreField(name, event.target.value)}
      />
    </label>
  )

  const extensionField = (slot: OrgProfileExtensionSlot, field: OrgProfileExtensionSlot['fields'][number]) => {
    const value = extensionValues[slot.key]?.[field.name]
    if (field.type === 'checkbox') {
      return (
        <label key={field.name} className="flex items-center gap-2 self-end pb-2 text-sm">
          <input
            type="checkbox"
            className="size-4 accent-teal-700"
            checked={Boolean(value)}
            disabled={fieldsDisabled}
            onChange={(event) => setExtensionField(slot.key, field.name, event.target.checked)}
          />
          {field.label}
        </label>
      )
    }
    return (
      <label key={field.name} className="block">
        <span className={labelClass}>{field.label}</span>
        <input
          className={fieldInputClass}
          type={field.type ?? 'text'}
          value={typeof value === 'string' || typeof value === 'number' ? String(value) : ''}
          placeholder={field.placeholder}
          disabled={fieldsDisabled}
          onChange={(event) => setExtensionField(slot.key, field.name, event.target.value)}
        />
      </label>
    )
  }

  const fieldsetClass = 'm-0 rounded-xl border border-slate-200 bg-white p-4 shadow-sm sm:p-5'
  const legendClass = 'px-1 text-sm font-semibold text-slate-900'

  // Có shell thì nút nằm trong <form> của trang; không shell thì không có form bao — nút tự gọi lưu.
  const saveButton = (
    <Button
      type={withShell ? 'submit' : 'button'}
      onClick={withShell ? undefined : () => void save()}
      unstyled
      className={btnPrimaryClass}
      disabled={!canSave}
    >
      <Save className="size-4" />
      {saving ? messages.saving : messages.save}
    </Button>
  )

  const defaultContent = loading ? (
    <p role="status" className="m-0 text-sm text-slate-500">{messages.loading}</p>
  ) : (
    <div className="flex flex-col gap-4">
      <fieldset className={fieldsetClass}>
        <legend className={legendClass}>{messages.general}</legend>
        <div className="grid gap-4 sm:grid-cols-2">
          <label className="block">
            <span className={labelClass}>{messages.orgCode}</span>
            <input
              className={`${fieldInputClass} font-mono`}
              value={profile?.org.code ?? ''}
              readOnly
              disabled
              title={messages.readOnlyHint}
            />
          </label>
          <label className="block">
            <span className={labelClass}>{messages.orgName}</span>
            <input
              className={fieldInputClass}
              value={profile?.org.name ?? ''}
              readOnly
              disabled
              title={messages.readOnlyHint}
            />
          </label>
          <p className="m-0 text-xs text-slate-500 sm:col-span-2">{messages.readOnlyHint}</p>
          {textField('address', messages.address)}
          {textField('province', messages.province)}
          {textField('phone', messages.phone, 'tel')}
          {textField('fax', messages.fax)}
          {textField('email', messages.email, 'email')}
          {textField('website', messages.website)}
          {textField('logoUrl', messages.logoUrl)}
          {textField('paymentCode', messages.paymentCode)}
        </div>
      </fieldset>

      <fieldset className={fieldsetClass}>
        <legend className={legendClass}>{messages.legalRep}</legend>
        <div className="grid gap-4 sm:grid-cols-2">
          {textField('representative', messages.representative)}
          {textField('representativeTitle', messages.representativeTitle)}
          {textField('legalRepPhone', messages.legalRepPhone, 'tel')}
          {textField('legalRepDob', messages.legalRepDob, 'date')}
          <label className="block">
            <span className={labelClass}>{messages.legalRepGender}</span>
            <select
              className={fieldInputClass}
              value={core.legalRepGender == null ? '' : String(core.legalRepGender)}
              disabled={fieldsDisabled}
              onChange={(event) =>
                setCoreField(
                  'legalRepGender',
                  event.target.value === '' ? null : Number(event.target.value),
                )
              }
            >
              <option value="">—</option>
              <option value="1">{messages.genderMale}</option>
              <option value="0">{messages.genderFemale}</option>
            </select>
          </label>
          {textField('legalRepPassport', messages.legalRepPassport)}
          {textField('identityCard', messages.identityCard)}
          <label className="flex items-center gap-2 self-end pb-2 text-sm">
            <input
              type="checkbox"
              className="size-4 accent-teal-700"
              checked={core.useIdentityCard}
              disabled={fieldsDisabled}
              onChange={(event) => setCoreField('useIdentityCard', event.target.checked)}
            />
            {messages.useIdentityCard}
          </label>
        </div>
      </fieldset>

      <fieldset className={fieldsetClass}>
        <legend className={legendClass}>{messages.bank}</legend>
        <div className="grid gap-4 sm:grid-cols-2">
          {textField('bankAccount', messages.bankAccount)}
          {textField('bankName', messages.bankName)}
        </div>
      </fieldset>

      {extensions.map((slot) => (
        <fieldset key={slot.key} className={fieldsetClass}>
          <legend className={legendClass}>{slot.title}</legend>
          {slot.description ? (
            <p className="mb-3 mt-0 text-sm text-slate-500">{slot.description}</p>
          ) : null}
          <div className="grid gap-4 sm:grid-cols-2">
            {slot.fields.map((field) => extensionField(slot, field))}
          </div>
        </fieldset>
      ))}

      <div className="flex justify-end">{saveButton}</div>
    </div>
  )

  const contentCtx: OrgProfilePageContentContext = {
    profile,
    core,
    extensionValues,
    loading,
    saving,
    readOnly,
    setCoreField,
    setExtensionField,
    reload,
    save,
    DefaultContent: defaultContent,
  }

  const resolved = resolveOrgContent(content, contentCtx, defaultContent)

  if (!withShell) {
    return <>{resolved}</>
  }

  return (
    <OrgPageShell
      title={title ?? messages.title}
      description={description ?? messages.description}
      headerActions={headerActions}
      className={className}
    >
      <form onSubmit={onSubmit} noValidate>
        {resolved}
      </form>
    </OrgPageShell>
  )
}
