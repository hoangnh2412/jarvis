export type SettingGroup = {
  name: string
  displayName: string
  description?: string | null
  order: number
}

export type SettingFormItem = {
  group: string
  key: string
  name: string
  type:
    | 'Text'
    | 'Textarea'
    | 'Combobox'
    | 'Checkbox'
    | 'Switch'
    | 'Password'
    | 'Number'
    | 'Email'
    | 'Radio'
    | 'MultiSelect'
    | 'DateTime'
    | 'Date'
    | 'Image'
    | string
  options?: string | null
  description?: string | null
  defaultValue?: string | null
  isReadOnly: boolean
  isEncrypted: boolean
  value: string
  isPersisted: boolean
  /** Phạm vi kế thừa giá trị: "Platform" | "Tenant" | null (phạm vi hiện tại đã persist). */
  inheritedFrom?: string | null
}

export type SettingConnection = {
  apiBase: string
  tenantId: string
  apiKey: string
  /** Header thêm cho mỗi request; truyền hàm để lấy giá trị mới mỗi lần gọi (vd. Bearer token sau khi làm mới). */
  headers?: Record<string, string> | (() => Record<string, string>)
  /** `false` cho site Platform: cấu hình Platform không thuộc tenant nào (ADR 2026-11-19 D6). Mặc định `true`. */
  requiresTenant?: boolean
  /** Org ID cho phạm vi Org — khi có, API service gửi header `X-Org-Id`. */
  orgId?: string
  /** `true` khi người dùng không có quyền Manage — ẩn nút Lưu, disable control ghi. */
  readOnly?: boolean
  /** `true` khi caller là Admin / TenantAdmin / OrgAdmin — cho phép sửa mục chỉ đọc (SET-BR-007). */
  isAdmin?: boolean
}

export type SettingOption = {
  label: string
  value: string
}

export function parseSettingOptions(raw?: string | null): SettingOption[] {
  if (!raw) return []

  return raw
    .split('|')
    .filter(Boolean)
    .map((entry) => {
      const separator = entry.indexOf(':')
      if (separator < 0) {
        const value = decodeOptionPart(entry)
        return { value, label: value }
      }

      return {
        value: decodeOptionPart(entry.slice(0, separator)),
        label: decodeOptionPart(entry.slice(separator + 1)),
      }
    })
}

function decodeOptionPart(value: string) {
  try {
    return decodeURIComponent(value)
  } catch {
    return value
  }
}
