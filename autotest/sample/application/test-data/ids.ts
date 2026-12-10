import { randomBytes, randomUUID } from 'node:crypto';
import { newUniqueId } from '@jarvis/autotest';
import type { CatalogAdminAccountInput } from '../../integrations/contracts/models';

/** Tiền tố mọi mã / tài khoản autotest tạo trên catalog — để nhận ra và dọn tay nếu cần. */
export const AUTOTEST_CATALOG_PREFIX = 'at';

/** GUID ngẫu nhiên — gần như chắc chắn không tồn tại trong catalog (dùng cho case "ngoài phạm vi" / "không tồn tại"). */
export function unknownGuid(): string {
  return randomUUID();
}

/** So GUID không phân biệt hoa thường (env có thể copy chữ hoa từ SQL, API trả chữ thường). */
export function sameGuid(actual: string | null | undefined, expected: string): boolean {
  return (actual ?? '').toLowerCase() === expected.toLowerCase();
}

/** Mật khẩu chắc chắn sai cho tài khoản thật (không lộ mật khẩu đúng trong log). */
export function wrongPassword(): string {
  return newUniqueId('sai-mat-khau');
}

/** Giá trị duy nhất theo lần chạy — để PUT hai lần thấy giá trị khác nhau. */
export function uniqueText(prefix: string): string {
  return newUniqueId(prefix);
}

/** Mã tenant / org ngẫu nhiên `at-…` (≤ 64 ký tự, chữ thường — backend `NormalizeCode` hạ chữ thường). */
export function newCatalogCode(): string {
  return newUniqueId(AUTOTEST_CATALOG_PREFIX).toLowerCase();
}

/**
 * Admin ban đầu cho tenant / org tạo trong test: username `at-…`, mật khẩu ngẫu nhiên có chữ hoa, chữ thường, số
 * (≥ 8 ký tự — đủ policy mặc định của Sample). Không in mật khẩu ra log.
 */
export function newCatalogAdmin(): CatalogAdminAccountInput {
  const username = newUniqueId(AUTOTEST_CATALOG_PREFIX).toLowerCase();
  return {
    username,
    email: `${username}@autotest.local`,
    password: `At${randomBytes(9).toString('base64url')}9`,
    displayName: 'Autotest admin',
  };
}
