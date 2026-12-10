import { useParams } from 'react-router-dom'
import { ManagedTemplateEditor } from './ManagedTemplateEditor'

export function ManagedTemplateCreatePage() {
  return <ManagedTemplateEditor mode="create" />
}

export function ManagedTemplateEditPage() {
  const { code = '' } = useParams()
  return <ManagedTemplateEditor key={code} mode="metadata" code={code} />
}

export function ManagedTemplateConfigurationPage() {
  const { code = '' } = useParams()
  return <ManagedTemplateEditor key={code} mode="configuration" code={code} />
}

/** Alias tên cũ (HRM/Acc Host) — cùng page Platform. */
export const ImportExportTemplateCreatePage = ManagedTemplateCreatePage
export const ImportExportTemplateEditPage = ManagedTemplateEditPage
export const ImportExportTemplateConfigurationPage = ManagedTemplateConfigurationPage
