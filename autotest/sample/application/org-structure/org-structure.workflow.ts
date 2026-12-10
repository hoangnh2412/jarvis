import type { OrgStructureApiClient } from '../../integrations/sample/org-structure-api.client';
import type {
  OrgStructureUnit,
  OrgStructureLegalEntity,
  OrgStructureUnitType,
  OrgStructureJobTitle,
  OrgStructureTemplatePreview,
  OrgStructureMemberCount,
} from '../../integrations/contracts/org-structure-models';

// ── Units ──────────────────────────────────────────────────────

export function listUnits(client: OrgStructureApiClient): Promise<OrgStructureUnit[]> {
  return client.listUnits();
}

export function createUnit(
  client: OrgStructureApiClient,
  input: { code: string; name: string; unitType: string; parentId?: string | null; sortOrder?: number },
): Promise<OrgStructureUnit> {
  return client.createUnit(input);
}

export function updateUnit(
  client: OrgStructureApiClient,
  id: string,
  input: { code: string; name: string; unitType: string; sortOrder?: number },
): Promise<OrgStructureUnit> {
  return client.updateUnit(id, input);
}

export function moveUnit(
  client: OrgStructureApiClient,
  id: string,
  parentId: string | null,
): Promise<OrgStructureUnit> {
  return client.moveUnit(id, parentId);
}

export function setUnitActive(
  client: OrgStructureApiClient,
  id: string,
  isActive: boolean,
): Promise<OrgStructureUnit> {
  return client.setUnitActive(id, isActive);
}

export function getDescendants(client: OrgStructureApiClient, id: string): Promise<OrgStructureUnit[]> {
  return client.getDescendants(id);
}

// ── Legal Entities ─────────────────────────────────────────────

export function listLegalEntities(client: OrgStructureApiClient): Promise<OrgStructureLegalEntity[]> {
  return client.listLegalEntities();
}

export function createLegalEntity(
  client: OrgStructureApiClient,
  input: { code: string; name: string; taxCode: string },
): Promise<OrgStructureLegalEntity> {
  return client.createLegalEntity(input);
}

// ── Unit Types ─────────────────────────────────────────────────

export function listUnitTypes(client: OrgStructureApiClient): Promise<OrgStructureUnitType[]> {
  return client.listUnitTypes();
}

export function createUnitType(
  client: OrgStructureApiClient,
  input: { code: string; name: string; icon: string },
): Promise<OrgStructureUnitType> {
  return client.createUnitType(input);
}

export function deleteUnitType(client: OrgStructureApiClient, id: string): Promise<void> {
  return client.deleteUnitType(id);
}

// ── Job Titles ─────────────────────────────────────────────────

export function listJobTitles(client: OrgStructureApiClient): Promise<OrgStructureJobTitle[]> {
  return client.listJobTitles();
}

export function createJobTitle(
  client: OrgStructureApiClient,
  input: { code: string; name: string },
): Promise<OrgStructureJobTitle> {
  return client.createJobTitle(input);
}

// ── Templates ──────────────────────────────────────────────────

export function previewTemplate(
  client: OrgStructureApiClient,
  code: string,
  rootName: string,
): Promise<OrgStructureTemplatePreview> {
  return client.previewTemplate(code, rootName);
}

export function applyTemplate(
  client: OrgStructureApiClient,
  input: {
    orgId: string;
    tenantId: string;
    templateCode: string;
    rootName: string;
    confirmed: boolean;
    nodes: Array<{ code: string; name: string; unitType: string; parentCode: string | null; path: string }>;
  },
): Promise<OrgStructureUnit[]> {
  return client.applyTemplate(input);
}

// ── Members ────────────────────────────────────────────────────

export function listMemberSummary(client: OrgStructureApiClient): Promise<OrgStructureMemberCount[]> {
  return client.listMemberSummary();
}
