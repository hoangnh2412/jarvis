import { useEffect, useMemo, useRef, useState, type ChangeEvent, type FormEvent } from 'react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import {
  Button,
  Card,
  ConfirmDialog,
  FieldSelect,
  getErrorMessage,
  InputText,
  Label,
  notify,
} from '@platform/core'
import { MappingTable } from '../components/MappingTable'
import { ManagedTemplateFileField } from '../components/ManagedTemplateFileField'
import { ImportExportPageShell } from '../components/PageShell'
import {
  btnOutlinedClass,
  btnPrimaryClass,
  fieldInputClass,
} from '../components/fieldStyles'
import {
  getImportExportEntityFields,
  listImportExportEntities,
  parseExcelHeaders,
} from '../services'
import {
  getManagedTemplate,
  saveManagedTemplate,
  type TemplateDefinition,
} from '../services/managedTemplates'
import { getManagedTemplateRuntime } from '../services/managedTemplateRuntime'
import type {
  ColumnMapping,
  ImportExportEntitySummary,
  ImportExportFieldSchema,
} from '../types'
import { getManagedTemplateEditorSchema } from '../validation/managedTemplateForm'
import './managedTemplateEditor.css'

export type ManagedTemplateEditorProps = {
  mode: 'create' | 'metadata' | 'configuration'
  code?: string
}

const emptyDefinition = (): TemplateDefinition => ({
  code: '', name: '', fileName: '', mappings: [], sheets: [], headerRow: 1, startRow: 2,
})

const contractFieldLabels: Record<string, string> = {
  EmployeeName: 'Họ và tên',
  EmployeeCode: 'Mã nhân viên',
  ContractNumber: 'Số hợp đồng',
  SigningDate: 'Ngày ký',
  ContractName: 'Tên hợp đồng',
  ContractType: 'Loại hợp đồng',
  ContractTerm: 'Thời hạn hợp đồng',
  WorkForm: 'Hình thức làm việc',
  EffectiveFrom: 'Ngày có hiệu lực',
  EffectiveTo: 'Ngày hết hạn',
  BasicSalary: 'Lương cơ bản (VNĐ)',
  InsuranceSalary: 'Lương đóng bảo hiểm (VNĐ)',
  SalaryPercentage: 'Tỷ lệ hưởng lương',
  CompanyRepresentative: 'Người đại diện công ty ký',
  MohStatus: 'Trạng thái HĐLĐ trên Bộ Nội vụ',
  Summary: 'Trích yếu',
  Note: 'Ghi chú',
}

export function ManagedTemplateEditor({ mode, code = '' }: ManagedTemplateEditorProps) {
  const fieldDisplayOverrides =
    getManagedTemplateRuntime()?.fieldDisplayNameOverrides ?? contractFieldLabels
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const settingKey = mode === 'metadata' ? null : searchParams.get('settingKey')
  const settingMatch = settingKey && /^ImportExport\.(.+)\.(?:Import|Export)TemplateCode$/i.exec(settingKey)
  const templateCode = mode === 'create' && settingMatch ? searchParams.get('templateCode')?.trim() : null
  const shortcutError = mode === 'create' && settingKey && (!settingMatch || !templateCode)
    ? 'Không xác định được mã mẫu hoặc đối tượng dữ liệu từ cấu hình ImportExport.' : ''
  const [definition, setDefinition] = useState<TemplateDefinition>(() => ({
    ...emptyDefinition(),
    ...(templateCode && settingMatch ? { code: templateCode, entityKey: settingMatch[1] } : {}),
  }))
  const [fileId, setFileId] = useState<string>()
  const [documentId, setDocumentId] = useState<string>()
  const [templateId, setTemplateId] = useState<string>()
  const [file, setFile] = useState<File>()
  const [saving, setSaving] = useState(false)
  const [submitted, setSubmitted] = useState(false)
  const [loading, setLoading] = useState(mode !== 'create')
  const [loadFailed, setLoadFailed] = useState(Boolean(shortcutError))
  const [entityError, setEntityError] = useState('')
  const [entities, setEntities] = useState<ImportExportEntitySummary[]>([])
  const [fieldSchemas, setFieldSchemas] = useState<Record<string, ImportExportFieldSchema>>({})
  const [loadingFields, setLoadingFields] = useState(false)
  const [confirmMappings, setConfirmMappings] = useState(false)
  const [lockedFieldNames, setLockedFieldNames] = useState<string[]>([])
  const mappingTableRef = useRef<HTMLDivElement>(null)
  const [legacyEntityNotice, setLegacyEntityNotice] = useState(false)
  const legacyInferenceAttempted = useRef(false)

  useEffect(() => {
    if (mode === 'create') return
    let cancelled = false
    void getManagedTemplate(code).then((managed) => {
      if (cancelled) return
      const firstSheet = managed.definition.sheets?.[0]
      setDefinition({
        ...managed.definition,
        entityKey: settingMatch ? settingMatch[1] : managed.definition.entityKey,
        sheetName: firstSheet?.sheetName ?? managed.definition.sheetName,
        mappings: firstSheet?.mappings ?? managed.definition.mappings,
        sheets: [],
      })
      setFileId(managed.dmsId ?? undefined)
      setDocumentId(managed.dmsId ?? undefined)
      setTemplateId(managed.id)
    }).catch((cause) => {
      if (cancelled) return
      setLoadFailed(true)
      notify.error(getErrorMessage(cause, 'Không tải được mẫu Excel.'))
    })
      .finally(() => { if (!cancelled) setLoading(false) })
    return () => { cancelled = true }
  }, [code, mode, settingMatch?.[1]])

  useEffect(() => {
    if (mode === 'metadata') return
    let cancelled = false
    void listImportExportEntities().then((items) => {
      if (cancelled) return
      setEntities(items)
      if (settingMatch) {
        const entity = items.find((item) => item.key.toLowerCase() === settingMatch[1].toLowerCase())
        if (entity) setDefinition((current) => ({ ...current, entityKey: entity.key }))
        else {
          setEntityError('Đối tượng dữ liệu của Setting không có trong danh sách ImportExport.')
          setLoadFailed(true)
        }
      }
    }).catch((cause) => {
      if (cancelled) return
      notify.error(getErrorMessage(cause, 'Không tải được danh sách đối tượng.'))
      if (settingMatch) {
        setEntityError('Không kiểm tra được Đối tượng dữ liệu của Setting. Vui lòng tải lại trang.')
        setLoadFailed(true)
      }
    })
    return () => { cancelled = true }
  }, [mode, settingMatch?.[1]])

  const update = <K extends keyof TemplateDefinition>(key: K, value: TemplateDefinition[K]) =>
    setDefinition((current) => ({ ...current, [key]: value }))

  useEffect(() => {
    if (mode === 'metadata' || loading) return
    const entityKey = definition.entityKey?.trim()
    let cancelled = false
    setFieldSchemas({})
    if (entityKey) {
      setLoadingFields(true)
      void getImportExportEntityFields(entityKey).then((fields) => {
        if (!cancelled) setFieldSchemas(Object.fromEntries(fields.map((field) => [field.name, field])))
      }).catch((cause) => {
        if (!cancelled) notify.error(getErrorMessage(cause, 'Không tải được các trường của đối tượng.'))
      }).finally(() => { if (!cancelled) setLoadingFields(false) })
    }
    return () => { cancelled = true }
  }, [definition.entityKey, loading, mode])

  useEffect(() => {
    if (mode !== 'configuration' || loading || definition.entityKey || entities.length === 0 || legacyInferenceAttempted.current) return
    legacyInferenceAttempted.current = true
    let cancelled = false
    setLoadingFields(true)
    void (async () => {
      if (entities.length === 1) {
        setDefinition((current) => current.entityKey ? current : { ...current, entityKey: entities[0].key })
        return
      }
      const fieldNames = new Set(
        definition.mappings
          .map((mapping) => mapping.fieldName.trim().toLowerCase())
          .filter(Boolean),
      )
      if (fieldNames.size === 0) {
        setLegacyEntityNotice(true)
        return
      }
      const results = await Promise.allSettled(entities.map(async (entity) => ({
        key: entity.key, fields: await getImportExportEntityFields(entity.key),
      })))
      if (cancelled) return
      const matches = results.flatMap((result) => {
        if (result.status !== 'fulfilled') return []
        const { key, fields } = result.value
        const available = new Set(fields.map((field) => field.name.trim().toLowerCase()))
        return [...fieldNames].every((name) => available.has(name)) ? [key] : []
      })
      if (matches.length === 1)
        setDefinition((current) => current.entityKey ? current : { ...current, entityKey: matches[0] })
      else setLegacyEntityNotice(true)
    })().finally(() => { if (!cancelled) setLoadingFields(false) })
    return () => { cancelled = true }
  }, [definition.entityKey, definition.mappings, entities, loading, mode])

  const entityKeyNormalized = definition.entityKey?.trim().toLowerCase() ?? ''
  const isContractEntity =
    entityKeyNormalized === 'contract' || entityKeyNormalized === 'hrm.contract' || entityKeyNormalized.endsWith('.contract')
  const backendFieldNames = Object.keys(fieldSchemas)
  const knownOverrideNames = Object.keys(fieldDisplayOverrides)
  const orderedFieldNames = isContractEntity
    ? [
        ...knownOverrideNames.filter((name) => backendFieldNames.some((field) => field.toLowerCase() === name.toLowerCase())),
        ...backendFieldNames.filter((name) => !knownOverrideNames.some((field) => field.toLowerCase() === name.toLowerCase())),
      ]
    : backendFieldNames
  const fieldsByName = new Map(Object.values(fieldSchemas).map((field) => [field.name.toLowerCase(), field]))
  const orderedFields = orderedFieldNames
    .map((name) => fieldsByName.get(name.toLowerCase()))
    .filter((field): field is ImportExportFieldSchema => Boolean(field))

  // Excel headers lưu lại để COLUMN dùng dropdown
  const [excelHeaders, setExcelHeaders] = useState<string[]>([])

  const fillMappings = async () => {
    if (!file) {
      notify.error('Vui lòng tải lên tệp mẫu Excel trước khi tự điền cột.')
      setConfirmMappings(false)
      return
    }

    try {
      // BE đọc Excel headers + lấy field schemas + match → trả tất cả mappings
      const result = await parseExcelHeaders(
        file,
        definition.headerRow,
        definition.sheetName ?? undefined,
        definition.entityKey ?? undefined,
      )

      if (result.sheetName && !definition.sheetName) {
        update('sheetName', result.sheetName)
      }

      if (result.mappings.length === 0) {
        notify.error('Không tìm thấy dữ liệu từ file Excel hoặc đối tượng dữ liệu.')
        setConfirmMappings(false)
        return
      }

      // Lưu Excel headers cho dropdown COLUMN
      setExcelHeaders(result.mappings.filter((m) => m.columnName).map((m) => m.columnName!))

      // Chuyển BE response → ColumnMapping[]
      const mappings: ColumnMapping[] = result.mappings.map((m) => ({
        columnName: m.columnName ?? '',
        fieldName: m.fieldName ?? '',
        required: m.required,
        unique: m.unique,
        regex: m.regex ?? null,
        minLength: m.minLength ?? null,
        maxLength: m.maxLength ?? null,
        min: m.min ?? null,
        max: m.max ?? null,
      }))

      update('mappings', mappings)
      setLockedFieldNames(mappings.filter((m) => m.fieldName).map((m) => m.fieldName))
    } catch (cause) {
      notify.error(getErrorMessage(cause, 'Không đọc được tiêu đề từ file Excel.'))
    }
    setConfirmMappings(false)
  }

  const mappingFieldSchemas = { ...fieldSchemas }
  if (isContractEntity) {
    for (const [fieldName, displayName] of Object.entries(fieldDisplayOverrides)) {
      const schema = mappingFieldSchemas[fieldName]
      if (schema) mappingFieldSchemas[fieldName] = { ...schema, displayName }
    }
  }
  if (definition.entityKey && Object.keys(fieldSchemas).length > 0) {
    for (const mapping of definition.mappings) {
      if (mapping.fieldName && !mappingFieldSchemas[mapping.fieldName]) {
        mappingFieldSchemas[mapping.fieldName] = Object.values(fieldSchemas).find((field) =>
          field.name.trim().toLowerCase() === mapping.fieldName.trim().toLowerCase(),
        ) ?? {
          name: mapping.fieldName, displayName: mapping.fieldName,
          dataType: 'unknown', clrType: '', required: false, isNumeric: false,
        }
      }
    }
  }
  const backendFieldOrderIndex = new Map(orderedFieldNames.map((fieldName, index) => [fieldName.toLowerCase(), index]))
  const orderedMappingEntries = definition.mappings
    .map((mapping, sourceIndex) => ({ mapping, sourceIndex }))
    .sort((left, right) => {
      const leftIndex = backendFieldOrderIndex.get(left.mapping.fieldName.trim().toLowerCase()) ?? Number.MAX_SAFE_INTEGER
      const rightIndex = backendFieldOrderIndex.get(right.mapping.fieldName.trim().toLowerCase()) ?? Number.MAX_SAFE_INTEGER
      return leftIndex - rightIndex || left.sourceIndex - right.sourceIndex
    })
  useEffect(() => {
    const entityFields = new Set(Object.keys(fieldSchemas).map((name) => name.trim().toLowerCase()))
    const filledFields = new Set(lockedFieldNames.map((name) => name.trim().toLowerCase()))
    const fieldInputs = mappingTableRef.current?.querySelectorAll<HTMLInputElement>('tbody tr td:nth-child(2) input')
    fieldInputs?.forEach((input, index) => {
      const fieldName = orderedMappingEntries[index]?.mapping.fieldName.trim().toLowerCase()
      input.setAttribute('aria-required', 'true')
      input.readOnly = Boolean(fieldName && (filledFields.has(fieldName) || (mode === 'configuration' && entityFields.has(fieldName))))
      if (input.readOnly) input.setAttribute('aria-readonly', 'true')
      else input.removeAttribute('aria-readonly')
    })
  }, [fieldSchemas, lockedFieldNames, mode, orderedMappingEntries])
  const selectedEntityKey = entities.find((entity) =>
    entity.key.toLowerCase() === definition.entityKey?.trim().toLowerCase(),
  )?.key ?? definition.entityKey ?? null
  const entityOptions = definition.entityKey && !entities.some((entity) =>
    entity.key.toLowerCase() === definition.entityKey?.trim().toLowerCase(),
  ) ? [{ label: definition.entityKey, value: definition.entityKey }, ...entities.map((entity) => ({ label: entity.displayName, value: entity.key }))]
    : entities.map((entity) => ({ label: entity.displayName, value: entity.key }))

  const needsFileSelection = !fileId && !definition.location
  const storedFileVisible = !file && Boolean(fileId || definition.fileName)

  const validation = useMemo(() => getManagedTemplateEditorSchema(mode).safeParse({
    ...definition,
    file: Boolean(file) || !needsFileSelection,
    fileName: file?.name ?? definition.fileName,
  }), [definition, file, needsFileSelection, mode])
  const validationErrors: Record<string, string> = {}
  if (submitted && !validation.success) {
    for (const issue of validation.error.issues)
      validationErrors[issue.path.join('.')] ??= issue.message
  }
  const fieldError = (field: string) => validationErrors[field]
    ? <p id={`template-error-${field}`} role="alert" className="m-0 mt-1.5 text-xs text-red-600">{validationErrors[field]}</p>
    : null
  const fieldValidation = (field: string) => ({
    'aria-invalid': Boolean(validationErrors[field]),
    'aria-describedby': validationErrors[field] ? `template-error-${field}` : undefined,
  })
  const mappingRowErrors = orderedMappingEntries.map(({ sourceIndex }) => ({
    columnName: validationErrors[`mappings.${sourceIndex}.columnName`]
      ? { type: 'zod', message: validationErrors[`mappings.${sourceIndex}.columnName`] } : undefined,
  }))
  const mappingFieldErrors = Object.entries(validationErrors)
    .filter(([path]) => /^mappings\.\d+\.fieldName$/.test(path))
    .map(([path, message]) => {
      const sourceIndex = Number(path.split('.')[1])
      return { path, message, rowIndex: orderedMappingEntries.findIndex((entry) => entry.sourceIndex === sourceIndex) }
    })
  useEffect(() => {
    const fieldInputs = mappingTableRef.current?.querySelectorAll<HTMLInputElement>('tbody tr td:nth-child(2) input')
    fieldInputs?.forEach((input, index) => {
      const error = mappingFieldErrors.find((item) => item.rowIndex === index)
      const cell = input.closest('td')
      if (error) {
        input.setAttribute('aria-invalid', 'true')
        input.setAttribute('aria-describedby', `template-mapping-field-error-${index}`)
        cell?.setAttribute('data-field-error', error.message)
      } else {
        input.removeAttribute('aria-invalid')
        input.removeAttribute('aria-describedby')
        cell?.removeAttribute('data-field-error')
      }
    })
  }, [mappingFieldErrors, orderedMappingEntries])

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    setSubmitted(true)
    if (!validation.success) return
    const mappings = orderedMappingEntries.map(({ mapping }) => mapping)
    setSaving(true)
    try {
      const saved = await saveManagedTemplate({
        ...definition,
        code: code || validation.data.code,
        name: validation.data.name,
        fileName: file?.name ?? definition.fileName,
        mappings,
        sheets: [],
      }, file, fileId, templateId)
      setFileId(saved.dmsId ?? undefined)
      setDocumentId(saved.dmsId ?? undefined)
      setDefinition(saved.definition)
      notify.success('Đã lưu mẫu Excel.')
      // Caller (HRM/Acc/…) truyền returnTo trên query — editor không hardcode path module.
      const returnTo = searchParams.get('returnTo')
      if (returnTo && returnTo.startsWith('/') && !returnTo.startsWith('//')) {
        navigate(returnTo)
      } else {
        navigate(-1)
      }
    } catch (cause) {
      notify.error(getErrorMessage(cause, 'Không lưu được mẫu Excel.'))
    } finally {
      setSaving(false)
    }
  }

  const title = mode === 'create' ? 'Tạo mẫu Excel'
    : mode === 'metadata' ? 'Sửa thông tin mẫu Excel' : `Cấu hình mẫu Excel: ${code}`
  const description = mode === 'metadata' ? undefined : 'Thiết lập tệp mẫu, dòng dữ liệu và các cột tương ứng.'

  return (
    <>
    <form onSubmit={(event) => void submit(event)} className="template-editor-form flex h-full min-h-0 flex-col" noValidate>
    <ImportExportPageShell
      title={title}
      description={description}
      className="px-4 py-4 sm:px-6"
      headerActions={<>
        <Button type="button" unstyled className={btnOutlinedClass} onClick={() => navigate(-1)}>
          Hủy
        </Button>
        <Button type="submit" unstyled className={btnPrimaryClass} disabled={saving || loading || loadFailed}>
          {saving ? 'Đang lưu…' : 'Lưu'}
        </Button>
      </>}
    >
      {loading ? <p role="status">Đang tải...</p> : <>
        {loadFailed ? <p role="alert">{shortcutError || entityError || 'Không tải được mẫu Excel. Vui lòng tải lại trang.'}</p> : null}
        <div>
          <Card.Root className="mx-auto w-full max-w-8xl rounded-xl border border-line bg-white shadow-sm">
            <Card.Body className="space-y-4 p-5 sm:p-6">
              {mode !== 'configuration' ? <div className="grid gap-4 sm:grid-cols-2">
                <div>
                  <Label htmlFor="template-code" className="mb-1.5 block text-sm font-medium text-slate-700">Mã mẫu <span className="text-red-600" aria-hidden="true">*</span></Label>
                  <InputText {...fieldValidation('code')} id="template-code" required unstyled className={fieldInputClass} value={definition.code}
                    disabled={mode !== 'create' || Boolean(settingMatch)} onChange={(event: ChangeEvent<HTMLInputElement>) => update('code', event.target.value)} />
                    {fieldError('code')}
                </div>
                <div>
                  <Label htmlFor="template-name" className="mb-1.5 block text-sm font-medium text-slate-700">Tên mẫu <span className="text-red-600" aria-hidden="true">*</span></Label>
                  <InputText {...fieldValidation('name')} id="template-name" required unstyled className={fieldInputClass} value={definition.name}
                    onChange={(event: ChangeEvent<HTMLInputElement>) => update('name', event.target.value)} />
                    {fieldError('name')}
                </div>
              </div> : null}

              {mode !== 'metadata' ? <>

                <div>
                  <Label htmlFor="template-file" className="mb-1.5 block text-sm font-medium text-slate-700">
                    Tệp mẫu (.xlsx / .xls) <span className="text-red-600" aria-hidden="true">*</span>
                  </Label>
                  <ManagedTemplateFileField
                    fileName={file?.name ?? definition.fileName}
                    documentId={documentId || fileId}
                    disabled={saving}
                    invalid={Boolean(validationErrors.file)}
                    className={[
                      storedFileVisible ? 'template-stored-file-upload' : '',
                      validationErrors.file ? 'template-file-upload-invalid' : '',
                    ].filter(Boolean).join(' ')}
                    onUploaded={({ file: nextFile, documentId: nextDocumentId }) => {
                      setFile(nextFile)
                      setDefinition((current) => ({ ...current, fileName: nextFile.name }))
                      setFileId(nextDocumentId)
                      setDocumentId(nextDocumentId)
                      // Tự điền Tên trang tính = sheet đầu tiên của file Excel
                      void parseExcelHeaders(nextFile, definition.headerRow).then((result) => {
                        if (result.sheetName) {
                          setDefinition((current) => current.sheetName ? current : { ...current, sheetName: result.sheetName })
                        }
                      }).catch(() => { /* ignore — user sẽ nhập tay */ })
                    }}
                    onCleared={() => {
                      setFile(undefined)
                      setFileId(undefined)
                      setDocumentId(undefined)
                      update('sheetName', null)
                      update('mappings', [])
                      setLockedFieldNames([])
                      setExcelHeaders([])
                    }}
                  />
                  {fieldError('file')}
                </div>


                <div className="grid gap-4 sm:grid-cols-2">
                  <div>
                    <Label htmlFor="template-sheet" className="mb-1.5 block text-sm font-medium text-slate-700">Tên trang tính</Label>
                    <InputText id="template-sheet" unstyled className={fieldInputClass} value={definition.sheetName ?? ''}
                      disabled readOnly />
                    <p className="m-0 mt-1.5 text-xs text-mute">Tự động lấy từ sheet đầu tiên của file Excel đã tải lên.</p>
                  </div>
                  <div>
                    <Label htmlFor="template-entity" className="mb-1.5 block text-sm font-medium text-slate-700">
                      Đối tượng dữ liệu
                    </Label>
                    <div className="flex flex-wrap items-start gap-2">
                      <div className="min-w-0 flex-1">
                        <FieldSelect
                          key={`${selectedEntityKey ?? ''}:${entityOptions.length}`}
                          value={selectedEntityKey}
                          options={entityOptions}
                          onChange={(entityKey) => {
                            update('entityKey', entityKey || null)
                            setLegacyEntityNotice(false)
                            setLockedFieldNames([])
                          }}
                          className="template-entity-select-trigger !h-11 !rounded-xl !px-3.5 !text-sm"
                          placeholder="— Chọn đối tượng —"
                          disabled={loadingFields || entities.length === 0 || Boolean(settingMatch)}
                        />
                      </div>
                      <Button type="button" unstyled className={`${btnOutlinedClass} !h-11 !rounded-xl`}
                        disabled={loadingFields || Object.keys(fieldSchemas).length === 0 || !file}
                        onClick={() => definition.mappings.length > 0 ? setConfirmMappings(true) : void fillMappings()}>
                        Tự điền cột
                      </Button>
                    </div>
                    {loadingFields ? <p className="m-0 mt-1.5 text-xs text-mute">Đang tải cấu trúc dữ liệu...</p> : null}
                    {legacyEntityNotice ? <p className="m-0 mt-1.5 text-xs text-amber-700">Mẫu cũ chưa lưu đối tượng dữ liệu. Chọn đối tượng để áp dụng đúng điều kiện cho các cột tương ứng.</p> : null}
                  </div>
                </div>
                <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
                  <div>
                    <Label htmlFor="template-header-row" className="mb-1.5 block text-sm font-medium text-slate-700">Dòng tiêu đề <span className="text-red-600" aria-hidden="true">*</span></Label>
                    <InputText {...fieldValidation('headerRow')} id="template-header-row" required unstyled type="number" min={1} step={1} className={fieldInputClass}
                      value={definition.headerRow} onChange={(event: ChangeEvent<HTMLInputElement>) => update('headerRow', Number(event.target.value))} />
                    {fieldError('headerRow')}
                  </div>
                  <div>
                    <Label htmlFor="template-start-row" className="mb-1.5 block text-sm font-medium text-slate-700">Dòng bắt đầu dữ liệu <span className="text-red-600" aria-hidden="true">*</span></Label>
                    <InputText {...fieldValidation('startRow')} id="template-start-row" required unstyled type="number" min={definition.headerRow + 1} step={1} className={fieldInputClass}
                      value={definition.startRow} onChange={(event: ChangeEvent<HTMLInputElement>) => update('startRow', Number(event.target.value))} />
                    {fieldError('startRow')}
                  </div>
                  <div>
                    <Label htmlFor="template-row-count" className="mb-1.5 block text-sm font-medium text-slate-700">Số dòng dữ liệu</Label>
                    <InputText {...fieldValidation('rowCount')} id="template-row-count" unstyled type="number" min={1} className={fieldInputClass}
                      placeholder="Không bắt buộc" value={definition.rowCount ?? ''}
                      onChange={(event: ChangeEvent<HTMLInputElement>) => update('rowCount', event.target.value === '' ? null : Number(event.target.value))} />
                    {fieldError('rowCount')}
                  </div>
                </div>
                <div ref={mappingTableRef} className={`template-required-mappings${validationErrors.mappings ? ' template-mappings-invalid' : ''}`}>
                  <MappingTable value={orderedMappingEntries.map(({ mapping }) => mapping)}
                    onChange={(mappings) => update('mappings', mappings.map((mapping) => {
                      const schema = Object.values(fieldSchemas).find((field) =>
                        field.name.trim().toLowerCase() === mapping.fieldName.trim().toLowerCase(),
                      )
                      return schema?.required ? { ...mapping, required: true } : mapping
                    }))}
                    fieldSchemas={mappingFieldSchemas} excelHeaders={excelHeaders} rowErrors={mappingRowErrors}
                    disabled={loadingFields || !file || (mode === 'configuration' && (!definition.entityKey || Object.keys(fieldSchemas).length === 0))} />
                </div>
                  {fieldError('mappings')}
                  {mappingFieldErrors.map(({ path, message, rowIndex }) => <p key={path} id={`template-mapping-field-error-${rowIndex}`} role="alert" className="sr-only">
                    Dòng {rowIndex + 1} — Trường dữ liệu: {message}
                  </p>)}
                </> : null}
            </Card.Body>
          </Card.Root>
        </div>
      </>}
    </ImportExportPageShell>
    </form>
    <ConfirmDialog open={confirmMappings} onClose={() => setConfirmMappings(false)}
      onConfirm={() => void fillMappings()} title="Thay thế các cột tương ứng?"
      description="Thay thế cấu hình cột hiện tại bằng các trường của đối tượng dữ liệu đã chọn?"
      confirmText="Thay thế" />
  </>
  )
}
