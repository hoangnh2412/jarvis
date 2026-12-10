# Sổ nợ tài liệu (`doc-debt`)

**Cái gì còn thiếu, và vì sao chấp nhận thiếu.**

Chế độ `mvp` và `maintain` cố tình **không** điền đủ 19 DOC — đó là lựa chọn hợp lý, không phải cẩu thả. Nhưng lựa chọn đó chỉ lành mạnh khi món nợ **hiện hình**. File này là chỗ nợ hiện hình.

Nằm ở gốc `memory/` vì nó **cắt ngang mọi phase** — *bản đồ đường lên `standard`* (ADR-020). Không nhầm với [`open-questions.md`](open-questions.md) (nợ tiền đề phiên) hay `memory.md` (nhắc việc cá nhân, gitignore).

> Chế độ `standard` thường để file này rỗng. Không rỗng cũng không sao: nó thành danh sách việc trước khi chốt baseline.

## Vì sao phải ghi

- **Trả nợ được** — lên `standard` là làm theo danh sách này, không phải ngồi nhớ lại.
- **Bàn giao được** — người mới đọc một file là biết tài liệu hụt ở đâu.
- **Không tự lừa mình** — không ghi thì sau vài tháng "tạm thời thiếu" thành "vốn dĩ không có".

## Sổ nợ

| # | Thiếu gì | Module / phạm vi | Vì sao chấp nhận thiếu | Cần trước khi | Trạng thái |
|---|----------|------------------|------------------------|---------------|------------|
| 1 | DOC-03 bảng module (dòng tenants, orgs, identity, settings, companyprofile) · DOC-04 BR khoá Tenant/Org · DOC-06 FR + DOC-07 AC cho realm / phạm vi / khoá / hồ sơ Org · DOC-08/11/12 phần đổi theo ADR · DOC-13 NFR | dự án · tenants · orgs · identity | Code đã có trước hồ sơ; kế hoạch 2026-11-19 chạy theo ADR 2026-11-19_platform_realm-scope-lock thay FR/AC; readiness #3 BYPASS theo lệnh "thực hiện toàn bộ" của người dùng 2026-11-19 | chốt baseline v1.0 | ☐ nợ |
| 2 | Sample dùng `DevBypassTenantConnectionStringResolver` (mọi tenant chung một CSDL). Khi bỏ bypass: tenant mới tạo phải có chuỗi kết nối (`PUT …/connection`) **trước** khi `IPlatformCatalogAdminProvisioner` ghi admin; `SampleIdentityDbContext` trỏ tenant gốc cần CSDL tenant gốc tồn tại. Chưa có DOC-17 runbook cho bước này | Sample · tenants · identity | Môi trường dev một CSDL; người dùng chốt "môi trường test, không cần migrate" 2026-11-19 | trước khi tách CSDL theo tenant | ☐ nợ |
| 3 | Autotest E2E (`autotest/sample`) chưa chạy với host thật — chỉ `tsc` + `--list`; lint FE còn ~145 lỗi cũ nên tiêu chí "lint xanh" đổi thành "không thêm lỗi mới" | autotest · frontend | Không có host/.env trong phiên; lỗi lint là nợ trước ADR | trước khi ký T2 / baseline | ☐ nợ |
| 4 | Cơ cấu tổ chức (OST) và Phạm vi dữ liệu (ABAC) cho **site Platform**: DOC-03 ghi "bật", DEC-REQ-001 chốt, nhưng code chỉ có cho App (ADR D1 cũ, test kiến trúc còn khẳng định OST thuộc App) | org-structure · iam · Platform | Người dùng chốt phạm vi 2026-11-23 sau khi code đợt 1 đã xong; tài liệu là SSOT nên mô tả trước | trước khi mở việc code OST/ABAC Platform | ☐ nợ |
| 5 | Module **License** (`LIC`): tenant cấp license cho Org — chưa có DOC, chưa có code | license | Anh hoangnh chốt "module riêng, làm sau" 2026-11-23 | trước khi Org cần kiểm license | ☐ nợ |
| 6 | ~~`TEN-BR-010`: quản trị tenant tự tạo tenant con / Org trong nhánh mình~~ — **đã code** `AppTenantController.CreateAsync` (POST `/app/tenants`, kiểm cha trong nhánh qua `ITenantScopeTree`), commit `1c55e52` 2026-11-29. Khu quản lý tenant ở site Tenant (frontend) nếu chốt B vẫn còn mở | tenant · orgs · iam · frontend | — | — | ✅ hết nợ (BE); FE site Tenant còn `TBD` |
| 7 | `TEN-BR-011`: metadata tenant + Cài đặt định nghĩa trường mở rộng (tên, ý nghĩa, kiểu) — chưa có code, chưa có DOC ở `SET` | tenant · setting | Chốt nghiệp vụ 2026-11-23 | trước khi có trường mở rộng đầu tiên | ☐ nợ |
| 8 | Luật "đổi ngữ cảnh làm việc sang tenant con / Org của tenant con" (trước đây `TEN-BR-009`) dời về IAM theo DEC-REQ-003. **IAM đã có docs folder** (`docs/iam/`) và `IAM-BR-009` đánh dấu `TBD` cho nội dung này. Nội dung đã chốt chi tiết (DEC-REQ-005): Org thuộc tenant JWT luôn vào được; chuyển tenant con cần quyền chung "chuyển sang tenant con" (áp mọi tenant con); mở Org của tenant con cần thêm quyền chung "truy cập Org tenant con" (theo phân cấp vai trò, không gán riêng từng Org); quản trị tenant gốc tự cấp hai quyền. **Còn nợ**: nội dung chi tiết DEC-REQ-005 chưa triển khai thành FR/AC riêng trong `iam-auth` | iam · tenant | Chốt nghiệp vụ 2026-11-24 (open-questions #19, DEC-REQ-005); IAM docs folder tạo 2026-12-03 | trước khi code đổi ngữ cảnh / chốt baseline module IAM hoặc Tenant | ☐ nợ (giảm) |
| 9 | ADR `realm-scope-lock` D2 giả định đăng nhập App/Tenant **bắt buộc** có org claim (thiếu → 401 `SessionScopeMissing`) — mâu thuẫn với quyết định #18 (chọn Org không bắt buộc ở site Tenant). Cần ADR mới/bổ sung (SA): token/scope khi chưa chọn Org, route + quyền tách 2 khu theo kỷ luật DEC-REQ-004 | platform · tenant · iam | Quyết định nghiệp vụ 2026-11-24 mới hơn ADR kỹ thuật hiện có (2026-11-19); đổi ADR là việc của SA, BA không tự sửa | trước khi thiết kế/code site Tenant 2 khu | ☐ nợ |
| 11 | ~~`TEN-BR-014`: quản trị tenant tự khoá (ghi/hẳn) tenant con trong nhánh mình~~ — **đã code** `AppTenantController.SetLockAsync` (PATCH `/app/tenants/{id}/lock`, chặn khoá chính mình + kiểm trong nhánh), commit `1c55e52` 2026-11-29 | tenant | — | — | ✅ hết nợ |
| 12 | ~~UC/FR/AC/TC cho module **Catalog** (`CAT`) chưa viết; UC/FR/AC của OST features cần cập nhật~~ — **đã xong**: CAT 9 UC, 11 FR, 31 AC, 44 TC chia 4 feature + ADR + BR + SAD. OST ost-catalogs sửa xong (satellite only, chức danh deprecated → CAT); ost-members BR-016 đã trỏ CAT | catalog · org-structure | — | — | ✅ hết nợ |
| 13 | ~~Refactor code theo DEC-REQ-009~~ — **7/7 xong** (WF-008): ✅ tách entity ra Platform.Catalog, ✅ thêm JobStep, ✅ migration tạo bảng + seed, ✅ đổi API path, ✅ cập nhật frontend service, ✅ bỏ IPositionEntity/OrgChartPosition (bước 11), ✅ UnitType string → UnitTypeCatalogItemId Guid (bước 12). Review PASS | catalog · org-structure | — | — | ✅ hết nợ |
| 14 | Module **Business Profile** (`BPF`) — DEC-REQ-010: (a) UC/FR/AC cần viết với ID `BPF-*` — hiện nội dung nằm ở `docs/org/org-profile/` với ID `ORG-*`; (b) Owner=Tenant chưa wiring (controller, route); (c) OrgUnit.businessProfileId thay legalEntityId — refactor entity + migration + bỏ `ILegalEntityEntity`/`DetailsJson`; (d) thêm MST vào entity BPF; (e) rename code `Platform.Modules.OrgProfile` → `Platform.Modules.BusinessProfile` (không gấp); (f) FE chưa tách khỏi `modules/orgs/frontend`; (g) OST feature ost-legal-entity UC/FR/AC cần cập nhật trỏ BPF | business-profile · org · org-structure | BR đã có (BPF-BR-001…005); gom Legal Entity 2026-12-02 | trước khi bật TenantProfile hoặc refactor OST legal entity | ☐ nợ |
| 10 | Code hiện tại (`TenantCatalogScopeTree`, `OrgCatalogTenantScopeValidator`, `WorkingScopeSelects.tsx`) cho mọi user tự động truy cập mọi tenant con / Org trong phạm vi theo cây (DEC-ARC-002 TH2, DEC-ARC-009), chưa kiểm hai quyền mới "chuyển tenant con" / "truy cập Org tenant con" theo DEC-REQ-005. Cần bổ sung kiểm quyền ở cả FE (ẩn lựa chọn khi thiếu quyền) và BE (chặn request) | tenant · orgs · iam · frontend | Luật mới (DEC-REQ-005) chốt sau khi code đã chạy theo luật cũ (tự động theo cây, không kiểm quyền) | trước khi áp dụng luật phân quyền chuyển tenant/org con ở production | ☐ nợ |
| 15 | `tc.md` (test case) chưa có ở cả 4 feature của module **Setting** (setting-catalog, setting-ui, setting-persistence, setting-read). AC đã đủ — TC viết khi QC vào | setting | BR/UC/FR/AC đã [OK] 2026-12-02; TC viết sau khi AC ổn định | trước khi QC viết test tự động cho SET | ☐ nợ |
| 16 | `nfr.md` chưa có cho module **Setting**: chưa ghi yêu cầu phi chức năng (cache, hiệu năng đọc/ghi, bảo mật encryption key rotation, giới hạn kích thước giá trị…) | setting | Tập trung chốt chức năng trước; NFR viết khi SA thiết kế chi tiết | trước khi code phần cache/encryption hoặc chốt baseline SET | ☐ nợ |
| 17 | ~~Vai `backend-developer` / `frontend-developer` vùng ghi lệch~~ — **đã sửa** `profile.json → path_map` (minipower `57e13c6` feat path_map, 2026-12-05): `backend` → `["frameworks", "modules", "Sample", "UnitTest"]`, `frontend` → `["frameworks/frontend", "modules/*/frontend", "Sample/clients", "design"]`. Guard đã map đúng: BE writes `frameworks/**`, `modules/**`, `Sample/**`, `UnitTest/**`; FE writes `frameworks/frontend/**`, `modules/*/frontend/**`, `Sample/clients/**`, `design/**` | minipower · cấu hình | — | — | ✅ hết nợ |
| 18 | Module NUM — **NFR** (`nfr.md`) chưa viết: concurrency throughput, response time Next(), history retention, JSON query performance | num | Ưu tiên hoàn thành tính năng module trước (anh hoangnh chốt 2026-12-05) | trước khi code phần cache/index tuning hoặc chốt baseline NUM | ☐ nợ |
| 19 | Module NUM — **ADR chưa Accepted**: 18 quyết định thiết kế đang Proposed (2026-12-05). Anh hoangnh sẽ accept khi xong hết | num | Code theo Proposed, accept sau (anh hoangnh chốt 2026-12-05) | trước khi chốt baseline NUM | ☐ nợ |
| 20 | ~~Module NUM — DOC-12 API Spec~~ — **đã viết** `docs/num/numbering/api.md` (NUM-API-001): 11 endpoint, 11 mã lỗi 975xx, 6 DTO, 5 permission key, trace FR↔AC đầy đủ | num | — | — | ✅ hết nợ |

**Cách điền:**

| Cột | Ghi gì |
|-----|--------|
| **Thiếu gì** | DOC + mục cụ thể — `DOC-04 Business Rules`, không phải "tài liệu nghiệp vụ" |
| **Module / phạm vi** | `{MOD}` nếu là DOC theo module; `dự án` nếu cấp dự án |
| **Vì sao chấp nhận thiếu** | Lý do thật: *"MVP demo 3 tuần"*, *"rule chôn trong code, chưa khai quật"* |
| **Cần trước khi** | Sự kiện bắt buộc trả nợ — `chốt baseline v1.0`, `bàn giao`, `lên standard` |

## Khi nào ghi thêm

- `prereq-gate` **nhắc thiếu tiền đề** mà bạn vẫn quyết làm tiếp → ghi vào đây. Đó chính là lúc món nợ phát sinh.
- Bỏ qua một mục trong template DOC vì chế độ hiện tại không cần.
- Khai quật hệ cũ (`maintain`) và biết mình chưa đụng tới vùng nào.

## Điều kiện lên `standard`

Sổ này **không còn dòng nào ở trạng thái "nợ"** cho các DOC trong `docs_focus` của `standard` — rồi mới chốt baseline đầu tiên. Chuyển chế độ đi qua [change-control] và **phải kèm DEC**.

Không có bước di trú cấu trúc: khung folder đã đủ từ ngày init, chỉ là điền tiếp.

[change-control]: ../docs/06-changes/
