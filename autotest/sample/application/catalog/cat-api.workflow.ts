import type { CatalogApiClient } from '../../integrations/sample/catalog-api.client';
import type { EffectiveCatalogGroup, EffectiveCatalogItem } from '../../integrations/contracts/catalog-models';

// ── Seed expectations (CatalogSeedData — 5 System groups, 20 items) ───

/** Group codes seeded by EF migration in sort order. */
const SEED_GROUP_CODES = ['JOB_TITLE', 'JOB_POSITION', 'JOB_GRADE', 'JOB_STEP', 'UNIT_TYPE'] as const;

/** JOB_POSITION: 6 items with intra-group hierarchy (parentInGroupItemId). */
const JOB_POSITION_ITEM_CODES = ['TGD', 'GD', 'PGD', 'TP', 'PP', 'NV'] as const;

// ── Groups ──────────────────────────────────────────────────────

/** List seed groups and verify count + codes + system flag. */
export async function listSeedGroups(client: CatalogApiClient): Promise<EffectiveCatalogGroup[]> {
  const groups = await client.listGroups();

  if (groups.length < SEED_GROUP_CODES.length) {
    throw new Error(
      `Expected at least ${SEED_GROUP_CODES.length} seed groups, got ${groups.length}`,
    );
  }

  for (const code of SEED_GROUP_CODES) {
    const found = groups.find((g) => g.code === code);
    if (!found) {
      throw new Error(`Seed group "${code}" not found in response`);
    }
    if (!found.isSystem) {
      throw new Error(`Seed group "${code}" should be isSystem=true`);
    }
  }

  // JOB_STEP must have parentGroupCode = JOB_GRADE
  const jobStep = groups.find((g) => g.code === 'JOB_STEP');
  if (jobStep && jobStep.parentGroupCode !== 'JOB_GRADE') {
    throw new Error(
      `JOB_STEP.parentGroupCode expected "JOB_GRADE", got "${jobStep.parentGroupCode}"`,
    );
  }

  return groups;
}

// ── Items — JOB_POSITION hierarchy ──────────────────────────────

/** List JOB_POSITION items and verify hierarchy (parentInGroupItemId chain). */
export async function listJobPositionItems(
  client: CatalogApiClient,
): Promise<EffectiveCatalogItem[]> {
  const items = await client.listItems('JOB_POSITION');

  if (items.length < JOB_POSITION_ITEM_CODES.length) {
    throw new Error(
      `Expected at least ${JOB_POSITION_ITEM_CODES.length} JOB_POSITION items, got ${items.length}`,
    );
  }

  for (const code of JOB_POSITION_ITEM_CODES) {
    const found = items.find((i) => i.code === code);
    if (!found) {
      throw new Error(`JOB_POSITION item "${code}" not found`);
    }
    if (!found.isSystem) {
      throw new Error(`JOB_POSITION item "${code}" should be isSystem=true`);
    }
    if (!found.isActive) {
      throw new Error(`JOB_POSITION item "${code}" should be isActive=true`);
    }
  }

  // Verify hierarchy: TGD (root) → GD → PGD, TGD → TP → PP, NV (root)
  const byCode = new Map(items.map((i) => [i.code, i]));

  function assertParent(childCode: string, parentCode: string | null): void {
    const child = byCode.get(childCode)!;
    if (parentCode === null) {
      if (child.parentInGroupItemId !== null) {
        throw new Error(`${childCode}.parentInGroupItemId expected null, got "${child.parentInGroupItemId}"`);
      }
      return;
    }
    const parent = byCode.get(parentCode)!;
    if (child.parentInGroupItemId !== parent.id) {
      throw new Error(
        `${childCode}.parentInGroupItemId expected id of "${parentCode}" (${parent.id}), got "${child.parentInGroupItemId}"`,
      );
    }
  }

  assertParent('TGD', null);   // root
  assertParent('GD', 'TGD');   // TGD → GD
  assertParent('PGD', 'GD');   // GD → PGD
  assertParent('TP', 'TGD');   // TGD → TP
  assertParent('PP', 'TP');    // TP → PP
  assertParent('NV', null);    // root (no parent)

  return items;
}
