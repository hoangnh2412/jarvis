import type { JarvisEnvelope } from '../contracts/models';

/** Lấy `data` của envelope; thiếu thì ném lỗi rõ endpoint. */
export function unwrapData<T>(body: JarvisEnvelope<T> | null | undefined, endpoint: string): T {
  if (!body || body.data === undefined || body.data === null) {
    throw new Error(`${endpoint} không có data trong envelope`);
  }
  return body.data;
}
