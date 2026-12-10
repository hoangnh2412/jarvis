import type { RawApiResponse } from '@jarvis/autotest';
import type { AccountApiClient } from '../../integrations/sample/account-api.client';
import type {
  AppLoginData,
  JarvisEnvelope,
  LoginCredentials,
  PlatformLoginData,
} from '../../integrations/contracts/models';
import { buildScopeHeaders } from '../../integrations/contracts/scope-headers';
import { decodeJwtPayload } from '../../integrations/contracts/jwt';
import type { AppLoginInput, AppSession, PlatformSession } from './session';

/**
 * Đăng nhập qua API (ADR realm-scope-lock D2): App gửi X-Tenant-Id + X-Org-Id, Platform không cần phạm vi.
 * Bản `attempt*` trả raw để spec assert mã lỗi (98001, 98014–98017).
 */
function credentialsOf(input: LoginCredentials): LoginCredentials {
  return { userName: input.userName, password: input.password };
}

export async function loginAppApi(account: AccountApiClient, input: AppLoginInput): Promise<AppSession> {
  const data = await account.loginApp(
    credentialsOf(input),
    buildScopeHeaders({ tenantId: input.tenantId, orgId: input.orgId }),
  );
  return {
    realm: 'app',
    accessToken: data.accessToken,
    refreshToken: data.refreshToken,
    userId: data.userId,
    tenantId: data.tenantId,
    orgId: data.orgId,
    claims: decodeJwtPayload(data.accessToken),
  };
}

export function attemptLoginAppApi(
  account: AccountApiClient,
  input: AppLoginInput,
): Promise<RawApiResponse<JarvisEnvelope<AppLoginData>>> {
  return account.loginAppRaw(
    credentialsOf(input),
    buildScopeHeaders({ tenantId: input.tenantId, orgId: input.orgId }),
  );
}

export async function loginPlatformApi(
  account: AccountApiClient,
  credentials: LoginCredentials,
): Promise<PlatformSession> {
  const data = await account.loginPlatform(credentialsOf(credentials));
  return {
    realm: 'platform',
    accessToken: data.accessToken,
    refreshToken: data.refreshToken,
    userId: data.userId,
    claims: decodeJwtPayload(data.accessToken),
  };
}

export function attemptLoginPlatformApi(
  account: AccountApiClient,
  credentials: LoginCredentials,
): Promise<RawApiResponse<JarvisEnvelope<PlatformLoginData>>> {
  return account.loginPlatformRaw(credentialsOf(credentials));
}
