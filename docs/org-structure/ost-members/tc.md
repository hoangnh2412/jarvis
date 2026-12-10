---
kind: TC
module: OST
feature: ost-members
version: "—"
status: Draft
traces:
  refines:
    - OST-AC-030
    - OST-AC-031
    - OST-AC-032
---

# Gán thành viên vào đơn vị — Test Cases

### OST-TC-028 — Gán thành viên vào đơn vị

- **Trace:** `OST-AC-030`
- **Precondition:** Đơn vị "Phòng Kế toán" đang hoạt động, người dùng "Lan" thuộc Org, chức vụ "Nhân viên" và ngạch "Bậc 3" có trong danh mục.

```gherkin
Given đơn vị "Phòng Kế toán" đang hoạt động
And người dùng "Lan" thuộc Org
And chức vụ "Nhân viên" và ngạch "Bậc 3" có trong danh mục
When gán Lan vào Phòng Kế toán với chức vụ "Nhân viên", ngạch "Bậc 3"
Then Lan xuất hiện trong danh sách thành viên Phòng Kế toán
And thông tin chức vụ = "Nhân viên", ngạch = "Bậc 3"
And isActive = true
```

### OST-TC-029 — Gán thành viên kèm chức danh tuỳ chọn

- **Trace:** `OST-AC-030`
- **Precondition:** Chức danh "Kế toán viên" có trong danh mục.

```gherkin
Given đơn vị "Phòng Kế toán" đang hoạt động
And người dùng "Hoa" thuộc Org
When gán Hoa vào Phòng Kế toán với chức vụ "Nhân viên", ngạch "Bậc 2", chức danh "Kế toán viên"
Then Hoa xuất hiện trong danh sách thành viên
And jobTitleName = "Kế toán viên"
```

### OST-TC-030 — Gán trùng user vào cùng đơn vị → từ chối

- **Trace:** `OST-AC-030` (negative — unique constraint)
- **Precondition:** Lan đã là thành viên Phòng Kế toán.

```gherkin
Given Lan đã là thành viên Phòng Kế toán
When gán Lan vào Phòng Kế toán lần nữa
Then hệ thống từ chối — user đã là thành viên đơn vị này
```

### OST-TC-031 — Sửa thông tin thành viên

- **Trace:** `OST-AC-031`
- **Precondition:** Lan là thành viên Phòng Kế toán, chức vụ "Nhân viên".

```gherkin
Given Lan là thành viên Phòng Kế toán, chức vụ "Nhân viên", ngạch "Bậc 3"
When sửa chức vụ Lan thành "Trưởng nhóm", ngạch "Bậc 5"
Then hệ thống cập nhật thành công
And chức vụ mới = "Trưởng nhóm", ngạch mới = "Bậc 5"
```

### OST-TC-032 — Vô hiệu hoá thành viên

- **Trace:** `OST-AC-032`
- **Precondition:** Lan là thành viên hoạt động trong Phòng Kế toán.

```gherkin
Given Lan là thành viên hoạt động (isActive = true) trong Phòng Kế toán
When vô hiệu hoá thành viên Lan
Then Lan chuyển sang isActive = false
And Lan không còn trong danh sách thành viên hoạt động
```

### OST-TC-033 — Kích hoạt lại thành viên

- **Trace:** `OST-AC-032` (reverse)
- **Precondition:** Lan đã vô hiệu trong Phòng Kế toán.

```gherkin
Given Lan là thành viên vô hiệu (isActive = false) trong Phòng Kế toán
When kích hoạt lại thành viên Lan
Then Lan chuyển sang isActive = true
And Lan xuất hiện lại trong danh sách thành viên hoạt động
```
