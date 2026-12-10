---
kind: REF
module: IAM
status: Draft
---

# Danh mục chính sách phạm vi (Policy Catalog) — IAM

| Version | Date | Author | Status |
|---------|------|--------|--------|
| — | 2026-12-05 | SA | Draft |

Tài liệu này giải thích **7 chính sách phạm vi chuẩn (seed)** của hệ thống — luật xác định "người dùng được thấy/sửa dữ liệu nào" (ABAC), bổ sung cho quyền hành động RBAC ("người dùng được làm gì"). Nguồn: `IAM-BR-045` (`docs/iam/iam-data-scope/br.md`), ADR [`identity-requirement.md`](../_shared/adr/identity-requirement.md) §10–12, ADR [`2026-08-14_platform_rbac-abac-authorization.md`](../_shared/adr/2026-08-14_platform_rbac-abac-authorization.md) §5.6.

Viết cho người đọc nghiệp vụ (quản trị viên gán quyền) — không yêu cầu đọc code để hiểu.

## 1. Bảy chính sách chuẩn

| Mã | Tên | Quy tắc | Dùng cho |
|---|---|---|---|
| `SameTenant` | Cùng khách thuê | `Resource.TenantId == User.TenantId` | TenantAdmin, IT tập đoàn |
| `SameOrg` | Cùng tổ chức | `Resource.OrgId == User.OrgId` | OrgAdmin, Director, CFO |
| `SameOrganizationalUnit` | Cùng đơn vị tổ chức | `Resource.OrganizationalUnitId == User.OrganizationalUnitId` | Trưởng phòng |
| `SameLegalEntity` | Cùng pháp nhân | `Resource.LegalEntityId == User.LegalEntityId` | Pháp nhân |
| `WithinOuSubtree` | Trong nhánh đơn vị | `Resource.OrganizationalUnitPath StartsWith User.OrganizationalUnitPath` | Trưởng bộ phận (thấy phòng con) |
| `OwnerOnly` | Chỉ dữ liệu tự tạo | `Resource.CreatedBy == User.Id` | Nhân viên |
| `ApproveLimit` | Trong hạn mức duyệt | `Resource.Amount <= User.ApproveLimit` | CFO, Trưởng phòng (hạn mức khác nhau) |

Mỗi chính sách lưu ở bảng `Policies` (mã, tên, phạm vi resource/action tuỳ chọn); điều kiện cụ thể là một hoặc nhiều **quy tắc** (`PolicyRules`) — xem `docs/iam/db.md` §2.

Quyền hạn mức (`ApproveLimit`) và vị trí trong cây tổ chức (`OrganizationalUnitPath`) là **thuộc tính riêng từng người dùng** (UserClaim) — cùng một chính sách `ApproveLimit` nhưng CFO giới hạn 10 triệu, Trưởng phòng giới hạn 2 triệu, không cần tạo hai chính sách khác nhau.

## 2. Ngữ nghĩa AND/OR — 3 tầng

Kiểm quyền trên một bản ghi dữ liệu đi qua ba tầng, theo đúng thứ tự:

```text
Tầng 1 — Quy tắc trong CÙNG MỘT chính sách:    OR  (đạt một quy tắc là đủ)
Tầng 2 — Chính sách gán trên CÙNG MỘT vai trò:  AND (phải đạt tất cả chính sách)
Tầng 3 — Nhiều vai trò của CÙNG MỘT người dùng: OR  (một vai trò đạt là được — "per-role path")
```

| Tầng | Quan hệ | Áp dụng khi |
|---|---|---|
| 1. Quy tắc → Chính sách | **OR** | Một chính sách gồm nhiều quy tắc (chính sách tổ hợp, ví dụ "chủ sở hữu HOẶC cùng phòng") |
| 2. Chính sách → Vai trò | **AND** | Một vai trò được gán nhiều chính sách (ví dụ CFO phải cùng Org **và** trong hạn mức) |
| 3. Vai trò → Người dùng | **OR** | Một người có nhiều vai trò — chỉ cần một vai trò đủ điều kiện là được truy cập |

Phân quyền tổng = **RBAC AND ABAC**: RBAC trả lời "được làm hành động này không" — từ chối thì dừng ngay, không chạy ABAC (`IAM-BR-040`). RBAC cho phép thì mới kiểm ABAC theo 3 tầng trên.

## 3. Ví dụ — vai trò đơn chính sách (AND giữa chính sách)

Vai trò **CFO** gán hai chính sách: `SameOrg` **AND** `ApproveLimit`.

```text
Vai trò CFO
 ├── SameOrg        → Resource.OrgId == User.OrgId
 └── ApproveLimit   → Resource.Amount <= User.ApproveLimit

Duyệt chi (Expense.Approve), Amount = 8.000.000, User.ApproveLimit = 10.000.000, cùng Org
  → SameOrg: PASS · ApproveLimit: PASS → AND cả hai PASS → ALLOW

Duyệt chi Amount = 15.000.000 (vượt hạn mức)
  → SameOrg: PASS · ApproveLimit: FAIL → AND fail → DENY
```

## 4. Ví dụ — chính sách tổ hợp (OR giữa quy tắc trong cùng chính sách)

Chính sách **`OwnerOrSameDept`** gồm 2 quy tắc trong cùng một chính sách: `OwnerOnly` **OR** `SameDepartment`.

```text
Chính sách OwnerOrSameDept (1 Policy, 2 PolicyRule theo Order)
 ├── Rule 1: Resource.CreatedBy == User.Id                        (OwnerOnly)
 └── Rule 2: Resource.DepartmentId == User.DepartmentId           (SameDepartment)

Nhân viên A xem bản ghi do chính A tạo               → Rule 1 PASS → OR đạt → ALLOW
Nhân viên A xem bản ghi của đồng nghiệp cùng phòng    → Rule 1 FAIL, Rule 2 PASS → OR đạt → ALLOW
Nhân viên A xem bản ghi của phòng khác, không phải chủ → cả hai FAIL → DENY
```

Khác với §3: ở đây **một chính sách** chứa nhiều quy tắc (OR nội bộ), còn ở §3 là **hai chính sách riêng** cùng gán trên một vai trò (AND giữa chúng). Không trộn hai cách dùng cho cùng một yêu cầu nghiệp vụ — chọn đúng mô hình theo luật thật (nếu luật là OR thì phải là một chính sách nhiều quy tắc, không phải hai chính sách riêng gán cùng vai trò).

## 5. Giới hạn — chính sách mới cần code (`IAM-BR-044`)

Ở giai đoạn hiện tại, quản trị viên **chỉ gán hoặc bỏ** chính sách có sẵn trong danh sách 7 chính sách chuẩn (§1) cho vai trò — **không** tạo chính sách mới hay tự biên tập quy tắc qua giao diện quản trị. Operand (`Resource.*`, `User.*`) và operator (`==`, `!=`, `>`, `>=`, `<`, `<=`, `IN`, `StartsWith`) cũng chỉ lấy từ danh sách trắng do hệ thống khai báo sẵn (`IAM-BR-042`, `IAM-BR-043`).

Cần một điều kiện phạm vi mới ngoài 7 chính sách chuẩn (ví dụ một thuộc tính nghiệp vụ mới) → phải **yêu cầu đội phát triển bổ sung bằng mã nguồn** (đăng ký operand mới, thêm chính sách seed mới) — không có lối tắt qua UI. Ghi yêu cầu này vào `open-questions.md` hoặc `doc-debt.md` của feature liên quan khi phát sinh (`IAM-FR-041`).

---

## Ghi chú khác

- Chỉ **Admin toàn hệ thống** (toàn quyền, không gắn chính sách nào) mới bỏ qua kiểm ABAC hoàn toàn — thấy mọi dữ liệu. `TenantAdmin` và `OrgAdmin` vẫn luôn kèm `SameTenant`/`SameOrg` tương ứng, không phải wildcard trần (`IAM-BR-047`).
- Khi **tạo** bản ghi mới, hệ thống tự động gắn khách thuê/tổ chức/người tạo theo phạm vi người đang thao tác (auto-stamp) — không tự nhập; sau khi tạo không được sửa sang phạm vi khác (`IAM-BR-046`).
- Khi **đọc danh sách**, hệ thống lọc theo phạm vi trước khi trả về (data scope filter) — không tải hết rồi lọc sau; khi thao tác một bản ghi ngoài phạm vi, trả lỗi "không tìm thấy", không lộ "có nhưng không có quyền" (`IAM-BR-048`).
- Trace: `docs/iam/iam-data-scope/br.md` (`IAM-BR-040`…`IAM-BR-050`), `docs/iam/iam-data-scope/fr.md` (`IAM-FR-035`…`IAM-FR-041`).

---

## Change Log

| Version | Thay đổi | Tác giả |
|---------|----------|---------|
| — | Khởi tạo — 7 chính sách chuẩn + ngữ nghĩa AND/OR (2026-12-05) | SA |
