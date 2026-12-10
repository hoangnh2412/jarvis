/** Types matching API Spec docs/num/api.md §4. */

export type ResetCycle = 'none' | 'yearly' | 'quarterly' | 'monthly'

export type NumberingTemplate = {
  id: string
  key: string
  format: string
  resetCycle: ResetCycle
  step: number
  historyEnabled: boolean
  description: string
  isActive: boolean
  createdAt: string
}

export type NumberingSequence = {
  id: string
  periodKey: string
  partitionKey: string
  counter: number
  state: Record<string, string>
  lastGeneratedAt: string | null
}

export type NumberingTemplateDetail = NumberingTemplate & {
  sequences: NumberingSequence[]
}

export type NumberingResult = {
  counter: number
  formattedValue: string
  periodKey: string
  partition: string
}

export type NumberingHistory = {
  id: number
  counter: number
  formattedValue: string
  periodKey: string
  partitionKey: string
  generatedAt: string
  contextJson: Record<string, string>
  isDeleted: boolean
  deletedAt: string | null
}

export type CounterInfo = {
  counter: number
  periodKey: string
  partition: string
  lastGeneratedAt: string | null
}

export type PagedResult<T> = {
  items: T[]
  totalCount: number
  page: number
  size: number
}

// ── Write inputs ────────────────────────────────────────────

export type CreateTemplateInput = {
  key: string
  format: string
  resetCycle: ResetCycle
  step?: number
  historyEnabled?: boolean
  description?: string
}

export type UpdateTemplateInput = {
  format?: string
  resetCycle?: ResetCycle
  step?: number
  historyEnabled?: boolean
  description?: string
}

export type NextRequest = {
  templateKey: string
  partition?: string
  context?: Record<string, string>
}

export type SetCounterRequest = {
  templateKey: string
  periodKey?: string
  partition?: string
  value: number
  force?: boolean
}
