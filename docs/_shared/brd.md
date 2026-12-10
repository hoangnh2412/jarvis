# DOC-03 — BRD

| Version | Date | Author | Status |
|---------|------|--------|--------|
| — | 2026-11-23 | BA | Draft |

> Khung đầy đủ: [template DOC-03](../../../discovery/templates/DOC-03-brd.md). Cách viết: [docs-convention](../00-governance/docs-convention.md) — gạch đầu dòng, có use case, cho người dùng Platform đọc.

## 1. Platform là gì

- Bộ nền tảng dùng chung để xây phần mềm doanh nghiệp (.NET + React): đăng nhập, tổ chức, phân quyền, cài đặt, thông báo, tệp, nhập xuất, quy trình.
- Người dùng Platform là **đội xây hệ thống** trên nền này: họ lấy module có sẵn, không tự làm lại.
- Chi tiết vì sao và cho ai: [DOC-01](DOC-01-vision-business-case.md), [DOC-02](DOC-02-stakeholder-analysis.md) (`TBD`).

## 2. Hai site

- **Site Platform** — cho đội vận hành nền tảng. Đăng nhập không cần chọn khách thuê. Quản lý khách thuê (tenant), tổ chức, người dùng và quyền của đội vận hành, cấu hình chung.
- **Site App** — cho người dùng của **một** khách thuê. Đăng nhập phải chọn tenant và tổ chức; dữ liệu nhìn thấy là của tenant/tổ chức đó.
- Tài khoản của site này không dùng được ở site kia.
- **Site Tenant có hai khu** (quản lý tenant / làm việc Org) **phải tách rõ** — route, menu, quyền của hai khu không trộn lẫn — để sau này vẫn tách được thành site riêng nếu cần, không phải viết lại. Chi tiết kỹ thuật: ADR mới của SA (doc-debt #9).
- Use case: Công ty A thuê nền tảng. Đội vận hành (site Platform) mở tenant "Công ty A" và tạo admin cho A. Admin A đăng nhập site App để dựng phòng ban, tạo người dùng, cấu hình riêng của A.

## 3. Luật xuyên suốt

- **Tenant không sở hữu dữ liệu nghiệp vụ; Org mới sở hữu.** Tenant quản lý Org và license. Tenant cần dữ liệu riêng thì tạo Org cho chính mình. Chi tiết: [TEN DOC-04](../03-modules/tenant/DOC-04-business-rules.md).
- **Tên site (chốt 2026-11-24, DEC-REQ-003):** *Site Platform* (đội vận hành) và *Site Tenant* (người của tenant; chọn Org để vào khu làm việc của Org, không chọn thì ở khu quản lý tenant — chọn Org không bắt buộc). Tài liệu hiện còn dùng "site App" = site Tenant.

- **Khách thuê có cấp con.** Tenant có thể có tenant con (chi nhánh, đại lý). Người dùng tenant cha được chuyển sang làm việc ở tenant con với **đúng quyền của mình ở tenant cha**; dữ liệu nhìn thấy là của tenant con.
- **Tổ chức có cấp con.** Trong một tenant, tổ chức có thể có tổ chức cha.
- **Không xoá tenant / tổ chức, chỉ khoá.** Hai mức: *khoá ghi* — vẫn đăng nhập nhưng chỉ xem; *khoá hẳn* — không đăng nhập được. Khoá cha thì mọi tenant con và tổ chức bên trong khoá theo. Có hiệu lực ở lần đăng nhập kế tiếp.
- **Tạo tenant / tổ chức luôn kèm tài khoản quản trị đầu tiên**, để có người vào dựng tiếp.
- Quyết định kỹ thuật tương ứng: ADR [realm-scope-lock](../04-platform/DOC-09-adr/2026-11-19_platform_realm-scope-lock.md) (chỉ tham chiếu, không cần đọc để hiểu nghiệp vụ).

## 4. Module index

Đăng ký mỗi module — mỗi dòng map tới folder `03-modules/{module-id}/`. Trừ **Tenant** chỉ có ở site Platform, mọi module thiết kế cho **cả hai site**; cột *Bật ở Platform* nói giai đoạn hiện tại site Platform dùng module nào.

| Module ID | MOD prefix | Tên hiển thị | Folder | Site | Bật ở Platform (giai đoạn này) | Phụ thuộc | Priority | In scope | Ghi chú |
|-----------|------------|--------------|--------|------|-------------------------------|-----------|----------|----------|---------|
| `tenant` | `TEN` | Tenant — khách thuê | `03-modules/tenant/` | Platform | ✔ | — | TBD | ☑ | Có cấp con; khoá 2 mức |
| `organization` | `ORG` | Organization — tổ chức | `03-modules/organization/` | cả hai | ✔ | TEN | TBD | ☑ | Có cấp con; hồ sơ tổ chức; App chỉ xem + cập nhật hồ sơ |
| `iam` | `IAM` | IAM — tài khoản & phân quyền | `docs/iam/` | cả hai | ✔ đầy đủ | TEN, ORG | TBD | ☑ | 4 phần: đăng nhập & phiên · người dùng · vai trò & quyền · phạm vi dữ liệu |
| `catalog` | `CAT` | Danh mục | `docs/catalog/` | cả hai | — | ORG, IAM | TBD | ☑ | Danh mục dùng chung: nhóm + mục, 3 tầng scope (System/Tenant/Org), cha-con, override (shadow + Id gốc), seed. 4 feature: cat-management, cat-override, cat-query, cat-seed. ADR + DEC-ARC-006 (2026-12-04) |
| `business-profile` | `BPF` | Business Profile — hồ sơ doanh nghiệp | `docs/business-profile/` | cả hai | ✔ | ORG | TBD | ☑ | Hồ sơ doanh nghiệp dùng chung (18 trường, MST bắt buộc + extension); Org 1:1, Tenant 1:1, OrgUnit N:1 (= pháp nhân). Code: `Platform.Modules.OrgProfile` |
| `org-structure` | `OST` | Cơ cấu tổ chức | `docs/org-structure/` | cả hai | ✔ (code Platform chưa có — [doc-debt #4](../../memory/doc-debt.md)) | ORG, IAM, CAT, BPF | TBD | ☑ | Phòng ban, thành viên; pháp nhân gắn qua BPF |
| `setting` | `SET` | Cài đặt | `03-modules/setting/` | cả hai | ✔ | TEN, ORG | TBD | ☑ | Cấu hình ba phạm vi: chung (Platform) / riêng tenant / riêng tổ chức (Org), kế thừa Org → Tenant → Platform |
| `num` | `NUM` | Numbering — sinh số tuần tự | `docs/num/` | cả hai | — | ORG, SET | TBD | ☑ | Dịch vụ hạ tầng T2; API Next() cấp số/mã tuần tự cho mọi module; template + sequence + history |
| `notification` | `NTF` | Thông báo | `03-modules/notification/` | cả hai | — | IAM | TBD | ☑ | Thông báo trong hệ thống, thời gian thực |
| `file` | `FIL` | Tệp | `03-modules/file/` | cả hai | — | IAM | TBD | ☑ | Lưu, tải, quản lý tệp theo thư mục |
| `import-export` | `IEX` | Nhập / xuất | `03-modules/import-export/` | cả hai | — | IAM, FIL | TBD | ☑ | Nhập, xuất Excel theo mẫu |
| `workflow` | `WFL` | Quy trình | `03-modules/workflow/` | cả hai | — | IAM, OST | TBD | ☑ | Luồng công việc nhiều bước, phê duyệt |
| `messaging` | `MSG` | Nhắn tin | `03-modules/messaging/` | cả hai | — | SET | TBD | ☑ | Gửi email / tin nhắn ra ngoài |
| `license` | `LIC` | License | `03-modules/license/` | cả hai | — | TEN, ORG | TBD | ☐ làm sau | Tenant cấp license cho Org (gói, hạn, số lượng). Chưa có code — doc-debt #5 |

- *Priority* để `TBD` chờ chốt (đề xuất: Must = TEN, ORG, IAM, SET; Should = OST, NTF, FIL, IEX; Could = WFL, MSG).
- *Phụ thuộc* = nên đọc module nào trước; không phải ràng buộc kỹ thuật.

**Ví dụ ID:** `TEN-FR-001`, `IAM-UC-003`, `ORG-BR-002` (MOD = cột MOD prefix).

## 5. Ngoài phạm vi

- Nghiệp vụ riêng của từng sản phẩm xây trên Platform (hoá đơn, bán hàng, kế toán…).
- Xoá cứng tenant / tổ chức / người dùng.
