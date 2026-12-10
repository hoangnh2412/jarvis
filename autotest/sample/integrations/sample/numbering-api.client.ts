import { ApiClient, type RawApiResponse } from '@jarvis/autotest'
import type { JarvisEnvelope } from '../contracts/models'
import type {
  NumberingTemplate,
  NumberingTemplateDetail,
  NumberingResult,
  NumberingHistory,
  PagedResult,
  CreateTemplateRequest,
  NextRequest,
  SetCounterRequest,
} from '../contracts/numbering-models'
import { unwrapData } from './envelope'

const BASE = '/api/v1/numbering'

/**
 * Client cho Numbering API — 11 endpoint theo API Spec NUM-API-001.
 */
export class NumberingApiClient extends ApiClient {
  // ── Template CRUD ───────────────────────────────────────────

  async createTemplate(input: CreateTemplateRequest): Promise<NumberingTemplate> {
    const body = await this.post<JarvisEnvelope<NumberingTemplate>>(`${BASE}/templates`, { body: input })
    return unwrapData(body, `POST ${BASE}/templates`)
  }

  createTemplateRaw(
    input: Partial<CreateTemplateRequest>,
  ): Promise<RawApiResponse<JarvisEnvelope<NumberingTemplate>>> {
    return this.requestRaw<JarvisEnvelope<NumberingTemplate>>('POST', `${BASE}/templates`, { body: input })
  }

  async listTemplates(params?: {
    page?: number
    size?: number
    search?: string
    isActive?: boolean
  }): Promise<PagedResult<NumberingTemplate>> {
    const qs = new URLSearchParams()
    if (params?.page) qs.set('page', String(params.page))
    if (params?.size) qs.set('size', String(params.size))
    if (params?.search) qs.set('search', params.search)
    if (params?.isActive !== undefined) qs.set('isActive', String(params.isActive))
    const path = `${BASE}/templates${qs.toString() ? '?' + qs.toString() : ''}`
    const body = await this.get<JarvisEnvelope<PagedResult<NumberingTemplate>>>(path)
    return unwrapData(body, path)
  }

  async getTemplateDetail(id: string): Promise<NumberingTemplateDetail> {
    const path = `${BASE}/templates/${id}`
    const body = await this.get<JarvisEnvelope<NumberingTemplateDetail>>(path)
    return unwrapData(body, path)
  }

  async toggleTemplate(id: string): Promise<NumberingTemplate> {
    const path = `${BASE}/templates/${id}/toggle`
    const body = await this.patch<JarvisEnvelope<NumberingTemplate>>(path)
    return unwrapData(body, path)
  }

  toggleTemplateRaw(id: string): Promise<RawApiResponse<JarvisEnvelope<NumberingTemplate>>> {
    return this.requestRaw<JarvisEnvelope<NumberingTemplate>>('PATCH', `${BASE}/templates/${id}/toggle`)
  }

  // ── Core ────────────────────────────────────────────────────

  async next(input: NextRequest): Promise<NumberingResult> {
    const body = await this.post<JarvisEnvelope<NumberingResult>>(`${BASE}/next`, { body: input })
    return unwrapData(body, `POST ${BASE}/next`)
  }

  nextRaw(input: Partial<NextRequest>): Promise<RawApiResponse<JarvisEnvelope<NumberingResult>>> {
    return this.requestRaw<JarvisEnvelope<NumberingResult>>('POST', `${BASE}/next`, { body: input })
  }

  async setCounter(input: SetCounterRequest): Promise<void> {
    await this.put<JarvisEnvelope<unknown>>(`${BASE}/counter`, { body: input })
  }

  setCounterRaw(input: Partial<SetCounterRequest>): Promise<RawApiResponse<JarvisEnvelope<unknown>>> {
    return this.requestRaw<JarvisEnvelope<unknown>>('PUT', `${BASE}/counter`, { body: input })
  }

  // ── History ─────────────────────────────────────────────────

  async listHistory(params: {
    templateId: string
    page?: number
    size?: number
    status?: string
    from?: string
    to?: string
  }): Promise<PagedResult<NumberingHistory>> {
    const qs = new URLSearchParams()
    qs.set('templateId', params.templateId)
    if (params.page) qs.set('page', String(params.page))
    if (params.size) qs.set('size', String(params.size))
    if (params.status) qs.set('status', params.status)
    if (params.from) qs.set('from', params.from)
    if (params.to) qs.set('to', params.to)
    const path = `${BASE}/history?${qs.toString()}`
    const body = await this.get<JarvisEnvelope<PagedResult<NumberingHistory>>>(path)
    return unwrapData(body, path)
  }

  async searchHistory(params: {
    templateId: string
    contextField: string
    contextValue: string
  }): Promise<NumberingHistory[]> {
    const qs = new URLSearchParams({
      templateId: params.templateId,
      contextField: params.contextField,
      contextValue: params.contextValue,
    })
    const path = `${BASE}/history/search?${qs.toString()}`
    const body = await this.get<JarvisEnvelope<NumberingHistory[]>>(path)
    return unwrapData(body, path)
  }

  async softDeleteHistory(id: number): Promise<void> {
    await this.post<JarvisEnvelope<unknown>>(`${BASE}/history/${id}/delete`)
  }

  softDeleteHistoryRaw(id: number): Promise<RawApiResponse<JarvisEnvelope<unknown>>> {
    return this.requestRaw<JarvisEnvelope<unknown>>('POST', `${BASE}/history/${id}/delete`)
  }
}
