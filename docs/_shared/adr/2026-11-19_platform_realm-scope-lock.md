# ADR — Ranh giới Platform / App: realm, phạm vi tenant/org và khoá D1 | D2 | D3 | D4 | D1, D8 | D8 | D7 |

> **Trạng thái:** 🟢 Accepted  
> **Ngày:** 2026-11-19 · Accept: 2026-12-09 (anh hoangnh) · Implement: 🟡 đang làm (WF-010)  
> **Amendment 2026-12-09:** D2 bổ sung 2 quyền kiểm soát chuyển ngữ cảnh sang tenant con (xem §5.2 cuối mục). Trước amendment này, D2 TH2 cho phép mọi user tenant cha chuyển sang mọi tenant con không cần quyền riêng — rủi ro đã ghi ở §6 "Rủi ro — chấp nhận". Amendment thu hẹp rủi ro đó bằng 2 permission `Tenant.SwitchChild` / `Tenant.AccessChildOrg`, implement ở DEC-ARC-007 / WF-010 step 07.  
> **Loại:** Ranh giới hệ thống / bảo mật / HTTP API / dữ liệu catalog  
> **Liên quan:** [Module Organization](./2026-10-17_platform_orgs-module.md) (D10, D16), [Module Tenant](./2026-08-07_platform_tenants-module.md) (T2 `IsActive`), [Org catalog events](./2026-10-21_platform_orgs-catalog-events.md) (`SetActive`), [Setting abstractions](./2026-08-13-adr-platform-setting-abstractions.md), [Current user / tenant](./2026-08-01_platform_current-user-tenant.md) (D5 home vs working tenant), [RBAC + ABAC](./2026-08-14_platform_rbac-abac-authorization.md), [Module OrgStructure](./2026-10-17_platform_orgstructure-module.md), [Lọc path MultiOrg](./2026-11-10_platform_multiorg-path-filter.md), [architecture-rules.md](./architecture-rules.md)  
> **Phạm vi:** Hai site Platform và App: đăng nhập, xác định tenant/org cho mỗi request, API thuộc site nào, nơi lưu Tenant/Org, khoá Tenant/Org, hồ sơ Org, Settings của Platform, lưu phiên trên trình duyệt.  
> **Ngoài phạm vi:** Quản lý domain và connection string của tenant trên giao diện (làm sau — D7). Thu hồi tức thì token đang dùng khi khoá (D4). Đăng nhập bằng API key / Basic cho máy (giữ nguyên, xem D1). Giới hạn tần suất API đăng nhập.  
> **Chú thích icon:** 🟢 xong · 🟡 đang làm · 🔴 chưa làm

---

## 1. Bối cảnh

**Từ vựng dùng trong ADR này**

| Từ | Nghĩa |
|----|-------|
| Tenant | Một khách hàng thuê hệ thống. Tenant có thể có tenant con (chi nhánh, đại lý…) |
| Org | Một đơn vị / pháp nhân thuộc một tenant. Org có thể có org con |
| Realm | "Vùng đăng nhập": Platform hoặc App. Phiên đăng nhập của vùng nào chỉ dùng được ở vùng đó |
| Master | Cơ sở dữ liệu chung của Platform |
| Token | "Vé" hệ thống cấp sau khi đăng nhập; trình duyệt gửi kèm mỗi lần gọi API |
| 403 | Bị từ chối |

Hệ thống có hai site dùng chung một backend:

| Site | Ai dùng | Làm gì | Dữ liệu |
|------|---------|--------|---------|
| **Platform** | Đội vận hành nền tảng | Quản lý Tenant, Org, tài khoản và quyền của Platform, cấu hình Platform | Master |
| **App** | Người dùng của từng tenant | Nghiệp vụ, hồ sơ Org, cơ cấu tổ chức, tài khoản và quyền của App | CSDL của tenant |

Mỗi tenant tương ứng một App riêng. App chỉ lưu mã Tenant, mã Org để tham chiếu về Platform.

ADR gộp tám quyết định vì chúng là một đợt thay đổi: tách vùng (D1, D8) kéo theo luật phạm vi (D2), nơi lưu Tenant/Org (D3) và khoá (D4); Org lên Master kéo theo hồ sơ Org (D5); site Platform riêng cần Settings riêng (D6); trang gọi API không tồn tại phải gỡ (D7).

## 2. Vấn đề

Rà soát code ngày 2026-11-14 thấy ranh giới hai site chưa được giữ:

| # | Vấn đề | Hệ quả | Giải quyết bởi |
|---|--------|--------|----------------|
| P1 | API Platform đọc danh sách org chỉ cần đăng nhập | Người dùng App đọc được org của **mọi** tenant | D1 |
| P2 | Không có luật "phiên site nào chỉ gọi API site đó" | Phiên Platform gọi được API App mà không có phạm vi; phiên App gọi được một số API Platform | D1 |
| P3 | Tenant/Org gửi kèm request không được đối chiếu với phiên | Người dùng tenant A gửi mã tenant B là vào được dữ liệu B | D2 |
| P4 | Org nằm trong CSDL của tenant (host Sample) | Trái nguyên tắc "App chỉ tham chiếu"; khi mỗi tenant có CSDL riêng, Platform không biết mở CSDL nào | D3 |
| P5 | Tenant/Org chỉ có bật/tắt; màn hình gọi sai API | Không có chế độ chỉ đọc; bấm "kích hoạt" lại làm ngừng tenant | D4 |
| P6 | Site Platform dùng trang người dùng / vai trò của App | Platform quản lý nhầm tài khoản App | D1, D8 |
| P7 | Hai site dùng chung một chỗ lưu phiên trên trình duyệt | Đăng nhập site này làm mất phiên site kia | D8 |
| P8 | Trang Connection / Domain của tenant gọi API không tồn tại | Trang luôn lỗi | D7 |

## 3. Ràng buộc

| # | Ràng buộc |
|---|-----------|
| C1 | Platform và App có tài khoản, vai trò, quyền và phạm vi **riêng**, không dùng chung |
| C2 | Không xoá Tenant, không xoá Org — chỉ khoá |
| C3 | Host Sample và CSDL dev/test của nó được xoá dữ liệu, không cần chuyển dữ liệu (người dùng xác nhận 2026-11-19). Host khác (VNA): TBD |
| C4 | Đăng nhập Platform không cần Tenant/Org |
| C5 | Mã lỗi theo quy ước dải mã §14.1 của skill `minipower-backend-convention-dotnet` — module không cấp mã trong `99xxx`; khối `98xxx` đã hết |

---

## 4. Phương án đã cân nhắc

| # | Phương án | Tóm tắt | Ưu | Nhược |
|---|-----------|---------|----|-------|
| O1 | Giữ API chung, kiểm vùng bằng điều kiện trong code | Ít file | Nhanh | Dễ quên, máy không kiểm được |
| O2 | **Mỗi API thuộc đúng một vùng**, gắn luật ở lớp cha, máy kiểm bằng test kiến trúc | Tách theo site | Đơn giản, kiểm được | Lặp vài API đọc ở hai site |
| O3 | Tách hai backend riêng | Cách ly tuyệt đối | Rõ ràng | Gấp đôi vận hành |
| O4 | Phạm vi người dùng theo bảng người dùng ↔ org | Đổi org theo danh sách cho phép | Chi tiết | Thêm dữ liệu; người dùng không cần |
| O5 | **Phạm vi theo cây tenant** (tenant trong phiên và tenant con) | Không thêm dữ liệu | Khớp mô hình tenant cha-con có sẵn | Không giới hạn theo từng người dùng |
| O6 | Không cho đổi tenant/org sau đăng nhập | Muốn đổi thì đăng nhập lại | An toàn nhất | Người dùng cần đổi không đăng nhập lại |

Chọn **O2 cho D1** và **O5 cho D2**. Phương án bị loại của D3–D8 ghi ở cột cuối bảng §5.

---

## 5. Quyết định

Chúng ta tách hai site thành hai vùng độc lập. Phiên của site nào chỉ gọi được API của site đó. Tenant và Org thuộc Platform, lưu trên Master. App lấy tenant/org từ phiên và chỉ được đổi theo luật D2.

| # | Quyết định | Tóm tắt | Phương án bị loại · DEC |
|---|------------|---------|--------------------------|
| D1 | **Mỗi API thuộc đúng một vùng** | Phiên sai vùng → 403. Bảng phân vùng ở §5.1 | O1, O3 · DEC-ARC-001 |
| D2 | **Xác định tenant/org** | Đăng nhập App chọn tenant + org; sau đó tenant/org lấy từ phiên, đổi theo §5.2 | O4, O6 · DEC-ARC-002 |
| D3 | **Tenant và Org lưu trên Master** | Platform thêm / sửa / khoá; App chỉ đọc | Giữ Org ở CSDL tenant · DEC-ARC-003 |
| D4 | **Khoá 2 mức, khoá cha lan xuống con** | Khoá ghi → vẫn vào được, chỉ đọc. Khoá đọc-ghi → không vào được | Giữ bật/tắt; kiểm khoá từng request · DEC-ARC-004 |
| D5 | **Hồ sơ Org chỉ xem và sửa** | Mỗi Org một hồ sơ, không có thao tác tạo | Module hồ sơ mới · DEC-ARC-005 |
| D6 | **Platform có trang Settings riêng** | Cấu hình Platform tách khỏi cấu hình tenant | Dùng chung Settings của App · DEC-ARC-006 |
| D7 | **Gỡ trang Connection / Domain** | Gỡ giao diện, làm lại sau | Làm backend ngay · DEC-ARC-007 |
| D8 | **Mỗi site một phiên trên trình duyệt; menu Platform chỉ có trang Platform** | Đăng nhập hai site cùng lúc được | Dùng chung chỗ lưu phiên · DEC-ARC-008 |

### 5.1 D1 — Mỗi API thuộc đúng một vùng

| Phiên | Gọi API Platform | Gọi API App | Gọi API dùng chung |
|-------|------------------|-------------|---------------------|
| Platform | Theo quyền Platform | **403** | Được |
| App | **403** | Theo quyền App + phạm vi D2 | Được |
| Chưa đăng nhập | 401 (trừ API công khai) | 401 (trừ API công khai) | 401 |

**Phân vùng API**

| Vùng | API |
|------|-----|
| Platform | Mọi API dưới `/platform/` — tenant, org, người dùng, vai trò, quyền, settings của Platform |
| App | Mọi API nghiệp vụ còn lại: `/app/…`, cơ cấu tổ chức, file, thông báo, import/export, settings của tenant, hồ sơ Org, các API demo của Sample |
| Dùng chung (danh sách đóng) | Thông tin người đang đăng nhập (`/me`) — trả theo vùng của phiên |
| Công khai (danh sách đóng) | Đăng nhập, làm mới phiên, danh mục tenant/org cho màn đăng nhập, cài đặt hệ thống lần đầu (`/system/install`) |

Danh mục tenant/org trên màn đăng nhập chỉ trả mã, tên; không trả trạng thái khoá, domain hay connection; ẩn tenant/org đang khoá đọc-ghi (theo mức khoá thật D4). Lộ danh sách khách hàng là rủi ro chấp nhận vì màn đăng nhập cần chọn.

[Kỹ thuật]
- Policy `Realm.App`, `Realm.Platform`, `Realm.Any` (hằng trong `Platform.Authentication`). Lớp cha `AppApiControllerBase`, `PlatformApiControllerBase`, `SharedApiControllerBase` gắn sẵn `[Authorize(Policy = …)]`.
- Test kiến trúc: mọi controller kế thừa đúng một lớp cha, trừ danh sách đóng các controller/action công khai. Route `/platform/` đi với lớp cha Platform, miễn trừ tường minh các action công khai dưới `/platform/account`. Thêm controller công khai hoặc dùng chung phải sửa test.
- Danh tính máy (API key, Basic, Cognito) không mang claim `realm` → 403 ở mọi API có policy realm. Controller demo dành riêng cho các scheme này nằm trong danh sách đóng của test.
- 403 do sai vùng có body `BaseResponse` mã `ScopeErrorCode.RealmMismatch` (`IAuthorizationMiddlewareResultHandler`); policy khác fail → `99403` có body.
- Bỏ `RequestAccessRealmHolder`, `AccessRealmMiddleware` (không còn ai đọc).

> **Thay đổi 2026-11-23 (DEC-REQ-001):** site Platform **sẽ có** Cơ cấu tổ chức và Phạm vi dữ liệu (ABAC) cho đội vận hành; phần "Platform không có OrgStructure" trong D1 không còn hiệu lực về nghiệp vụ. Code chưa làm — doc-debt #4. Thiết kế kỹ thuật khi làm sẽ là ADR mới, không sửa phần còn lại của D1.

### 5.2 D2 — Xác định tenant/org

**Đăng nhập App.** Người dùng nhập tài khoản, mật khẩu và chọn tenant, org.

| Thông tin | Lấy từ (theo thứ tự ưu tiên) |
|-----------|------------------------------|
| Tenant | Domain của trang → mã tenant gửi kèm request → tham số trên đường dẫn |
| Org | Mã org gửi kèm request |

- Tenant và org ghi vào phiên **luôn lấy từ hồ sơ tài khoản** đã xác thực, không lấy từ thông tin gửi lên. Thông tin gửi lên chỉ dùng để tìm tài khoản.
- Kiểm khoá **sau** khi mật khẩu đúng, để người chưa đăng nhập không dò được tenant nào đang khoá.

**Các API khác của App (đã đăng nhập).** Tóm tắt: người dùng chỉ đổi được sang tenant con của mình và org thuộc tenant đó; mọi cách đổi khác bị từ chối.

| TH | Gửi kèm request | Xử lý |
|----|-----------------|-------|
| TH1 | Không gửi tenant, org | Dùng tenant, org trong phiên |
| TH2 | Gửi cả tenant và org | Đổi sang tenant/org khác. Tenant phải là tenant trong phiên **hoặc tenant con** (mọi cấp) của nó; org phải thuộc tenant đó. Sai → 403 |
| TH3 | Chỉ gửi tenant | **403** — org trong phiên không thuộc tenant mới. Áp dụng cả khi tenant gửi lên trùng tenant trong phiên (chốt 2026-11-19) |
| TH4 | Chỉ gửi org | Org phải thuộc tenant trong phiên. Sai → 403 |

TH1–TH4 là nhãn con của D2, không phải mã mục độc lập.

- Không kiểm người dùng có được phép vào tenant/org mới hay không: bất kỳ người dùng nào của tenant cha đổi được sang mọi tenant con và org của chúng; bất kỳ người dùng nào trong một tenant vào được mọi org của tenant đó. Xem rủi ro ở §6.
- Mọi lý do sai phạm vi (TH2, TH4) trả **cùng một mã**, cùng một câu, không nhắc lại mã gửi lên — để không lộ tenant/org nào tồn tại. Kiểm thuộc phạm vi trước, kiểm khoá sau.
- Tenant/org gửi kèm **trùng** phiên (TH2 hoặc TH4) → xử lý như TH1: không tra khoá, không thêm chế độ chỉ đọc. Frontend App gửi kèm cả hai trên mọi request nên đây là trường hợp thường gặp.
- Đích đổi sang (khác phiên) đang khoá: khoá đọc-ghi → 403; khoá ghi → chỉ đọc trong request đó. Đây là **ngoại lệ có chủ ý** của D4 (đích không có trong phiên nên phải tra mỗi request). Chế độ chỉ đọc của request = phiên đang chỉ đọc **hoặc** đích đang khoá ghi.
- Request của Platform: bỏ qua tenant/org gửi kèm. API Platform cần tenant thì nhận tường minh ở đường dẫn / body.

[Kỹ thuật]
- Đăng nhập App: `POST /api/v1/app/account/login`, body `{ userName, password }`. Tenant: `ITenantDomainLookup` theo `Host` → header `X-Tenant-Id` → query `tenantId` (Guid). Org: header `X-Org-Id` (Guid). Thiếu tenant → 400 `AccountErrorCode.LoginTenantRequired` (98016); thiếu org → 400 `LoginOrgRequired` (98017). Bỏ `tenantCode`/`orgCode` khỏi `AppLoginBody`, `AppLoginCommand`.
- Token App: `sub`, claim tenant (cấu hình `TenantClaimName`), claim org mới `org_id`, `realm=app`, `access_mode=readonly` khi khoá ghi. Token thiếu claim tenant/org → 401 `ScopeErrorCode.SessionScopeMissing`.
- `OrgFirstRequestScopeResolver` viết lại theo TH1–TH4; request chưa đăng nhập không có phạm vi.
- **Một nguồn duy nhất:** request App đã đăng nhập chỉ lấy tenant/org từ scope đã kiểm. `TenantIdResolverFactory` với principal có claim `realm` trả tenant từ scope/claim, không đọc header/query/host. Header/query/host resolver chỉ còn cho đăng nhập.
- Mã lỗi họ `970xx` — `ScopeErrorCode` (framework, `Platform.DDD.Domain.Shared`): `97001 RealmMismatch` (403), `97002 OutOfScope` (403, mọi lỗi TH2/TH4), `97003 OrgRequired` (403, TH3), `97004 ReadOnly` (403), `97005 TargetLocked` (403, đích khoá đọc-ghi), `97006 SessionScopeMissing` (401). Middleware ghi body bằng `BaseResponse`, không viết JSON tay. Khối `970xx` cần thêm vào bảng §14.1 của minipower (Q5).

#### D2.1 — Quyền sau khi chuyển sang tenant con *(bổ sung 2026-11-21, DEC-ARC-009)*

Ví dụ: tenant cha **Công ty A**, tenant con **Chi nhánh B**. Chị Lan có tài khoản ở Công ty A, vai trò "Kế toán" (xem, sửa hoá đơn; không xoá). Chị Lan chuyển sang Chi nhánh B (TH2):

| Câu hỏi | Luật |
|---|---|
| Thấy dữ liệu của ai? | Của **Chi nhánh B** |
| Được làm gì? | Theo **vai trò của chị Lan ở Công ty A** — ở B chị cũng chỉ xem, sửa hoá đơn |

- Quyền đọc từ **tenant gốc của tài khoản** (tenant trong token), không đọc từ tenant đã chuyển sang. Tài khoản chỉ tồn tại ở tenant gốc.
- Tenant con không cấp vai trò riêng cho người dùng tenant cha (phương án bị loại: xem DEC-ARC-009).
- Để chọn được org của tenant con, API `/app/orgs` trả cả org của tenant con khi host đăng ký `SubtreeOrgTenantVisibility`; mỗi dòng kèm `tenantId`. Người dùng tenant cha vì thế thấy mã, tên org của các tenant con.
- Frontend App: bộ chọn phạm vi lấy tenant từ `/app/tenants`, org từ `/app/orgs`; chọn xong gửi cả `X-Tenant-Id` + `X-Org-Id` (TH2); đăng xuất xoá lựa chọn.

[Kỹ thuật]
- `IPermissionProvider` / `IAppIdentityStore` phải trỏ CSDL identity của tenant trong **claim tenant của token**, không theo tenant ambient sau khi `MultiOrgMiddleware` đổi phạm vi. Hiện Sample map `IdentityDbContextBase` → `SampleTenantDbContext` (đi theo ambient) — cần test xác minh (T14) rồi sửa.

#### D2.2 — Quyền kiểm soát chuyển sang tenant con *(amendment 2026-12-09, DEC-ARC-007, WF-010 step 07)*

Thu hẹp rủi ro TH2 đã ghi ở §6: trước amendment này, **mọi** user tenant cha chuyển được sang **mọi** tenant con mà không cần quyền riêng. Amendment bổ sung 2 quyền kiểm soát việc này, theo quyết định nghiệp vụ IAM-BR-006 (module `iam-auth`):

| Quyền | Khi nào kiểm | Thiếu quyền → |
|---|---|---|
| `Tenant.SwitchChild` | TH2 khi tenant đích khác tenant trong phiên (chuyển sang tenant con bất kỳ, không phân biệt cấp) | 403 `ScopeErrorCode.OutOfScope` (`97002`) |
| `Tenant.AccessChildOrg` | TH2 khi tenant đích khác tenant trong phiên **và** đã qua kiểm org thuộc tenant đó | 403 `ScopeErrorCode.OutOfScope` (`97002`) |

- Org khác **trong cùng tenant phiên** (TH4) không cần 2 quyền này — giữ nguyên rủi ro đã chấp nhận ở §6.
- Quyền đọc theo tenant gốc của tài khoản (D2.1) — `IPermissionProvider.HasPermissionAsync` truy vấn theo `userId`, không đổi theo tenant đã chuyển sang.
- Không có `IPermissionProvider` đăng ký trong DI → cho qua như trước amendment (backward-compatible, không phá môi trường chưa nâng cấp).

[Kỹ thuật]
- `ContextSwitchPermissions : IPermissionDefinition` — khai báo 2 hằng, nạp catalog bằng reflection lúc khởi động, không cần migration riêng.
- `OrgFirstRequestScopeResolver` thêm `IPermissionProvider? permissionProvider = null` (optional), kiểm `Tenant.SwitchChild` ngay sau `IsSameOrDescendantAsync`, kiểm `Tenant.AccessChildOrg` ngay sau `ValidateOrgBelongsToTenantAsync` (chỉ khi `tenantId != sessionTenant`).
- Test: `UnitTest/MultiOrg/OrgFirstScopeResolverTests.cs` — TH2 thiếu quyền → forbidden, đủ quyền → allowed; TH4 không cần quyền; thiếu `IPermissionProvider` → cho qua.
- Chi tiết implement: `workflows/WF-010-iam-code-alignment/07-context-switch.md`.

### 5.3 D3 — Tenant/Org trên Master

| Việc | Platform | App |
|------|----------|-----|
| Thêm / sửa / khoá Tenant | Có | Không |
| Thêm / sửa / khoá Org | Có | Không |
| Đọc Tenant | Có (đủ thông tin) | Chỉ tenant trong cây của phiên; không có connection string |
| Đọc Org | Có | Org của tenant đang làm việc; thêm org của tenant con khi host đăng ký `SubtreeOrgTenantVisibility` (D2.1) |

- Không xoá Tenant, không xoá Org.
- Migration Sample `RealmScopeLock` (Tenant) **drop bảng `org`** trên CSDL tenant, không chuyển dữ liệu sang Master — theo quyết định "môi trường test, xoá hết, không cần migrate" (2026-11-19). Host thật phải có bước chuyển org + cập nhật `OrgId` của user trước khi áp migration (doc-debt #2).
- Org **có cha-con** cùng tenant (`ParentId`), chọn cha lúc tạo; chưa có API đổi cha (DEC-ARC-009).
- Tạo tenant / org **bắt buộc** `initialAdmin`; host tạo tài khoản `TENANT_ADMIN` (gán tenant) / `ORG_ADMIN` (gán tenant + org) qua `IPlatformCatalogAdminProvisioner`. Sample đăng ký `PlatformCatalogAdminProvisioner` của module identity.
- Thay [D10 của ADR Orgs](./2026-10-17_platform_orgs-module.md) ("Org trong CSDL tenant") cho host Sample. Cùng hướng với ADR-009 mà ADR Orgs trỏ tới (`orgs` trên Master); file ADR-009 không có trong thư mục này.

[Kỹ thuật]
- `DbSet<Org>` chuyển từ `SampleTenantDbContext` sang `SampleMasterDbContext`; module Orgs dùng UoW Master. Danh sách org toàn catalog chạy một truy vấn, lọc tuỳ chọn `tenantId`.
- `/platform/orgs/{id}` (đọc, sửa, khoá) không nhận `tenantId` vì `Id` duy nhất toàn catalog. `POST /platform/orgs`: `tenantId` chỉ trong body. `by-code/{code}` giữ `tenantId`.
- `/app/tenants`, `/app/orgs`: realm App, DTO riêng không có `connectionString`, giới hạn theo cây tenant của phiên / tenant đang làm việc.

### 5.4 D4 — Khoá

| Mức | Tài khoản trong phạm vi bị khoá |
|-----|----------------------------------|
| Không khoá | Dùng bình thường |
| **Khoá ghi** | Đăng nhập được, **chỉ đọc** |
| **Khoá đọc-ghi** | **Không đăng nhập được** |

- Khoá tenant → mọi tenant con và mọi org của chúng bị khoá theo. Khoá org → mọi org con bị khoá theo.
- Mức khoá thật của một org = mức **cao nhất** trên chuỗi: tenant gốc … tenant, org gốc … org. Mở khoá cha thì con trở về mức riêng của nó.
- Có hiệu lực ở lần **đăng nhập** hoặc **làm mới phiên** kế tiếp. Phiên đang dùng chưa bị thu hồi: độ trễ tối đa bằng thời sống của token (cấu hình `MaxExpireMinutes`; hiện để 0 nên mặc định 60 phút). Khoá không phải công cụ thu hồi khẩn cấp.
- "Chỉ đọc" = chỉ đọc dữ liệu. Ngoại lệ là **danh sách đóng** (đăng xuất, làm mới phiên, đổi mật khẩu, các API tìm kiếm / xuất / đánh dấu đã đọc dùng phương thức ghi), liệt kê trong test; thêm ngoại lệ phải sửa test.
- Tạo tenant/org con dưới cha đang khoá đọc-ghi → từ chối.
- Tài khoản Platform không bị ảnh hưởng.
- Thay T2 ("vô hiệu hoá = `IsActive=false`") của [ADR Tenants](./2026-08-07_platform_tenants-module.md) và `SetActive` của [ADR Org events](./2026-10-21_platform_orgs-catalog-events.md).

[Kỹ thuật]
- Enum `CatalogLockLevel { None, Write, ReadWrite }` thay `IsActive` trên Tenant và Org. Trên dây là chuỗi camelCase `"none" | "write" | "readWrite"`.
- `PATCH /api/v1/platform/tenants/{id}/lock`, `PATCH /api/v1/platform/orgs/{id}/lock`, body `{ level }` bắt buộc (thiếu / sai → 400 `99400`). Policy cố định `PlatformTenantPermissions.Delete` / `PlatformOrgPermissions.Delete` — giữ đúng quyền "vô hiệu hoá" cũ, đổi mô tả thành "Khoá / mở khoá" (không hạ mức quyền; khoá lan xuống cả cây con). Trả descriptor mới. Không có API xoá.
- Descriptor có `lockLevel` (của riêng) và `effectiveLockLevel` (chỉ đọc). Bộ lọc danh sách `lockLevel` thay `isActive`.
- Đăng nhập / làm mới: khoá đọc-ghi → 403 `AccountErrorCode.TenantLocked` (98014) / `OrgLocked` (98015); khoá ghi → claim `access_mode=readonly`. Mô tả 98003 / 98004 đổi thành "không tồn tại". `AppRefreshTokenCommandHandler` phải kiểm khoá.
- Cha khoá đọc-ghi khi tạo con → 409 `TenantErrorCode.ParentInactive` (98405) / `OrgErrorCode.Inactive` (98304), mô tả đổi sang "đang bị khoá".
- Filter chỉ đọc (MVC): phương thức khác GET/HEAD/OPTIONS → 403 `ScopeErrorCode.ReadOnly`, trừ endpoint công khai (`[AllowAnonymous]` — đăng nhập lại) và action có `[AllowWhenReadOnly]`. Danh sách đóng (test kiến trúc): `AppAccountController.Logout`, `.Refresh`, `.ChangePassword`; `NotificationsController.MarkRead`, `.MarkUnread`, `.MarkAllRead`; `ExcelController.Export`. Không phủ SignalR (`/hubs/`), SSE (`/sse/`), Elsa (`/elsa/`) — xem §6.

### 5.5 D5 — Hồ sơ Org

- App cho xem và sửa hồ sơ của Org đang làm việc. Không có thao tác tạo.
- Chưa từng lưu thì hiện hồ sơ trống kèm mã, tên Org. Lưu lần đầu tạo hồ sơ, các lần sau cập nhật.
- Mã, tên Org chỉ để xem — đổi ở Platform.

[Kỹ thuật] Dùng lại `Platform.Modules.OrgProfile` (đổi tên từ `Platform.Modules.CompanyProfile` 2026-11-30 — module chỉ thật sự nối dây cho chủ sở hữu `Org`): thêm loại chủ sở hữu `Org`. Route `/api/v1/app/company-profile` đổi thành `GET/PUT /api/v1/app/org-profile`, chủ sở hữu = org trong phạm vi request, body không có `OrgId`, `org.code`/`org.name` trong response chỉ đọc. Hồ sơ chủ sở hữu tenant không còn API App. Trang "Thông tin doanh nghiệp" của frontend đổi sang API mới.

### 5.6 D6 — Settings của Platform

- Site Platform có trang Settings riêng; cấu hình Platform lưu trên Master, tách khỏi cấu hình của từng tenant.
- Settings của App giữ như hiện tại, chỉ phiên App gọi được.
- Nhóm cấu hình nào thuộc Platform: Q2.

[Kỹ thuật] `PlatformSettingController` dưới `/api/v1/platform/settings`, đủ 8 action như `/api/v1/settings`, chỉ cần phiên Platform (chưa có quyền riêng — Q2). Cột `TenantId` của setting không nhận null nên cấu hình Platform dùng mã dành riêng `PlatformSettingScope.TenantId` (host phải nối module Setting vào UoW Master); `ISettingScope` (`RealmSettingScope` theo claim `realm`) cho `ISettingManager` biết đang ở phạm vi Platform.

### 5.7 D7 — Gỡ trang Connection / Domain

Gỡ route, menu, liên kết tới trang Connection và Domain của tenant. Giữ API `/platform/tenants/{id}/connection` (chỉ Platform, quyền quản lý). Xác định tenant theo domain khi đăng nhập (D2) vẫn giữ.

### 5.8 D8 — Phiên và menu trên trình duyệt

- Mỗi site lưu phiên riêng; đăng nhập, đăng xuất site này không ảnh hưởng site kia.
- Menu site Platform chỉ chứa trang Platform: tenant, org, người dùng / vai trò / quyền của Platform, Settings Platform. Không có cơ cấu tổ chức, thông báo.

[Kỹ thuật] Khoá localStorage `jarvis.app.*` và `jarvis.platform.*`; chọn theo shell của URL.

---

## 6. Hệ quả

| Hướng | Hệ quả |
|-------|--------|
| Tốt | Phiên site nào chỉ chạm dữ liệu site đó; máy kiểm được bằng test kiến trúc |
| Tốt | Không còn đọc chéo tenant ngoài cây của phiên |
| Tốt | Khoá có chế độ chỉ đọc, lan theo cây |
| Chi phí | Đổi API Tenant/Org (bật/tắt → khoá), đăng nhập App (tenant/org gửi kèm request) |
| Chi phí | Xoá dữ liệu Org cũ trong CSDL tenant của host Sample (C3) |
| Rủi ro — **đã thu hẹp** (D2.2) | **TH2:** từ 2026-12-09 cần quyền `Tenant.SwitchChild` (và `Tenant.AccessChildOrg` cho org của tenant con) — không còn mặc định cho mọi user tenant cha. Tenant cha và tenant anh em vẫn không truy cập được |
| Rủi ro — chấp nhận | **TH4:** mọi người dùng trong một tenant vào được mọi org của tenant đó. Org là ngữ cảnh làm việc, không phải ranh giới quyền; tách dữ liệu giữa các org cùng tenant do quyền chức năng / dữ liệu của App đảm nhận |
| Rủi ro — chấp nhận | Tenant/Org bị khoá đọc-ghi vẫn dùng được phiên đang có tới khi hết hạn (mặc định 60 phút). Trong thời gian đó vẫn đổi được sang org anh em chưa khoá (TH4) |
| Rủi ro | Chỉ đọc chưa phủ SignalR, SSE, Elsa |
| Rủi ro | TH2 sang tenant con: tài khoản chỉ nằm ở CSDL tenant cha. Khi mỗi tenant có CSDL riêng, quyền của người dùng ở tenant con cần thiết kế thêm |

---

## 7. Confirm *(bắt buộc trước khi Accepted)*

| # | Câu hỏi | Trả lời |
|---|---------|---------|
| Q1 | TH2: "phạm vi truy cập" = tenant trong phiên **và mọi tenant con** (mọi cấp) — đúng chưa? | Giả định, chờ xác nhận |
| Q2 | Nhóm cấu hình nào thuộc Platform? | TBD — làm cơ chế trước |
| Q3a | Accept D1–D4? | Chờ |
| Q3b | Accept D5? | Chờ |
| Q3c | Accept D6 (sau Q2)? | Chờ |
| Q3d | Accept D7, D8? | Chờ |
| Q4 | Chọn O2 + O5? | Chờ |
| Q5 | Thêm khối `970xx · ScopeErrorCode · framework` vào bảng §14.1 của minipower (người giữ minipower) | Chờ |
| Q6 | Mã quyền `Platform.Tenant.Delete` / `Platform.Org.Delete` nay mang nghĩa "khoá / mở khoá": giữ mã hay đổi tên mã (chạm seed quyền, vai trò)? | Chờ |

---

## 8. Test cases

### 8.1 Smoke

| # | Case | Expect | Nơi | Trạng thái |
|---|------|--------|-----|------------|
| T1 | Build solution + unit test | 0 failed | `dotnet test UnitTest/UnitTest.csproj -m:1` | 🟡 2026-11-21: 901/909 xanh. 8 đỏ có sẵn từ trước ADR (đỏ cả trên HEAD): Workflow ×2, SignalR `NotificationAppService` ×2, `RealtimeHostRegistration` ×1, `MultitenancyEf` ×3. `RealtimeRedisMultiplexerTests` treo khi không có Redis → loại bằng `--filter` |
| T2 | Đăng nhập App và Platform trên cùng trình duyệt | Hai phiên cùng tồn tại | Smoke tay · `autotest/sample/tests/ui/two-sites.spec.ts` | 🔴 chưa chạy (cần host Sample) |

### 8.2 Regression — kỳ vọng đổi theo ADR

| # | Case | Expect | Nơi | Trạng thái |
|---|------|--------|-----|------------|
| T3 | Catalog Org | Xanh; kỳ vọng đổi: `IsActive` → khoá | `UnitTest/Org/*` (`OrgManagerTests`, `CatalogLockChainTests`) | 🟢 |
| T4 | Đăng nhập App / Platform | Xanh; kỳ vọng đổi: tenant/org qua header | `UnitTest/Account/*` | 🟢 |
| T5 | Resolve phạm vi | Viết lại theo TH1–TH4 (test D16 cũ đổi kỳ vọng) | `UnitTest/MultiOrg/*` | 🟢 |

### 8.3 Test mới

| # | Case | Expect | Nơi | Trạng thái |
|---|------|--------|-----|------------|
| T6 | Phiên sai vùng; controller không thuộc vùng nào | 403 `97001`; test kiến trúc fail | `UnitTest/Architecture/RealmControllerArchitectureTests`, `UnitTest/Authentication/RealmPipelineTests` (TestServer) | 🟢 |
| T7 | TH1–TH4; header trùng phiên = TH1 (không tra khoá); TH2 sang tenant anh em / tenant cha; org tenant khác (cùng mã `97002`); token thiếu claim; chưa đăng nhập → 401; Platform bỏ qua header | Theo §5.2 | `UnitTest/MultiOrg/OrgFirstScopeResolverTests`, `MultiOrgMiddlewareTests`; Platform bỏ qua header: `UnitTest/Tenant/RealmScopeIsolationTests` | 🟢 |
| T8 | Đăng nhập: domain > header > tham số; tenant B bằng tài khoản tenant A; org khác `user.OrgId`; thiếu org | `InvalidCredentials` / `LoginOrgRequired` | `UnitTest/Account/AppLoginCommandHandlerTests`; thứ tự domain > header > tham số: `UnitTest/Tenant/RealmScopeIsolationTests` | 🟢 |
| T9 | Khoá: mức cao nhất trên chuỗi; mở khoá cha; đăng nhập / làm mới bị chặn; claim chỉ đọc; `[AllowWhenReadOnly]`; tài khoản Platform không ảnh hưởng; đích TH2 khoá | Theo §5.4 | `UnitTest/Tenant` (`TenantManagerTests`, `CatalogLockGuardTests`, `CatalogLockLevelJsonTests`), `UnitTest/Org/CatalogLockChainTests`, `UnitTest/Account`, `UnitTest/Mvc/ReadOnlyRequestFilterTests`, `UnitTest/Authentication/RealmPipelineTests`; tài khoản Platform: `PlatformLoginCommandHandlerTests` | 🟢 |
| T10 | App không ghi được Tenant/Org; `/app/tenants` không có connection string, ngoài cây → 404 | Theo §5.3 | `UnitTest/Architecture/RealmControllerArchitectureTests`, `UnitTest/Tenant/RealmScopeIsolationTests`; migration: `UnitTest/Infrastructure/RealmScopeLockMigrationTests` | 🟢 |
| T11 | Hồ sơ Org: GET mặc định; PUT 2 lần → 1 bản ghi; không có POST | Theo §5.5 | `UnitTest/OrgProfile/OrgProfileTests` | 🟢 |
| T12 | Settings Platform dùng `PlatformSettingScope.TenantId`; Settings App không đổi | Theo §5.6 | `UnitTest/Setting/SettingScopeTests`; quyền View/Manage: `RealmControllerArchitectureTests` | 🟢 |
| T13 | Frontend: không còn route Connection/Domain; menu Platform không có trang App | grep = 0 | `Sample/clients/web` | 🟢 grep 2026-11-20 = 0; menu Platform (`routing/buildShellNav.ts`) không có Cơ cấu tổ chức / Hồ sơ tổ chức |
| T14 | D2.1: phiên App đổi sang tenant con → quyền vẫn theo tenant gốc; TH1 không đổi | 200 với quyền tenant gốc; không 403 | `UnitTest/Authorization/HomeTenantIdentityConnectionTests` (3 test: nghiệp vụ theo ambient, identity theo tenant gốc, không tenant gốc → ambient) | 🟢 2026-11-21 |
| T15 | D3: POST tenant → user `TENANT_ADMIN` đúng `TenantId`; POST org → user `ORG_ADMIN` đúng `OrgId`; `/app/orgs` trả org tenant con | Theo §5.3 | `UnitTest/Tenant/CatalogAdminProvisionerTests` (TENANT_ADMIN, ORG_ADMIN, tenant lạ, subtree visibility); E2E `autotest/sample/tests/api/catalog-admin.spec.ts` | 🟢 unit 2026-11-21 · 🔴 E2E chưa chạy |

### 8.4 E2E (autotest)

| Spec | Phủ | Trạng thái |
|------|-----|------------|
| `autotest/sample/tests/api/realm-scope.spec.ts` | D1 401/97001, D2 TH1–TH4, đăng nhập App 98016/98017, D3 catalog, `/app/tenants` không connection string | 🔴 chưa chạy (cần Host + `.env`) |
| `autotest/sample/tests/api/lock.spec.ts` | D4 body 99400, khoá ghi → 97004, khoá đọc-ghi → 98014/98015, mở khoá | 🔴 chưa chạy |
| `autotest/sample/tests/api/org-profile.spec.ts` | D5 GET/PUT, không POST | 🔴 chưa chạy |
| `autotest/sample/tests/api/auth-settings.spec.ts` | Claim realm/org, Settings App + Platform (D6) | 🔴 chưa chạy |
| `autotest/sample/tests/ui/navigation.spec.ts`, `ui/two-sites.spec.ts` | T2, D8 localStorage tách, menu Platform/App | 🔴 chưa chạy |

`tsc --noEmit` và `playwright --list` xanh (51 test / 6 file) 2026-11-20.

### 8.5 Done khi

T1–T15 🟢.

---

## 9. Kế hoạch triển khai

| Phase | Việc | Done khi | Phụ thuộc |
|-------|------|----------|-----------|
| 0 | Confirm §7 | Accepted | — |
| 1 | D1 vùng | T1, T6 xanh | 0 |
| 2 | D2 phạm vi + đăng nhập | T4, T5, T7, T8 xanh | 1 |
| 3 | D3 Org lên Master, D4 khoá, D5 hồ sơ, D6 Settings, migration | T3, T9–T12 xanh | 2 |
| 4 | Frontend D7, D8 + màn khoá, hồ sơ Org, Settings | T2, T13, `tsc -b` + lint xanh | 1–3 |

---

## 10. Checklist Done

| # | Việc | Trạng thái |
|---|------|------------|
| 1 | D1–D8 trong code | 🔴 |
| 2 | §8 xanh | 🔴 |
| 3 | [README index](./README.md) cập nhật | 🟢 |
| 4 | Khi Accept: dòng change log trong ADR Tenants, ADR Org events; trạng thái ADR Orgs "Superseded một phần (D10, D16)" | 🔴 |

---

## 11. Tham chiếu thêm

- Decision log `memory/decision-log.md`: DEC-ARC-001 ↔ D1 · 002 ↔ D2 · 003 ↔ D3 · 004 ↔ D4 · 005 ↔ D5 · 006 ↔ D6 · 007 ↔ D7 · 008 ↔ D8
- Nợ tài liệu `memory/doc-debt.md`: DOC-03 chưa có dòng module; DOC-04/06/07 của tenants, orgs, identity; DOC-12 cho các API đổi ở ADR này
- `Sample/appsettings.json` chứa khoá ký JWT và API key mẫu cho dev — không dùng ở production
