import { z } from 'zod'

/**
 * Admin khởi tạo — trần lấy từ `PlatformCatalogAdminProvisioner.NormalizeRequired`:
 * username ≤ 256, password ≤ 128. Email trống: backend gán `{username}@catalog.local`.
 * DisplayName trống → null. Không áp policy mật khẩu vì provisioner hash thẳng.
 */
const initialAdminSchema = z.object({
  username: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập tên đăng nhập')
    .max(256, 'Tên đăng nhập tối đa 256 ký tự'),
  email: z
    .string()
    .trim()
    .max(256, 'Email tối đa 256 ký tự')
    .refine(
      (value) => value.length === 0 || /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value),
      'Email không hợp lệ',
    ),
  password: z
    .string()
    .refine((value) => value.trim().length > 0, 'Vui lòng nhập mật khẩu')
    .refine((value) => value.trim().length <= 128, 'Mật khẩu tối đa 128 ký tự'),
  displayName: z.string().trim().nullable().optional(),
})

const tenantIdentitySchema = z.object({
  code: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập mã tenant')
    .max(64, 'Mã tenant tối đa 64 ký tự'),
  name: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập tên tenant')
    .max(256, 'Tên tenant tối đa 256 ký tự'),
  parentId: z.string().uuid('ParentId không hợp lệ').nullable().optional(),
})

/** Form tạo tenant — bắt buộc `initialAdmin` (mã 98408 nếu thiếu). */
export const tenantFormSchema = tenantIdentitySchema.extend({
  initialAdmin: initialAdminSchema,
})

/** Form sửa — `PUT` không nhận admin khởi tạo; bỏ qua khối admin còn trong state. */
export const tenantEditFormSchema = tenantIdentitySchema.extend({
  initialAdmin: z.any(),
})

export type TenantFormData = z.infer<typeof tenantFormSchema>

export const tenantFormDefaultValues: TenantFormData = {
  code: '',
  name: '',
  parentId: null,
  initialAdmin: {
    username: '',
    email: '',
    password: '',
    displayName: null,
  },
}
