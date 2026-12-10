import { OrgProfilePage } from '@platform/businessprofile'

/** Hồ sơ của Org đang làm việc — GET/PUT `v1/app/org-profile`, mock trả hồ sơ rỗng lần đầu (upsert). */
export function OrgProfilePrototypePage() {
  return (
    <OrgProfilePage
      locale="vi"
      title="Hồ sơ tổ chức"
      description="ACME Trụ sở chính — org đang làm việc trong phiên demo này."
    />
  )
}
