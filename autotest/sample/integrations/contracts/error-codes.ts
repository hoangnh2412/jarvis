/**
 * Mã lỗi trên dây dạng `{EntryAssembly}:{mã}` (vd. `Sample:97001`) — so khớp theo đuôi `:{mã}`.
 * ADR realm-scope-lock §5.1 (D1), §5.2 (D2), §5.4 (D4).
 */

/** `ScopeErrorCode` (framework `Platform.DDD.Domain.Shared`) — họ 970xx. */
export const ScopeErrorCode = {
  /** D1 — phiên sai vùng, hoặc danh tính máy không có claim `realm`. */
  RealmMismatch: '97001',
  /** D2 TH2/TH4 — tenant/org gửi kèm ngoài phạm vi (cùng một mã cho mọi lý do). */
  OutOfScope: '97002',
  /** D2 TH3 — chỉ gửi X-Tenant-Id. */
  OrgRequired: '97003',
  /** D4 — ghi khi phiên/đích chỉ đọc. */
  ReadOnly: '97004',
  /** D2 — đích đổi sang đang khoá đọc-ghi. */
  TargetLocked: '97005',
  /** D2 — token thiếu claim tenant/org. */
  SessionScopeMissing: '97006',
} as const;

/** `AccountErrorCode` (module Account) — đăng nhập. */
export const AccountErrorCode = {
  InvalidCredentials: '98001',
  /** Tenant gửi lên không tồn tại (§5.4: mô tả đổi thành "không tồn tại"). */
  TenantUnavailable: '98003',
  /** Org gửi lên không tồn tại trong tenant. */
  OrgUnavailable: '98004',
  TenantLocked: '98014',
  OrgLocked: '98015',
  LoginTenantRequired: '98016',
  LoginOrgRequired: '98017',
} as const;

/** `TenantErrorCode` (module Tenants) — họ 984xx. */
export const TenantErrorCode = {
  NotFound: '98401',
  CodeAlreadyExists: '98402',
  InvalidInput: '98403',
  InvalidParent: '98404',
  /** BR-008 — tenant cha đang khoá (ghi hoặc hẳn). */
  ParentInactive: '98405',
  Inactive: '98406',
  ConnectionAlreadySet: '98407',
  /** D3 / DEC-ARC-009 — tạo tenant bắt buộc `initialAdmin`. */
  InitialAdminRequired: '98408',
  /** BR-001 — mã tenant không đổi sau khi tạo. */
  CodeImmutable: '98409',
  /** BR-010/014 — tenant nằm ngoài nhánh của người thao tác. */
  OutsideBranch: '98410',
} as const;

/** `OrgErrorCode` (module Orgs) — họ 983xx. */
export const OrgErrorCode = {
  TenantRequired: '98301',
  NotFound: '98302',
  CodeAlreadyExists: '98303',
  Inactive: '98304',
  InvalidInput: '98305',
  HardDeleteDisabled: '98306',
  InvalidParent: '98307',
  /** D3 / DEC-ARC-009 — tạo org bắt buộc `initialAdmin`. */
  InitialAdminRequired: '98308',
  /** Mã Org không đổi sau khi tạo — nhất quán với `TenantErrorCode.CodeImmutable` (98409). */
  CodeImmutable: '98309',
} as const;

/** `BaseErrorCode` (framework) — mã theo HTTP status. */
export const BaseErrorCode = {
  BadRequest: '99400',
  Unauthorized: '99401',
  Forbidden: '99403',
  NotFound: '99404',
} as const;

/** Đọc `code` từ body envelope (best-effort). */
export function readErrorCode(body: unknown): string | undefined {
  if (!body || typeof body !== 'object') return undefined;
  const code = (body as { code?: unknown }).code;
  return typeof code === 'string' ? code : undefined;
}

/** Đọc `error.message` từ body envelope (best-effort) — chỉ để log khi assert fail. */
export function readErrorMessage(body: unknown): string | undefined {
  if (!body || typeof body !== 'object') return undefined;
  const error = (body as { error?: unknown }).error;
  if (!error || typeof error !== 'object') return undefined;
  const message = (error as { message?: unknown }).message;
  return typeof message === 'string' ? message : undefined;
}

/** `Sample:97001` khớp `97001`; mã trần `97001` cũng khớp. */
export function matchesErrorCode(wireCode: string | undefined, expected: string): boolean {
  if (!wireCode) return false;
  return wireCode === expected || wireCode.endsWith(`:${expected}`);
}
