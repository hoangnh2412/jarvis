/**
 * `SettingPage` của `@platform/setting` gọi `fetch()` thuần (không qua axios/platformHttp), nên
 * không chặn được bằng axios-mock-adapter. Bọc `window.fetch`: khớp tiền tố `apiBase` đã khai ở
 * `configureSettingConnection` (`src/app/http.ts`) thì trả mock, còn lại giao cho fetch gốc.
 */

const API_BASE = '/v1/app/settings'

type SettingGroup = {
  name: string
  displayName: string
  description?: string | null
  order: number
}

type SettingFormItem = {
  group: string
  key: string
  name: string
  type: string
  options?: string | null
  description?: string | null
  defaultValue?: string | null
  isReadOnly: boolean
  isEncrypted: boolean
  value: string
  isPersisted: boolean
}

const GROUPS: SettingGroup[] = [
  { name: 'Email', displayName: 'Email', description: 'Cấu hình gửi email SMTP', order: 0 },
  { name: 'Ui', displayName: 'Giao diện', description: 'Logo, màu sắc, tên hiển thị', order: 1 },
  { name: 'Security', displayName: 'Bảo mật', description: 'Chính sách mật khẩu, phiên đăng nhập', order: 2 },
  { name: 'Notify', displayName: 'Thông báo', description: 'Bật/tắt kênh thông báo', order: 3 },
]

const FORM_ITEMS: Record<string, SettingFormItem[]> = {
  Email: [
    { group: 'Email', key: 'Email.Host', name: 'SMTP Host', type: 'Text', value: 'smtp.gmail.com', defaultValue: '', isReadOnly: false, isEncrypted: false, isPersisted: true },
    { group: 'Email', key: 'Email.Port', name: 'SMTP Port', type: 'Number', value: '587', defaultValue: '25', isReadOnly: false, isEncrypted: false, isPersisted: true },
    { group: 'Email', key: 'Email.Username', name: 'Username', type: 'Text', value: 'noreply@acme.vn', defaultValue: '', isReadOnly: false, isEncrypted: false, isPersisted: true },
    { group: 'Email', key: 'Email.Password', name: 'Password', type: 'Password', value: 'demo-secret', defaultValue: '', isReadOnly: false, isEncrypted: true, isPersisted: true },
    { group: 'Email', key: 'Email.UseSsl', name: 'Dùng SSL', type: 'Switch', value: 'true', defaultValue: 'false', isReadOnly: false, isEncrypted: false, isPersisted: true },
    { group: 'Email', key: 'Email.From', name: 'Địa chỉ gửi mặc định', type: 'Email', value: 'noreply@acme.vn', defaultValue: '', isReadOnly: false, isEncrypted: false, isPersisted: true },
  ],
  Ui: [
    { group: 'Ui', key: 'Ui.Logo', name: 'Logo', type: 'Image', value: '', defaultValue: '', isReadOnly: false, isEncrypted: false, isPersisted: false },
    { group: 'Ui', key: 'Ui.PrimaryColor', name: 'Màu chủ đạo', type: 'Text', value: '#3b5bdb', defaultValue: '#3b5bdb', isReadOnly: false, isEncrypted: false, isPersisted: true },
    { group: 'Ui', key: 'Ui.SiteName', name: 'Tên hiển thị', type: 'Text', value: 'ACME Platform', defaultValue: 'Platform', isReadOnly: false, isEncrypted: false, isPersisted: true },
    { group: 'Ui', key: 'Ui.MaxUploadMb', name: 'Dung lượng tải lên tối đa (MB)', type: 'Number', options: 'decimals:1', value: '10.5', defaultValue: '5', isReadOnly: false, isEncrypted: false, isPersisted: true },
  ],
  Security: [
    { group: 'Security', key: 'Security.PasswordMinLength', name: 'Độ dài mật khẩu tối thiểu', type: 'Number', value: '8', defaultValue: '6', isReadOnly: false, isEncrypted: false, isPersisted: true },
    { group: 'Security', key: 'Security.Require2fa', name: 'Bắt buộc xác thực 2 lớp', type: 'Switch', value: 'false', defaultValue: 'false', isReadOnly: false, isEncrypted: false, isPersisted: false },
    { group: 'Security', key: 'Security.SessionTimeoutMinutes', name: 'Thời gian hết phiên (phút)', type: 'Number', value: '30', defaultValue: '30', isReadOnly: true, isEncrypted: false, isPersisted: true },
  ],
  Notify: [
    { group: 'Notify', key: 'Notify.EmailEnabled', name: 'Bật thông báo qua email', type: 'Switch', value: 'true', defaultValue: 'true', isReadOnly: false, isEncrypted: false, isPersisted: true },
    {
      group: 'Notify',
      key: 'Notify.DigestFrequency',
      name: 'Tần suất tổng hợp',
      type: 'Combobox',
      options: 'daily:Hàng ngày|weekly:Hàng tuần|never:Không bao giờ',
      value: 'weekly',
      defaultValue: 'daily',
      isReadOnly: false,
      isEncrypted: false,
      isPersisted: true,
    },
  ],
}

function jsonResponse(body: unknown, status = 200): Response {
  return new Response(JSON.stringify({ data: body }), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

function errorResponse(message: string, status = 400): Response {
  return new Response(JSON.stringify({ error: { message } }), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

export function installSettingsFetchMock() {
  const originalFetch = window.fetch.bind(window)

  window.fetch = async (input: RequestInfo | URL, init?: RequestInit): Promise<Response> => {
    const url = typeof input === 'string' ? input : input instanceof URL ? input.toString() : input.url
    if (!url.startsWith(API_BASE)) {
      return originalFetch(input, init)
    }

    const path = url.slice(API_BASE.length)
    const method = (init?.method ?? 'GET').toUpperCase()

    await new Promise((resolve) => setTimeout(resolve, 200))

    if (method === 'GET' && path === '/groups') {
      return jsonResponse([...GROUPS].sort((a, b) => a.order - b.order))
    }

    if (method === 'GET' && path.startsWith('/form')) {
      const group = new URLSearchParams(path.split('?')[1] ?? '').get('group') ?? ''
      return jsonResponse(FORM_ITEMS[group] ?? [])
    }

    if (method === 'PUT' && path.startsWith('/group/')) {
      const group = decodeURIComponent(path.slice('/group/'.length))
      const items = FORM_ITEMS[group]
      if (!items) return errorResponse('Mã cấu hình chưa được khai báo.', 400)
      const body = JSON.parse((init?.body as string) ?? '{}') as { values?: Record<string, string> }
      const values = body.values ?? {}
      for (const [key, value] of Object.entries(values)) {
        const item = items.find((i) => i.key === key)
        if (!item) return errorResponse('Mục không thuộc nhóm này.', 400)
        if (item.isReadOnly) return errorResponse('Mục này chỉ đọc, không thể sửa.', 409)
        if (item.type === 'Email' && value && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) {
          return errorResponse('Giá trị không hợp lệ (định dạng email sai).', 400)
        }
        if (item.isEncrypted && value.trim() === '') {
          return errorResponse('Mật khẩu không được để trống.', 400)
        }
        item.value = value
        item.isPersisted = true
      }
      return jsonResponse(null)
    }

    if (method === 'DELETE') {
      const key = decodeURIComponent(path.slice(1))
      for (const items of Object.values(FORM_ITEMS)) {
        const item = items.find((i) => i.key === key)
        if (item) {
          if (item.isReadOnly) return errorResponse('Mục này chỉ đọc, không thể xoá.', 409)
          item.value = item.defaultValue ?? ''
          item.isPersisted = false
          return jsonResponse(null)
        }
      }
      return errorResponse('Mã cấu hình chưa được khai báo.', 404)
    }

    return errorResponse(`Mock chưa khai báo route: ${method} ${path}`, 404)
  }
}
