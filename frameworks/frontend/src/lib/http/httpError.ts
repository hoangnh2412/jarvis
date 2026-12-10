/** Lỗi HTTP đã chuẩn hoá: nguyên body lỗi backend + `status` HTTP (0 = không có response). */
export type HttpErrorBody = Record<string, unknown> & { status: number }

const NO_RESPONSE_MESSAGE = 'Không thể kết nối tới máy chủ'

/**
 * Chuẩn hoá lỗi axios cho interceptor: giữ nguyên body backend (không dựng câu mới), gắn `status`.
 * Body `Blob` JSON (request `responseType: 'blob'`) được đọc ra; body rỗng / không phải JSON ⇒ `{ status }`.
 */
export async function toHttpError(error: unknown): Promise<HttpErrorBody> {
  const response = (error as { response?: { status?: number; data?: unknown } } | null)?.response
  if (!response) return { status: 0, Message: NO_RESPONSE_MESSAGE }

  const status = response.status ?? 0
  let data = response.data
  if (typeof Blob !== 'undefined' && data instanceof Blob && data.type.includes('json')) {
    try {
      data = JSON.parse(await data.text())
    } catch {
      data = undefined // Body không đọc được ⇒ chỉ còn status.
    }
  }

  // Chỉ object JSON thuần là body lỗi; Blob không phải JSON, mảng, chuỗi ⇒ chỉ còn status.
  if (Object.prototype.toString.call(data) === '[object Object]') {
    return { ...(data as Record<string, unknown>), status }
  }
  return { status }
}

/**
 * `fetch` theo cùng hợp đồng lỗi với `platformHttp`: không có response ⇒ `{ status: 0, Message }`,
 * response lỗi ⇒ `toFetchHttpError`. Huỷ request (`AbortError`) ném nguyên để caller bỏ qua.
 */
export async function fetchOrThrow(input: RequestInfo | URL, init?: RequestInit): Promise<Response> {
  let response: Response
  try {
    response = await fetch(input, init)
  } catch (cause) {
    if ((cause as { name?: unknown } | null)?.name === 'AbortError') throw cause
    throw await toHttpError(cause)
  }
  if (!response.ok) throw await toFetchHttpError(response)
  return response
}

/** Như `toHttpError` cho client `fetch`: đọc body JSON của response lỗi, gắn `status`. */
export async function toFetchHttpError(response: Response): Promise<HttpErrorBody> {
  let data: unknown
  try {
    const text = await response.text()
    data = text ? JSON.parse(text) : undefined
  } catch {
    data = undefined // Body không đọc được ⇒ chỉ còn status.
  }
  return toHttpError({ response: { status: response.status, data } })
}
