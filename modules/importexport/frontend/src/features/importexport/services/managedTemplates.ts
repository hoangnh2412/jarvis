import type { AxiosInstance } from 'axios'
import type { ColumnMapping, SheetTemplate } from '../types'
import { unwrap } from './response'
import { requireManagedTemplateRuntime } from './managedTemplateRuntime'

let getHttp: (() => AxiosInstance) | null = null

/** Gọi một lần từ services/index sau khi có getImportExportHttp — tránh circular import. */
export function bindManagedTemplateHttp(getter: () => AxiosInstance): void {
  getHttp = getter
}

export type TemplateDefinition = {
  tenantId?: string
  code: string
  entityKey?: string | null
  name: string
  fileName: string
  location?: string | null
  mappings: ColumnMapping[]
  sheets: SheetTemplate[]
  headerRow: number
  startRow: number
  rowCount?: number | null
  sheetName?: string | null
  createdAt?: string
  updatedAt?: string
}

export type ManagedTemplate = {
  id: string
  dmsId: string | null
  definition: TemplateDefinition
}

const route = '/v1/lexora/importexport/templates'

function http(): AxiosInstance {
  if (!getHttp) {
    throw new Error('Managed template HTTP chưa bind. Import @platform/importexport services trước.')
  }
  return getHttp()
}

export async function listManagedTemplates(): Promise<ManagedTemplate[]> {
  const response = await http().get(route)
  return unwrap(response.data, 'Không tải được danh sách mẫu Excel.')
}

export async function getManagedTemplate(code: string): Promise<ManagedTemplate> {
  const response = await http().get(`${route}/${encodeURIComponent(code)}`)
  return unwrap(response.data, 'Không tải được mẫu Excel.')
}

export async function saveManagedTemplate(
  definition: TemplateDefinition,
  file?: File,
  currentDmsId?: string,
  templateId?: string,
): Promise<ManagedTemplate> {
  const runtime = requireManagedTemplateRuntime()
  // DmsId = DocumentId (BE GetAsync document).
  const dmsId =
    currentDmsId
    ?? (file
      ? (await runtime.uploadDocument(file, runtime.documentEntityType)).documentId
      : undefined)
  if (!dmsId && (!templateId || !definition.location)) {
    throw new Error('Cần chọn file mẫu Excel.')
  }
  const payload = { id: templateId ?? null, dmsId: dmsId ?? null, definition }
  const response = templateId
    ? await http().put(`${route}/${encodeURIComponent(definition.code)}`, payload)
    : await http().post(route, payload)
  return unwrap(response.data, 'Không lưu được mẫu Excel.')
}

export async function deleteManagedTemplate(code: string): Promise<void> {
  await http().delete(`${route}/${encodeURIComponent(code)}`)
}

export async function downloadManagedTemplate(code: string, fileName: string): Promise<void> {
  const response = await http().get(`${route}/${encodeURIComponent(code)}/file`, {
    responseType: 'blob',
  })
  const blob = unwrap<Blob>(response.data, 'Không tải được file mẫu Excel.')
  const url = URL.createObjectURL(blob)
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = fileName
  document.body.append(anchor)
  anchor.click()
  anchor.remove()
  window.setTimeout(() => URL.revokeObjectURL(url), 0)
}
