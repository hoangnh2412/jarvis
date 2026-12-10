---
kind: BR
module: BPF
feature: bpf-core
---

# Business Rules — bpf-core

**Tag đọc lại:** `[OK]` anh hoangnh đã confirm. `[REVIEW]` chưa confirm — hoặc mới thêm, hoặc đang/vừa điều chỉnh. Mục chưa có tag coi như `[REVIEW]`.

| ID | Luật | Tag |
|---|---|---|
| `BPF-BR-001` | Mỗi đơn vị nghiệp vụ (Org, Tenant) có **một hồ sơ doanh nghiệp** (1:1), xác định bằng cặp `(OwnerType, OwnerId)`. Ngoài ra, mỗi đơn vị trong cơ cấu tổ chức (OrgUnit) có thể gắn **tối đa một** hồ sơ doanh nghiệp (1:1); đơn vị không gắn riêng → **thừa kế** hồ sơ từ đơn vị cha gần nhất trên cây. Hồ sơ gắn vào OrgUnit chính là **pháp nhân**. Phần lõi gồm **18 trường**, trong đó **MST (Mã số thuế) bắt buộc**, còn lại tuỳ chọn: MST, Địa chỉ, Tỉnh/Thành phố, Điện thoại, Fax, Email, Website, Logo (URL), Mã thanh toán, Người đại diện, Chức danh, Điện thoại đại diện, Ngày sinh (đại diện), Giới tính (đại diện), Số hộ chiếu, Số CCCD/CMND, Dùng CCCD/CMND thay hộ chiếu (cờ chọn), Số tài khoản ngân hàng, Ngân hàng. Sản phẩm cụ thể mở rộng thêm **khối riêng** (extension), module BPF chỉ lưu trữ payload JSON — không hiểu nội dung. Hồ sơ chỉ **xem và sửa**, không có thao tác tạo riêng — lần lưu đầu tiên tạo hồ sơ luôn. | `[REVIEW]` |
| `BPF-BR-002` | Khi đơn vị chủ sở hữu bị **khoá ghi hoặc khoá hẳn** (mức khoá do module entity quyết — Tenant: `TEN-BR-005`/`006`, Org: `ORG-BR-001`), hồ sơ chỉ xem, không sửa được. | `[OK]` |
| `BPF-BR-003` | Hồ sơ doanh nghiệp gắn vào đơn vị (OrgUnit): mỗi đơn vị gắn **tối đa một** hồ sơ (1:1). Đơn vị không gắn riêng → **thừa kế** hồ sơ từ đơn vị cha gần nhất trên cây phòng ban. Khi gắn: đơn vị phải đang hoạt động và cùng Org. Có thể bỏ gắn hoặc đổi sang hồ sơ khác bất kỳ lúc nào. | `[REVIEW]` |
| `BPF-BR-006` | **MST duy nhất trong Org.** Không tạo hoặc sửa hồ sơ có MST trùng với hồ sơ khác trong cùng Org (kể cả hồ sơ chính của Org). | `[REVIEW]` |

## Danh sách 18 trường (cập nhật 2026-12-02)

| Nhóm | Trường | Giới hạn | Bắt buộc |
|---|---|---|---|
| Pháp lý | **Mã số thuế (MST)** | 20 ký tự | **Có** |
| Thông tin chung | Địa chỉ | 1000 ký tự | Không |
| | Tỉnh/Thành phố | 400 | Không |
| | Điện thoại | 30 | Không |
| | Fax | 30 | Không |
| | Email | 320 | Không |
| | Website | 1000 | Không |
| | Logo (URL) | 1000 | Không |
| | Mã thanh toán | 50 | Không |
| Người đại diện pháp luật | Người đại diện | 400 | Không |
| | Chức danh | 400 | Không |
| | Điện thoại đại diện | 30 | Không |
| | Ngày sinh | — (ngày) | Không |
| | Giới tính | — (Nam/Nữ) | Không |
| | Số hộ chiếu | 50 | Không |
| | Số CCCD/CMND | 50 | Không |
| | Dùng CCCD/CMND thay hộ chiếu | — (cờ chọn) | Không |
| Ngân hàng | Số tài khoản | 50 | Không |
| | Ngân hàng (tên) | 400 | Không |

## Chủ sở hữu hồ sơ

| Cách gắn | Quan hệ | Ví dụ |
|---|---|---|
| OwnerType=`Org`, OwnerId=OrgId | 1:1 — mỗi Org một hồ sơ | Hồ sơ chung "Công ty ABC" |
| OwnerType=`Tenant`, OwnerId=TenantId | 1:1 — mỗi Tenant một hồ sơ | Hồ sơ khách thuê |
| OrgUnit.businessProfileId | 1:1 — mỗi đơn vị gắn tối đa 1; không gắn → thừa kế từ cha | Chi nhánh HN gắn hồ sơ "Chi nhánh ABC HN"; Phòng KD bên dưới thừa kế |

## Thừa kế hồ sơ trên cây phòng ban

```
Org "Tập đoàn ABC" → hồ sơ chính (OwnerType=Org)
├── Chi nhánh HN → gắn hồ sơ "Chi nhánh HN" (MST -001)
│   ├── Phòng KD HN   (không gắn → thừa kế "Chi nhánh HN")
│   └── Kho HN        (không gắn → thừa kế "Chi nhánh HN")
├── Chi nhánh HCM → gắn hồ sơ "Chi nhánh HCM" (MST -002)
│   └── Phòng KD HCM  (không gắn → thừa kế "Chi nhánh HCM")
└── Ban Giám đốc      (không gắn → thừa kế hồ sơ chính Org)
```

## Thay đổi so với phiên bản trước

- Gom **Legal Entity** (entity riêng trong OST) + **Business Profile** thành 1 entity. Pháp nhân = hồ sơ doanh nghiệp có MST gắn vào đơn vị.
- MST thêm vào danh sách trường lõi, bắt buộc (17 → 18 trường). MST duy nhất trong Org.
- Chuyển N:1 → **1:1 + thừa kế** từ cây phòng ban.
- **Bỏ vô hiệu hoá** hồ sơ — hồ sơ chỉ xem và sửa; muốn đơn vị không còn pháp nhân → bỏ gắn.
- Quyết định: DEC-REQ-010 bổ sung 2026-12-02.
