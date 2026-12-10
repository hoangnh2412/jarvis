type OrgEnvelope<T> = {
  code?: string
  data?: T
  error?: {
    message?: string
    systemMessage?: string
  } | null
}

export function unwrapOrgBody<T>(body: unknown, fallback: string): T {
  if (body == null || body === '') {
    throw new Error(fallback)
  }

  if (typeof body === 'object' && body !== null && 'data' in body) {
    const envelope = body as OrgEnvelope<T>
    if (envelope.data == null) {
      // Envelope lỗi: ném nguyên body để page hiện `[code] message` của backend.
      if (envelope.error) throw envelope
      throw new Error(fallback)
    }
    return envelope.data
  }

  return body as T
}
