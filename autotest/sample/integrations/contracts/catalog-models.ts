// ── Effective DTOs — merged across 3 scope tiers (System / Tenant / Org) ──

/** `GET /api/v1/catalogs` → `data[]` — group after merge (SAD §4.1). */
export interface EffectiveCatalogGroup {
  id: string;
  code: string;
  name: string;
  parentGroupCode: string | null;
  sortOrder: number;
  isSystem: boolean;
  metadataJson: string | null;
}

/** `GET /api/v1/catalogs/{groupCode}/items` → `data[]` — item after merge (SAD §4.1, §5). */
export interface EffectiveCatalogItem {
  id: string;
  groupCode: string;
  code: string;
  name: string;
  parentItemId: string | null;
  parentInGroupItemId: string | null;
  sortOrder: number;
  isActive: boolean;
  isSystem: boolean;
  metadataJson: string | null;
}

// ── Request bodies ──────────────────────────────────────────────

/** Body `POST /api/v1/catalogs`. */
export interface CreateGroupRequest {
  code: string;
  name: string;
  parentGroupCode?: string | null;
  sortOrder: number;
  metadata?: string | null;
}

/** Body `POST /api/v1/catalogs/{groupCode}/items`. */
export interface CreateItemRequest {
  code: string;
  name: string;
  parentItemId?: string | null;
  parentInGroupItemId?: string | null;
  sortOrder: number;
  metadata?: string | null;
}
