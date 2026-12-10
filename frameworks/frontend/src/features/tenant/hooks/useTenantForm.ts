import {
  useForm as useRHFForm,
  type Resolver,
  type UseFormReturn,
} from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import {
  tenantEditFormSchema,
  tenantFormDefaultValues,
  tenantFormSchema,
  type TenantFormData,
} from '../validation'

export type UseTenantFormOptions = {
  mode?: 'create' | 'edit'
  defaultValues?: Partial<TenantFormData>
}

export function useTenantForm(
  options: UseTenantFormOptions = {},
): UseFormReturn<TenantFormData> {
  const schema = options.mode === 'edit' ? tenantEditFormSchema : tenantFormSchema
  return useRHFForm<TenantFormData>({
    resolver: zodResolver(schema) as Resolver<TenantFormData>,
    mode: 'onChange',
    defaultValues: {
      ...tenantFormDefaultValues,
      ...options.defaultValues,
    },
  })
}
