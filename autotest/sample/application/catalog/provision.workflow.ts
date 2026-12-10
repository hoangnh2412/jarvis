import type { RawApiResponse } from '@jarvis/autotest';
import type {
  CatalogAdminProvisionResult,
  CreateOrgBody,
  CreateOrgData,
  CreateTenantBody,
  CreateTenantData,
  JarvisEnvelope,
  PlatformOrg,
  PlatformTenant,
} from '../../integrations/contracts/models';
import { PLATFORM_ORGS_PATH, type PlatformOrgsApiClient } from '../../integrations/sample/platform-orgs-api.client';
import {
  PLATFORM_TENANTS_PATH,
  type PlatformTenantsApiClient,
} from '../../integrations/sample/platform-tenants-api.client';

/**
 * Tạo tenant / org kèm admin ban đầu (ADR realm-scope-lock D3, DEC-ARC-009): `initialAdmin` bắt buộc
 * (thiếu → 400 98408 tenant / 98308 org). Host có `IPlatformCatalogAdminProvisioner` thì `data = { tenant|org, initialAdmin }`;
 * host không đăng ký thì `data` là descriptor trần — `require*` ném lỗi nêu rõ nguyên nhân.
 * Không có API xoá (D4) — spec dọn bằng cách khoá `readWrite` tenant vừa tạo.
 */
export interface ProvisionedTenant {
  tenant: PlatformTenant;
  initialAdmin: CatalogAdminProvisionResult;
}

export interface ProvisionedOrg {
  org: PlatformOrg;
  initialAdmin: CatalogAdminProvisionResult;
}

const NO_PROVISIONER = 'host chưa đăng ký IPlatformCatalogAdminProvisioner (response không có initialAdmin)';

export function createTenant(client: PlatformTenantsApiClient, body: CreateTenantBody): Promise<CreateTenantData> {
  return client.create(body);
}

/** Body tuỳ ý (kể cả thiếu `initialAdmin`) — để assert 400. */
export function attemptCreateTenant(
  client: PlatformTenantsApiClient,
  body: Partial<CreateTenantBody>,
): Promise<RawApiResponse<JarvisEnvelope<CreateTenantData>>> {
  return client.createRaw(body);
}

export function createOrg(client: PlatformOrgsApiClient, body: CreateOrgBody): Promise<CreateOrgData> {
  return client.create(body);
}

export function attemptCreateOrg(
  client: PlatformOrgsApiClient,
  body: Partial<CreateOrgBody>,
): Promise<RawApiResponse<JarvisEnvelope<CreateOrgData>>> {
  return client.createRaw(body);
}

/** Id tenant vừa tạo dù host có provisioner hay không — lấy trước để `afterAll` còn khoá được. */
export function createdTenantId(data: CreateTenantData): string | undefined {
  return data.tenant?.id ?? data.id;
}

export function createdOrgId(data: CreateOrgData): string | undefined {
  return data.org?.id ?? data.id;
}

export function requireProvisionedTenant(data: CreateTenantData): ProvisionedTenant {
  if (!data.tenant || !data.initialAdmin) {
    throw new Error(`${PLATFORM_TENANTS_PATH}: ${NO_PROVISIONER}; tenant đã tạo id=${createdTenantId(data) ?? '?'}`);
  }
  return { tenant: data.tenant, initialAdmin: data.initialAdmin };
}

export function requireProvisionedOrg(data: CreateOrgData): ProvisionedOrg {
  if (!data.org || !data.initialAdmin) {
    throw new Error(`${PLATFORM_ORGS_PATH}: ${NO_PROVISIONER}; org đã tạo id=${createdOrgId(data) ?? '?'}`);
  }
  return { org: data.org, initialAdmin: data.initialAdmin };
}
