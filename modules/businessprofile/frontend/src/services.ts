import { platformHttp } from '@platform/core'
import type { SaveOrgProfilePayload } from './types'

const ORG_PROFILE_API_PATH = 'v1/app/org-profile'

/** Hồ sơ của Org đang làm việc (App). Chưa lưu thì backend trả hồ sơ trống kèm mã, tên Org. */
export function callGetOrgProfile() {
  return platformHttp.get(ORG_PROFILE_API_PATH)
}

/**
 * Lưu hồ sơ Org đang làm việc — lần đầu tạo, các lần sau cập nhật.
 * Không có API tạo riêng, body không có `orgId` (ADR realm-scope-lock D5).
 */
export function callSaveOrgProfile(data: SaveOrgProfilePayload) {
  return platformHttp.put(ORG_PROFILE_API_PATH, {
    core: {
      ...data.core,
      // Backend là DateOnly? — chuỗi rỗng không parse được, chưa nhập thì gửi null.
      legalRepDob: data.core.legalRepDob.trim() || null,
    },
    extensions: data.extensions,
  })
}
