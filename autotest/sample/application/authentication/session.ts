import type { LoginCredentials } from '../../integrations/contracts/models';
import {
  ACCESS_MODE_READONLY,
  JWT_CLAIMS,
  readClaim,
  type JwtClaims,
} from '../../integrations/contracts/jwt';

/** Phiên App: token mang `realm=app`, tenant, `org_id`; `access_mode=readonly` khi khoá ghi (ADR realm-scope-lock D2, D4). */
export interface AppSession {
  realm: 'app';
  accessToken: string;
  refreshToken?: string;
  userId?: string;
  tenantId: string;
  orgId: string;
  claims: JwtClaims;
}

/** Phiên Platform: token mang `realm=platform`, không có tenant/org (C4). */
export interface PlatformSession {
  realm: 'platform';
  accessToken: string;
  refreshToken?: string;
  userId?: string;
  claims: JwtClaims;
}

export type Session = AppSession | PlatformSession;

/** Đầu vào đăng nhập App — tenant/org trống thì không gửi header tương ứng (để kiểm 98016 / 98017). */
export interface AppLoginInput extends LoginCredentials {
  tenantId?: string;
  orgId?: string;
}

export function realmClaim(session: Session): string | undefined {
  return readClaim(session.claims, JWT_CLAIMS.realm);
}

export function orgIdClaim(session: Session): string | undefined {
  return readClaim(session.claims, JWT_CLAIMS.orgId);
}

/** Token có `access_mode=readonly` (khoá ghi — D4). */
export function isReadOnlySession(session: Session): boolean {
  return readClaim(session.claims, JWT_CLAIMS.accessMode)?.toLowerCase() === ACCESS_MODE_READONLY;
}
