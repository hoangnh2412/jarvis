import { Plus, Trash2 } from 'lucide-react'
import { useMemo, useState, type ChangeEvent } from 'react'
import type { FieldError } from 'react-hook-form'
import { Button, Card, FeatureDialog, InputText, SearchableSelect, ToggleSwitch } from '@platform/core'
import type { ColumnMapping, ImportExportFieldSchema } from '../types'
import {
  btnPrimaryCompactClass,
  btnTextClass,
  fieldInputCompactClass,
  fieldInputCompactInvalidClass,
} from './fieldStyles'

export type MappingRowErrors = Array<
  | {
      columnName?: FieldError
      fieldName?: FieldError
    }
  | undefined
>

export type MappingTableProps = {
  value: ColumnMapping[]
  onChange: (next: ColumnMapping[]) => void
  disabled?: boolean
  fieldSchemas?: Record<string, ImportExportFieldSchema>
  /** Excel headers cho dropdown COLUMN — trống thì COLUMN là text input. */
  excelHeaders?: string[]
  /** Per-row errors from react-hook-form (`errors.mappings`) after submit */
  rowErrors?: MappingRowErrors
}

/** RHF + zod có thể trả array hoặc object keyed by index */
export function normalizeMappingRowErrors(
  errors: MappingRowErrors | Record<number, MappingRowErrors[number]> | undefined,
): MappingRowErrors | undefined {
  if (!errors) return undefined
  if (Array.isArray(errors)) return errors

  const rows: MappingRowErrors = []
  for (const [key, row] of Object.entries(errors)) {
    if (!/^\d+$/.test(key) || !row || typeof row !== 'object') continue
    rows[Number(key)] = row as MappingRowErrors[number]
  }
  return rows.length > 0 ? rows : undefined
}

function columnNameError(
  rowErrors: MappingRowErrors | undefined,
  index: number,
): string | undefined {
  if (!Array.isArray(rowErrors)) return undefined
  const message = rowErrors[index]?.columnName?.message
  return typeof message === 'string' && message.trim() !== '' ? message : undefined
}

function mappingFromSchema(field: ImportExportFieldSchema): ColumnMapping {
  return {
    columnName: field.displayName || field.name,
    fieldName: field.name,
    required: field.required,
    unique: false,
    regex: field.regex ?? null,
    minLength: field.minLength ?? null,
    maxLength: field.maxLength ?? null,
    min: field.isNumeric ? (field.min ?? null) : null,
    max: field.isNumeric ? (field.max ?? null) : null,
  }
}

function parseOptionalNumber(raw: string): number | null {
  const trimmed = raw.trim()
  if (trimmed === '') return null
  const n = Number(trimmed)
  return Number.isFinite(n) ? n : null
}

/** Chưa nạp schema → không suy đoán được kiểu, mở cả rule text và numeric. */
function isTextField(schema: ImportExportFieldSchema | undefined): boolean {
  if (!schema) return true
  return schema.dataType === 'string' || schema.dataType === 'enum'
}

function isNumericField(schema: ImportExportFieldSchema | undefined): boolean {
  if (!schema) return true
  return schema.isNumeric
}

function resolveFieldSchema(
  schemas: Record<string, ImportExportFieldSchema> | undefined,
  fieldName: string,
): ImportExportFieldSchema | undefined {
  if (!schemas || !fieldName.trim()) return undefined
  if (schemas[fieldName]) return schemas[fieldName]
  const lower = fieldName.trim().toLowerCase()
  return Object.values(schemas).find(
    (schema) => schema.name.trim().toLowerCase() === lower,
  )
}

function MappingToggle({
  checked,
  disabled,
  ariaLabel,
  onCheckedChange,
}: {
  checked: boolean
  disabled?: boolean
  ariaLabel: string
  onCheckedChange: (checked: boolean) => void
}) {
  return (
    <ToggleSwitch.Root
      checked={checked}
      disabled={disabled}
      onCheckedChange={(e: { checked: boolean }) => onCheckedChange(e.checked)}
      className="relative inline-flex h-5 w-9 shrink-0"
      inputClassName="absolute inset-0 z-10 m-0 h-full w-full cursor-pointer appearance-none opacity-0 disabled:cursor-not-allowed"
      ariaLabel={ariaLabel}
    >
      <ToggleSwitch.Control className="pointer-events-none relative inline-flex h-5 w-9 items-center rounded-full bg-slate-200 transition-colors data-[checked]:bg-teal-700">
        <ToggleSwitch.Handle className="absolute left-0.5 top-0.5 h-4 w-4 rounded-full bg-white shadow transition-transform data-[checked]:translate-x-4" />
      </ToggleSwitch.Control>
    </ToggleSwitch.Root>
  )
}

function FieldPickerDialog({
  open,
  onClose,
  entityFields,
  usedFieldNames,
  onConfirm,
}: {
  open: boolean
  onClose: () => void
  entityFields: ImportExportFieldSchema[]
  usedFieldNames: Set<string>
  onConfirm: (selected: ImportExportFieldSchema[]) => void
}) {
  const [pendingSelection, setPendingSelection] = useState<Set<string>>(new Set())

  // Reset selection when dialog opens
  const prevOpen = useState(open)[0]
  useMemo(() => {
    if (open && !prevOpen) setPendingSelection(new Set())
  }, [open])

  // All fields: checked = already in mapping (disabled) OR pending selection
  const isUsed = (name: string) => usedFieldNames.has(name.trim().toLowerCase())
  const isChecked = (field: ImportExportFieldSchema) =>
    isUsed(field.name) || pendingSelection.has(field.name)

  const toggleField = (field: ImportExportFieldSchema) => {
    if (isUsed(field.name)) return // already in mapping, don't toggle
    setPendingSelection((prev) => {
      const next = new Set(prev)
      if (next.has(field.name)) next.delete(field.name)
      else next.add(field.name)
      return next
    })
  }

  const handleConfirm = () => {
    const selected = entityFields.filter((f) => pendingSelection.has(f.name))
    onConfirm(selected)
    setPendingSelection(new Set())
  }

  return (
    <FeatureDialog
      open={open}
      onClose={() => { setPendingSelection(new Set()); onClose() }}
      title="Thêm cột từ đối tượng dữ liệu"
      description={`Chọn field cần thêm vào mapping. Field đã có trong bảng hiện checkbox đã chọn.`}
      size="lg"
      cancelLabel="Đóng"
      footer={
        <div className="flex w-full items-center justify-between gap-3">
          <span className="text-xs text-mute">
            {pendingSelection.size > 0
              ? `Đã chọn thêm ${pendingSelection.size} field`
              : `${usedFieldNames.size}/${entityFields.length} field đang dùng`}
          </span>
          <div className="flex items-center gap-2">
            <Button type="button" unstyled className={btnTextClass} onClick={() => { setPendingSelection(new Set()); onClose() }}>
              Đóng
            </Button>
            <Button
              type="button"
              unstyled
              className={btnPrimaryCompactClass}
              disabled={pendingSelection.size === 0}
              onClick={handleConfirm}
            >
              Thêm {pendingSelection.size > 0 ? `(${pendingSelection.size})` : ''}
            </Button>
          </div>
        </div>
      }
    >
      {entityFields.length === 0 ? (
        <p className="m-0 text-sm text-mute">
          Chưa có schema entity. Chọn đối tượng dữ liệu rồi thử lại.
        </p>
      ) : (
        <div className="overflow-x-auto">
          <table className="w-full border-collapse text-left text-sm">
            <thead>
              <tr className="border-b border-line bg-slate-50/80 text-xs font-semibold uppercase tracking-wide text-mute">
                <th className="w-10 px-3 py-2 text-center">#</th>
                <th className="px-3 py-2">Tên hiển thị</th>
                <th className="px-3 py-2 font-mono">Field name</th>
                <th className="px-3 py-2">Kiểu</th>
                <th className="px-3 py-2 text-center">Bắt buộc</th>
              </tr>
            </thead>
            <tbody>
              {entityFields.map((field) => {
                const used = isUsed(field.name)
                const checked = isChecked(field)
                const cantUncheck = used && field.required

                return (
                  <tr
                    key={field.name}
                    className={[
                      'border-b border-line/60 last:border-b-0 transition-colors',
                      used ? 'bg-slate-50/50' : 'cursor-pointer hover:bg-slate-50',
                    ].join(' ')}
                    onClick={() => !cantUncheck && toggleField(field)}
                  >
                    <td className="px-3 py-2 text-center">
                      <input
                        type="checkbox"
                        className="size-4 rounded border-slate-300 accent-teal-700 disabled:opacity-50"
                        checked={checked}
                        disabled={cantUncheck}
                        onChange={() => !cantUncheck && toggleField(field)}
                        onClick={(e) => e.stopPropagation()}
                        title={cantUncheck ? 'Field bắt buộc, không thể bỏ chọn' : undefined}
                      />
                    </td>
                    <td className="px-3 py-2 text-sm font-medium text-ink">
                      {field.displayName || field.name}
                    </td>
                    <td className="px-3 py-2 font-mono text-xs text-mute">
                      {field.name}
                    </td>
                    <td className="px-3 py-2 text-xs text-mute">
                      {field.dataType || '—'}
                    </td>
                    <td className="px-3 py-2 text-center">
                      {field.required ? (
                        <span className="inline-block rounded bg-teal-50 px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wide text-teal-800">
                          REQ
                        </span>
                      ) : (
                        <span className="text-xs text-mute">—</span>
                      )}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}
    </FeatureDialog>
  )
}

export function MappingTable({
  value,
  onChange,
  disabled = false,
  fieldSchemas,
  excelHeaders = [],
  rowErrors,
}: MappingTableProps) {
  const [pickerOpen, setPickerOpen] = useState(false)

  const entityFields = useMemo(() => {
    if (!fieldSchemas) return []
    return Object.values(fieldSchemas).sort((a, b) =>
      a.name.localeCompare(b.name, undefined, { sensitivity: 'base' }),
    )
  }, [fieldSchemas])

  const usedFieldNames = useMemo(() => {
    const used = new Set<string>()
    for (const row of value) {
      const name = row.fieldName?.trim()
      if (name) used.add(name.toLowerCase())
    }
    return used
  }, [value])

  const availableFields = useMemo(
    () =>
      entityFields.filter(
        (field) => !usedFieldNames.has(field.name.trim().toLowerCase()),
      ),
    [entityFields, usedFieldNames],
  )

  // Track which Excel headers are already used in COLUMN
  const usedColumnNames = useMemo(() => {
    const used = new Set<string>()
    for (const row of value) {
      const name = row.columnName?.trim()
      if (name) used.add(name.toLowerCase())
    }
    return used
  }, [value])

  const headerOptions = useMemo(
    () => excelHeaders.map((h) => ({ label: h, value: h })),
    [excelHeaders],
  )

  const updateRow = (index: number, patch: Partial<ColumnMapping>) => {
    onChange(value.map((row, i) => (i === index ? { ...row, ...patch } : row)))
  }


  return (
    <Card.Root className="rounded-xl border border-line bg-white shadow-sm" style={{ overflow: 'visible' }}>
      <Card.Header className="flex flex-wrap items-center justify-between gap-3 border-b border-line px-4 py-3">
        <div className="min-w-0">
          <Card.Title className="m-0 text-sm font-semibold text-ink">
            Column mappings
          </Card.Title>
          <Card.Subtitle className="mt-0.5 m-0 text-xs text-mute">
            Map header Excel → field name output
          </Card.Subtitle>
        </div>
        <Button
          type="button"
          unstyled
          disabled={disabled || availableFields.length === 0}
          title={
            entityFields.length === 0
              ? 'Chọn đối tượng dữ liệu trước khi thêm cột'
              : availableFields.length === 0
                ? 'Đã map hết field của đối tượng dữ liệu'
                : undefined
          }
          className={btnPrimaryCompactClass}
          onClick={() => setPickerOpen(true)}
        >
          <Plus className="size-3.5" />
          Thêm cột
        </Button>
      </Card.Header>

      <FieldPickerDialog
        open={pickerOpen}
        onClose={() => setPickerOpen(false)}
        entityFields={entityFields}
        usedFieldNames={usedFieldNames}
        onConfirm={(selected) => {
          onChange([...value, ...selected.map(mappingFromSchema)])
          setPickerOpen(false)
        }}
      />

      <Card.Body className="overflow-visible p-0">
        <table className="w-full min-w-[900px] border-collapse text-left text-sm">
          <thead>
            <tr className="border-b border-line bg-slate-50/80 text-xs font-semibold uppercase tracking-wide text-mute">
              <th className="px-3 py-2">Column</th>
              <th className="px-3 py-2">Field</th>
              <th className="px-3 py-2 text-center">Req</th>
              <th className="px-3 py-2 text-center">Unique</th>
              <th className="px-3 py-2">Regex</th>
              <th className="px-3 py-2">MinLen</th>
              <th className="px-3 py-2">MaxLen</th>
              <th className="px-3 py-2">Min</th>
              <th className="px-3 py-2">Max</th>
              <th className="w-12 px-3 py-2" />
            </tr>
          </thead>
          <tbody>
            {value.map((row, index) => {
              const columnError = columnNameError(rowErrors, index)
              const schema = resolveFieldSchema(fieldSchemas, row.fieldName)
              const schemaRequired = Boolean(schema?.required)
              const showTextLength = isTextField(schema)
              const showNumeric = isNumericField(schema)

              return (
                <tr
                  key={index}
                  className="border-b border-line/80 last:border-b-0"
                >
                  <td className="px-3 py-2 align-top">
                    {excelHeaders.length > 0 ? (
                      <SearchableSelect
                        value={row.columnName || ''}
                        options={headerOptions}
                        onValueChange={(val) => updateRow(index, { columnName: typeof val === 'string' ? val : '' })}
                        placeholder="— Chọn cột Excel —"
                        disabled={disabled}
                        triggerClassName="relative flex h-9 w-full min-w-[160px] items-center justify-between gap-1 rounded-md border border-slate-200 bg-white px-2.5 text-sm text-slate-800 outline-none transition hover:border-slate-300 focus-within:border-teal-500 focus-within:ring-2 focus-within:ring-teal-500/15"
                        popupClassName="kit-searchable-select__popup !z-[9999]"
                      />
                    ) : (
                      <InputText
                        unstyled
                        disabled={disabled}
                        value={row.columnName}
                        required
                        aria-invalid={columnError ? true : undefined}
                        aria-describedby={
                          columnError ? `mapping-column-error-${index}` : undefined
                        }
                        onChange={(e: ChangeEvent<HTMLInputElement>) =>
                          updateRow(index, { columnName: e.target.value })
                        }
                        className={[
                          columnError
                            ? fieldInputCompactInvalidClass
                            : fieldInputCompactClass,
                          'min-w-[100px]',
                        ].join(' ')}
                      />
                    )}
                    {columnError ? (
                      <p
                        id={`mapping-column-error-${index}`}
                        className="mt-1 mb-0 text-xs text-red-600"
                      >
                        {columnError}
                      </p>
                    ) : null}
                  </td>
                  <td className="px-3 py-2">
                    <InputText
                      unstyled
                      disabled
                      readOnly
                      value={row.fieldName}
                      className={`${fieldInputCompactClass} min-w-[100px] !bg-slate-100`}
                    />
                  </td>
                  <td className="px-3 py-2 text-center">
                    <div className="flex justify-center">
                      <MappingToggle
                        checked={schemaRequired || Boolean(row.required)}
                        disabled={disabled || schemaRequired}
                        ariaLabel="Required"
                        onCheckedChange={(checked) =>
                          updateRow(index, { required: checked })
                        }
                      />
                    </div>
                  </td>
                  <td className="px-3 py-2 text-center">
                    <div className="flex justify-center">
                      <MappingToggle
                        checked={Boolean(row.unique)}
                        disabled={disabled}
                        ariaLabel="Unique"
                        onCheckedChange={(checked) =>
                          updateRow(index, { unique: checked })
                        }
                      />
                    </div>
                  </td>
                  <td className="px-3 py-2">
                    <InputText
                      unstyled
                      disabled={disabled}
                      value={row.regex ?? ''}
                      onChange={(e: ChangeEvent<HTMLInputElement>) => {
                        const raw = e.target.value
                        updateRow(index, {
                          regex: raw.trim() === '' ? null : raw,
                        })
                      }}
                      className={`${fieldInputCompactClass} min-w-[140px] font-mono text-xs`}
                      placeholder="^[A-Z0-9]+$"
                    />
                  </td>
                  <td className="px-3 py-2">
                    {(() => {
                      const schemaMax = schema?.maxLength
                      const minVal = parseOptionalNumber(String(row.minLength ?? ''))
                      const minExceedsSchema = schemaMax != null && minVal != null && minVal > schemaMax
                      return <>
                        <InputText
                          unstyled
                          disabled={disabled || !showTextLength}
                          value={row.minLength == null ? '' : String(row.minLength)}
                          onChange={(e: ChangeEvent<HTMLInputElement>) => {
                            let v = parseOptionalNumber(e.target.value)
                            if (schemaMax != null && v != null && v > schemaMax) v = schemaMax
                            updateRow(index, { minLength: v })
                          }}
                          className={`${minExceedsSchema ? fieldInputCompactInvalidClass : fieldInputCompactClass} w-20`}
                          placeholder="—"
                          title={schemaMax != null ? `DB max: ${schemaMax}` : undefined}
                        />
                        {minExceedsSchema && <p className="mt-0.5 mb-0 text-[10px] text-red-600">≤ {schemaMax}</p>}
                      </>
                    })()}
                  </td>
                  <td className="px-3 py-2">
                    {(() => {
                      const schemaMax = schema?.maxLength
                      const maxVal = parseOptionalNumber(String(row.maxLength ?? ''))
                      const exceedsSchema = schemaMax != null && maxVal != null && maxVal > schemaMax
                      return <>
                        <InputText
                          unstyled
                          disabled={disabled || !showTextLength}
                          value={row.maxLength == null ? '' : String(row.maxLength)}
                          onChange={(e: ChangeEvent<HTMLInputElement>) => {
                            let v = parseOptionalNumber(e.target.value)
                            if (schemaMax != null && v != null && v > schemaMax) v = schemaMax
                            updateRow(index, { maxLength: v })
                          }}
                          className={`${exceedsSchema ? fieldInputCompactInvalidClass : fieldInputCompactClass} w-20`}
                          placeholder={schemaMax != null ? String(schemaMax) : '—'}
                          title={schemaMax != null ? `DB max: ${schemaMax}` : undefined}
                        />
                        {exceedsSchema && <p className="mt-0.5 mb-0 text-[10px] text-red-600">≤ {schemaMax}</p>}
                      </>
                    })()}
                  </td>
                  <td className="px-3 py-2">
                    <InputText
                      unstyled
                      disabled={disabled || !showNumeric}
                      value={row.min == null ? '' : String(row.min)}
                      onChange={(e: ChangeEvent<HTMLInputElement>) =>
                        updateRow(index, {
                          min: parseOptionalNumber(e.target.value),
                        })
                      }
                      className={`${fieldInputCompactClass} w-20`}
                      placeholder="—"
                    />
                  </td>
                  <td className="px-3 py-2">
                    <InputText
                      unstyled
                      disabled={disabled || !showNumeric}
                      value={row.max == null ? '' : String(row.max)}
                      onChange={(e: ChangeEvent<HTMLInputElement>) =>
                        updateRow(index, {
                          max: parseOptionalNumber(e.target.value),
                        })
                      }
                      className={`${fieldInputCompactClass} w-20`}
                      placeholder="—"
                    />
                  </td>
                  <td className="px-3 py-2 text-right">
                    <Button
                      type="button"
                      unstyled
                      disabled={disabled || schemaRequired || value.length <= 1}
                      title={
                        schemaRequired
                          ? 'Không xóa được cột bắt buộc của đối tượng dữ liệu'
                          : undefined
                      }
                      className={`${btnTextClass} !text-slate-400 hover:!bg-red-50 hover:!text-red-600 disabled:hover:!bg-transparent disabled:hover:!text-slate-400`}
                      aria-label="Xóa mapping"
                      onClick={() =>
                        onChange(value.filter((_, i) => i !== index))
                      }
                    >
                      <Trash2 className="size-4" />
                    </Button>
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </Card.Body>
    </Card.Root>
  )
}
