---
kind: AC
module: OST
feature: ost-unit-lifecycle
---

# Vô hiệu hoá / kích hoạt đơn vị — Acceptance Criteria

AC viết theo Gherkin (Given / When / Then). Mỗi AC trỏ FR và BR.

### OST-AC-010 — Vô hiệu đơn vị không còn vị trí hoạt động

- FR: `OST-FR-004` · BR: `OST-BR-006`

```gherkin
Given đơn vị "Phòng Nhân sự" không có vị trí hoạt động nào (và con cháu cũng vậy)
When vô hiệu hoá Phòng Nhân sự
Then hệ thống chuyển Phòng Nhân sự sang trạng thái vô hiệu
```

### OST-AC-011 — Vô hiệu đơn vị còn vị trí hoạt động → từ chối

- FR: `OST-FR-004` · BR: `OST-BR-006`

```gherkin
Given đơn vị "Phòng Kế toán" có 2 vị trí đang hoạt động
When vô hiệu hoá Phòng Kế toán
Then hệ thống từ chối — phải vô hiệu hoá vị trí trước
```

### OST-AC-012 — Kích hoạt đơn vị, cha hoạt động

- FR: `OST-FR-004` · BR: `OST-BR-007`

```gherkin
Given đơn vị "Phòng Nhân sự" đã vô hiệu, cha "Ban Giám đốc" đang hoạt động
When kích hoạt Phòng Nhân sự
Then hệ thống chuyển Phòng Nhân sự sang trạng thái hoạt động
```

### OST-AC-013 — Kích hoạt đơn vị, cha vô hiệu → từ chối

- FR: `OST-FR-004` · BR: `OST-BR-007`

```gherkin
Given đơn vị "Phòng Nhân sự" đã vô hiệu, cha "Ban Giám đốc" cũng đã vô hiệu
When kích hoạt Phòng Nhân sự
Then hệ thống từ chối — đơn vị cha phải đang hoạt động
```

### OST-AC-014 — Không xoá đơn vị

- FR: `OST-FR-004` · BR: `OST-BR-008`

```gherkin
Given đơn vị "Phòng Nhân sự" tồn tại
When cố xoá đơn vị
Then hệ thống không cho xoá — chỉ có vô hiệu hoá
```
