import { OrgStructurePage, type OrgStructureAssignableUser } from '@platform/orgstructure'

const ASSIGNABLE_USERS: OrgStructureAssignableUser[] = [
  { id: 'u1', userName: 'nguyenvana', fullName: 'Nguyễn Văn A', email: 'a@acme.vn', isActive: true },
  { id: 'u2', userName: 'tranthib', fullName: 'Trần Thị B', email: 'b@acme.vn', isActive: true },
  { id: 'u3', userName: 'levanc', fullName: 'Lê Văn C', email: 'c@acme.vn', isActive: true },
  { id: 'u4', userName: 'phamthid', fullName: 'Phạm Thị D', email: 'd@acme.vn', isActive: true },
]

async function loadUsers() {
  return ASSIGNABLE_USERS
}

/** Prototype module OST — `OrgStructurePage` tự gọi API cây đơn vị, pháp nhân, danh mục, thành viên. */
export function OrgStructurePrototypePage() {
  return <OrgStructurePage canManage loadUsers={loadUsers} />
}
