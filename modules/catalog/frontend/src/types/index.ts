/**
 * Effective catalog types matching backend EffectiveCatalogGroup / EffectiveCatalogItem
 * (Platform.Catalog.Contracts).
 */

export type EffectiveCatalogGroup = {
  id: string
  code: string
  name: string
  parentGroupCode: string | null
  sortOrder: number
  isSystem: boolean
  metadataJson: string | null
}

export type EffectiveCatalogItem = {
  id: string
  groupCode: string
  code: string
  name: string
  parentItemId: string | null
  parentInGroupItemId: string | null
  sortOrder: number
  isActive: boolean
  isSystem: boolean
  metadataJson: string | null
}

// ── Write inputs ────────────────────────────────────────────

export type CreateGroupInput = {
  code: string
  name: string
  parentGroupCode?: string | null
  sortOrder?: number
  metadata?: string | null
}

export type UpdateGroupInput = {
  name: string
  sortOrder?: number
  metadata?: string | null
}

export type CreateItemInput = {
  code: string
  name: string
  parentItemId?: string | null
  parentInGroupItemId?: string | null
  sortOrder?: number
  metadata?: string | null
}

export type UpdateItemInput = {
  name: string
  parentInGroupItemId?: string | null
  sortOrder?: number
  isActive?: boolean
  metadata?: string | null
}

export type OverrideItemInput = {
  name: string
  parentInGroupItemId?: string | null
  sortOrder?: number
  isActive?: boolean
  metadata?: string | null
}
