import type { RawApiResponse } from '@jarvis/autotest';
import type {
  CatalogLockBody,
  CatalogLockLevel,
  JarvisEnvelope,
  PlatformOrg,
  PlatformTenant,
} from '../../integrations/contracts/models';
import type { PlatformOrgsApiClient } from '../../integrations/sample/platform-orgs-api.client';
import type { PlatformTenantsApiClient } from '../../integrations/sample/platform-tenants-api.client';

/**
 * Khoá Tenant / Org 2 mức (ADR realm-scope-lock D4): `PATCH …/{id}/lock` body `{ level }`.
 * `with*Lock` luôn trả mức khoá về `none` trong `finally`, kể cả khi bước giữa fail — không để lại dữ liệu khoá.
 */
export function setTenantLock(
  client: PlatformTenantsApiClient,
  tenantId: string,
  level: CatalogLockLevel,
): Promise<PlatformTenant> {
  return client.setLock(tenantId, level);
}

export function attemptSetTenantLock(
  client: PlatformTenantsApiClient,
  tenantId: string,
  body: CatalogLockBody,
): Promise<RawApiResponse<JarvisEnvelope<PlatformTenant>>> {
  return client.setLockRaw(tenantId, body);
}

export function setOrgLock(
  client: PlatformOrgsApiClient,
  orgId: string,
  level: CatalogLockLevel,
): Promise<PlatformOrg> {
  return client.setLock(orgId, level);
}

export function attemptSetOrgLock(
  client: PlatformOrgsApiClient,
  orgId: string,
  body: CatalogLockBody,
): Promise<RawApiResponse<JarvisEnvelope<PlatformOrg>>> {
  return client.setLockRaw(orgId, body);
}

async function withLock<TDescriptor, TResult>(
  apply: (level: CatalogLockLevel) => Promise<TDescriptor>,
  level: CatalogLockLevel,
  run: (descriptor: TDescriptor) => Promise<TResult>,
): Promise<TResult> {
  let result: TResult;
  try {
    const descriptor = await apply(level);
    result = await run(descriptor);
  } catch (error) {
    // Giữ lỗi gốc của bước test; mở khoá lỗi thì chỉ cảnh báo để người chạy mở tay.
    try {
      await apply('none');
    } catch (restoreError) {
      console.error('[lock] KHÔNG trả được mức khoá về "none" — mở khoá tay trên Platform.', restoreError);
    }
    throw error;
  }
  // Bước test đạt: mở khoá lỗi thì để test fail — báo dữ liệu còn bị khoá.
  await apply('none');
  return result;
}

export function withTenantLock<TResult>(
  client: PlatformTenantsApiClient,
  tenantId: string,
  level: CatalogLockLevel,
  run: (tenant: PlatformTenant) => Promise<TResult>,
): Promise<TResult> {
  return withLock((next) => client.setLock(tenantId, next), level, run);
}

export function withOrgLock<TResult>(
  client: PlatformOrgsApiClient,
  orgId: string,
  level: CatalogLockLevel,
  run: (org: PlatformOrg) => Promise<TResult>,
): Promise<TResult> {
  return withLock((next) => client.setLock(orgId, next), level, run);
}
