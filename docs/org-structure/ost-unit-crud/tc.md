---
kind: TC
module: OST
feature: ost-unit-crud
version: "—"
status: Draft
traces:
  refines:
    - OST-AC-001
    - OST-AC-002
    - OST-AC-003
    - OST-AC-004
    - OST-AC-005
    - OST-AC-006
    - OST-AC-007
    - OST-AC-008
    - OST-AC-009
---

# Quản lý đơn vị tổ chức — Test Cases

## FR-001 — Tạo đơn vị

### OST-TC-001 — Tạo đơn vị gốc thành công

- **Trace:** `OST-AC-001`
- **Precondition:** Org "Công ty A" đã tồn tại, chưa có đơn vị nào.

```gherkin
Given quản trị Org "Công ty A" đang mở cơ cấu tổ chức
When tạo đơn vị mới mã "BGD", tên "Ban Giám đốc", loại "Ban", không chọn cha
Then hệ thống tạo đơn vị "BGD" thành công
And đơn vị là đơn vị gốc (parentId = null)
And trạng thái hoạt động (isActive = true)
And path = "/bgd"
```

### OST-TC-002 — Tạo đơn vị con dưới cha

- **Trace:** `OST-AC-002`
- **Precondition:** Org có đơn vị gốc "BGD" đang hoạt động.

```gherkin
Given đơn vị "Ban Giám đốc" (BGD) đã tồn tại, đang hoạt động
When tạo đơn vị mã "PKT", tên "Phòng Kế toán", loại "Phòng", cha = BGD
Then hệ thống tạo đơn vị "PKT" thành công
And parentId = id của BGD
And path = "/bgd/pkt"
```

### OST-TC-003 — Tạo đơn vị mã trùng → từ chối

- **Trace:** `OST-AC-003`
- **Precondition:** Org đã có đơn vị mã "PKT".

```gherkin
Given Org đã có đơn vị mã "PKT"
When tạo đơn vị mới với mã "PKT"
Then hệ thống trả lỗi Conflict, error code "CodeAlreadyExists"
And không tạo đơn vị mới
```

### OST-TC-004 — Tạo đơn vị gắn pháp nhân vô hiệu → từ chối

- **Trace:** `OST-AC-004`
- **Precondition:** Pháp nhân "PL-001" tồn tại nhưng đã vô hiệu.

```gherkin
Given pháp nhân "PL-001" ở trạng thái vô hiệu (isActive = false)
When tạo đơn vị mới và chọn pháp nhân "PL-001"
Then hệ thống từ chối — pháp nhân phải đang hoạt động
```

### OST-TC-005 — Tạo đơn vị gắn pháp nhân hoạt động → thành công

- **Trace:** `OST-AC-001`, `OST-AC-004` (happy path bổ sung)
- **Precondition:** Pháp nhân "PL-002" đang hoạt động.

```gherkin
Given pháp nhân "PL-002" ở trạng thái hoạt động
When tạo đơn vị mới mã "CN-HN", tên "Chi nhánh Hà Nội", gắn pháp nhân "PL-002"
Then hệ thống tạo đơn vị thành công
And legalEntityId = id của PL-002
```

## FR-002 — Sửa đơn vị

### OST-TC-006 — Sửa tên và loại đơn vị

- **Trace:** `OST-AC-005`
- **Precondition:** Đơn vị "PKT" đã tồn tại.

```gherkin
Given đơn vị "Phòng Kế toán" (PKT) đã tồn tại
When sửa tên thành "Phòng Tài chính – Kế toán", đổi loại thành "Ban"
Then hệ thống cập nhật thành công
And tên hiển thị mới là "Phòng Tài chính – Kế toán"
And loại đơn vị mới là "Ban"
```

### OST-TC-007 — Sửa mã đơn vị → path cập nhật

- **Trace:** `OST-AC-005`
- **Precondition:** Đơn vị "PKT" dưới "BGD", có đơn vị con "NKT" (path "/bgd/pkt/nkt").

```gherkin
Given cây: BGD → PKT → NKT (path: /bgd/pkt/nkt)
When sửa mã PKT thành "PTC"
Then path đơn vị được cập nhật thành "/bgd/ptc"
And path đơn vị con NKT được cập nhật thành "/bgd/ptc/nkt"
```

### OST-TC-008 — Sửa mã trùng mã đơn vị khác → từ chối

- **Trace:** `OST-AC-006`
- **Precondition:** Org có đơn vị "PKT" và "PNS".

```gherkin
Given Org có đơn vị "PKT" và "PNS"
When sửa mã "PKT" thành "PNS"
Then hệ thống trả lỗi Conflict, error code "CodeAlreadyExists"
And mã đơn vị không thay đổi
```

## FR-003 — Di chuyển đơn vị

### OST-TC-009 — Di chuyển đơn vị sang cha mới

- **Trace:** `OST-AC-007`
- **Precondition:** Cây: BGD → PKT; đơn vị KTC đang hoạt động cùng Org.

```gherkin
Given cây: BGD → PKT, và đơn vị "Khối Tài chính" (KTC) đang hoạt động
When di chuyển PKT từ dưới BGD sang dưới KTC
Then PKT trở thành con của KTC
And path PKT cập nhật thành "/ktc/pkt" (hoặc tương ứng path KTC)
And con cháu của PKT cũng cập nhật path theo
```

### OST-TC-010 — Di chuyển thành con cháu chính nó → từ chối (cycle)

- **Trace:** `OST-AC-008`
- **Precondition:** Cây: BGD → KTC → PKT.

```gherkin
Given cây: BGD → KTC → PKT
When di chuyển BGD sang dưới PKT
Then hệ thống từ chối — tạo vòng trong cây
And error code "InvalidParent"
```

### OST-TC-011 — Di chuyển sang cha vô hiệu → từ chối

- **Trace:** `OST-AC-009`
- **Precondition:** KTC đã vô hiệu.

```gherkin
Given đơn vị KTC đã vô hiệu (isActive = false)
When di chuyển PKT sang dưới KTC
Then hệ thống từ chối — cha mới phải đang hoạt động
And error code "ParentInactive"
```

### OST-TC-012 — Di chuyển sang Org khác → từ chối

- **Trace:** `OST-AC-008` (mở rộng: cross-org)
- **Precondition:** Đơn vị cha thuộc Org B, đơn vị con thuộc Org A.

```gherkin
Given đơn vị PKT thuộc Org A, đơn vị XYZ thuộc Org B
When di chuyển PKT sang dưới XYZ
Then hệ thống từ chối — đơn vị cha phải cùng Org
And error code "InvalidParent"
```
