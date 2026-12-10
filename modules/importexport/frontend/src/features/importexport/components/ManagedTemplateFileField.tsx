import { useState } from 'react'
import { KitFileUpload, getErrorMessage, notify } from '@platform/core'
import type { UseFileUploadChangeEvent } from '@primereact/types/headless/fileupload'
import { requireManagedTemplateRuntime } from '../services/managedTemplateRuntime'

export type ManagedTemplateFileFieldProps = {
  fileName?: string
  documentId?: string
  disabled?: boolean
  invalid?: boolean
  className?: string
  onUploaded: (result: {
    file: File
    documentId: string
    fileStorageEntryId?: string
  }) => void
  onCleared?: () => void
}

/**
 * Chọn file → upload DMS documents (qua configureManagedTemplates) → trả DocumentId.
 */
export function ManagedTemplateFileField({
  fileName,
  documentId,
  disabled,
  invalid,
  className,
  onUploaded,
  onCleared,
}: ManagedTemplateFileFieldProps) {
  const [uploading, setUploading] = useState(false)
  const stored = Boolean(documentId || fileName)

  const handleChange = (event: UseFileUploadChangeEvent) => {
    const next = event.acceptedFiles?.[0]
    if (!next) {
      onCleared?.()
      return
    }
    let runtime
    try {
      runtime = requireManagedTemplateRuntime()
    } catch (error) {
      notify.error(getErrorMessage(error, 'Chưa gắn upload DMS cho editor mẫu.'))
      onCleared?.()
      return
    }
    setUploading(true)
    void runtime
      .uploadDocument(next, runtime.documentEntityType ?? 'importexport-templates')
      .then((uploaded) => {
        if (!uploaded?.documentId?.trim()) {
          throw new Error('DMS không trả documentId sau khi upload.')
        }
        onUploaded({
          file: next,
          documentId: uploaded.documentId,
          fileStorageEntryId: uploaded.fileStorageEntryId,
        })
      })
      .catch((error) => {
        notify.error(getErrorMessage(error, 'Không tải được tệp mẫu lên DMS.'))
        onCleared?.()
      })
      .finally(() => setUploading(false))
  }

  return (
    <div className={className}>
      {stored && !uploading ? (
        <p className="m-0 mb-2 truncate text-sm text-slate-700">
          {fileName || 'Tệp mẫu đã lưu'}
        </p>
      ) : null}
      <KitFileUpload
        mode="advanced"
        uploadMode="single"
        accept=".xlsx,.xls"
        fileLimit={1}
        maxFileSize={Number.MAX_SAFE_INTEGER}
        disabled={disabled || uploading}
        invalid={invalid}
        dropzoneTitle={stored ? 'Chọn tệp khác để thay thế' : 'Kéo thả tệp mẫu vào đây'}
        dropzoneHint={stored ? '' : 'hoặc bấm để chọn từ máy'}
        limitsText="Định dạng: .xlsx, .xls"
        showUploadButton={false}
        showClearButton={false}
        onChange={handleChange}
      />
      {uploading ? <p className="m-0 mt-1.5 text-xs text-slate-500">Đang tải lên DMS…</p> : null}
    </div>
  )
}
