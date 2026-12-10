import {
  BearerTokenAuth,
  CompositeAuth,
  createTestHarness,
  type AuthStrategy,
  type IHttpTransport,
  type RawApiResponse,
} from '@jarvis/autotest';
import type { SampleEnv } from '../config/env';
import { createSampleClients, type SampleClients } from './client-registry';
import type {
  AppLoginData,
  AppOrg,
  AppTenant,
  CatalogLockBody,
  CatalogLockLevel,
  CreateOrgBody,
  CreateOrgData,
  CreateTenantBody,
  CreateTenantData,
  JarvisEnvelope,
  LoginCredentials,
  OrgProfile,
  OrgProfileSaveBody,
  PlatformLoginData,
  PlatformOrg,
  PlatformTenant,
  SettingFormItem,
  SettingGroup,
  WhoAmI,
} from '../integrations/contracts/models';
import { AppScopeHeadersAuth } from '../integrations/sample/app-scope-headers.auth';
import type { ScopeHeaderValues } from '../integrations/contracts/scope-headers';
import { probeAnonymousAuth } from '../application/auth/probe-auth.workflow';
import {
  attemptLoginAppApi,
  attemptLoginPlatformApi,
  loginAppApi,
  loginPlatformApi,
} from '../application/authentication/api-login.workflow';
import type { AppLoginInput, AppSession, PlatformSession, Session } from '../application/authentication/session';
import {
  getOrgSettingForm,
  getOrgSettingFormRaw,
  listAppSettingGroups,
  listOrgSettingGroups,
  listPlatformSettingGroups,
  probeAppSettingGroups,
  probeOrgSettingGroups,
  probePlatformSettingGroups,
  saveOrgSettingGroup,
} from '../application/settings/list-groups.workflow';
import {
  listAppOrgs,
  listAppTenants,
  listPlatformOrgs,
  listPlatformTenants,
  probeAppOrgs,
  probeAppTenants,
  probePlatformOrgs,
  probePlatformTenants,
} from '../application/catalog/catalog.workflow';
import {
  attemptCreateOrg,
  attemptCreateTenant,
  createOrg,
  createTenant,
} from '../application/catalog/provision.workflow';
import {
  attemptSetOrgLock,
  attemptSetTenantLock,
  setOrgLock,
  setTenantLock,
  withOrgLock,
  withTenantLock,
} from '../application/catalog/lock.workflow';
import {
  getOrgProfile,
  probeCreateOrgProfile,
  probeGetOrgProfile,
  probeSaveOrgProfile,
  saveOrgProfile,
} from '../application/org-profile/org-profile.workflow';
import {
  listUnits,
  createUnit,
  updateUnit,
  moveUnit,
  setUnitActive,
  getDescendants,
  listLegalEntities,
  createLegalEntity,
  listUnitTypes,
  createUnitType,
  deleteUnitType,
  listJobTitles,
  createJobTitle,
  previewTemplate,
  applyTemplate,
  listMemberSummary,
} from '../application/org-structure/org-structure.workflow';
import type {
  OrgStructureUnit,
  OrgStructureLegalEntity,
  OrgStructureUnitType,
  OrgStructureJobTitle,
  OrgStructureTemplatePreview,
  OrgStructureMemberCount,
} from '../integrations/contracts/org-structure-models';

/** Một "người gọi" = bộ client mang cùng một danh tính (ẩn danh, phiên App, phiên Platform). */
export type Caller = SampleClients;

export interface CallerOptions {
  /** Phiên App: gửi kèm X-Tenant-Id + X-Org-Id trùng phiên như frontend (mặc định `true`). `false` = chỉ Bearer. */
  scopeHeaders?: boolean;
  /**
   * Phiên App: đổi phạm vi sang tenant/org khác (TH2 — tenant con trong cây của phiên) trên MỌI request của caller.
   * Thay cho header trùng phiên; bỏ qua khi `scopeHeaders: false`.
   */
  scope?: ScopeHeaderValues;
}

type Raw<T> = Promise<RawApiResponse<JarvisEnvelope<T>>>;
type Headers = Record<string, string>;

/** Facade API cho spec — spec chỉ gọi workflow qua đây, không tự dựng HTTP. ADR realm-scope-lock D1–D6. */
export type SampleApp = {
  env: SampleEnv;
  /** Không gửi header xác thực. */
  anonymous: Caller;
  /** Bearer theo phiên; phiên App mặc định kèm header phạm vi trùng phiên (TH1). */
  as(session: Session, options?: CallerOptions): Caller;

  auth: {
    probeWhoAmI(): Promise<WhoAmI>;
    /** Đăng nhập App; trường bỏ trống lấy APP_* trong env. */
    loginApp(input?: Partial<AppLoginInput>): Promise<AppSession>;
    attemptLoginApp(input: AppLoginInput): Raw<AppLoginData>;
    /** Đăng nhập Platform; trường bỏ trống lấy PLATFORM_* trong env. */
    loginPlatform(input?: Partial<LoginCredentials>): Promise<PlatformSession>;
    attemptLoginPlatform(input: LoginCredentials): Raw<PlatformLoginData>;
  };

  settings: {
    listAppGroups(caller: Caller, headers?: Headers): Promise<SettingGroup[]>;
    probeAppGroups(caller: Caller, headers?: Headers): Raw<SettingGroup[]>;
    listPlatformGroups(caller: Caller): Promise<SettingGroup[]>;
    probePlatformGroups(caller: Caller, headers?: Headers): Raw<SettingGroup[]>;
    /** Org settings — cần phiên App có org_id (SET-UC-005). */
    listOrgGroups(caller: Caller): Promise<SettingGroup[]>;
    probeOrgGroups(caller: Caller, headers?: Headers): Raw<SettingGroup[]>;
    getOrgForm(caller: Caller, group: string): Promise<SettingFormItem[]>;
    getOrgFormRaw(caller: Caller, group: string, headers?: Headers): Raw<SettingFormItem[]>;
    saveOrgGroup(caller: Caller, group: string, values: Record<string, string>): Promise<unknown>;
  };

  catalog: {
    listPlatformTenants(caller: Caller): Promise<PlatformTenant[]>;
    probePlatformTenants(caller: Caller, headers?: Headers): Raw<PlatformTenant[]>;
    listPlatformOrgs(caller: Caller, tenantId?: string): Promise<PlatformOrg[]>;
    probePlatformOrgs(caller: Caller, headers?: Headers): Raw<PlatformOrg[]>;
    listAppTenants(caller: Caller): Promise<AppTenant[]>;
    probeAppTenants(caller: Caller, headers?: Headers): Raw<AppTenant[]>;
    /** `/app/orgs` — org của tenant đang làm việc (+ tenant con khi host có `SubtreeOrgTenantVisibility`, D2.1). */
    listAppOrgs(caller: Caller): Promise<AppOrg[]>;
    probeAppOrgs(caller: Caller, headers?: Headers): Raw<AppOrg[]>;
    /** Tạo tenant / org kèm admin ban đầu (D3, DEC-ARC-009). Không có API xoá — dọn bằng khoá `readWrite`. */
    createTenant(caller: Caller, body: CreateTenantBody): Promise<CreateTenantData>;
    attemptCreateTenant(caller: Caller, body: Partial<CreateTenantBody>): Raw<CreateTenantData>;
    createOrg(caller: Caller, body: CreateOrgBody): Promise<CreateOrgData>;
    attemptCreateOrg(caller: Caller, body: Partial<CreateOrgBody>): Raw<CreateOrgData>;
    setTenantLock(caller: Caller, tenantId: string, level: CatalogLockLevel): Promise<PlatformTenant>;
    attemptSetTenantLock(caller: Caller, tenantId: string, body: CatalogLockBody): Raw<PlatformTenant>;
    setOrgLock(caller: Caller, orgId: string, level: CatalogLockLevel): Promise<PlatformOrg>;
    attemptSetOrgLock(caller: Caller, orgId: string, body: CatalogLockBody): Raw<PlatformOrg>;
    withTenantLock<T>(
      caller: Caller,
      tenantId: string,
      level: CatalogLockLevel,
      run: (tenant: PlatformTenant) => Promise<T>,
    ): Promise<T>;
    withOrgLock<T>(caller: Caller, orgId: string, level: CatalogLockLevel, run: (org: PlatformOrg) => Promise<T>): Promise<T>;
  };

  orgProfile: {
    get(caller: Caller): Promise<OrgProfile>;
    probeGet(caller: Caller): Raw<OrgProfile>;
    save(caller: Caller, body: OrgProfileSaveBody): Promise<OrgProfile>;
    probeSave(caller: Caller, body: OrgProfileSaveBody): Raw<OrgProfile>;
    probeCreate(caller: Caller, body: OrgProfileSaveBody): Promise<RawApiResponse<unknown>>;
  };

  orgStructure: {
    listUnits(caller: Caller): Promise<OrgStructureUnit[]>;
    createUnit(
      caller: Caller,
      input: { code: string; name: string; unitType: string; parentId?: string | null; sortOrder?: number; businessProfileId?: string | null },
    ): Promise<OrgStructureUnit>;
    updateUnit(
      caller: Caller,
      id: string,
      input: { code: string; name: string; unitType: string; sortOrder?: number; businessProfileId?: string | null },
    ): Promise<OrgStructureUnit>;
    moveUnit(caller: Caller, id: string, parentId: string | null): Promise<OrgStructureUnit>;
    setUnitActive(caller: Caller, id: string, isActive: boolean): Promise<OrgStructureUnit>;
    getDescendants(caller: Caller, id: string): Promise<OrgStructureUnit[]>;
    listLegalEntities(caller: Caller): Promise<OrgStructureLegalEntity[]>;
    createLegalEntity(caller: Caller, input: { code: string; name: string; taxCode: string }): Promise<OrgStructureLegalEntity>;
    listUnitTypes(caller: Caller): Promise<OrgStructureUnitType[]>;
    createUnitType(caller: Caller, input: { code: string; name: string; icon: string }): Promise<OrgStructureUnitType>;
    deleteUnitType(caller: Caller, id: string): Promise<void>;
    listJobTitles(caller: Caller): Promise<OrgStructureJobTitle[]>;
    createJobTitle(caller: Caller, input: { code: string; name: string }): Promise<OrgStructureJobTitle>;
    previewTemplate(caller: Caller, code: string, rootName: string): Promise<OrgStructureTemplatePreview>;
    applyTemplate(
      caller: Caller,
      input: {
        orgId: string; tenantId: string; templateCode: string; rootName: string; confirmed: boolean;
        nodes: Array<{ code: string; name: string; unitType: string; parentCode: string | null; path: string }>;
      },
    ): Promise<OrgStructureUnit[]>;
    listMemberSummary(caller: Caller): Promise<OrgStructureMemberCount[]>;
  };
};

function strategyFor(session: Session, options: CallerOptions = {}): AuthStrategy {
  const bearer = new BearerTokenAuth(session.accessToken);
  if (session.realm === 'platform' || options.scopeHeaders === false) {
    return bearer;
  }
  const scope = options.scope ?? { tenantId: session.tenantId, orgId: session.orgId };
  return new CompositeAuth([bearer, new AppScopeHeadersAuth(scope)]);
}

export function bootstrap(transport: IHttpTransport, env: SampleEnv): SampleApp {
  const clientsWith = (authHeaders: Headers): Caller =>
    createTestHarness({ transport, baseUrl: env.apiUrl, authHeaders }, createSampleClients);

  const anonymous = clientsWith({});

  return {
    env,
    anonymous,
    as: (session, options) => clientsWith(strategyFor(session, options).applyHeaders()),

    auth: {
      probeWhoAmI: () => probeAnonymousAuth(anonymous.auth),
      loginApp: (input = {}) =>
        loginAppApi(anonymous.account, {
          userName: input.userName ?? env.appUserName,
          password: input.password ?? env.appPassword,
          tenantId: input.tenantId ?? env.appTenantId,
          orgId: input.orgId ?? env.appOrgId,
        }),
      attemptLoginApp: (input) => attemptLoginAppApi(anonymous.account, input),
      loginPlatform: (input = {}) =>
        loginPlatformApi(anonymous.account, {
          userName: input.userName ?? env.platformUserName,
          password: input.password ?? env.platformPassword,
        }),
      attemptLoginPlatform: (input) => attemptLoginPlatformApi(anonymous.account, input),
    },

    settings: {
      listAppGroups: (caller, headers) => listAppSettingGroups(caller.appSettings, headers),
      probeAppGroups: (caller, headers) => probeAppSettingGroups(caller.appSettings, headers),
      listPlatformGroups: (caller) => listPlatformSettingGroups(caller.platformSettings),
      probePlatformGroups: (caller, headers) => probePlatformSettingGroups(caller.platformSettings, headers),
      listOrgGroups: (caller) => listOrgSettingGroups(caller.orgSettings),
      probeOrgGroups: (caller, headers) => probeOrgSettingGroups(caller.orgSettings, headers),
      getOrgForm: (caller, group) => getOrgSettingForm(caller.orgSettings, group),
      getOrgFormRaw: (caller, group, headers) => getOrgSettingFormRaw(caller.orgSettings, group, headers),
      saveOrgGroup: (caller, group, values) => saveOrgSettingGroup(caller.orgSettings, group, values),
    },

    catalog: {
      listPlatformTenants: (caller) => listPlatformTenants(caller.platformTenants),
      probePlatformTenants: (caller, headers) => probePlatformTenants(caller.platformTenants, headers),
      listPlatformOrgs: (caller, tenantId) => listPlatformOrgs(caller.platformOrgs, tenantId),
      probePlatformOrgs: (caller, headers) => probePlatformOrgs(caller.platformOrgs, headers),
      listAppTenants: (caller) => listAppTenants(caller.appTenants),
      probeAppTenants: (caller, headers) => probeAppTenants(caller.appTenants, headers),
      listAppOrgs: (caller) => listAppOrgs(caller.appOrgs),
      probeAppOrgs: (caller, headers) => probeAppOrgs(caller.appOrgs, headers),
      createTenant: (caller, body) => createTenant(caller.platformTenants, body),
      attemptCreateTenant: (caller, body) => attemptCreateTenant(caller.platformTenants, body),
      createOrg: (caller, body) => createOrg(caller.platformOrgs, body),
      attemptCreateOrg: (caller, body) => attemptCreateOrg(caller.platformOrgs, body),
      setTenantLock: (caller, tenantId, level) => setTenantLock(caller.platformTenants, tenantId, level),
      attemptSetTenantLock: (caller, tenantId, body) => attemptSetTenantLock(caller.platformTenants, tenantId, body),
      setOrgLock: (caller, orgId, level) => setOrgLock(caller.platformOrgs, orgId, level),
      attemptSetOrgLock: (caller, orgId, body) => attemptSetOrgLock(caller.platformOrgs, orgId, body),
      withTenantLock: (caller, tenantId, level, run) => withTenantLock(caller.platformTenants, tenantId, level, run),
      withOrgLock: (caller, orgId, level, run) => withOrgLock(caller.platformOrgs, orgId, level, run),
    },

    orgProfile: {
      get: (caller) => getOrgProfile(caller.orgProfile),
      probeGet: (caller) => probeGetOrgProfile(caller.orgProfile),
      save: (caller, body) => saveOrgProfile(caller.orgProfile, body),
      probeSave: (caller, body) => probeSaveOrgProfile(caller.orgProfile, body),
      probeCreate: (caller, body) => probeCreateOrgProfile(caller.orgProfile, body),
    },

    orgStructure: {
      listUnits: (caller) => listUnits(caller.orgStructure),
      createUnit: (caller, input) => createUnit(caller.orgStructure, input),
      updateUnit: (caller, id, input) => updateUnit(caller.orgStructure, id, input),
      moveUnit: (caller, id, parentId) => moveUnit(caller.orgStructure, id, parentId),
      setUnitActive: (caller, id, isActive) => setUnitActive(caller.orgStructure, id, isActive),
      getDescendants: (caller, id) => getDescendants(caller.orgStructure, id),
      listLegalEntities: (caller) => listLegalEntities(caller.orgStructure),
      createLegalEntity: (caller, input) => createLegalEntity(caller.orgStructure, input),
      listUnitTypes: (caller) => listUnitTypes(caller.orgStructure),
      createUnitType: (caller, input) => createUnitType(caller.orgStructure, input),
      deleteUnitType: (caller, id) => deleteUnitType(caller.orgStructure, id),
      listJobTitles: (caller) => listJobTitles(caller.orgStructure),
      createJobTitle: (caller, input) => createJobTitle(caller.orgStructure, input),
      previewTemplate: (caller, code, rootName) => previewTemplate(caller.orgStructure, code, rootName),
      applyTemplate: (caller, input) => applyTemplate(caller.orgStructure, input),
      listMemberSummary: (caller) => listMemberSummary(caller.orgStructure),
    },
  };
}
