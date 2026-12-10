/** Reason phrase chuẩn của HTTP status (IANA HTTP Status Code Registry / RFC 9110). */
const HTTP_REASON_PHRASES: Record<number, string> = {
  400: 'Bad Request',
  401: 'Unauthorized',
  402: 'Payment Required',
  403: 'Forbidden',
  404: 'Not Found',
  405: 'Method Not Allowed',
  406: 'Not Acceptable',
  407: 'Proxy Authentication Required',
  408: 'Request Timeout',
  409: 'Conflict',
  410: 'Gone',
  411: 'Length Required',
  412: 'Precondition Failed',
  413: 'Content Too Large',
  414: 'URI Too Long',
  415: 'Unsupported Media Type',
  416: 'Range Not Satisfiable',
  417: 'Expectation Failed',
  421: 'Misdirected Request',
  422: 'Unprocessable Content',
  423: 'Locked',
  424: 'Failed Dependency',
  425: 'Too Early',
  426: 'Upgrade Required',
  428: 'Precondition Required',
  429: 'Too Many Requests',
  431: 'Request Header Fields Too Large',
  451: 'Unavailable For Legal Reasons',
  500: 'Internal Server Error',
  501: 'Not Implemented',
  502: 'Bad Gateway',
  503: 'Service Unavailable',
  504: 'Gateway Timeout',
  505: 'HTTP Version Not Supported',
  507: 'Insufficient Storage',
  508: 'Loop Detected',
  511: 'Network Authentication Required',
}

function httpReasonPhrase(status: number): string {
  return HTTP_REASON_PHRASES[status] ?? (status >= 500 ? 'Server Error' : 'Client Error')
}

function pickString(...candidates: unknown[]): string | undefined {
  for (const value of candidates) {
    if (typeof value === 'string' && value.trim()) return value.trim()
  }
  return undefined
}

function pickStatus(...candidates: unknown[]): number | undefined {
  for (const value of candidates) {
    if (typeof value === 'number' && value >= 400 && value < 600) return value
  }
  return undefined
}

/** Câu lỗi backend trong body — không đọc `systemMessage` (chi tiết kỹ thuật, chỉ để log). */
function messageFromData(data: unknown, depth = 0): string | undefined {
  if (data == null || depth > 4) return undefined
  if (typeof data === 'string' && data.trim()) return data.trim()
  if (typeof data !== 'object') return undefined

  const obj = data as Record<string, unknown>

  // Platform envelope: { code, error: { message, systemMessage }, traceId, ... }
  const nested =
    messageFromData(obj.error, depth + 1) ??
    messageFromData(obj.Error, depth + 1) ??
    messageFromData(obj.errors, depth + 1) ??
    messageFromData(obj.Errors, depth + 1)

  return (
    pickString(obj.message, obj.Message, obj.title, obj.Title, obj.detail, obj.Detail) ??
    nested ??
    pickString(
      typeof obj.error === 'string' ? obj.error : undefined,
      typeof obj.Error === 'string' ? obj.Error : undefined,
    )
  )
}

type ErrorLike = {
  response?: { status?: unknown; data?: unknown }
  data?: unknown
  status?: unknown
  Status?: unknown
  message?: unknown
  Message?: unknown
}

function isEnvelope(obj: Record<string, unknown>): boolean {
  return 'code' in obj || 'Code' in obj || 'error' in obj || 'Error' in obj
}

/** Body lỗi backend: AxiosError ⇒ `response.data`; body đã chuẩn hoá ⇒ chính nó; AxiosResponse ⇒ `data`. */
function bodyOf(error: object): unknown {
  const err = error as ErrorLike
  if (err.response) return err.response.data
  if (error instanceof Error) return undefined
  if (isEnvelope(error as Record<string, unknown>)) return error
  return err.data ?? error
}

/**
 * Câu lỗi hiển thị cho người dùng — nguyên văn mã + câu backend, không bọc lại.
 * - Body có `code` + message ⇒ `[code] message`
 * - Thiếu message ⇒ reason phrase của HTTP status; thiếu `code` ⇒ mã là `HTTP {status}`
 * - Không phải lỗi HTTP ⇒ `Error.message`, không có thì `fallback`
 */
export function getErrorMessage(error: unknown, fallback: string) {
  if (typeof error === 'string') return error.trim() || fallback
  if (!error || typeof error !== 'object') return fallback

  const err = error as ErrorLike
  const body = bodyOf(error)
  const bodyObj = body && typeof body === 'object' ? (body as Record<string, unknown>) : undefined
  const code = pickString(bodyObj?.code, bodyObj?.Code)
  const status = pickStatus(err.response?.status, bodyObj?.status, bodyObj?.Status, err.status)

  let message = bodyObj ? messageFromData(bodyObj) : undefined
  if (!message) {
    // AxiosError.message thường là "Request failed with status code 500" — không dùng.
    const fromProps = pickString(err.message, err.Message)
    if (fromProps && !/^Request failed with status code \d+/i.test(fromProps)) message = fromProps
  }
  if (!message && status) message = httpReasonPhrase(status)

  const shownCode = code ?? (status ? `HTTP ${status}` : undefined)
  const text = message ?? fallback
  return shownCode ? `[${shownCode}] ${text}` : text
}
