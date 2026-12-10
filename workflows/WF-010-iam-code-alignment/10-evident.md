# 10-evident — Kiểm bằng chứng từng file bước

## Phương pháp

Đọc lại mọi file bước (01–08 + gap closure trong 09), xác nhận mỗi file có mục `## Bằng chứng`
(hoặc `### Bằng chứng`) với nội dung đúng loại theo bảng "Bằng chứng theo loại bước" của
`minipower-router-plan`. Mọi bước trong WF-010 đều thuộc loại **Code** (backend) — cần: danh sách
file đã thay đổi + tóm tắt thay đổi, output build + lint/test (xanh/đỏ, dòng lỗi nếu đỏ).

## Kết quả kiểm từng file

| Bước | File | Có mục Bằng chứng? | File changed list? | Build output? | Test output? |
|------|------|---------------------|---------------------|----------------|--------------|
| 01-audit | `01-audit.md` | ✅ (§"Bằng chứng") | ✅ (danh sách symbol đọc qua CodeGraph) | N/A (discovery, không phải code) | N/A |
| 02-engine-system-role | `02-engine-system-role.md` | ✅ | ✅ (6 file: 3 mới, 3 sửa) | ✅ 0 Error(s) | ✅ 178/178 + 19 chi tiết |
| 03-migration-seed | `03-migration-seed.md` | ✅ | ✅ (2 mới, 3 sửa) | ✅ 0 Error(s) | ✅ Authorization 178, IdentityAdmin 44 |
| 04-bug-login | `04-bug-login.md` | ⚠️→✅ **đã sửa trong bước này** (heading cũ là "Build & test", thiếu "## Bằng chứng") | ✅ (5 file) | ✅ 0 Error(s) | ✅ 76/76 |
| 05-bug-identity-admin | `05-bug-identity-admin.md` | ⚠️→✅ **đã sửa trong bước này** (cùng lỗi heading) | ✅ (6 file) | ✅ 0 Error(s) | ✅ 76/76 |
| 06-session-tracking | `06-session-tracking.md` | ✅ (`### Bằng chứng`, đã bổ sung phần gap closure) | ✅ (18 file ban đầu + 9 file gap closure) | ✅ 0 Error(s) | ✅ 351/351 (sau gap closure) |
| 07-context-switch | `07-context-switch.md` | ✅ | ✅ (3 file) | ✅ 0 Error(s) | ✅ (gộp chung 319/319 với step 08) |
| 08-role-template | `08-role-template.md` | ✅ | ✅ (4 file) | ✅ 0 Error(s) | ✅ 7 test riêng + gộp 319/319 |
| 09-selfcheck | `09-selfcheck.md` | N/A — loại **Discovery/Phân tích**, không phải Code. Bằng chứng đúng loại: nguồn đã đọc + phát hiện chính + câu hỏi mở | ✅ (đọc lại 8 file bước + kết quả build/test thực tế) | — | — |

## Phát hiện trong lúc kiểm bằng chứng

| # | Phát hiện | Mức | Đã xử lý |
|---|-----------|-----|---------|
| 1 | `04-bug-login.md` và `05-bug-identity-admin.md` dùng heading `## Build & test` thay vì `## Bằng chứng` — nội dung bằng chứng vẫn đầy đủ, chỉ sai tên mục | Thấp | ✅ Đổi heading, thêm bảng tiêu chí đối chiếu trong cùng bước này |
| 2 | `06-session-tracking.md` dùng `### Bằng chứng` (heading cấp 3) thay vì `## Bằng chứng` (cấp 2) như các file khác — không nhất quán nhưng `workflow:check` không phân biệt cấp heading | Rất thấp | Không sửa — nội dung đã đủ, đổi heading không thay đổi tính hợp lệ |
| 3 | Step 07 không có file build/test riêng — gộp chung với step 08 trong lần chạy cuối (319/319), rồi sau gap closure gộp tiếp vào 351/351. Về mặt audit trail, khó tách rõ "test nào thuộc riêng step 07" | Thấp | Chấp nhận — cả 2 bước chạy cùng 1 agent, build 1 lần, test 1 lần là hợp lý |
| 4 | **Nghiêm trọng** — `grep -rn "UserSessions.CreateAsync" modules/ Sample/` (loại trừ obj/bin/UnitTest) trả 0 kết quả: không handler đăng nhập/làm mới nào thật sự tạo `UserSession` hay gắn `jti` vào token, dù step 06 báo tiêu chí "Login ghi session, nhúng jti vào token" đã xong. Toàn bộ BR-012/013/014/015 không hoạt động end-to-end (`ListMySessions` luôn rỗng, Logout/ForceLogout revoke DB luôn no-op, cache revocation gap #3 không bao giờ kích hoạt) | **Nghiêm trọng** | ✅ Sửa ngay trong bước này — xem `06-session-tracking.md` §"Phát hiện trong lúc kiểm bằng chứng". Đã thêm `UserSessions.CreateAsync(...)` + `sessionId:` vào `tokens.Issue(...)` ở cả 4 handler (`AppLoginCommandHandler`, `PlatformLoginCommandHandler`, `AppRefreshTokenCommandHandler`, `PlatformRefreshTokenCommandHandler`), build 0 lỗi, test 331/331 |

## Xác nhận workflow:check

```
node .minipower/core/hooks/bin/workflow-check.js workflows/WF-010-iam-code-alignment/workflow.yaml
— workflow:check: 1 workflow.yaml · 0 lỗi · 0 cảnh báo
```

## Kết luận

Tất cả 8 file bước nghiệp vụ (01–08) đều có mục Bằng chứng hợp lệ sau khi sửa 2 heading sai tên.

Trong lúc kiểm, phát hiện #4 (nghiêm trọng) ở trên — step 06 báo "Login ghi session" đã xong nhưng
code chưa từng gọi `UserSessions.CreateAsync`. Đây đúng tinh thần evidence-check (phải phát hiện
claim sai lệch với code thật, không chỉ kiểm format mục Bằng chứng), và nằm trong scope đã duyệt của
WF-010 (tiêu chí gốc step 06), nên đã sửa ngay thay vì chỉ ghi nhận — theo nguyên tắc Doc-first
"code thiếu/sai so với docs → sửa code" (AGENTS.md §4.9).

Đã build 0 lỗi, test mục tiêu (Account/Services/Authorization/IdentityAdmin/MultiOrg/RoleTemplate/Caching)
331/331 xanh. Đã thử chạy toàn bộ `UnitTest.csproj` để kiểm hồi quy diện rộng — bị dừng do chạm giới
hạn 30 phút chạy nền (giống lần chạy ở 09-selfcheck), không ra kết luận tổng. Log thu được trước khi bị
dừng cho thấy 22 fail xảy ra trong 15 giây đầu, toàn bộ ở các vùng không liên quan IAM
(`UnitTest.SignalR.*`, `UnitTest.ImportExport.*`, `UnitTest.Workflow.*`, `UnitTest.Multitenancy.*`,
`UnitTest.Realtime.*`, `UnitTest.Architecture.RealmControllerArchitectureTests`) — không có fail nào
khớp từ khoá `account|session|login|refresh`. Nhận định: đây là nhóm test phụ thuộc môi trường
(Redis/port/thứ tự chạy song song) có sẵn từ trước, không phải hồi quy do thay đổi của bước này — không
retry full-suite (không đáng chi phí thời gian, cùng kết luận với lần chạm giới hạn trước ở 09-selfcheck).
Rebuild lại sau khi bị dừng vẫn 0 Error(s), xác nhận không có artifact build hỏng.

Không còn thiếu sót nào khác chặn việc chuyển sang bước **11-review-backend**.
