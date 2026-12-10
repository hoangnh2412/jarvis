# Incidents — sự cố vận hành

Mỗi sự cố một file `YYYY-MM-DD-slug.md`. Không cần `_index.md`.

| Loại | Template | Khi nào |
|------|----------|---------|
| Incident report | `TPL-incident-report` | Mọi sự cố SEV1–3 — ghi trong lúc còn nóng |
| Postmortem | `TPL-postmortem` | Sự cố nghiêm trọng hoặc **lặp lại** — phân tích không đổ lỗi, sau khi đã xử lý |

- Vai viết: `devsecops`.
- Postmortem lộ ra luật nghiệp vụ chôn trong code → báo `business-analyst` ghi vào `docs/{module}/{feature}/br.md`, trỏ ngược về sự cố.
- Sự cố đẻ ra thay đổi chính thức → CR ở [`../changes/`](../changes/README.md) khi người yêu cầu.
