import type {
  CreateTenantPayload,
  GetTenantListParams,
  TenantLockLevelValue,
  UpdateTenantPayload,
} from '../types'
import instance from './req'

export const callGetTenantList = async (params?: GetTenantListParams) => {
  return await instance.get('v1/platform/tenants', { params })
}

export const callGetTenant = async (id: string) => {
  return await instance.get(`v1/platform/tenants/${id}`)
}

export const callCreateTenant = async (data: CreateTenantPayload) => {
  return await instance.post('v1/platform/tenants', data)
}

export const callUpdateTenant = async (
  id: string,
  data: UpdateTenantPayload,
) => {
  return await instance.put(`v1/platform/tenants/${id}`, data)
}

/** Đặt mức khoá riêng của tenant; trả descriptor mới. Không có API xoá tenant (ADR realm-scope-lock D3, D4). */
export const callSetTenantLock = async (
  id: string,
  level: TenantLockLevelValue,
) => {
  return await instance.patch(`v1/platform/tenants/${id}/lock`, { level })
}
