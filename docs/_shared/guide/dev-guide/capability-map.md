# Giới thiệu tính năng (capabilities)

Tài liệu **overview** cho PM, BA, lead và dev cần bản đồ platform trước khi đọc code. Ít snippet; chi tiết kỹ thuật → guide tương ứng trong folder này.

## Bản đồ capability

| Capability | Mô tả ngắn | Package / module chính | Hướng dẫn kỹ thuật |
|------------|------------|-------------------------|---------------------|
| Authentication | Xác thực (JWT, ApiKey, Basic, Cognito…) | `Platform.Authentication.*` | [authentication/README.md](./authentication/README.md) |
| Current user / tenant | Profile user & tenant trong request / job | `Platform.Authentication`, `Platform.Multitenancy` | [authentication/current-user.md](./authentication/current-user.md) |
| Authorization | RBAC + ABAC, policy, data scope | `Platform.Authorization.*` | ADR [RBAC+ABAC](../../adr/2026-08-14_platform_rbac-abac-authorization.md) |
| Multitenancy | Tenant hiện tại, connection DB theo tenant | `Platform.Multitenancy.*` | ADR Multitenancy |
| Caching | Memory + Redis, invalidation | `Platform.Caching.*` | *(bổ sung)* |
| Realtime / Notifications | SignalR, SSE, inbox | `Platform.Realtime.*`, `modules/notifications` | ADR Notifications / Realtime |
| Import / Export | Template Excel, pipeline import | `modules/importexport` | `modules/.../doc/` |
| Workflow | Elsa embedded / client | `Platform.Workflow`, `modules/workflows` | Sample `Program.cs` |
| Observability | OTEL trace/log/metric | `Platform.OpenTelemetry.*` | Sample telemetry |

## Authentication (overview)

**Xác thực** request API: JWT Bearer, API Key header, HTTP Basic, và mở rộng (Cognito, cookie, …) trên nền ASP.NET Core Authentication.

- Cấu hình scheme và profile qua `appsettings` (bật/tắt, đổi profile không rebuild).
- Tách **hành vi scheme** (header name, realm, JWT validate) và **credential** (`Source`: config vs storage).
- Contract provider rõ (`IApiKeyProvider`, `IBasicCredentialProvider`, password policy) cho multitenancy và DB.

| Trong phạm vi | Ngoài phạm vi (module khác) |
|---------------|-----------------------------|
| Scheme handlers, `AddPlatformAuthentication`, `AddCore*` | RBAC/ABAC (`Platform.Authorization`) |
| Map `AuthenticationOptions`, password policy validator | Phát hành token login (Identity / `Platform.Modules.Account`) |
| `ICurrentUser` accessor (đọc user sau AuthN) | Quản lý user admin (IdentityAdmin) |

Demo: [Sample/Program.cs](../../../../Sample/Program.cs) + [SampleAuthenticationExtensions](../../../../Sample/Extensions/SampleAuthenticationExtensions.cs); config [Sample/appsettings.json](../../../../Sample/appsettings.json) section `Authentication`.

Tài liệu kỹ thuật đầy đủ: **[authentication/README.md](./authentication/README.md)**.

## Cách viết bài trong dev-guide

- **Một file/folder một capability** (vd. `authentication/`, `multitenancy/`).
- Nêu: giá trị, phạm vi, phụ thuộc hạ tầng, giới hạn đã biết, link Sample demo.
- Link ADR khi cần giải thích *quyết định*, không copy ADR vào đây.

## Trạng thái module (tham chiếu)

Bảng chi tiết theo module: [README.md](../../../../README.md) (mục modules).
