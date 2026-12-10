/** DTO cho module Numbering — khớp API Spec docs/num/api.md §4. */

export interface NumberingTemplate {
  id: string
  key: string
  format: string
  resetCycle: string
  step: number
  historyEnabled: boolean
  description: string
  isActive: boolean
  createdAt: string
}

export interface NumberingTemplateDetail extends NumberingTemplate {
  sequences: NumberingSequence[]
}

export interface NumberingSequence {
  id: string
  periodKey: string
  partitionKey: string
  counter: number
  state: Record<string, string>
  lastGeneratedAt: string | null
}

export interface NumberingResult {
  counter: number
  formattedValue: string
  periodKey: string
  partition: string
}

export interface NumberingHistory {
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

export interface PagedResult<T> {
  items: T[]
  totalCount: number
  page: number
  size: number
}

export interface CreateTemplateRequest {
  key: string
  format: string
  resetCycle: string
  step: number
  historyEnabled: boolean
  description: string
}

export interface NextRequest {
  templateKey: string
  partition?: string
  context?: Record<string, string>
}

export interface SetCounterRequest {
  templateKey: string
  periodKey?: string
  partition?: string
  value: number
  force?: boolean
}
