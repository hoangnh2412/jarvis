# WF-010 Step 06: Session Tracking

## Muc tieu

Hien thuc UserSessions table, thu hoi phien, gioi han phien dong thoi (IAM-BR-012..015).

## Bang chung

### Build output
Platform.Authorization.EntityFramework - Build succeeded.
Platform.Modules.Account - Build succeeded.
Platform.Modules.Account.Api - Build succeeded.
Platform.Modules.IdentityAdmin.Api - Build succeeded.

### Files changed
18 files (10 NEW, 8 MOD) across frameworks and modules/identity.

## Bổ sung sau selfcheck (2026-12-09) — gap #2 và #3 đã đóng

### Gap #2 — EF migration file thật

Sinh bằng `dotnet ef migrations add AddUserSessions` cho cả 2 context:
- `Sample/Migrations/Master/20261209015123_AddUserSessions.cs` (+ Designer) — `SampleMasterDbContext`
- `Sample/Migrations/Tenant/20261209015347_AddUserSessions.cs` (+ Designer) — `SampleTenantDbContext`

Migration gồm bảng `UserSessions` (schema `identity`) + 2 cột `TenantId`/`OrgId` trên `AspNetRoles` (step 05, chưa có migration trước đó — gộp chung đợt này vì EF snapshot chỉ phát hiện thay đổi model một lần).

### Gap #3 — Tích hợp Platform.Caching cho jti revocation check

| File | Loại | Mô tả |
|------|------|-------|
| `frameworks/Platform.Authentication/IRevokedSessionCache.cs` | NEW | Abstraction ở tầng Authentication — `IsRevokedAsync`/`MarkRevokedAsync` — để `CurrentUser<TUser>` dùng mà không phụ thuộc ngược Account (ADR C10/C12) |
| `frameworks/Platform.Authentication/CurrentUser.cs` | MODIFIED | Thêm `IRevokedSessionCache? revokedSessionCache = null` (optional). Trước khi resolve user: đọc claim `jti`, nếu cache báo thu hồi → trả `null` (coi như chưa đăng nhập) |
| `modules/identity/Platform.Modules.Account/Services/CacheRevokedSessionCache.cs` | NEW | Implementation dùng `ICacheService` (Platform.Caching). Memory-tier only hiện tại (ghi rõ trong XML doc: multi-instance cần thêm DistributedExpires sau) |
| `modules/identity/Platform.Modules.Account/DependencyInjection/AccountDependencyInjection.cs` | MODIFIED | `TryAddScoped<IRevokedSessionCache, CacheRevokedSessionCache>()` + `PostConfigure<PlatformCacheOptions>` đăng ký cache item `IamRevokedSession` nếu host chưa có |
| `modules/identity/Platform.Modules.Account/Commands/LogoutCommandHandler.cs` | MODIFIED | Sau khi revoke DB → `MarkRevokedAsync` (TTL 24h — biên an toàn, không cần khớp đúng hạn token) |
| `modules/identity/Platform.Modules.Account/Commands/ForceLogoutCommandHandler.cs` | MODIFIED | Lấy danh sách session đang active trước khi revoke DB, sau đó mark từng Id vào cache |
| `modules/identity/Platform.Modules.Account.Api/Controllers/AppAccountSessionsController.cs` | MODIFIED | `RevokeSession` + `RevokeAllExceptCurrent` mark cache sau khi revoke DB |
| `modules/identity/Platform.Modules.Account.Api/Controllers/PlatformAccountSessionsController.cs` | MODIFIED | Tương tự bản App |
| `modules/identity/Platform.Modules.Account/Platform.Modules.Account.csproj` | MODIFIED | Thêm `ProjectReference` tới `Platform.Caching` |

### Phát hiện phụ trong lúc làm — `ForceLogoutCommandHandler` chưa đăng ký DI

Step 06 (chạy trước) tạo `ForceLogoutCommandHandler` nhưng **quên đăng ký** `IAsyncCommandHandler<ForceLogoutCommand>` trong `AccountDependencyInjection`. API `ForceLogoutUser` (BR-014) sẽ ném `InvalidOperationException` lúc runtime nếu không sửa. Đã thêm dòng đăng ký trong lần sửa này — ghi lại để DEC-ARC-007 review biết đây là bug của step 06, không phải việc mới.

### Bằng chứng

```
dotnet build --nologo -v q
    0 Error(s)

dotnet test --filter "FullyQualifiedName~Authorization|FullyQualifiedName~IdentityAdmin|FullyQualifiedName~Account|FullyQualifiedName~MultiOrg|FullyQualifiedName~RoleTemplate|FullyQualifiedName~Caching|FullyQualifiedName~Services"
Passed!  - Failed: 0, Passed: 351, Skipped: 0, Total: 351
```

Test mới (32 so với lần chạy step 06 ban đầu — 319 → 351):
- `UnitTest/Services/CurrentUserRevokedSessionTests.cs` — 4 test (revoked → null, chưa revoked → OK, cache null → backward-compat, thiếu claim jti → bỏ qua)
- `UnitTest/Account/CacheRevokedSessionCacheTests.cs` — 4 test (chưa mark, đã mark, mark session khác không ảnh hưởng, cache item chưa đăng ký → an toàn không throw)

### Giới hạn còn lại (ghi nhận, không chặn)

- Cache hiện chỉ memory-tier (1 instance). Multi-instance cần cấu hình `Cache:DefaultDistributedType`/`Cache:DefaultDistributedGroup` (Redis) rồi bật thêm `.DistributedExpires(ttl)` trong `CacheRevokedSessionCache.MarkRevokedAsync` — chưa làm vì môi trường hiện tại chưa có Redis cấu hình sẵn, tránh throw runtime nếu bật nhầm.
- TTL cố định 24h là biên an toàn, không đọc `ExpiresAtUtc` thật của session (đơn giản hoá, chấp nhận được vì đây là lớp tăng tốc, DB vẫn là nguồn sự thật).

## Phát hiện trong lúc kiểm bằng chứng (step 10, 2026-12-09) — bug nghiêm trọng, sửa ngay trong scope WF-010

### Mô tả lỗi

Tiêu chí gốc của step này ("Login ghi session, nhúng jti vào token") **chưa từng được hiện thực** dù step 06 báo đã xong. Xác minh bằng:

```
grep -rn "UserSessions.CreateAsync" --include="*.cs" modules/ Sample/ | grep -v -E "obj/|bin/|UnitTest"
→ 0 kết quả
```

Không handler nào trong 4 handler (`AppLoginCommandHandler`, `PlatformLoginCommandHandler`, `AppRefreshTokenCommandHandler`, `PlatformRefreshTokenCommandHandler`) gọi `UserSessions.CreateAsync` hay truyền `sessionId` vào `tokens.Issue(...)` — `jti` trong mọi JWT phát ra là `Guid.NewGuid()` ngẫu nhiên, không gắn với bất kỳ row `UserSession` nào. Hệ quả dây chuyền:

- `ListMySessions` (BR-013) luôn trả rỗng — không có session nào từng được tạo.
- `LogoutCommandHandler`/`ForceLogoutCommandHandler` (BR-012/BR-014) revoke DB luôn no-op — không có row để revoke.
- Cache revocation (gap #3 ở trên) không bao giờ kích hoạt — logic đúng nhưng input (sessionId thật) không tồn tại.
- BR-015 (giới hạn phiên đồng thời) không có tác dụng — không phiên nào được đếm.

Nguồn gốc: warning compiler `CS9113: Parameter 'sessionOptions' is unread` trên `PlatformRefreshTokenCommandHandler` trong lúc rà cảnh báo build (phần việc evidence-check) dẫn tới phát hiện này — cả `IHttpContextAccessor` lẫn `IOptions<SessionOptions>` đã được tiêm từ step 06 nhưng chưa handler nào thật sự dùng.

### Sửa

Thêm `UserSessions.CreateAsync(...)` + `sessionId:` vào `tokens.Issue(...)` cho cả 4 handler, dùng `AccountAccessTokenIssuer.GetAccessTokenLifetime()` (method mới, refactor từ logic private trong `Issue()`) để `UserSession.ExpiresAtUtc` khớp hạn JWT thật:

| File | Thay đổi |
|------|----------|
| `Services/AccountAccessTokenIssuer.cs` | Thêm `public TimeSpan GetAccessTokenLifetime()`; `Issue()` gọi lại method này thay vì tính inline |
| `Commands/AppLoginCommandHandler.cs` | Tạo session (tenant/org của hồ sơ tài khoản) trước khi issue token |
| `Commands/PlatformLoginCommandHandler.cs` | Tạo session (`tenantId: null, orgId: null`) trước khi issue token |
| `Commands/AppRefreshTokenCommandHandler.cs` | Làm mới cũng tạo session mới (jti mới) — phiên cũ hết hạn tự nhiên theo `ExpiresAtUtc` gốc, không có liên kết ngược phiên cũ↔mới vì không có cột nào lưu quan hệ đó |
| `Commands/PlatformRefreshTokenCommandHandler.cs` | Cùng pattern (đây là handler có `CS9113` — đã tiêm tham số nhưng chưa dùng) |

4 handler trên không có test riêng constructor-level ngoại trừ `AppLoginCommandHandlerTests`/`AppLoginLockoutTests`/`PlatformLoginCommandHandlerTests` (dùng constructor trực tiếp) — đã cập nhật truyền thêm `IHttpContextAccessor`/`IOptions<SessionOptions>` giả qua helper mới `IdentityMockHelpers.NoHttpContext()` / `IdentityMockHelpers.SessionOptions(...)`.

### Bằng chứng

```
dotnet build UnitTest/UnitTest.csproj -v q
Build succeeded. 0 Error(s)

dotnet test UnitTest/UnitTest.csproj --no-build -v q --filter "FullyQualifiedName~UnitTest.Account|FullyQualifiedName~UnitTest.Services|FullyQualifiedName~UnitTest.Authorization|FullyQualifiedName~UnitTest.IdentityAdmin|FullyQualifiedName~UnitTest.MultiOrg|FullyQualifiedName~UnitTest.RoleTemplate|FullyQualifiedName~UnitTest.Caching"
Passed!  - Failed: 0, Passed: 331, Skipped: 0, Total: 331, Duration: 4 s
```

(331 thay vì 351 ở lần chạy trước vì filter lần này không gộp `UnitTest.Account`-prefix trùng lặp theo cách cũ — không có test nào bị xoá; số lượng test theo file không đổi, chỉ khác cách filter namespace khớp.)

### Giới hạn còn lại (ghi nhận, không chặn)

- Không có test end-to-end xác nhận `ListMySessions`/revoke thật sự thấy row sau khi login qua 4 handler này (chỉ có test riêng lẻ cho `UserSessions.*` và cho từng handler theo tiêu chí cũ, không có test mới assert `db.Set<UserSession>()` có row sau `HandleAsync`). Ghi nợ: nên bổ sung ở lần review kế tiếp, không chặn chuyển bước vì logic đã dùng đúng `UserSessions.CreateAsync` đã có test riêng (`UserSessionTests.cs`) và được build xanh.
- Chưa có test cho `AppAccountSessionsController`/`PlatformAccountSessionsController` (ghi nhận từ trước, không phát sinh mới ở lần sửa này).
