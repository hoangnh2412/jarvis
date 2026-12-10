import { numberingHttp } from '../http'
import type {
  CreateTemplateInput,
  UpdateTemplateInput,
  NextRequest,
  SetCounterRequest,
  NumberingTemplate,
  NumberingTemplateDetail,
  NumberingResult,
  NumberingHistory,
  CounterInfo,
  PagedResult,
} from '../types'

const API = '/api/v1/numbering'

// ── Query keys (for @tanstack/react-query consumers) ────────

export const numberingQueryKeys = {
  templates: ['numbering', 'templates'] as const,
  templateDetail: (id: string) => ['numbering', 'templates', id] as const,
  history: (templateId: string) => ['numbering', 'history', templateId] as const,
}

// ── Template CRUD ──────────────────────────────────────────

export async function createTemplate(data: CreateTemplateInput): Promise<NumberingTemplate> {
  return numberingHttp.post<NumberingTemplate>(`${API}/templates`, data)
}

export async function listTemplates(params?: {
  page?: number
  size?: number
  search?: string
  isActive?: boolean
}): Promise<PagedResult<NumberingTemplate>> {
  return numberingHttp.get<PagedResult<NumberingTemplate>>(`${API}/templates`, params as Record<string, unknown>)
}

export async function getTemplateDetail(id: string): Promise<NumberingTemplateDetail> {
  return numberingHttp.get<NumberingTemplateDetail>(`${API}/templates/${id}`)
}

export async function updateTemplate(id: string, data: UpdateTemplateInput): Promise<NumberingTemplate> {
  return numberingHttp.put<NumberingTemplate>(`${API}/templates/${id}`, data)
}

export async function toggleTemplate(id: string): Promise<NumberingTemplate> {
  return numberingHttp.patch<NumberingTemplate>(`${API}/templates/${id}/toggle`)
}

// ── Core ───────────────────────────────────────────────────

export async function generateNext(data: NextRequest): Promise<NumberingResult> {
  return numberingHttp.post<NumberingResult>(`${API}/next`, data)
}

export async function setCounter(data: SetCounterRequest): Promise<void> {
  await numberingHttp.put(`${API}/counter`, data)
}

export async function getCurrentCounter(params: {
  templateKey: string
  periodKey?: string
  partition?: string
}): Promise<CounterInfo> {
  return numberingHttp.get<CounterInfo>(`${API}/counter`, params as Record<string, unknown>)
}

// ── History ────────────────────────────────────────────────

export async function listHistory(params: {
  templateId: string
  page?: number
  size?: number
  status?: string
  from?: string
  to?: string
}): Promise<PagedResult<NumberingHistory>> {
  return numberingHttp.get<PagedResult<NumberingHistory>>(`${API}/history`, params as Record<string, unknown>)
}

export async function searchHistory(params: {
  templateId: string
  contextField: string
  contextValue: string
}): Promise<NumberingHistory[]> {
  return numberingHttp.get<NumberingHistory[]>(`${API}/history/search`, params as Record<string, unknown>)
}

export async function softDeleteHistory(id: number): Promise<void> {
  await numberingHttp.post(`${API}/history/${id}/delete`)
}
