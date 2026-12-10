import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type UseFormReturn } from 'react-hook-form'
import {
  orgFormDefaultValues,
  orgFormSchema,
  orgPlatformFormSchema,
  type OrgFormData,
} from '../validation'

export type UseOrgFormOptions = {
  defaultValues?: Partial<OrgFormData>
  /** Shell Platform: bắt buộc chọn tenant chủ khi tạo org. */
  platformCatalog?: boolean
}

/**
 * Một form cho cả tạo và sửa: `requireAdmin` trong giá trị form quyết định khối admin có bắt buộc không
 * (`true` khi tạo — `reset(orgFormDefaultValues)`; `false` khi sửa — `reset(toOrgFormValues(org))`).
 */
export function useOrgForm(
  options: UseOrgFormOptions = {},
): UseFormReturn<OrgFormData> {
  return useForm<OrgFormData>({
    resolver: zodResolver(options.platformCatalog ? orgPlatformFormSchema : orgFormSchema),
    mode: 'onChange',
    defaultValues: {
      ...orgFormDefaultValues,
      ...options.defaultValues,
    },
  })
}
