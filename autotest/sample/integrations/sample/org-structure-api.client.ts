import { ApiClient, type RawApiResponse } from '@jarvis/autotest';
import type {
  JarvisEnvelope,
  OrgStructureUnit,
  OrgStructureLegalEntity,
  OrgStructureUnitType,
  OrgStructureJobTitle,
  OrgStructureTemplatePreview,
  OrgStructureMember,
  OrgStructureMemberCount,
} from '../contracts/org-structure-models';
import { unwrapData } from './envelope';

const BASE = '/api/v1/org-structure';

/** API client cho module Cơ cấu tổ chức — App realm, cần X-Tenant-Id + X-Org-Id. */
export class OrgStructureApiClient extends ApiClient {
  // ── Units ──────────────────────────────────────────────────────

  async listUnits(): Promise<OrgStructureUnit[]> {
    const body = await this.get<JarvisEnvelope<OrgStructureUnit[]>>(`${BASE}/units`);
    return unwrapData(body, `${BASE}/units`);
  }

  listUnitsRaw(headers?: Record<string, string>): Promise<RawApiResponse<JarvisEnvelope<OrgStructureUnit[]>>> {
    return this.requestRaw('GET', `${BASE}/units`, { headers });
  }

  async createUnit(input: {
    code: string;
    name: string;
    unitType: string;
    parentId?: string | null;
    sortOrder?: number;
    businessProfileId?: string | null;
  }): Promise<OrgStructureUnit> {
    const body = await this.post<JarvisEnvelope<OrgStructureUnit>>(`${BASE}/units`, { body: input });
    return unwrapData(body, `${BASE}/units`);
  }

  async updateUnit(
    id: string,
    input: { code: string; name: string; unitType: string; sortOrder?: number; businessProfileId?: string | null },
  ): Promise<OrgStructureUnit> {
    const body = await this.put<JarvisEnvelope<OrgStructureUnit>>(`${BASE}/units/${id}`, { body: input });
    return unwrapData(body, `${BASE}/units/${id}`);
  }

  async moveUnit(id: string, parentId: string | null): Promise<OrgStructureUnit> {
    const body = await this.patch<JarvisEnvelope<OrgStructureUnit>>(`${BASE}/units/${id}/parent`, {
      body: { parentId },
    });
    return unwrapData(body, `${BASE}/units/${id}/parent`);
  }

  async setUnitActive(id: string, isActive: boolean): Promise<OrgStructureUnit> {
    const body = await this.patch<JarvisEnvelope<OrgStructureUnit>>(`${BASE}/units/${id}/active`, {
      body: { isActive },
    });
    return unwrapData(body, `${BASE}/units/${id}/active`);
  }

  async getDescendants(id: string): Promise<OrgStructureUnit[]> {
    const body = await this.get<JarvisEnvelope<OrgStructureUnit[]>>(`${BASE}/units/${id}/descendants`);
    return unwrapData(body, `${BASE}/units/${id}/descendants`);
  }

  // ── Legal Entities ─────────────────────────────────────────────

  async listLegalEntities(): Promise<OrgStructureLegalEntity[]> {
    const body = await this.get<JarvisEnvelope<OrgStructureLegalEntity[]>>(`${BASE}/legal-entities`);
    return unwrapData(body, `${BASE}/legal-entities`);
  }

  async createLegalEntity(input: {
    code: string;
    name: string;
    taxCode: string;
  }): Promise<OrgStructureLegalEntity> {
    const body = await this.post<JarvisEnvelope<OrgStructureLegalEntity>>(`${BASE}/legal-entities`, { body: input });
    return unwrapData(body, `${BASE}/legal-entities`);
  }

  // ── Unit Types ─────────────────────────────────────────────────

  async listUnitTypes(): Promise<OrgStructureUnitType[]> {
    const body = await this.get<JarvisEnvelope<OrgStructureUnitType[]>>(`${BASE}/unit-types`);
    return unwrapData(body, `${BASE}/unit-types`);
  }

  async createUnitType(input: { code: string; name: string; icon: string }): Promise<OrgStructureUnitType> {
    const body = await this.post<JarvisEnvelope<OrgStructureUnitType>>(`${BASE}/unit-types`, { body: input });
    return unwrapData(body, `${BASE}/unit-types`);
  }

  async deleteUnitType(id: string): Promise<void> {
    await this.delete(`${BASE}/unit-types/${id}`);
  }

  // ── Job Titles ─────────────────────────────────────────────────

  async listJobTitles(): Promise<OrgStructureJobTitle[]> {
    const body = await this.get<JarvisEnvelope<OrgStructureJobTitle[]>>(`${BASE}/job-titles`);
    return unwrapData(body, `${BASE}/job-titles`);
  }

  async createJobTitle(input: { code: string; name: string }): Promise<OrgStructureJobTitle> {
    const body = await this.post<JarvisEnvelope<OrgStructureJobTitle>>(`${BASE}/job-titles`, { body: input });
    return unwrapData(body, `${BASE}/job-titles`);
  }

  // ── Templates ──────────────────────────────────────────────────

  async previewTemplate(code: string, rootName: string): Promise<OrgStructureTemplatePreview> {
    const body = await this.get<JarvisEnvelope<OrgStructureTemplatePreview>>(
      `${BASE}/templates/${code}/preview?rootName=${encodeURIComponent(rootName)}`,
    );
    return unwrapData(body, `${BASE}/templates/${code}/preview`);
  }

  async applyTemplate(input: {
    orgId: string;
    tenantId: string;
    templateCode: string;
    rootName: string;
    confirmed: boolean;
    nodes: Array<{ code: string; name: string; unitType: string; parentCode: string | null; path: string }>;
  }): Promise<OrgStructureUnit[]> {
    const body = await this.post<JarvisEnvelope<OrgStructureUnit[]>>(`${BASE}/templates/apply`, { body: input });
    return unwrapData(body, `${BASE}/templates/apply`);
  }

  // ── Members ────────────────────────────────────────────────────

  async listMemberSummary(): Promise<OrgStructureMemberCount[]> {
    const body = await this.get<JarvisEnvelope<OrgStructureMemberCount[]>>(`${BASE}/unit-members/summary`);
    return unwrapData(body, `${BASE}/unit-members/summary`);
  }

  async listMembers(unitId: string): Promise<OrgStructureMember[]> {
    const body = await this.get<JarvisEnvelope<OrgStructureMember[]>>(`${BASE}/unit-members/${unitId}`);
    return unwrapData(body, `${BASE}/unit-members/${unitId}`);
  }

  async createMember(
    unitId: string,
    input: { userId: string; jobPositionId: string; jobGradeId: string; jobTitleId?: string | null },
  ): Promise<OrgStructureMember> {
    const body = await this.post<JarvisEnvelope<OrgStructureMember>>(`${BASE}/unit-members/${unitId}`, {
      body: input,
    });
    return unwrapData(body, `${BASE}/unit-members/${unitId}`);
  }
}
