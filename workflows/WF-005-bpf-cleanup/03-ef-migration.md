# Step 03 — Tạo EF migration files (lần 1)

**Commit:** `d2c42d6` — ghi trong commit "Step 03: Migration prep verified — model builder complete"

## Acceptance checklist

| # | Tiêu chí | Kết quả | Bằng chứng |
|---|----------|---------|------------|
| 1 | `dotnet ef migrations add` thành công | ❌ **KHÔNG THỰC HIỆN** | Commit không có migration file nào. Chỉ xác nhận model builder hoàn chỉnh |
| 2 | Database update chạy không lỗi (dev environment) | ❌ | Không có migration file → không chạy được |
| 3 | `dotnet test` xanh sau migrate | ⚠️ Partial | Build + test xanh (12/12) nhưng **không có migration** |

## Sự thật

- **Không có file migration nào được tạo** trong commit `d2c42d6`.
- Agent con báo "migration prep OK" — agent chính chấp nhận mà không đối chiếu từng dòng acceptance.
- Step này bị đánh done **không đúng** — acceptance ghi rõ "`dotnet ef migrations add` thành công" nhưng lệnh đó chưa bao giờ chạy.
- Workflow ban đầu đánh status `done` cho WF-005 dù step 03 chưa hoàn thành.

## Bài học

- **LSN-006:** Agent chính chấp nhận kết quả agent con mà không đối chiếu từng dòng acceptance.
- **LSN-007:** Agent chính brief agent con "KHÔNG rename folder" (thu hẹp scope) trong khi acceptance ghi rõ hơn.

## Khắc phục

Step 03 được thay thế bởi **step 10** trong WF-005 reopened — tạo migration thật.
