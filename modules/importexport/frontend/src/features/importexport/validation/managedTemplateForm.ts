import { z } from 'zod'

export type ManagedTemplateEditorMode = 'create' | 'metadata' | 'configuration'

const mappingSchema = z.looseObject({
  columnName: z.string({ error: 'Vui lòng nhập tên cột Excel.' }).trim().min(1, 'Vui lòng nhập tên cột Excel.'),
  fieldName: z.string({ error: 'Vui lòng nhập trường dữ liệu.' }).trim().min(1, 'Vui lòng nhập trường dữ liệu.'),
})

const mappingsSchema = z.array(mappingSchema, { error: 'Cấu hình cột phải là một danh sách.' })
  .min(1, 'Vui lòng thêm ít nhất một cột tương ứng.')

const metadataSchema = z.object({
  code: z.string().trim().min(1, 'Vui lòng nhập mã mẫu.'),
  name: z.string().trim().min(1, 'Vui lòng nhập tên mẫu.'),
  file: z.boolean().refine(Boolean, 'Vui lòng chọn tệp mẫu Excel.'),
})

const configurationSchema = metadataSchema.extend({
  fileName: z.string(),
  sheetName: z.string({ error: 'Vui lòng nhập tên trang tính.' }).trim().min(1, 'Vui lòng nhập tên trang tính.'),
  headerRow: z.number().int('Dòng tiêu đề phải là số nguyên.').min(1, 'Dòng tiêu đề phải từ 1 trở lên.'),
  startRow: z.number().int('Dòng bắt đầu dữ liệu phải là số nguyên.').min(1, 'Dòng bắt đầu dữ liệu phải từ 1 trở lên.'),
  rowCount: z.number().int('Số dòng dữ liệu phải là số nguyên.').positive('Số dòng dữ liệu phải lớn hơn 0.').nullish(),
  mappings: mappingsSchema,
}).superRefine((values, context) => {
  if (values.startRow <= values.headerRow) {
    context.addIssue({
      code: 'custom',
      path: ['startRow'],
      message: 'Dòng bắt đầu dữ liệu phải lớn hơn dòng tiêu đề.',
    })
  }
})

export const getManagedTemplateEditorSchema = (mode: ManagedTemplateEditorMode) =>
  mode === 'metadata' ? metadataSchema : configurationSchema
