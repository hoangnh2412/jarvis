import type { HarnessDependencies } from '@jarvis/autotest';
import { AccountApiClient } from '../integrations/sample/account-api.client';
import { AppOrgsApiClient } from '../integrations/sample/app-orgs-api.client';
import { AppTenantsApiClient } from '../integrations/sample/app-tenants-api.client';
import { AuthApiClient } from '../integrations/sample/auth-api.client';
import { CatalogApiClient } from '../integrations/sample/catalog-api.client';
import { OrgProfileApiClient } from '../integrations/sample/org-profile-api.client';
import { OrgStructureApiClient } from '../integrations/sample/org-structure-api.client';
import { PlatformOrgsApiClient } from '../integrations/sample/platform-orgs-api.client';
import { PlatformSettingsApiClient } from '../integrations/sample/platform-settings-api.client';
import { PlatformTenantsApiClient } from '../integrations/sample/platform-tenants-api.client';
import { AppSettingsApiClient } from '../integrations/sample/settings-api.client';
import { NumberingApiClient } from '../integrations/sample/numbering-api.client';
import { OrgSettingsApiClient } from '../integrations/sample/org-settings-api.client';

/**
 * Bộ client dùng chung một bộ header xác thực (ẩn danh, Bearer App hoặc Bearer Platform).
 * Vùng của API (ADR realm-scope-lock §5.1): `appSettings`, `appTenants`, `appOrgs`, `orgProfile`, `orgSettings` = App;
 * `platformSettings`, `platformTenants`, `platformOrgs` = Platform; `auth`, `account` = công khai.
 */
export type SampleClients = {
  auth: AuthApiClient;
  account: AccountApiClient;
  catalog: CatalogApiClient;
  appSettings: AppSettingsApiClient;
  orgSettings: OrgSettingsApiClient;
  appTenants: AppTenantsApiClient;
  appOrgs: AppOrgsApiClient;
  orgProfile: OrgProfileApiClient;
  orgStructure: OrgStructureApiClient;
  platformSettings: PlatformSettingsApiClient;
  platformTenants: PlatformTenantsApiClient;
  numbering: NumberingApiClient;
  platformOrgs: PlatformOrgsApiClient;
};

export function createSampleClients(deps: HarnessDependencies): SampleClients {
  const { transport, baseUrl, authHeaders } = deps;
  return {
    auth: new AuthApiClient(transport, baseUrl, authHeaders),
    account: new AccountApiClient(transport, baseUrl, authHeaders),
    catalog: new CatalogApiClient(transport, baseUrl, authHeaders),
    appSettings: new AppSettingsApiClient(transport, baseUrl, authHeaders),
    orgSettings: new OrgSettingsApiClient(transport, baseUrl, authHeaders),
    appTenants: new AppTenantsApiClient(transport, baseUrl, authHeaders),
    appOrgs: new AppOrgsApiClient(transport, baseUrl, authHeaders),
    orgProfile: new OrgProfileApiClient(transport, baseUrl, authHeaders),
    orgStructure: new OrgStructureApiClient(transport, baseUrl, authHeaders),
    platformSettings: new PlatformSettingsApiClient(transport, baseUrl, authHeaders),
    platformTenants: new PlatformTenantsApiClient(transport, baseUrl, authHeaders),
    numbering: new NumberingApiClient(transport, baseUrl, authHeaders),
    platformOrgs: new PlatformOrgsApiClient(transport, baseUrl, authHeaders),
  };
}
