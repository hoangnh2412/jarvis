---
kind: TC
module: OST
feature: ost-unit-lifecycle
version: "—"
status: Draft
traces:
  refines:
    - OST-AC-010
    - OST-AC-011
    - OST-AC-012
    - OST-AC-013
    - OST-AC-014
---

# Vô hiệu hoá / kích hoạt đơn vị — Test Cases

### OST-TC-013 — Vô hiệu đơn vị không còn vị trí hoạt động

- **Trace:** `OST-AC-010`
- **Precondition:** Đơn vị "Phòng Nhân sự" không có vị trí hoạt động (position isActive = true) nào trong nhánh.

```gherkin
Given đơn vị "Phòng Nhân sự" không có vị trí hoạt động nào
And con cháu cũng không có vị trí hoạt động
When vô hiệu hoá Phòng Nhân sự
Then hệ thống chuyển Phòng Nhân sự sang isActive = false
```

### OST-TC-014 — Vô hiệu đơn vị còn vị trí hoạt động → từ chối

- **Trace:** `OST-AC-011`
- **Precondition:** Đơn vị "Phòng Kế toán" có 2 vị trí đang hoạt động.

```gherkin
Given đơn vị "Phòng Kế toán" có 2 vị trí đang hoạt động (isActive = true)
When vô hiệu hoá Phòng Kế toán
Then hệ thống từ chối
And thông báo phải vô hiệu hoá vị trí trước
```

### OST-TC-015 — Kích hoạt đơn vị, cha đang hoạt động

- **Trace:** `OST-AC-012`
- **Precondition:** Phòng Nhân sự đã vô hiệu, cha "Ban Giám đốc" đang hoạt động.

```gherkin
Given đơn vị "Phòng Nhân sự" có isActive = false
And cha "Ban Giám đốc" có isActive = true
When kích hoạt Phòng Nhân sự
Then hệ thống chuyển Phòng Nhân sự sang isActive = true
```

### OST-TC-016 — Kích hoạt đơn vị, cha vô hiệu → từ chối

- **Trace:** `OST-AC-013`
- **Precondition:** Phòng Nhân sự đã vô hiệu, cha "Ban Giám đốc" cũng đã vô hiệu.

```gherkin
Given đơn vị "Phòng Nhân sự" có isActive = false
And cha "Ban Giám đốc" cũng có isActive = false
When kích hoạt Phòng Nhân sự
Then hệ thống từ chối — đơn vị cha phải đang hoạt động
```

### OST-TC-017 — Kích hoạt đơn vị gốc (không cha)

- **Trace:** `OST-AC-012` (edge case: đơn vị gốc)
- **Precondition:** Đơn vị gốc "BGD" đã vô hiệu, không có cha.

```gherkin
Given đơn vị gốc "BGD" có isActive = false, parentId = null
When kích hoạt BGD
Then hệ thống chuyển BGD sang isActive = true
And không kiểm tra cha (không có)
```

### OST-TC-018 — Không cho phép xoá đơn vị

- **Trace:** `OST-AC-014`
- **Precondition:** Đơn vị "Phòng Nhân sự" tồn tại.

```gherkin
Given đơn vị "Phòng Nhân sự" tồn tại
When gửi request xoá đơn vị (DELETE)
Then hệ thống không cho xoá — chỉ có vô hiệu hoá
And đơn vị vẫn tồn tại trong hệ thống
```
