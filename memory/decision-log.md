# Decision Log — {Tên dự án}

> Quyết định **có phương án bị loại** (lưu "tại sao"). **Một file cho cả dự án** — không chia phase (ADR-035 QĐ-7). ID vẫn `DEC-{PHASE}-NNN` trong từng entry.
> Schema đầy đủ: minipower pack `docs/decision-log.md`.

<!-- Thêm entry mới phía trên (mới nhất trước). -->

### DEC-ARC-008 — Accept ADR realm-scope-lock + amendment D2.2 (quyền chuyển tenant con) · [2026-12-09]
- Status: accepted
- Context: ADR `2026-11-19_platform_realm-scope-lock.md` ở trạng thái Proposed từ khi viết dù code đã implement D1–D8 phần lớn (WF-010 step 01 audit xác nhận). WF-010 step 07 cần 2 quyền mới (`Tenant.SwitchChild`, `Tenant.AccessChildOrg`) sửa đổi hành vi D2 TH2 (trước đây mọi user tenant cha vào mọi tenant con không cần quyền) — cần ADR được accept chính thức trước khi amendment.
- Options: (A) Accept toàn bộ D1–D8 + amendment D2 bổ sung 2 quyền. (B) Accept từng phần chỉ D2. (C) Hoãn, giữ code hiện tại.
- Decision: A. Accept ADR realm-scope-lock (🔴 Proposed → 🟢 Accepted, 2026-12-09). Thêm mục D2.2 (amendment): 2 quyền `Tenant.SwitchChild` / `Tenant.AccessChildOrg` kiểm soát TH2 (chuyển tenant con / org của tenant con); TH4 (org cùng tenant) không đổi. Cập nhật dòng rủi ro §6 TH2 từ "chấp nhận" sang "đã thu hẹp".
- Why: (loại B vì D1–D8 đã chạy production-ready qua WF-010 audit, accept từng phần tạo nợ tài liệu không cần thiết; loại C vì rủi ro TH2 đã ghi nhận từ đầu, có giải pháp sẵn (IAM-BR-006) nên không có lý do hoãn)
- Consequences: ADR chuyển Accepted — không còn là Proposed chờ duyệt. Code WF-010 step 07 (`ContextSwitchPermissions`, `OrgFirstRequestScopeResolver`) chính thức có cơ sở tài liệu.
- Affects: docs/_shared/adr/2026-11-19_platform_realm-scope-lock.md
- Trace: DEC-ARC-007; IAM-BR-005, IAM-BR-006; WF-010 step 07
- Confidence: cao (người dùng chốt trực tiếp)

### DEC-ARC-006 — Thiết kế module Catalog (`CAT`): 2 bảng chung, shadow PA3b (Id gốc), hierarchy kết hợp, Contracts in-process · [2026-12-04]
- Status: accepted
- Context: DEC-REQ-009 (2026-12-01) tách danh mục dùng chung từ OST thành module CAT. Thảo luận phiên 2026-12-03/04 chốt 30 bài toán thiết kế (D1–D5 data model, S1–S5 scope/override, H1–H5 hierarchy, C1–C5 consumer contract, M1–M4 seed/migration, A1–A4 API/UI, P1–P2 performance, B1–B4 ranh giới) + 5 edge case (E1–E5).
- Options: Xem chi tiết từng option trong [ADR 2026-12-04](docs/_shared/adr/2026-12-04_platform_catalog-module.md). Các phương án chính đã loại: shadow cổ điển (FK gãy + hierarchy gãy), PA1 clone (data nhân bản + System ko propagate), PA2 phẳng (ko override), SET config (orphan khi đổi group), parent dùng Code (ko cần khi PA3b đã giải bài toán Id gốc).
- Decision: (D1) 2 bảng CatalogGroup + CatalogItem. (D2) Guid Id ko FK. (S1) Shadow PA3b — consumer nhận Id gốc. (H1) Kết hợp inter+intra, parent dùng Id. (H5) Override lưu parent. (C1) Contracts in-process. (M1) EF migration InsertData. (M3) Clean cut. (A1) Controller chung `/catalogs/{groupCode}/items`. (B1–B4) Tách hoàn toàn CAT/SET/Auth, ko circular dependency.
- Why: PA3b giải quyết cả 3 vấn đề shadow cổ điển (FK stable, hierarchy ko gãy, merge gói gọn trong Contracts). Id cho parent vì PA3b đảm bảo consumer nhận System Id → trỏ thẳng. EF migration thay lazy seed vì deterministic + ko race condition.
- Consequences: Module mới Platform.Catalog (.Contracts, .EntityFramework, .Api). Refactor OST: xoá 4 entity cũ → inject ICatalogReader. Migration clean cut (doc-debt #13). UC/FR/AC/TC CAT chưa viết (doc-debt #12). Ko backward-compatible.
- Affects: docs/_shared/adr/2026-12-04_platform_catalog-module.md, docs/catalog/ (BR, SAD, README), modules/orgstructure/ (refactor), frameworks/Platform.Host/ (entity xoá)
- Trace: DEC-REQ-009; CAT-BR-001…034; CAT-CMP-001; ADR Orgs; ADR OrgStructure
- Confidence: high

### DEC-REQ-010 — Tách Business Profile (`BPF`) thành module riêng; gom Legal Entity vào BPF; MST bắt buộc · [2026-12-02]
- Status: accepted
- Context: (1) Hồ sơ doanh nghiệp (17 trường lõi) hiện là feature `org-profile` trong module ORG nhưng code đã tách `Platform.Modules.OrgProfile` với `OrgProfileOwnerType { Tenant, LegalEntity, Org }`. Anh hoangnh yêu cầu tách vì hồ sơ không nên phụ thuộc OST, và sắp có TenantProfile. (2) Thảo luận tiếp 2026-12-02: Legal Entity (entity riêng trong OST) trùng ~90% Business Profile — anh hoangnh chốt gom thành 1 entity. Pháp nhân = hồ sơ doanh nghiệp có MST gắn vào đơn vị. MST bắt buộc vì đã là Business Profile thì phải có MST.
- Options: Module — A giữ feature trong ORG / B tách 2 module / C tách 1 module chung. Legal Entity — A giữ entity riêng + delegate hồ sơ sang BPF / B gom thành 1 entity BPF. MST — A tuỳ chọn / B bắt buộc.
- Decision: Module = C (`BPF`); Legal Entity = B (gom); MST = B (bắt buộc). Chi tiết:
  - Org/Tenant: 1:1 qua OwnerType.
  - OrgUnit: N:1 qua businessProfileId (thay legalEntityId) — đây chính là pháp nhân.
  - 18 trường lõi (thêm MST bắt buộc, 17 cũ tuỳ chọn) + extension JSON.
  - OST-BR-010/011/012 (Legal Entity) gom vào BPF-BR-001/003/004/005.
  - Feature ost-legal-entity deprecated → trỏ BPF.
- Why: (loại A module vì hồ sơ là capability độc lập; loại B 2 module vì trùng hoàn toàn; loại A Legal Entity riêng vì trùng ~90% với BPF — 2 entity cho cùng 1 thứ; loại A MST tuỳ chọn vì đã là hồ sơ doanh nghiệp thì MST là bắt buộc pháp lý)
- Consequences: BPF 5 BR (001–005). OST bỏ feature ost-legal-entity, BR-010/011/012 strikethrough. OST-BR-001/004 sửa bỏ "pháp nhân" entity, thay bằng reference BPF. BRD cập nhật cả BPF và OST. Code chưa refactor: bỏ `ILegalEntityEntity`/`DetailsJson`, thêm MST, đổi FK — doc-debt #14.
- Affects: docs/business-profile/ (BR, README), docs/org-structure/ (BR, README), docs/_shared/brd.md, docs/_governance/business-glossary.md, docs/org/org-profile/br.md
- Trace: DEC-ARC-005; DEC-REQ-001; DEC-REQ-009; ORG-BR-008; OST-BR-010/011/012 → BPF-BR-001/003/004/005
- Confidence: cao (người dùng chốt trực tiếp qua nhiều vòng thảo luận)


### DEC-REQ-009 — Tách danh mục dùng chung ra module `catalog` (CAT); bỏ OrgChartPosition; thêm Bậc · [2026-12-01]
- Status: accepted
- Context: Thiết kế module OST, anh hoangnh đặt câu hỏi: (1) chức danh/ngạch nằm trong OST thì module khác như HR phải phụ thuộc OST — nên chuyển ra module danh mục dùng chung; (2) OrgChartPosition (vị trí trên sơ đồ) phức tạp, chưa gặp bao giờ ngoài headcount — nên bỏ. Tham khảo tài liệu HRM phân biệt 4 khái niệm: Chức danh (Job Title), Chức vụ (Job Position), Ngạch (Job Grade), Bậc (Job Step). Qua nhiều vòng thảo luận bổ sung: (3) catalog là danh mục dùng chung cho toàn hệ thống, không chỉ job; (4) catalog group có parentGroupCode (Bậc thuộc Ngạch ở mức group); (5) catalog item cha-con cùng group phục vụ ABAC; (6) 3 tầng scope System/Tenant/Org; (7) override item scope cao hơn; (8) unitType → FK catalog; (9) seed mặc định; (10) metadata JSON mở rộng.
- Options: Danh mục — A giữ trong OST / B tách module `job-catalog` chỉ job / C tách module `catalog` dùng chung toàn hệ thống. OrgChartPosition — A giữ / B bỏ, dùng cây chức vụ cha-con + cây phòng ban. Bậc — A chưa thêm / B thêm ngay.
- Decision: Danh mục = C (`catalog` / `CAT`); OrgChartPosition = B; Bậc = B. Chi tiết:
  - CatalogGroup + CatalogItem, 3 tầng scope, cha-con nội bộ, parentGroupCode, override item scope cao hơn, seed mặc định, metadata JSON.
  - Nhóm seed: `JOB_TITLE`, `JOB_POSITION` (cha-con nội bộ phục vụ ABAC), `JOB_GRADE`, `JOB_STEP` (parentGroup: `JOB_GRADE`), `UNIT_TYPE`.
  - `OrgUnit.unitType` → FK CatalogItem (group `UNIT_TYPE`).
  - Bỏ OrgChartPosition — reporting qua cây chức vụ cha-con + cây phòng ban, không thay thế headcount.
  - Gán User (giữ nguyên).
- Why: (loại A danh mục vì HR/Payroll phải reference cả OST chỉ vì danh mục — coupling sai; loại B `job-catalog` vì người dùng yêu cầu danh mục dùng chung cho toàn hệ thống, không chỉ job; loại A OrgChartPosition vì 90% doanh nghiệp chỉ cần phòng ban + thành viên + chức vụ, ô sơ đồ riêng phức tạp cho Platform core; loại A bậc vì cần ngay cho thang lương).
- Consequences: Module CAT mới trong BRD (9 BR). OST-BR-013 (chức danh) chuyển sang CAT. OST-BR-014, BR-015 (vị trí sơ đồ) bỏ. OST-BR-004, BR-006, BR-009, BR-016 sửa reference CAT. Feature ost-positions deprecated. Code chưa refactor — doc-debt #12, #13. Glossary bổ sung thuật ngữ.
- Affects: docs/_shared/brd.md, docs/catalog/ (mới), docs/org-structure/ (nhiều BR), docs/_governance/business-glossary.md
- Trace: DEC-REQ-001 (danh mục module); OST-BR-004, 006, 009, 013, 014, 015, 016; CAT-BR-001…009
- Confidence: cao (người dùng chốt trực tiếp qua nhiều vòng thảo luận)


### DEC-REQ-008 — `TEN-BR-014`: quản trị tenant tự khoá chi nhánh con trong nhánh mình · [2026-11-24]
- Status: accepted
- Context: Soạn DOC-05 Tenant, phát hiện khoảng trống — DOC-04 chỉ ví dụ đội vận hành khoá tenant, chưa nói quản trị tenant có tự khoá được chi nhánh con không.
- Decision: Có — quản trị tenant tự khoá (ghi/hẳn) tenant con trong nhánh mình, đối xứng với quyền tự tạo (`TEN-BR-010`). Đội vận hành vẫn khoá được ở mọi nhánh.
- Consequences: Thêm `TEN-BR-014`. Code hiện chỉ đội vận hành khoá được — doc-debt #11.
- Affects: docs/03-modules/tenant/DOC-04, DOC-05 (UC-005/006 actor)
- Trace: TEN-BR-010
- Confidence: cao (người dùng chốt trực tiếp)


### DEC-REQ-007 — `ORG-BR-001`: Org không xoá, khoá 2 mức, ưu tiên mức tenant · [2026-11-24]
- Status: accepted
- Context: Đọc duyệt DOC-04 Tenant, anh hoangnh yêu cầu bổ sung luật Org không được xoá, chỉ khoá 2 mức như Tenant.
- Decision: Ghi `ORG-BR-001` vào `docs/03-modules/organization/DOC-04-business-rules.md` (file mới, module `ORG` chưa có DOC-04 trước đó). Nội dung không phải quyết định kỹ thuật mới — đã có từ `DEC-ARC-004` / ADR `realm-scope-lock` D4 và đã code xong; đây chỉ là ghi lại thành luật nghiệp vụ.
- Consequences: Module Organization có DOC-04 nhưng mới 1 luật — còn thiếu toàn bộ luật khác (cha-con, hồ sơ, admin ban đầu…), ghi ở mục "Việc còn mở" của file đó, không phải doc-debt vì chưa tới lượt viết (chưa handoff H2 cho module ORG).
- Affects: docs/03-modules/organization/DOC-04 (mới), TEN-BR-006 (thêm cross-ref)
- Trace: DEC-ARC-004; ADR realm-scope-lock D4
- Confidence: cao (người dùng chốt trực tiếp, trùng quyết định kỹ thuật đã có)


### DEC-REQ-006 — Cơ chế kiểm quyền đổi ngữ cảnh: middleware so tenantId/orgId request với JWT · [2026-11-24]
- Status: accepted
- Context: Đọc duyệt DOC-04 Tenant, anh hoangnh xác nhận `TEN-BR-009` (DEC-REQ-005) thuộc IAM và mô tả cơ chế triển khai cụ thể. Vòng đầu BA diễn giải "Org thuộc tenant JWT luôn được phép, không cần quyền chuyển org" — **anh hoangnh sửa lại**: không có quyền "chuyển org" thì khoá cứng ở đúng Org trong JWT, không đổi được Org nào khác — kể cả Org khác cùng tenant lẫn Org thuộc tenant con.
- Decision: Hai việc tách bạch — (1) FE dùng 2 quyền ("chuyển tenant", "chuyển org") để ẩn/hiện ô chọn trên switcher; (2) BE kiểm ở **middleware**: so tenantId/orgId của request với tenantId/orgId trong JWT — khác thì bắt buộc qua đúng quyền tương ứng. Quyền "chuyển org" là điều kiện cho **mọi** lần đổi Org (không phân biệt cùng tenant hay tenant con); đổi sang Org thuộc tenant con thì cần thêm quyền "chuyển tenant" để vào đúng tenant đó.
- Affects: docs/03-modules/tenant/DOC-04 (TEN-BR-009); IAM DOC-04 khi viết; middleware xác thực/scope hiện có (`OrgFirstRequestScopeResolver` và tương đương)
- Trace: DEC-REQ-005; open-questions #19
- Confidence: cao (người dùng chốt trực tiếp, đã sửa đúng vòng sau)


### DEC-REQ-005 — Chuyển tenant con / mở Org tenant con cần quyền vai trò, không tự động theo cây · [2026-11-24]
- Status: accepted (nghiệp vụ) · doc-debt #10 cho phần code
- Context: Làm rõ nội dung luật #19 (đổi ngữ cảnh sang tenant con, dời sang IAM theo DEC-REQ-003/004). `DEC-ARC-002` (TH2) và `DEC-ARC-009` đang cho mọi user tự động truy cập mọi tenant con + Org trong phạm vi theo cây, không kiểm quyền gì thêm. Anh hoangnh bổ sung: phải có quyền mới được chuyển/mở.
- Options: Quyền theo từng tenant/Org cụ thể (danh sách gán riêng mỗi user) / quyền chung theo vai trò (áp cho mọi tenant con hoặc mọi Org tương ứng, không gán riêng từng mục).
- Decision: Quyền chung theo vai trò, hai quyền tách biệt — (1) "chuyển sang tenant con": có thì vào được **mọi** tenant con trong cây, không cấp riêng từng tenant; (2) "truy cập Org của tenant con": có thì mở được Org thuộc tenant con đã vào, theo phân cấp vai trò, không gán riêng từng Org. Org thuộc tenant trong JWT (tenant gốc đăng nhập) luôn truy cập được, không cần hai quyền trên. Quản trị tenant gốc (A, nơi user thuộc về) tự cấp hai quyền này qua gán vai trò — không cần đội vận hành can thiệp.
- Why (loại cấp theo từng tenant/Org cụ thể vì tốn công quản trị khi cây tenant con nhiều; chọn quyền chung cho gọn).
- Consequences: **Bổ sung, không thay thế** `DEC-ARC-002` TH2 và `DEC-ARC-009` — cây subtree vẫn là ranh giới tối đa, quyền vai trò là lớp lọc thêm bên trong ranh giới đó. Code hiện chưa kiểm quyền này (doc-debt #10). Nội dung đầy đủ ghi vào IAM khi có DOC-04 (doc-debt #8 đã cập nhật).
- Affects: docs/03-modules/tenant (tham chiếu), docs/03-modules/iam (khi viết DOC-04), `TenantCatalogScopeTree`, `OrgCatalogTenantScopeValidator`, `WorkingScopeSelects.tsx`
- Trace: open-questions #19; DEC-REQ-003; DEC-ARC-002; DEC-ARC-009
- Confidence: cao (người dùng chốt trực tiếp); tên quyền cụ thể / cách triển khai chờ IAM thiết kế


### DEC-REQ-004 — Giữ B (2 site) kèm kỷ luật tách để còn mở rộng sau · [2026-11-24]
- Status: accepted (kỷ luật mức nghiệp vụ) · chờ SA ra ADR (chi tiết kỹ thuật)
- Context: So sánh ưu/nhược A (3 site) và B (2 site) — xem bảng trong hội thoại 2026-11-24. Anh hoangnh giữ B nhưng yêu cầu có kỷ luật để không bít đường tách thành 3 site nếu tương lai cần (ví dụ Org cần domain riêng/white-label).
- Options: Giữ B không ràng buộc gì thêm / giữ B kèm 4 nguyên tắc tách route-quyền-domain dưới đây.
- Decision: Giữ B, kèm 4 nguyên tắc: (1) route/menu khu "quản lý tenant" và khu "làm việc Org" tách rõ, không chung 1 route xử lý cả hai; (2) quyền 2 khu tách lớp, không rò khi đổi/bỏ chọn Org; (3) chọn/bỏ chọn Org là hành động tường minh, có ranh giới kiểm bằng test riêng; (4) route không gắn cứng 1 domain, để sau thêm domain riêng cho Org chỉ cần thêm lớp ánh xạ domain→route.
- Why (loại "B không ràng buộc" vì nếu không kỷ luật ngay từ đầu, code dễ trộn 2 ngữ cảnh và việc tách site sau này thành viết lại thay vì refactor).
- Consequences: ADR `2026-11-19_platform_realm-scope-lock` D2 đang giả định đăng nhập App luôn có org claim bắt buộc (thiếu → 401 `SessionScopeMissing`) — mâu thuẫn với #18 (chọn Org không bắt buộc). Cần ADR mới/bổ sung do SA viết trước khi code site Tenant 2 khu — doc-debt #9.
- Affects: DOC-03 §2; ADR realm-scope-lock D2; frontend/backend site Tenant (iam, tenant, orgs)
- Trace: open-questions #18; DEC-REQ-003
- Confidence: cao phần nghiệp vụ (người dùng chốt trực tiếp); phần kỹ thuật chờ ADR SA


### DEC-REQ-003 — Chốt mô hình 2 site và dời luật chuyển tenant con sang IAM · [2026-11-24]
- Status: accepted
- Context: DEC-REQ-002 để ngỏ hai điểm (mô hình site, luật chuyển tenant con) chờ anh hoangnh chốt (open-questions #18, #19). Thảo luận tiếp khi hoàn thiện DOC-04 Tenant.
- Options: Site — A 3 site riêng (Platform / Tenant / Org) / B 2 site (Platform + Tenant có hai khu, chọn Org không bắt buộc). Luật chuyển tenant con — X luật ở Tenant (`TEN-BR-009`) / Y gom về IAM (chung cơ chế với chọn Org).
- Decision: Site = B; luật chuyển tenant con = Y (gom về IAM).
- Why (loại A vì tốn thêm một site và điều hướng riêng trong khi B chỉ cần switcher Org, không bắt buộc chọn; loại X vì đổi ngữ cảnh phiên — tenant con hay Org — là cùng một loại hành vi, gom một chỗ ở IAM tránh tách luật theo hai module cho cùng một cơ chế phiên).
- Consequences: DOC-03 §3 bỏ nhãn "chờ chốt"; DOC-04 Tenant bỏ nội dung `TEN-BR-009` (dời sang IAM, module IAM chưa có DOC-04 nên ghi doc-debt #8); đăng nhập site Tenant không bắt buộc chọn Org.
- Affects: docs/01-project/DOC-03, docs/03-modules/tenant/DOC-04, docs/03-modules/iam (khi viết)
- Trace: open-questions #18, #19 (đóng); DEC-REQ-002
- Confidence: cao (người dùng chốt trực tiếp)


### DEC-REQ-002 — Tenant là bên phân phối, Org sở hữu dữ liệu; quản trị tenant tự tạo con / Org; license tách module · [2026-11-23]
- Status: accepted (phần mô hình, BR-008, BR-010, LIC) · proposed (mô hình site B, cách X — open-questions #18, #19)
- Context: Viết DOC-04 Tenant. Người dùng mô tả mô hình: tenant (A) và chi nhánh (X, Y) quản lý Org và license, không sở hữu dữ liệu; Org sở hữu dữ liệu.
- Options: Ai tạo tenant con / Org — A chỉ site Platform / B quản trị tenant tự tạo trong nhánh mình. License — A mục TBD trong Tenant / B module riêng làm sau. Site — A 3 site / B 2 site có hai khu. Luật chuyển tenant con — X ở Tenant / Y gom IAM.
- Decision: tạo con/Org = B; license = B (module `LIC`, làm sau); không có tenant gốc duy nhất (nhiều tenant gốc); BR-008 cấm tạo dưới tenant khoá ghi hoặc khoá hẳn; site và X/Y = **đề xuất B, X — chờ chốt**.
- Why (loại "chỉ Platform tạo" vì tenant là bên phân phối phải tự mở chi nhánh / Org; loại "license trong Tenant" vì license có gói / hạn / số lượng, đủ lớn thành module).
- Consequences: Code hiện lệch BR-010 (doc-debt #6), BR-011 (doc-debt #7), BR-013 (doc-debt #5). Nếu chốt site B: nới luật "đăng nhập phải chọn Org" cho tài khoản quản trị tenant, đổi nhãn "site App" → "site Tenant".
- Affects: docs/03-modules/tenant, DOC-03, iam, orgs, frontend
- Trace: TEN-BR-001…013; DOC-03 §3, §4
- Confidence: cao phần accepted; trung bình phần proposed


### DEC-REQ-001 — Danh mục module Platform; IAM gom một module đầy đủ cho cả hai site; Cơ cấu tổ chức có ở Platform · [2026-11-23]
- Status: proposed
- Context: Bắt đầu mô tả nghiệp vụ toàn Platform (DOC-03, README module) làm SSOT cho người dùng Platform và cho AI. Cần chốt danh mục module, cách gom identity, và module nào có ở site Platform.
- Options: Identity — A tách 4 module (đăng nhập, người dùng, RBAC, ABAC) / B gom một module IAM, bên trong 4 phần. Phạm vi Platform — A IAM thiếu ABAC, không có Cơ cấu tổ chức (như ADR 2026-11-19 D1) / B IAM đầy đủ + Cơ cấu tổ chức cũng có ở Platform.
- Decision: 10 module (TEN, ORG, IAM, OST, SET, NTF, FIL, IEX, WFL, MSG); Identity B; phạm vi Platform B. Trừ Tenant chỉ Platform, mọi module cho cả hai site; giai đoạn này Platform bật TEN, ORG, IAM, OST, SET.
- Why (loại Identity A vì tách tạo phụ thuộc chéo trong hồ sơ trong khi code là một bộ và một owner; loại phạm vi A vì Platform sẽ có phòng ban của đội vận hành nên ABAC có đất dùng, cắt riêng thì nhỏ lẻ và IAM hai site khác nhau).
- Consequences: **Thay một phần D1 của ADR 2026-11-19** ("Platform không có OrgStructure") — code Platform chưa có OST/ABAC, ghi doc-debt #4; test kiến trúc `Org_structure_and_org_profile_belong_to_app` sẽ phải đổi khi làm. Tên "IAM" vào glossary.
- Affects: docs/01-project/DOC-03, docs/03-modules/*, ADR realm-scope-lock D1, UnitTest/Architecture
- Trace: DOC-03 §4; docs-convention.md
- Confidence: cao (người dùng chốt trực tiếp)


### DEC-ARC-009 — Chuyển sang tenant con: quyền theo tenant gốc, org có cha-con, admin ban đầu tự tạo · [2026-11-21]
- Status: proposed
- Context: Người dùng tenant cha chuyển sang tenant con (TH2) để CRUD dữ liệu của con. Tài khoản và vai trò chỉ tồn tại ở tenant cha; nếu đọc quyền ở tenant con thì mọi thao tác bị 403. Form tạo tenant/org nhận `initialAdmin` nhưng host chưa tạo tài khoản. Skill minipower ghi "org không có cha-con" lệch với code (`ParentId`).
- Options: Quyền sau khi chuyển — A theo vai trò ở tenant gốc (tenant trong JWT), áp nguyên cho tenant con / B mỗi tenant con cấp vai trò riêng / C chỉ admin tenant cha được ghi ở tenant con. Admin ban đầu — A host tạo ngay (`TENANT_ADMIN` cho tenant, `ORG_ADMIN` cho org) / B ghi nợ.
- Decision: Quyền A; admin A; org **có** cha-con cùng tenant (`ParentId`), chọn cha lúc tạo; App thấy org của tenant con qua `SubtreeOrgTenantVisibility`.
- Why (loại quyền B vì phải quản trị vai trò ở từng tenant con, trái ý "không kiểm người dùng thuộc tenant con"; loại C vì chưa có yêu cầu phân biệt admin/nhân viên khi chuyển; loại admin B vì tenant/org mới tạo không ai đăng nhập được).
- Consequences: Người dùng tenant cha có đúng quyền của mình trên mọi tenant con; dữ liệu đọc/ghi là của tenant con. Danh sách org phía App lộ mã, tên org của tenant con cho người dùng tenant cha. Skill `minipower-backend-orgs-dotnet` 1.1.0, `minipower-backend-tenants-dotnet` 1.1.0 cập nhật theo.
- Affects: PermissionProvider / identity store theo tenant gốc; Sample DI (provisioner, visibility); frontend orgs, tenant kit; skill minipower
- Trace: ADR 2026-11-19_platform_realm-scope-lock D2.1, D3, D4; open-questions #9, #10
- Confidence: trung bình — luật quyền chưa xác minh bằng test (kế hoạch B1)


### DEC-ARC-008 — Mỗi site một phiên trên trình duyệt; menu Platform chỉ trang Platform · [2026-11-19]
- Status: proposed
- Context: Hai site dùng chung khoá localStorage; menu Platform dùng trang người dùng / vai trò / cơ cấu tổ chức của App.
- Options: A dùng chung phiên, đăng xuất trước khi đổi site / B khoá `jarvis.app.*` và `jarvis.platform.*`, menu theo site
- Decision: B
- Why (loại A vì đăng nhập site này làm mất phiên site kia và Platform quản lý nhầm tài khoản App).
- Consequences: Frontend chọn khoá phiên theo shell của URL.
- Affects: Sample/clients/web (auth, routing), modules/identity frontend
- Trace: ADR 2026-11-19_platform_realm-scope-lock D8
- Confidence: cao

### DEC-ARC-007 — Gỡ trang Connection / Domain của tenant · [2026-11-19]
- Status: proposed
- Context: Hai trang gọi API `v1/tenants/{id}/connections|domains` không tồn tại ở backend.
- Options: A làm backend ngay / B gỡ, làm sau
- Decision: B
- Why (loại A vì chưa có thiết kế quản lý domain; người dùng chốt làm sau).
- Consequences: Xác định tenant theo domain khi đăng nhập vẫn giữ, nhưng chưa có màn quản lý domain.
- Affects: frontend tenant (TenantConnectionsPage, TenantDomainsPage), Sample routes
- Trace: ADR 2026-11-19_platform_realm-scope-lock D7
- Confidence: cao

### DEC-ARC-006 — Platform có trang Settings riêng trên Master · [2026-11-19]
- Status: proposed
- Context: Site Platform cần cấu hình riêng; `SettingManager` hiện bắt buộc có tenant.
- Options: A dùng chung `/settings` của App / B `/platform/settings`, bản ghi trên Master với mã tenant dành riêng `PlatformSettingScope.TenantId` (cột không nhận null)
- Decision: B
- Why (loại A vì token Platform không còn gọi API App — DEC-ARC-001).
- Consequences: Nhóm cấu hình thuộc Platform còn TBD (ADR Q2).
- Affects: modules/settings, Sample settings page
- Trace: ADR 2026-11-19_platform_realm-scope-lock D6
- Confidence: vừa

### DEC-ARC-005 — Hồ sơ Org chỉ xem và sửa, dùng lại CompanyProfile · [2026-11-19]
- Status: proposed
- Context: Mỗi Org đúng một hồ sơ; App quản lý hồ sơ Org.
- Options: A module OrgProfile mới / B dùng lại `Platform.Modules.CompanyProfile` với chủ sở hữu `Org`
- Decision: B — `GET/PUT /app/org-profile`, không có tạo
- Why (loại A vì CompanyProfile đã có lõi + extension, đã là upsert, chỉ thiếu loại chủ sở hữu Org).
- Consequences: Route `/app/company-profile` đổi sang `/app/org-profile`; trang hồ sơ doanh nghiệp đổi nguồn.
- Affects: modules/companyprofile, modules/tenants frontend (CompanyProfilePage)
- Trace: ADR 2026-11-19_platform_realm-scope-lock D5
- Confidence: cao

### DEC-ARC-004 — Khoá Tenant/Org 2 mức, lan xuống con, hiệu lực ở lần đăng nhập kế · [2026-11-19]
- Status: proposed
- Context: Không xoá Tenant/Org; cần chế độ chỉ đọc và chặn hẳn.
- Options: A giữ `IsActive` / B `CatalogLockLevel { None, Write, ReadWrite }`, mức thật = cao nhất trên chuỗi cha / C B + kiểm từng request
- Decision: B
- Why (loại A vì không có chỉ đọc; loại C vì người dùng chốt chưa cần hiệu lực tức thì).
- Consequences: Token đang dùng chưa bị thu hồi; làm mới token cũng tính lại khoá.
- Affects: modules/tenants, modules/orgs, modules/identity (login/refresh), frontend tenant/org
- Trace: ADR 2026-11-19_platform_realm-scope-lock D4
- Confidence: cao

### DEC-ARC-003 — Tenant và Org lưu trên Master · [2026-11-19]
- Status: proposed
- Context: Org đang nằm trong DB của tenant (ADR Orgs D10); App chỉ nên tham chiếu `TenantId`, `OrgId`.
- Options: A giữ Org ở DB tenant / B Org lên Master
- Decision: B
- Why (loại A vì khi mỗi tenant có DB riêng, Platform không biết mở DB nào để quản lý org).
- Consequences: Xoá dữ liệu Org cũ (môi trường test, không migrate).
- Affects: modules/orgs, Sample persistence, migration Master + Tenant
- Trace: ADR 2026-11-19_platform_realm-scope-lock D3 · ADR 2026-10-17_platform_orgs-module D10
- Confidence: cao

### DEC-ARC-002 — Phạm vi tenant/org lấy từ token, đổi theo TH1–TH4 · [2026-11-19]
- Status: proposed
- Context: Header tenant/org không được đối chiếu với tài khoản → đọc chéo tenant.
- Options: A bảng quyền user↔org / B cây tenant: tenant trong token và tenant con / C không cho đổi
- Decision: B — đăng nhập: tenant domain > header > tham số, org từ `X-Org-Id`; sau đăng nhập: TH1 token, TH2 hai header (tenant con + org thuộc tenant), TH3 403, TH4 org thuộc tenant trong token
- Why (loại A vì người dùng không cần phân quyền từng user khi đổi; loại C vì cần đổi org/tenant không đăng nhập lại).
- Consequences: Khi bật DB riêng từng tenant, quyền người dùng ở tenant con cần thiết kế thêm.
- Affects: frameworks/Platform.MultiOrg, modules/identity (login, token), frontend login
- Trace: ADR 2026-11-19_platform_realm-scope-lock D2, Q1
- Confidence: vừa — Q1 chờ xác nhận

### DEC-ARC-001 — Tách realm Platform/App theo controller · [2026-11-19]
- Status: proposed
- Context: Token Platform gọi được API App và ngược lại; `GET /platform/orgs` lộ org mọi tenant.
- Options: A `if` realm trong code / B controller theo site + policy ở lớp cha + test kiến trúc / C hai backend riêng
- Decision: B
- Why (loại A vì dễ quên, không kiểm tự động; loại C vì gấp đôi vận hành).
- Consequences: Lặp vài API đọc ở hai site.
- Affects: mọi controller trong frameworks/, modules/, Sample/
- Trace: ADR 2026-11-19_platform_realm-scope-lock D1
- Confidence: cao
