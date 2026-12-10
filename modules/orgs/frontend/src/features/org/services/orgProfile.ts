import { ORG_PROFILE_API_PATH } from '../constants'
import type { SaveOrgProfilePayload } from '../types'
import { orgHttp } from './org'

/** Hồ sơ của Org đang làm việc (App). Chưa lưu thì backend trả hồ sơ trống kèm mã, tên Org. */
export function callGetOrgProfile() {
  return orgHttp.get(ORG_PROFILE_API_PATH)
}

/**
 * Lưu hồ sơ Org đang làm việc — lần đầu tạo, các lần sau cập nhật.
 * Không có API tạo riêng, body không có `orgId` (ADR realm-scope-lock D5).
 */
export function callSaveOrgProfile(data: SaveOrgProfilePayload) {
  return orgHttp.put(ORG_PROFILE_API_PATH, {
    core: {
      ...data.core,
      // Backend là DateOnly? — chuỗi rỗng không parse được, chưa nhập thì gửi null.
      legalRepDob: data.core.legalRepDob.trim() || null,
    },
    extensions: data.extensions,
  })
}
