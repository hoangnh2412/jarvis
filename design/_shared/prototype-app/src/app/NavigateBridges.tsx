import { useEffect } from 'react'
import { useNavigate } from 'react-router-dom'
import { configureTenantNavigate } from '@platform/core'
import { configureOrgNavigate } from '@platform/orgs'

/**
 * Nối hàm điều hướng nội bộ của kit (`navigateTenant`, `navigateOrg` — gọi sau khi tạo/sửa/huỷ
 * thành công) với router của app. Không prefix theo shell vì app chỉ có một shell.
 */
export function NavigateBridges() {
  const navigate = useNavigate()

  useEffect(() => {
    configureTenantNavigate(navigate)
    configureOrgNavigate(navigate)
  }, [navigate])

  return null
}
