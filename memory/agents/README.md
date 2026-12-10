# memory/agents — Memory riêng từng vai

Mỗi vai một folder `memory/agents/{vai}/` (id vai, vd `business-analyst`). **Có commit** — bài học dùng chung cả đội, ở lại với vai khi vai đổi người. File từng vai **tạo khi vai ghi lần đầu**, init không tạo sẵn.

| File | Nội dung | Khuôn |
|------|----------|-------|
| `lessons.md` | Bài học của vai ở dự án này — agent đọc mục `open` trước mỗi việc | `TPL-lesson` |
| `platform-gaps.md` | Năng lực platform chưa có, đã tự viết — retro gom để đề xuất | `TPL-platform-gap` |
| `preferences.md` | Sở thích làm việc của vai ở dự án này | — |
| `handover-YYYY-MM-DD.md` | Bản bàn giao khi vai đổi người | `TPL-handover` |

## Vòng đời

- **`lessons.md` — `open → retired`.** Bài học bắt ở retro, hoặc khi người nói "làm chưa tốt" (`minipower-router-retro`). `open`: agent của vai đọc trước mỗi việc, trước cả skill. Bài học là lỗi của skill minipower thì kèm issue gửi tác giả — `Đã đưa vào skill: chưa — issue #NNN`. Khi skill đã nâng có chứa bài học, retro (người OK) đổi tiêu đề sang `retired`, ghi `Đã đưa vào skill: x.y.z` — agent thôi đọc. Bài học chỉ đúng ở dự án này (không skill nào chứa): retro hỏi người từng dòng — chuyển `retired` kèm lý do người nêu (`Đã đưa vào skill: không — chỉ dự án: {lý do}`), hoặc giữ `open`. Bài học chung mọi vai không ghi ở đây mà ở `docs/_governance/lessons.md`.
- **`platform-gaps.md` — `open → proposed → accepted → removed-local`.** Vai kỹ thuật ghi khi platform (Jarvis, `@platform/core`, …) chưa có năng lực, phải tự viết (code kèm comment `shortcut:`). Retro gom mục `open` của mọi vai thành một bảng; người quyết có đề xuất lên repo platform không (`proposed`). `accepted` khi platform ra bản có năng lực đó · `removed-local` khi đã gỡ code tự viết. PM đọc được mọi `platform-gaps.md` để đưa vào báo cáo.

## Ai ghi

Trong các agent vai, chỉ vai đó ghi folder của mình (vùng ghi chung `memory/agents/{role}/**`); retro do agent chính chạy cùng người cũng ghi vào đây. Memory chỉ giữ **cách làm** — không chép nội dung `docs/`, không lưu dữ liệu khách, không lưu secret.
