export type ManagedTemplateUploadResult = {
  documentId: string
  fileStorageEntryId?: string
}

export type ManagedTemplateRuntime = {
  /** Upload file mẫu qua DMS documents API — Host/DMS gắn implementation. */
  uploadDocument: (
    file: File,
    entityType: string,
  ) => Promise<ManagedTemplateUploadResult>
  destroyDocument?: (documentId: string) => Promise<void>
  /** entityType gửi DMS — mặc định importexport-templates. */
  documentEntityType?: string
  /** Nhãn cột theo entity (vd. Contract) — optional. */
  fieldDisplayNameOverrides?: Record<string, string>
}

let runtime: ManagedTemplateRuntime | null = null

export function configureManagedTemplates(next: ManagedTemplateRuntime): void {
  runtime = {
    ...next,
    documentEntityType:
      next.documentEntityType?.trim() || 'importexport-templates',
  }
}

export function requireManagedTemplateRuntime(): Required<
  Pick<ManagedTemplateRuntime, 'uploadDocument' | 'documentEntityType'>
> &
  ManagedTemplateRuntime {
  if (!runtime?.uploadDocument) {
    throw new Error(
      'Chưa configureManagedTemplates({ uploadDocument }). Gọi từ Host trước khi mở editor mẫu.',
    )
  }
  return {
    ...runtime,
    uploadDocument: runtime.uploadDocument,
    documentEntityType: runtime.documentEntityType ?? 'importexport-templates',
  }
}

export function getManagedTemplateRuntime(): ManagedTemplateRuntime | null {
  return runtime
}
