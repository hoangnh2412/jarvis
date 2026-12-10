import { z } from 'zod'
import type { Org } from '../types'

/**
 * Admin khởi tạo của org — trần lấy từ `PlatformCatalogAdminProvisioner.NormalizeRequired`:
 * username ≤ 256, password ≤ 128. Email trống: backend gán `{username}@catalog.local`.
 */
const orgInitialAdminSchema = z.object({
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

const orgFormCore = {
  code: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập mã organization')
    .max(64, 'Mã organization tối đa 64 ký tự'),
  name: z
    .string()
    .trim()
    .min(1, 'Vui lòng nhập tên organization')
    .max(256, 'Tên organization tối đa 256 ký tự'),
  tenantId: z.string().trim().optional(),
  /** Org cha cùng tenant — chỉ chọn lúc tạo; rỗng = org gốc (ADR realm-scope-lock D3, DEC-ARC-009). */
  parentId: z.string().trim().optional(),
  /** `true` khi tạo: `POST /platform/orgs` bắt buộc `initialAdmin` (98308). Sửa thì bỏ qua khối admin. */
  requireAdmin: z.boolean(),
  initialAdmin: orgInitialAdminSchema.partial(),
}

function requireAdminWhenCreating(
  data: { requireAdmin: boolean; initialAdmin: Partial<z.infer<typeof orgInitialAdminSchema>> },
  context: z.RefinementCtx,
) {
  if (!data.requireAdmin) return
  const result = orgInitialAdminSchema.safeParse({
    username: data.initialAdmin.username ?? '',
    email: data.initialAdmin.email ?? '',
    password: data.initialAdmin.password ?? '',
    displayName: data.initialAdmin.displayName ?? null,
  })
  if (result.success) return
  for (const issue of result.error.issues) {
    context.addIssue({ ...issue, path: ['initialAdmin', ...issue.path] })
  }
}

export const orgFormSchema = z.object(orgFormCore).superRefine(requireAdminWhenCreating)

export const orgPlatformFormSchema = z
  .object({
    ...orgFormCore,
    tenantId: z.string().trim().min(1, 'Vui lòng chọn tenant'),
  })
  .superRefine(requireAdminWhenCreating)

export type OrgFormData = z.infer<typeof orgFormSchema>

export const orgFormDefaultValues: OrgFormData = {
  code: '',
  name: '',
  tenantId: '',
  parentId: '',
  requireAdmin: true,
  initialAdmin: {
    username: '',
    email: '',
    password: '',
    displayName: null,
  },
}

/** Giá trị form sửa — không đổi tenant / cha, không gửi admin. */
export function toOrgFormValues(org: Pick<Org, 'code' | 'name' | 'tenantId' | 'parentId'>): OrgFormData {
  return {
    ...orgFormDefaultValues,
    code: org.code,
    name: org.name,
    tenantId: org.tenantId,
    parentId: org.parentId ?? '',
    requireAdmin: false,
  }
}
