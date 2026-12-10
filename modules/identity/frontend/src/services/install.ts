import { platformHttp, type HttpErrorBody } from '@platform/core'

export type SystemInstallInput = {
  userName: string
  password: string
  displayName?: string
}

export type SystemInstallResult = {
  userId: string
}

/** Body lỗi backend kèm `status` (platformHttp đã chuẩn hoá), hoặc Error khi response 2xx sai hình. */
export type SystemInstallError = HttpErrorBody | Error

/** Danh sách lỗi chính sách mật khẩu backend trả trong `data` của envelope lỗi — hiển thị nguyên văn. */
export function getInstallPolicyErrors(error: SystemInstallError): string[] | undefined {
  const rows = error instanceof Error ? undefined : error.data
  if (!Array.isArray(rows)) return undefined
  const lines = rows.filter((row): row is string => typeof row === 'string' && row.trim().length > 0)
  return lines.length ? lines : undefined
}

function unwrapBody(body: unknown): Record<string, unknown> {
  if (body && typeof body === 'object' && 'code' in body && 'data' in body) {
    const data = (body as { data: unknown }).data
    return data && typeof data === 'object' ? (data as Record<string, unknown>) : {}
  }
  return body && typeof body === 'object' ? (body as Record<string, unknown>) : {}
}

export async function installSystem(input: SystemInstallInput): Promise<SystemInstallResult> {
  const body = {
    user: {
      userName: input.userName.trim(),
      password: input.password,
      displayName: input.displayName?.trim() || undefined,
    },
  }
  const response = (await platformHttp.request({
    method: 'POST',
    url: '/api/v1/system/install',
    data: body,
  })) as { data: unknown }
  const payload = unwrapBody(response.data)
  const userId = payload.userId ?? payload.UserId
  if (typeof userId !== 'string' || !userId.trim()) {
    throw new Error('Máy chủ không trả mã người dùng sau khi cài đặt.')
  }
  return { userId: userId.trim() }
}
