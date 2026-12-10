---
kind: BR
module: ORG
feature: org-locking
---

# Business Rules — org-locking

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

| ID | Luật | Tag |
|---|---|---|
| `ORG-BR-001` | **Không xoá Org.** Chỉ khoá hai mức, giống Tenant: *khoá ghi* — người dùng vẫn đăng nhập, chỉ xem; *khoá hẳn* — không đăng nhập được. Mức khoá thật của một Org = mức cao nhất giữa mức riêng của Org và mức khoá thật của tenant chứa nó (trên chuỗi tenant cha). Nếu Org có Org cha, mức khoá thật cũng tính chuỗi Org cha. Khoá Org cha → Org con khoá theo; mở khoá cha → con trở về mức riêng. | `[OK]` |
| `ORG-BR-007` | Khoá Org có hiệu lực ở lần **đăng nhập hoặc làm mới phiên kế tiếp**; phiên đang mở không bị ngắt ngay. | `[REVIEW]` |

## Use case minh hoạ

- Khoá ghi Chi nhánh Hà Nội → Cửa hàng 1 cũng bị khoá ghi (`ORG-BR-001`). Mở khoá Chi nhánh → Cửa hàng 1 trở về mức riêng.
