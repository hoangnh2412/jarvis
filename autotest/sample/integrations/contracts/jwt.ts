/**
 * Đọc payload JWT (không kiểm chữ ký — chỉ để assert claim trong test).
 * Claim theo ADR realm-scope-lock §5.2/§5.4: `realm` (`app` | `platform`), `org_id`, `access_mode=readonly` khi khoá ghi.
 */
export type JwtClaims = Record<string, unknown>;

export const JWT_CLAIMS = {
  realm: 'realm',
  orgId: 'org_id',
  accessMode: 'access_mode',
} as const;

export const ACCESS_MODE_READONLY = 'readonly';

export function decodeJwtPayload(token: string): JwtClaims {
  const part = token.split('.')[1];
  if (!part) {
    throw new Error('Token không phải JWT (thiếu phần payload)');
  }
  const json = Buffer.from(part.replace(/-/g, '+').replace(/_/g, '/'), 'base64').toString('utf8');
  const payload: unknown = JSON.parse(json);
  if (!payload || typeof payload !== 'object') {
    throw new Error('Payload JWT không phải object');
  }
  return payload as JwtClaims;
}

/** Claim dạng chuỗi (claim lặp thì lấy phần tử đầu). */
export function readClaim(claims: JwtClaims, name: string): string | undefined {
  const value = claims[name];
  if (typeof value === 'string') return value;
  if (Array.isArray(value) && typeof value[0] === 'string') return value[0];
  return undefined;
}
