---
kind: AC
module: OST
feature: ost-members
---

# Gán thành viên vào đơn vị — Acceptance Criteria

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

### OST-AC-030 — Gán thành viên vào đơn vị

- FR: `OST-FR-009` · BR: `OST-BR-016`

```gherkin
Given đơn vị "Phòng Kế toán" đang hoạt động, người dùng "Lan" thuộc Org
When gán Lan vào Phòng Kế toán với chức vụ "Nhân viên", ngạch "Bậc 3"
Then Lan xuất hiện trong danh sách thành viên Phòng Kế toán
And thông tin chức vụ, ngạch hiển thị đúng
```

### OST-AC-031 — Sửa thông tin thành viên

- FR: `OST-FR-009` · BR: `OST-BR-016`

```gherkin
Given Lan là thành viên Phòng Kế toán, chức vụ "Nhân viên"
When sửa chức vụ Lan thành "Trưởng nhóm", ngạch "Bậc 5"
Then hệ thống cập nhật thành công
```

### OST-AC-032 — Vô hiệu hoá thành viên

- FR: `OST-FR-009` · BR: `OST-BR-016`

```gherkin
Given Lan là thành viên hoạt động trong Phòng Kế toán
When vô hiệu hoá thành viên Lan
Then Lan không còn hiển thị trong danh sách thành viên hoạt động
```
