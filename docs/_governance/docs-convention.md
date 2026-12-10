# Quy ước viết tài liệu nghiệp vụ — Platform

| Version | Status |
|---------|--------|
| — | Draft |

Áp cho mọi tài liệu nghiệp vụ trong `docs/_shared/{vision,stakeholder,brd}/` và `docs/{module}/{feature}/{br,uc,fr,ac}.md` (README module). Là lớp áp **thêm** trên khung DOC của skill minipower, không thay khung. Chốt bởi anh hoangnh 2026-11-23.

## Người đọc là ai

- Người **dùng Platform** để xây hệ thống của họ: cần biết Platform cung cấp **module nào, chức năng gì**, dùng vào việc gì.
- Viết cho **người đọc**, không viết cho AI. Người không chuyên kỹ thuật đọc hiểu được.
- Tài liệu này đồng thời là **SSOT nghiệp vụ**: AI khi code hoặc viết docs phải tuân theo nội dung ở đây; lệch giữa code và tài liệu là câu hỏi, không tự sửa tài liệu cho khớp code.

## Cách viết

- **Ngắn gọn, gạch đầu dòng.** Mỗi gạch một ý, một câu. Không đoạn văn dài.
- **Mỗi mục độc lập.** Đọc một mục hiểu được mục đó, không phải đọc mục trước.
- **Có use case cụ thể.** Mỗi chức năng kèm ít nhất một tình huống thật: ai làm gì, để được gì. Ví dụ: "Kế toán ở Công ty A chuyển sang Chi nhánh B để lập hoá đơn của B, vẫn chỉ làm được những việc vai trò Kế toán cho phép."
- **Không chi tiết kỹ thuật.** Không tên class, bảng, API, header, mã lỗi, claim, migration. Phần kỹ thuật nằm ở `docs/_shared/{sad,adr,db,api,integration,nfr,deploy}/` (SA sở hữu); tài liệu nghiệp vụ chỉ **trỏ** sang bằng ID khi cần.
- **Không thuật ngữ chuyên ngành đặc thù.** Dùng từ trong `business-glossary.md`; từ mới thì thêm vào glossary trước. Thuật ngữ bắt buộc phải dùng thì giải thích một dòng ngay lần đầu.
- **ID giữ nguyên.** `{MOD}-UC-NNN`, `{MOD}-FR-NNN`, `{MOD}-BR-NNN`, `{MOD}-AC-NNN` theo mục 5 AGENTS.md — ID là cầu nối sang test và code, không phải thuật ngữ kỹ thuật.
- **Chưa biết thì ghi `TBD`**, không bịa hành vi.

## Khuôn một chức năng (FR)

```text
- {MOD}-FR-NNN — Tên chức năng (một dòng)
  - Để làm gì: …
  - Ai dùng: …
  - Use case: {MOD}-UC-NNN — …
  - Luật đi kèm: {MOD}-BR-NNN (nếu có)
```

## Kiểm nhanh trước khi chốt

- Người không biết code đọc có hiểu không?
- Mỗi chức năng có use case chưa?
- Có từ nào không có trong glossary không?
- Có tên class / API / bảng / mã lỗi lọt vào không?
