---
kind: BR
module: CAT
feature: cat-override
---

# Override và tuỳ chỉnh — Luật nghiệp vụ

> Quyết định thiết kế chi tiết: [ADR 2026-12-04](../../_shared/adr/2026-12-04_platform_catalog-module.md). Thuật ngữ: [business-glossary](../../_governance/business-glossary.md).

## Override (ghi đè)

| ID | Luật |
|---|---|
| `CAT-BR-008` | **Ghi đè nhóm và mục.** Tenant hoặc Org có thể **ghi đè** (override) nhóm hoặc mục của tầng cao hơn bằng cách tạo bản ghi cùng mã ở tầng thấp hơn. Override **nhóm** có thể đổi: tên hiển thị, thứ tự, metadata — không đổi nhóm cha (`parentGroupCode`). Override **mục** có thể đổi: tên hiển thị, thứ tự, metadata, trạng thái hoạt động, trạng thái ẩn, vị trí trong cây cha-con. Cơ chế giống nhau cho cả nhóm và mục: hệ thống trả Id bản gốc, dữ liệu từ tầng gần nhất (xem BR-009). Ví dụ: System có mục "Giám đốc" (mã `GD`), Org A tạo mục mã `GD` ở scope Org → Org A thấy tên do mình đặt thay vì tên System. |
| `CAT-BR-009` | Khi truy vấn, hệ thống trả **định danh (Id) của mục gốc** (tầng cao nhất — System hoặc Tenant), nhưng **dữ liệu (tên, thứ tự, metadata…) lấy từ tầng gần nhất**. Module tiêu thụ lưu Id mục gốc → Id ổn định vĩnh viễn, không ảnh hưởng khi tạo/xoá override. Mục do Org/Tenant tự tạo mới (không phải override) → trả Id của chính nó. |
| `CAT-BR-010` | **Ẩn** mục của tầng cao hơn: tạo override với `isHidden = true`. Mục bị ẩn không hiển thị trong danh sách cho người dùng chọn, nhưng vẫn tồn tại trong hệ thống. Ví dụ: Org A không dùng chức vụ "Phó Tổng Giám đốc" → tạo override ẩn → dropdown chức vụ của Org A không hiển thị "PGĐ". |
| `CAT-BR-011` | **Vô hiệu hoá** mục của tầng cao hơn: tạo override với `isActive = false`. Mục vô hiệu hoá vẫn hiển thị (đánh dấu) nhưng không cho chọn mới. |
| `CAT-BR-012` | **Xoá override** = đánh dấu xoá mềm (`DeletedAt`) trên bản ghi override → quay lại mặc định. Hệ thống trả lại dữ liệu từ tầng gốc (System hoặc Tenant). Ví dụ: Org A xoá override "Giám đốc" → bản ghi override có `DeletedAt` → Org A thấy lại tên/thứ tự/trạng thái do System đặt. |
| `CAT-BR-013` | **Mục gốc đã được sử dụng** (module tiêu thụ đang tham chiếu Id gốc) thì không xoá mềm mục gốc — chỉ có thể vô hiệu hoá hoặc ẩn qua override. Bản ghi override **xoá mềm được** (revert — BR-012) vì module tiêu thụ lưu Id gốc, không lưu Id bản ghi override. |
| `CAT-BR-014` | **Không xoá** nhóm hoặc mục ở tầng cao hơn tầng mình. Org không xoá mục System/Tenant. Tenant không xoá mục System. |
| `CAT-BR-015` | **Cấm ẩn mục có con** trong cây cha-con (xem mục Phân cấp). Phải ẩn từ lá lên — ẩn mục con trước, rồi mới ẩn mục cha. |
| `CAT-BR-016` | **Override ảnh hưởng đúng 1 mục.** Khi override đổi vị trí cha-con, các mục con của mục bị override không tự động di chuyển theo. Ví dụ: Override "Giám đốc" đổi từ con TGĐ → gốc riêng; "Trưởng phòng" vẫn là con "Giám đốc", không di chuyển. |
| `CAT-BR-017` | **Override và thay đổi tầng gốc.** Nếu tầng gốc (System) đổi tên mục, Org đang override mục đó không thấy thay đổi (override thắng). Khi Org xoá override → thấy tên mới do System đặt. |
| `CAT-BR-018` | **Nhiều Org override cùng mục System:** mỗi Org có override riêng, độc lập. Org A đặt tên "Giám đốc điều hành", Org B đặt "Director" — cùng mục gốc System, Id giống nhau, dữ liệu khác nhau. |

## Kiểm tra sử dụng

| ID | Luật |
|---|---|
| `CAT-BR-029` | Trước khi **vô hiệu hoá hoặc ẩn** mục, hệ thống kiểm tra module tiêu thụ có đang sử dụng mục đó không. Module tiêu thụ đăng ký callback kiểm tra (`ICatalogUsageChecker`). |
