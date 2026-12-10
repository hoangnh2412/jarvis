import type { RawApiResponse } from '@jarvis/autotest';
import type {
  AppOrg,
  AppTenant,
  JarvisEnvelope,
  PlatformOrg,
  PlatformTenant,
} from '../../integrations/contracts/models';
import type { AppOrgsApiClient } from '../../integrations/sample/app-orgs-api.client';
import type { AppTenantsApiClient } from '../../integrations/sample/app-tenants-api.client';
import type { PlatformOrgsApiClient } from '../../integrations/sample/platform-orgs-api.client';
import type { PlatformTenantsApiClient } from '../../integrations/sample/platform-tenants-api.client';

/**
 * Đọc catalog Tenant / Org (ADR realm-scope-lock D3): Platform đọc đủ trên Master; App chỉ đọc cây tenant của phiên,
 * DTO không có connection string. Bản `probe*` trả raw để assert vùng (D1).
 * `/app/orgs` trả thêm org của tenant con khi host đăng ký `SubtreeOrgTenantVisibility` (D2.1).
 */
export function listPlatformTenants(client: PlatformTenantsApiClient): Promise<PlatformTenant[]> {
  return client.list();
}

export function probePlatformTenants(
  client: PlatformTenantsApiClient,
  headers?: Record<string, string>,
): Promise<RawApiResponse<JarvisEnvelope<PlatformTenant[]>>> {
  return client.listRaw(headers);
}

export function listPlatformOrgs(client: PlatformOrgsApiClient, tenantId?: string): Promise<PlatformOrg[]> {
  return client.list(tenantId);
}

export function probePlatformOrgs(
  client: PlatformOrgsApiClient,
  headers?: Record<string, string>,
): Promise<RawApiResponse<JarvisEnvelope<PlatformOrg[]>>> {
  return client.listRaw(headers);
}

export function listAppTenants(client: AppTenantsApiClient): Promise<AppTenant[]> {
  return client.list();
}

export function probeAppTenants(
  client: AppTenantsApiClient,
  headers?: Record<string, string>,
): Promise<RawApiResponse<JarvisEnvelope<AppTenant[]>>> {
  return client.listRaw(headers);
}

export function listAppOrgs(client: AppOrgsApiClient, headers?: Record<string, string>): Promise<AppOrg[]> {
  return client.list(headers);
}

export function probeAppOrgs(
  client: AppOrgsApiClient,
  headers?: Record<string, string>,
): Promise<RawApiResponse<JarvisEnvelope<AppOrg[]>>> {
  return client.listRaw(headers);
}
