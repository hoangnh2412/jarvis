---
kind: BR
module: CAT
feature: cat-management
---

# Quản lý nhóm và mục — Luật nghiệp vụ

> Quyết định thiết kế chi tiết: [ADR 2026-12-04](../../_shared/adr/2026-12-04_platform_catalog-module.md). Thuật ngữ: [business-glossary](../../_governance/business-glossary.md).

## Cấu trúc dữ liệu

| ID | Luật |
|---|---|
| `CAT-BR-001` | Hệ thống có **danh mục dùng chung** (Catalog) cho toàn bộ hệ thống. Danh mục gồm hai đối tượng: **nhóm** (CatalogGroup) và **mục** (CatalogItem). Nhóm phân loại — ví dụ: Chức danh, Chức vụ, Ngạch, Loại đơn vị. Mục là giá trị cụ thể trong nhóm — ví dụ: Kỹ sư, Trưởng phòng, G3 Senior, Phòng. |
| `CAT-BR-002` | Mỗi **nhóm** có: mã duy nhất (Code), tên hiển thị, thứ tự sắp xếp, metadata mở rộng (JSON). Nhóm do hệ thống tạo sẵn (`isSystem`) không xoá được. |
| `CAT-BR-003` | Mỗi **mục** có: mã duy nhất trong nhóm (cùng phạm vi), tên hiển thị, thứ tự sắp xếp, trạng thái hoạt động (`isActive`), trạng thái ẩn (`isHidden`), metadata mở rộng (JSON). Mã mục không đổi sau khi tạo. |

## Phạm vi 3 tầng (Scope)

| ID | Luật |
|---|---|
| `CAT-BR-004` | Nhóm và mục có **3 tầng phạm vi**: **(a) System** — dùng chung cả hệ thống, chỉ quản trị nền tảng (Platform admin) tạo/sửa/xoá; **(b) Tenant** — dùng chung cho một khách thuê, quản trị khách thuê (Tenant admin) tạo/sửa/xoá; **(c) Org** — riêng một tổ chức, quản trị tổ chức (Org admin) tạo/sửa/xoá. |
| `CAT-BR-005` | **Mọi tầng** đều tạo được nhóm mới và mục mới. Ví dụ: Org tạo nhóm "Loại phòng họp" dùng riêng cho Org đó; Tenant tạo nhóm "Hạng thẻ thành viên" dùng chung cho các Org trong Tenant. |

## Phân cấp (Hierarchy)

| ID | Luật |
|---|---|
| `CAT-BR-019` | **Nhóm cha-con (inter-group):** Nhóm có thể thuộc một nhóm cha (`parentGroupCode`). Chỉ cho phép **1 cấp** (nhóm cha không có nhóm cha). Mục trong nhóm con **bắt buộc** trỏ về một mục trong nhóm cha. Ví dụ: nhóm Bậc thuộc nhóm Ngạch — mỗi bậc phải thuộc một ngạch. |
| `CAT-BR-020` | **Mục cha-con trong cùng nhóm (intra-group):** Mục có thể có mục cha trong cùng nhóm (tuỳ chọn), tạo thành cây phân cấp. Không giới hạn độ sâu. Ví dụ: chức vụ TGĐ > GĐ > PGĐ > Trưởng phòng > Phó phòng > Nhân viên. |
| `CAT-BR-021` | **Kết hợp:** Một nhóm có thể dùng cả hai mô hình cha-con cùng lúc. Ví dụ: nhóm Bậc vừa thuộc nhóm Ngạch (inter-group), vừa có cây cha-con bên trong (intra-group: Bậc 3 > Bậc 2 > Bậc 1). |
| `CAT-BR-022` | **Chống vòng lặp:** Hệ thống kiểm tra khi tạo/sửa quan hệ cha-con — nếu tạo thành vòng lặp thì từ chối. Áp dụng cho cả inter-group và intra-group. |
| `CAT-BR-023` | **Cha-con chỉ trong cùng phạm vi** khi tạo mới. Override có thể lưu vị trí cha-con khác với mục gốc — cho phép Org đổi vị trí mục trong cây. Override không lưu vị trí cha → lấy vị trí từ mục gốc. |

## Mã duy nhất (Unique Key)

| ID | Luật |
|---|---|
| `CAT-BR-024` | Nhóm: mã duy nhất trong bộ **(Code, Tenant, Org)**. Cùng mã nhóm ở phạm vi khác nhau = override nhóm. |
| `CAT-BR-025` | Mục: mã duy nhất trong bộ **(GroupCode, Code, Tenant, Org)**. Cùng mã mục trong group khác = OK (mã `SENIOR` vừa trong Ngạch vừa trong Chức vụ). |
| `CAT-BR-026` | **Mã không đổi** sau khi tạo. Muốn đổi mã = tạo mục mới, migrate tham chiếu, xoá mục cũ. |

## Module tiêu thụ (Consumer)

| ID | Luật |
|---|---|
| `CAT-BR-027` | Module tiêu thụ tham chiếu mục bằng **Id** (định danh duy nhất toàn hệ thống), không tạo ràng buộc khoá ngoại trong cơ sở dữ liệu. |
| `CAT-BR-028` | Module tiêu thụ gọi Catalog qua **giao diện nội bộ** (Contracts, in-process), không qua API REST. |

## Metadata và mở rộng

| ID | Luật |
|---|---|
| `CAT-BR-030` | Nhóm và mục có **metadata** mở rộng (JSON). Module Catalog chỉ lưu trữ, không hiểu nội dung. Module cấu hình (Setting) khai báo cấu trúc metadata cho từng nhóm. Module tiêu thụ tự đọc và xử lý metadata. |
| `CAT-BR-031` | Các trường mở rộng dành cho nghiệp vụ cụ thể (icon, màu sắc, mô tả chi tiết…) **không nằm trong bảng Catalog**. Module tiêu thụ tự quản lý bảng mở rộng riêng, tham chiếu Id mục Catalog. Ví dụ: module Cơ cấu tổ chức quản lý icon loại đơn vị trong bảng riêng của mình. |

## Khoá và bảo mật

| ID | Luật |
|---|---|
| `CAT-BR-034` | Module Catalog **không tự kiểm tra** trạng thái khoá (lock) của tenant/tổ chức. Hệ thống đã có middleware kiểm tra ở tầng request — khi tenant/tổ chức bị khoá ghi, mọi thao tác ghi bị chặn trước khi vào Catalog. Thao tác đọc danh mục vẫn hoạt động bình thường. |
