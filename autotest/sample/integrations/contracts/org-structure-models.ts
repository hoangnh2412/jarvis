/** Contracts cho module Cơ cấu tổ chức — mirror server DTOs. */

export type { JarvisEnvelope } from './models';

export type OrgStructureUnit = {
  id: string;
  orgId: string;
  tenantId: string;
  parentId: string | null;
  code: string;
  name: string;
  unitType: string;
  sortOrder: number;
  isActive: boolean;
  businessProfileId: string | null;
  path: string;
};

export type OrgStructureLegalEntity = {
  id: string;
  orgId: string;
  code: string;
  name: string;
  taxCode: string;
  isActive: boolean;
};

export type OrgStructureUnitType = {
  id: string;
  code: string;
  name: string;
  icon: string;
  sortOrder: number;
};

export type OrgStructureJobTitle = {
  id: string;
  orgId: string;
  code: string;
  name: string;
};

export type OrgStructureTemplateNode = {
  code: string;
  name: string;
  unitType: string;
  parentCode: string | null;
  path: string;
};

export type OrgStructureTemplatePreview = {
  templateCode: string;
  rootName: string;
  nodes: OrgStructureTemplateNode[];
};

export type OrgStructureMember = {
  id: string;
  userId: string;
  userName: string;
  displayName: string | null;
  jobPositionId: string;
  jobPositionCode: string;
  jobPositionName: string;
  jobGradeId: string;
  jobGradeCode: string;
  jobGradeName: string;
  jobTitleId: string | null;
  jobTitleCode: string | null;
  jobTitleName: string | null;
  isActive: boolean;
  organizationalUnitId: string;
};

export type OrgStructureMemberCount = {
  organizationalUnitId: string;
  activeCount: number;
  totalCount: number;
};
