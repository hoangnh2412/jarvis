# Business Glossary — Trạng thái & thuật ngữ

| Version | Date | Author | Status |
|---------|------|--------|--------|
| — | YYYY-MM-DD | | Draft |

> Quy tắc versioning: [`doc-versioning.md`](doc-versioning.md).

**Nguồn sự thật duy nhất** cho mọi **trạng thái** và **thuật ngữ** dùng trong `docs/` — DOC, trace, DOC-16, stakeholder. Các file khác **tham chiếu** file này, không định nghĩa lại.

**Liên quan:** [`doc-versioning.md`](doc-versioning.md) · [stakeholder](../_shared/stakeholder/_index.md) (DOC-02)

---

## Mục lục

| Mục | Nội dung |
|-----|----------|
| **Trạng thái** | |
| [1](#1-doc--status) | DOC — Status |
| [2](#2-sign-off-registry) | Sign-off (registry) |
| [3](#3-doc-16--trạng-thái-thực-thi-tc) | DOC-16 — Trạng thái thực thi TC |
| **Thuật ngữ** | |
| [4](#4-req--priority-fr--ac) | REQ — Priority (FR / AC) |
| [5](#5-registry--author) | Registry — Author |
| [6](#6-dự-án--tm--sh--raci) | Dự án — TM / SH, RACI |
| [6.2](#62-raci--ma-trận-phân-công) | RACI — ma trận phân công *(chi tiết)* |
| [7](#7-doc-16--cột-catalog) | DOC-16 — Cột catalog |
| [8](#8-doc-16--layer-path-priority) | DOC-16 — Layer, Path, Priority |
| [9](#9-doc-16--defect-severity) | DOC-16 — Defect severity |
| **Nghiệp vụ Platform** | |
| [10](#10-platform--thuật-ngữ-nghiệp-vụ) | Platform — thuật ngữ nghiệp vụ |

---

## 1. DOC — Status

Áp dụng: header mọi DOC và trường `status` trong frontmatter artifact.

| Giá trị | Ý nghĩa | Khi nào dùng |
|---------|---------|--------------|
| **Draft** | Bản nháp — đang soạn hoặc chỉnh sửa; chưa đủ điều kiện duyệt | Mặc định khi mở DOC mới hoặc đang cập nhật nội dung |
| **Review** | Đủ nội dung — REQ owner đang rà soát trước sign-off | Author chuyển sang Review khi sẵn sàng ký; đồng bộ header `Status` trong file DOC |
| **Approved** | Đã sign-off REQ owner | Ghi người duyệt + thời gian duyệt |
| **Accepted** | Quyết định đã chốt — **ADR** | Team implement theo ADR; đổi qua ADR mới hoặc CR |
| **Superseded** | Đã thay thế — **ADR** / DOC arch cũ | Có ADR/DOC kế nhiệm; giữ trace lịch sử |
| **Deprecated** | Không dùng nữa — **legacy** | Chỉ tham chiếu |

**Luồng thông thường:** `Draft` → `Review` → *(REQ owner sign-off)* → `Approved`

**ADR:** `Draft` → `Accepted` → `Superseded`

**Version:** `version` trong frontmatter tăng mỗi lần đổi nội dung; duyệt ghi `approved_by` / `approved_at` — [`doc-versioning.md`](doc-versioning.md).

---

## 2. Sign-off (registry)

| Trường | Giá trị | Ý nghĩa |
|--------|---------|---------|
| **Sign-off** | **☐** | Chưa ký — mục Approval chưa `☑` |
| | **☑** | Đã ký REQ owner |
| **Người Sign-off** | **{alias}**, … | REQ owner trong mục Approval — alias hoặc tên ngắn |
| **Ngày sign-off** | **—** | Chưa có ngày trong mục Approval |
| | **YYYY-MM-DD** | Ngày ký REQ owner |

**REQ owner:** người **Accountable** phê duyệt DOC → **Approved** — xác định trong stakeholder ([DOC-02](../_shared/stakeholder/_index.md)) và RACI (§6.2). Stakeholder cấp trên có thể chỉ **Informed** — không chặn duyệt.

**Điều kiện `☐` → `☑`:** Nội dung đủ phạm vi; trace FR↔UC↔AC (nếu DOC REQ); không blocker mở; mục Approval có ngày ký — ghi `approved_by` / `approved_at` trong frontmatter.

---

## 3. DOC-16 — Trạng thái thực thi TC

Áp dụng: cột **Trạng thái** catalog; mục chi tiết TC (**Status**). Cột catalog → [Cột catalog](#7-doc-16--cột-catalog).

| Giá trị | Ý nghĩa |
|---------|---------|
| *(trống)* | Chưa thực thi |
| **Pass** | Đạt kết quả mong muốn |
| **Fail** | Không đạt — tạo defect |
| **Blocked** | Không chạy được (môi trường, dependency, data) |
| **Skip** | Bỏ qua có chủ đích — ghi lý do trong DOC-16 / test report |

Trace matrix (DOC-16 mục trace): **Pass** / **Fail** trên từng dòng FR↔TC.

---

## 4. REQ — Priority (FR / AC)

Áp dụng: cột Priority trong DOC-06, DOC-07.

| Giá trị | Ý nghĩa |
|---------|---------|
| **Must** | Bắt buộc cho release đầu; chặn UAT & go-live nếu chưa đáp ứng |
| **Should** | Quan trọng; có thể hoãn release nhỏ nếu trade-off |
| **Could** | Mong muốn; không chặn UAT / sign-off |

---

## 5. Registry — Author

| Thuật ngữ | Ý nghĩa |
|-----------|---------|
| **Người thực hiện tài liệu** | Khớp trường **Author** / `author` frontmatter — người soạn hoặc cập nhật lần gần nhất |
| Tên / alias | Giá trị trong header & frontmatter (vd. tên đầy đủ, **BA**, alias REQ owner) |

---

## 6. Dự án — TM / SH, RACI

| Ký hiệu | Ý nghĩa |
|---------|---------|
| **TM-xxx** | Thành viên dự án (nội bộ) — [Đăng ký stakeholder](../_shared/stakeholder/02-dang-ky-stakeholder.md) |
| **SH-xxx** | Stakeholder bên ngoài / persona vận hành — [Đăng ký stakeholder](../_shared/stakeholder/02-dang-ky-stakeholder.md) |

### 6.2 RACI — ma trận phân công

Áp dụng: bảng RACI trong [stakeholder — RACI](../_shared/stakeholder/04-raci-so-bo.md) và ma trận tương tự trong dự án.

| Ký hiệu | Tiếng Anh | Tiếng Việt | Vai trò |
|---------|-----------|------------|---------|
| **R** | Responsible | **Người thực hiện** | Làm trực tiếp công việc / deliverable; có thể nhiều **R** trên một hàng |
| **A** | Accountable | **Người chịu trách nhiệm** | **Một** người chốt kết quả; quyền quyết định cuối |
| **C** | Consulted | **Tham vấn** | Cho ý kiến **hai chiều** trước hoặc trong khi làm |
| **I** | Informed | **Được thông báo** | Nhận cập nhật **một chiều** sau khi có quyết định / tiến độ |

**Quy ước đọc bảng RACI:**

| Ghi chú | Ý nghĩa |
|---------|---------|
| **A/R** | Cùng một người vừa **chịu trách nhiệm** vừa **tự thực hiện** |
| Một hàng — một **A** | Mỗi deliverable chỉ **một** Accountable |
| **R** vs **C** | **R** = làm xong việc; **C** = góp ý, không owner công việc |
| **C** vs **I** | **C** = hỏi ý kiến trước khi chốt; **I** = báo cáo sau khi đã chốt |

**Ma trận stakeholder (Ảnh hưởng × Quan tâm):**

| Giá trị | Ý nghĩa |
|---------|---------|
| **Quản lý chặt** | Ảnh hưởng cao, quan tâm cao |
| **Giữ hài lòng** | Ảnh hưởng cao, quan tâm thấp hơn |
| **Thông báo** | Cần đồng bộ định kỳ |
| **Theo dõi** | Giám sát nhẹ |

**Mức Ảnh hưởng / Quan tâm:** Cao · Trung bình (TB) · Thấp.

---

## 7. DOC-16 — Cột catalog

Áp dụng: bảng catalog trong mọi `tc.md` (`docs/{module}/{feature}/tc.md`, DOC-16).

```text
| TC ID | AC | Mô tả | Kết quả mong muốn | Layer | Path | Priority | Test tự động | Trạng thái |
```

| Cột | Ý nghĩa |
|-----|---------|
| **TC ID** | `{MOD}-TC-{NNN}` |
| **AC** | `{MOD}-AC-{NNN}` dòng này kiểm — doc-graph nối TC → AC (cạnh `tests`); TC hiệu năng trỏ thêm `{MOD}-NFR-{NNN}` có ngưỡng |
| **Mô tả** | Tóm tắt kịch bản |
| **Kết quả mong muốn** | Expected outcome ngắn — kiểm được bằng máy |
| **Layer** | [Layer, Path, Priority](#8-doc-16--layer-path-priority) |
| **Path** | [Layer, Path, Priority](#8-doc-16--layer-path-priority) |
| **Priority** | [Layer, Path, Priority](#8-doc-16--layer-path-priority) *(kế thừa FR/AC hoặc quy tắc gán)* |
| **Test tự động** | `{file}#{TC ID}` dưới `autotest/` — hoặc `không tự động được: {lý do} — đề xuất: {cách tự động hoá}` |
| **Trạng thái** | Kết quả thực thi lấy từ CI — [Trạng thái thực thi TC](#3-doc-16--trạng-thái-thực-thi-tc) |

---

## 8. DOC-16 — Layer, Path, Priority

### Layer — tầng kiểm thử chính

| Giá trị | Ý nghĩa |
|---------|---------|
| `E2E` | Kiểm thử qua UI portal (FE + BE) |
| `FE` | Client validation; không gọi API |
| `BE/API` | API / integration; không qua UI |
| `FE/BE` | Validation FE **và** BE — ghi rõ trong DOC-16 chi tiết nếu chỉ một tầng |
| `PERF` | Hiệu năng — thời gian phản hồi, tải, người dùng đồng thời; ngưỡng lấy từ NFR (cột **AC** trỏ `{MOD}-NFR-…`), không tự đặt |

> Cột **Layer** = tầng **chính** khi thực thi catalog (một TC có thể chạy nhiều tầng).

### Path — loại luồng

| Giá trị | Ý nghĩa |
|---------|---------|
| `Happy` | Luồng thành công |
| `Unhappy` | Từ chối / lỗi nghiệp vụ / unauthorized |
| `Validation` | Input không hợp lệ (subset Unhappy) — **Priority** mặc định **Must** |

### Priority — catalog TC

| Giá trị | Ý nghĩa |
|---------|---------|
| `Must` | Map FR/AC **Must** — bắt buộc pass trước UAT / sign-off |
| `Should` | Map FR/AC **Should** hoặc TC edge bổ sung |
| `Could` | Map FR/AC/BR **Could** — không chặn UAT; chạy khi còn capacity |

**Quy tắc gán Priority (TC):**

1. TC có **FR / AC** → kế thừa priority DOC-06 / DOC-07.
2. **Path** = `Validation` → **Must** (trừ khi DOC-16 ghi khác).
3. TC chỉ **BR / UC** (edge) → mặc định **Should**.
4. TC không map requirement → **Could**.
5. Smoke / UAT: **Must** trước → **Should** regression → **Could** tùy chọn.

---

## 9. DOC-16 — Defect severity

| Severity | Ý nghĩa | SLA fix (tham chiếu) |
|----------|---------|------------------------|
| **Critical** | Chặn production / go-live | 24h |
| **High** | Tính năng chính hỏng | 3 ngày |
| **Medium** | Có workaround | Sprint kế |
| **Low** | Cosmetic | Backlog |

---

## 10. Platform — thuật ngữ nghiệp vụ

Từ dùng trong tài liệu nghiệp vụ module (BR/UC/FR/AC) và README feature. Tài liệu nghiệp vụ dùng đúng từ này, không đặt tên khác (DEC-REQ-001, [docs-convention](docs-convention.md)).

| Thuật ngữ | Nghĩa một dòng |
|-----------|----------------|
| **Site Platform** | Nơi đội vận hành nền tảng đăng nhập; không thuộc khách thuê nào |
| **Đội vận hành** (quản trị Platform) | Người dùng đăng nhập Site Platform; tạo/khoá tenant, tổ chức, người dùng & quyền của đội vận hành, cấu hình chung. Hai tên chỉ cùng một actor — dùng "Đội vận hành" trong tài liệu nghiệp vụ |
| **Site App** | Nơi người dùng của một khách thuê đăng nhập; phải chọn tenant và tổ chức |
| **Tenant** (khách thuê) | Một khách hàng thuê nền tảng; có thể có tenant con (chi nhánh, đại lý) |
| **Tổ chức** (organization) | Đơn vị kinh doanh trong một tenant, ví dụ người bán trên hoá đơn; có thể có tổ chức cha |
| **Hồ sơ doanh nghiệp** (Business Profile) | Thông tin pháp lý/liên hệ dùng trên hoá đơn, hợp đồng, báo cáo pháp lý — 18 trường lõi (MST bắt buộc) + khối mở rộng theo sản phẩm. Org/Tenant: 1:1. Gắn vào đơn vị trong cơ cấu (OrgUnit): N:1 = pháp nhân. Module `BPF` — DEC-REQ-010. Khác *hồ sơ người dùng* (user profile, thuộc IAM) |
| **Cơ cấu tổ chức** | Phòng ban (đơn vị) và thành viên bên trong một tổ chức. Pháp nhân gắn vào đơn vị qua hồ sơ doanh nghiệp (BPF). Danh mục nghề nghiệp (chức danh, chức vụ, ngạch, bậc) và loại đơn vị tham chiếu từ module Danh mục (CAT) |
| **IAM** | Tài khoản & phân quyền: đăng nhập, người dùng, vai trò & quyền, phạm vi dữ liệu |
| **Vai trò & quyền** (RBAC) | Vai trò gồm các quyền chức năng; người dùng được gán vai trò |
| **Phạm vi dữ liệu** (ABAC) | Luật ai thấy / sửa được dữ liệu nào theo thuộc tính (cùng phòng ban, hạn mức…) |
| **Chính sách phạm vi** (Policy) | Tập hợp điều kiện xác định người dùng được thao tác trên dữ liệu nào (ABAC). Gán cho vai trò. 7 chính sách chuẩn: SameTenant, SameOrg, SameOrganizationalUnit, SameLegalEntity, WithinOuSubtree, OwnerOnly, ApproveLimit. Module `IAM` feature `iam-data-scope` |
| **Danh mục quyền** (Permission Catalog) | Danh sách quyền khai báo sẵn trong mã nguồn, nạp lúc khởi động. Tách riêng site Platform và site App. Không tạo/sửa/xoá qua giao diện. Module `IAM` feature `iam-roles` |
| **Phiên làm mới** (Refresh Token) | Vé dùng để lấy phiên truy cập mới mà không đăng nhập lại. Hết hạn thì phải đăng nhập lại. Module `IAM` feature `iam-auth` |
| **Phiên truy cập** (Access Token) | Vé hệ thống cấp sau đăng nhập, mang thông tin người dùng, site, tenant, tổ chức, chế độ đọc/ghi. Có thời hạn. Module `IAM` feature `iam-auth` |
| **Quy tắc phạm vi** (Policy Rule) | Biểu thức điều kiện trong chính sách phạm vi: `Vế trái Phép_so_sánh Vế phải` (vd: Resource.OrgId == User.OrgId). Module `IAM` feature `iam-data-scope` |
| **Quyền** (Permission) | Hành động được phép làm (RBAC) — "người dùng được làm gì?". Gán cho vai trò; người dùng thừa hưởng từ mọi vai trò. Module `IAM` feature `iam-roles` |
| **Role Governance** | Luật cấp bậc: người thao tác chỉ được tạo/sửa/xoá vai trò hoặc người dùng có cấp thấp hơn mình. Chỉ gán quyền/chính sách mình đang có. Module `IAM` |
| **Vai trò hệ thống** (System Role) | Vai trò cố định do hệ thống tạo sẵn: Admin (1000), TenantAdmin (900), OrgAdmin (800). Bất biến — không sửa/xoá/đổi quyền. Module `IAM` feature `iam-roles` |
| **Vai trò nghiệp vụ** (Business Role) | Vai trò do quản trị viên tạo thêm (Director, CFO, Sales Manager…), thuộc riêng một tenant hoặc org. Module `IAM` feature `iam-roles` |
| **Khoá ghi** | Vẫn đăng nhập được nhưng chỉ xem |
| **Khoá hẳn** | Không đăng nhập được |
| **Chuyển sang tenant con** | Người dùng tenant cha làm việc trong tenant con với đúng quyền của mình ở tenant cha |
| **Tài khoản quản trị đầu tiên** | Tài khoản được tạo cùng lúc với tenant / tổ chức để có người vào dựng tiếp |
| **Danh mục** (Catalog) | Tập hợp các mục dùng chung trong hệ thống, phân theo nhóm; 3 tầng scope: System / Tenant / Org. Module `CAT` — DEC-REQ-009, DEC-ARC-006 |
| **Nhóm danh mục** (Catalog Group) | Nhóm phân loại trong danh mục — ví dụ: Chức danh, Chức vụ, Ngạch, Bậc, Loại đơn vị. Có thể thuộc nhóm cha (1 cấp) |
| **Mục danh mục** (Catalog Item) | Giá trị cụ thể trong nhóm — ví dụ: Kỹ sư, Trưởng phòng, G3 Senior, Phòng. Consumer tham chiếu bằng Id |
| **Ghi đè** (Override / Shadow) | Tenant hoặc Org tạo bản ghi cùng mã ở tầng thấp hơn để tuỳ chỉnh tên, thứ tự, ẩn, vô hiệu, đổi vị trí cây — riêng cho scope mình. Xoá override = quay lại mặc định |
| **Danh mục hiệu lực** (Effective) | Kết quả truy vấn sau khi gộp 3 tầng scope: mục trùng mã lấy tầng gần nhất (Org > Tenant > System), trả Id bản gốc |
| **Nhóm cha-con** (Inter-group) | Nhóm con thuộc nhóm cha (1 cấp). Mục trong nhóm con bắt buộc trỏ về mục trong nhóm cha. VD: Bậc thuộc Ngạch |
| **Mục cha-con** (Intra-group) | Mục có mục cha trong cùng nhóm, tạo cây phân cấp. VD: Chức vụ TGĐ > GĐ > Trưởng phòng |
| **Chức danh** (Job Title) | Tên gọi nghề nghiệp — người này làm nghề gì? Ví dụ: Kỹ sư phần mềm, Kế toán viên |
| **Chức vụ** (Job Position) | Vai trò quản lý trong tổ chức — giữ vị trí gì? Ví dụ: Trưởng phòng, Phó phòng. Có cây cha-con phục vụ ABAC |
| **Ngạch** (Job Grade) | Cấp độ nghề nghiệp — thuộc cấp nào? Ví dụ: G1 Junior, G3 Senior. Tuỳ chọn |
| **Bậc** (Job Step) | Mức phát triển trong một ngạch — ở mức nào? Ví dụ: Bậc 1, Bậc 2. Tuỳ chọn, thuộc một ngạch |
| **Đơn vị** (Organizational Unit) | Phòng ban xếp thành cây trong cơ cấu tổ chức; thuộc một Org |
| **Pháp nhân** (Legal Entity) | Hồ sơ doanh nghiệp (Business Profile) có MST gắn vào đơn vị tổ chức; không phải entity riêng — dùng chung module BPF (DEC-REQ-010) |
| **Thành viên** (Member) | Người dùng (User) được gán vào một đơn vị, kèm chức vụ, ngạch, bậc, chức danh từ danh mục dùng chung |
| **Loại đơn vị** (Unit Type) | Phân loại đơn vị tổ chức — Phòng, Ban, Nhóm, Bộ phận; tham chiếu từ danh mục dùng chung |

---

## Change Log

| Version | Thay đổi | Tác giả |
|---------|----------|---------|
| — | *(chưa có — chờ approve lần đầu)* | — |
