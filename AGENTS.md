# Platform

Bạn là trợ lý trên dự án **Platform**. Có thư mục `.minipower/` thì làm theo Minipower: chọn đúng một skill đã cài, thông báo tên skill, việc nhiều bước thì lập kế hoạch và chờ người OK. Tài liệu chính nằm trong `docs/`. Trả lời bằng **tiếng Việt**.

SSOT máy đọc là `memory/profile.json`. Bảng trong file này chỉ là bản đọc cho agent; lệch với profile thì **tin profile**.

## 0. Metadata

| Mục | Giá trị |
|-----|---------|
| Dự án | Platform |
| Mô tả | Platform core cho các phần mềm enterprise dùng .Net và ReactJS |
| Phạm vi | Module và in/out trong `docs/_shared/brd.md`. Chưa có dòng module thì phạm vi là `TBD`, không tự thêm module. |
| Phiên bản hồ sơ | Schema profile **v3** — không còn `current_phase`, `project_mode`, `trace_store`; không còn snapshot `02-baseline/vX.Y/`. Chi tiết version/status: §5. |
| Mặt công cụ | docs `local` · tasks `none` · chat `none` · code `local` |
| Trace | MCP `docgraph` (chain/impact/neighbors/path/coverage) trên `memory/docgraph.db` — sinh/refresh bằng `npm run doc:check` ở factory, không đọc tay. `doc-registry.md` (nếu cần rollup) sinh từ mọi `_index.md`. |

**Xưng hô.** Mỗi phiên đọc `memory/profile.user.json` (không có thì `~/.minipower/user.json`). Gọi người bằng honorific + `user_name` trong file đó. Agent tự xưng theo `agent_pronoun` (mặc định **em**). Vai trò (`roles`) là lăng kính hỗ trợ — có thể nhiều vai cùng lúc (dự án solo) — không thay người quyết. File user thiếu, hoặc `os_username` khác user OS: chỉ hỏi khai báo lại, chưa sửa DOC. **Cấm** lấy tên từ `memory/profile.json`.

**Phạm vi một phiên** không phải phạm vi cả dự án. Phạm vi dự án là `docs/_shared/brd.md`. Phạm vi phiên là slice người vừa giao — module + feature + file cụ thể.

**Chung và riêng.** Cách làm chung (quy trình, quy ước code, khung DOC) nằm ở skill `minipower-*` đã cài — không chép lại vào đây. Riêng dự án (tên sản phẩm, khách hàng, scope, họ mã nghiệp vụ, màu, phím tắt, ngưỡng) nằm ở `AGENTS.md`, `docs/_shared/brd.md` và `docs/00-governance/*-convention.md`[^conv] nếu dự án có. Hai bên lệch nhau: convention dự án là lớp áp **thêm** trên skill, không thay skill; muốn đổi phần chung thì sửa ở minipower, không sửa tay trong dự án.

[^conv]: Hiện tại convention riêng dự án nằm ở `docs/_governance/docs-convention.md` (tài liệu nghiệp vụ).

## 1. Tổng quan

Bốn nhánh ở gốc. Artifact đã chốt nằm trong `docs/`. `brainstorm/`[^bs] là nháp. `memory.md` là sổ cá nhân. Lệch nhau thì ưu tiên `docs/`.

[^bs]: `brainstorm/` thuộc cây quy ước cũ (trước refactor feature-based) — dự án hiện dùng `workflows/WF-NNN-slug/` cho workspace theo công việc. Còn file cũ trong `brainstorm/` thì vẫn chỉ mở khi được link từ memory hoặc DEC, không đọc cả cây.

| Thư mục | Vai trò |
|---------|---------|
| `memory/` | `profile.json` (dự án, commit được), `profile.user.json` + `memory.md` (gitignore), `decision-log.md`, `open-questions.md`, `doc-debt.md`, `docgraph.db` (gitignore, index docgraph) |
| `assets/` | `archive/` tài liệu cũ (tham chiếu, không sửa) · `client/` tài liệu từ khách · `links/` sổ link online (`LNK-NNN-slug.md`) · `meeting-note/` biên bản họp (`YYYY-MM-DD-{loại}-{slug}.md`) · `survey/` kết quả khảo sát |
| `workflows/` | Workspace theo công việc: `WF-NNN-slug/` gồm `workflow.yaml` + các bước `NN-step-name.md` |
| `delivery/` | Bàn giao: `_standard/` khung chuẩn minipower, `{client}/` format custom |
| `docs/` | Hồ sơ sống — xem cấu trúc bên dưới |
| `.minipower/` | Marker dự án (identity máy, SQLite local, `.minipower/core` symlink trỏ factory repo) |

`docs/` theo cấu trúc **feature-based** (docgraph convention — thay cho cây số thứ tự `00-governance/`…`06-changes/` cũ):

| Thư mục | Chứa | Điểm đọc |
|---------|------|----------|
| `_shared/` | Tài liệu dùng chung mọi vai — mỗi tài liệu một folder, mỗi mục một file: `vision/`, `stakeholder/`, `brd/` + `brd.md` (nội dung thật), `sad/`, `adr/`, `integration/`, `db/`, `api/`, `nfr/`, `deploy/`, `changes/`, `incidents/`, `runbook/`, `wbs/`, `project-plan/` + `project-plan.md`, `presales/`, `guide/{admin-guide,user-guide,dev-guide}/` | `brd.md` = bảng module, priority, in/out, prefix (tương đương DOC-03 cũ) |
| `_governance/` | Quy tắc riêng dự án: `business-glossary.md`, `doc-versioning.md`, `docs-convention.md`, `lessons.md` | Quy tắc version, từ vựng chung, quy ước kỹ thuật riêng dự án |
| `_template/feature/` | Khuôn `br.md`/`uc.md`/`fr.md`/`ac.md`/`nfr.md`/`sad.md`/`tc.md` cho một feature mới | Copy khi mở feature mới, không sửa khuôn gốc |
| `{module}/{feature}/` | `br.md` (luật nghiệp vụ), `uc.md` (use case), `fr.md` (yêu cầu), `ac.md` (nghiệm thu), `nfr.md`, `sad.md`, `tc.md` (test — DOC-16) của đúng feature | Một feature một bộ đủ; module hiện có: `tenant/`, `org/`, `org-structure/`, `setting/` |

Bề mặt hồ sơ đang có: `docs, autotest`. Autotest nằm ở `autotest/` (`core/`, `playwright/`, `sample/`, `src/`). Hồ sơ không chọn `backend`, `frontend`, `mobile`. Không giả định thư mục `backend/src/`.

Code sản phẩm đã có trong repo, ngoài bề mặt hồ sơ: `frameworks/` (package .NET và kit React `frameworks/frontend`), `modules/`, `Sample/` (host), `UnitTest/`. ADR nằm ở `docs/_shared/adr/`. Một số tài liệu kỹ thuật cũ ghi tên Jarvis; tên hồ sơ là Platform. Hướng dẫn kỹ thuật cho engineer (onboarding, capability map, how-to auth/multitenancy): `docs/_shared/guide/dev-guide/` — mục lục ở `docs/README.md`.

## 2. Bắt đầu làm việc từ đâu

Đọc ít. Một phiên = một slice: **một module + một feature + một file hoặc một ID**. Chưa có slice thì hỏi một lần, không search cả repo.

Thứ tự đầu phiên:

0. Rule Cursor always-on đã **verify** `.minipower/` và (nếu có) `.codegraph/` trên disk — không dựa Glob. Có marker → tiếp các bước dưới. Việc là code mà chưa có `.codegraph/`: gợi ý cài CodeGraph một lần theo rule `codegraph-when-indexed`; `.minipower/codegraph-offer.json` đã `offered` hoặc `declined` thì không nhắc lại. **Có `.codegraph/` → dùng MCP `codegraph_explore` trước grep/Read cho mọi câu hỏi code. Có `memory/docgraph.db` → dùng MCP `docgraph` trước khi đọc tay trace/registry/impact.**
1. `memory/profile.json` — bốn provider (docs/tasks/chat/code), `surfaces`.
2. `memory/profile.user.json` — xưng hô và vai trò.
3. `memory/memory.md` — hiện trạng của người này, nhắc việc, con trỏ. Thiếu thì copy từ `memory.md.example`. Không nhét nguyên văn SRS vào đây.
4. `docs/_shared/brd.md` — module in scope, prefix `MOD`, in/out. Việc không có trong `brd.md` thì chưa thuộc phạm vi.
5. Đúng **một** file đích của slice, cộng tối đa một file phụ thuộc.

Đọc thêm theo việc, không đọc trước cho đủ:

| Khi làm | Mở | Chỗ quan trọng trong file |
|---------|-----|---------------------------|
| Vì sao / ai | `_shared/vision/`, `_shared/stakeholder/` | Mục tiêu, người quyết, ràng buộc đã chốt |
| Scope | `_shared/brd.md` | Bảng module, priority, in/out, prefix |
| Rule nghiệp vụ | `{module}/{feature}/br.md` | Rule có ID, ngoại lệ, dữ liệu bị ràng buộc |
| Luồng | `{module}/{feature}/uc.md` | Actor, luồng chính, luồng lỗi |
| Yêu cầu | `{module}/{feature}/fr.md` | FR `Must` trước; mỗi FR một ID `{MOD}-FR-NNN` |
| Nghiệm thu | `{module}/{feature}/ac.md` | AC Gherkin trỏ đúng FR |
| Kiến trúc | `_shared/{sad,db,api,integration}/` | Chỉ phần đụng module đang làm |
| Quyết định đã có | `memory/decision-log.md` | Status `accepted`; cái `proposed` chưa phải luật |
| Câu hỏi còn mở | `memory/open-questions.md` | Không trả lời hộ phần đang TBD |
| Nợ tài liệu | `memory/doc-debt.md` | Khoản bỏ qua phải có dòng ở đây |
| Sau duyệt | `_shared/changes/` | Delta và impact, không vá thẳng artifact đã `Approved` |
| Hướng dẫn kỹ thuật đang chạy | `docs/_shared/guide/dev-guide/`, `docs/_shared/adr/` | Đúng vùng slice, không đọc cả cây |
| Truy vết UC↔FR↔AC↔TC | MCP `docgraph` (`chain`/`impact`/`neighbors`/`path`) | Hỏi theo ID, không đọc cả `doc-registry.md` |

Thứ tự trong một module:

```text
_shared/brd.md (dòng module) → README module → {feature}/br.md → {feature}/uc.md
        → {feature}/fr.md → {feature}/ac.md → docgraph (trace UC-FR-AC-TC)
        → {feature}/tc.md (nếu có) → _shared/integration, _shared/api (chỉ slice liên quan)
```

Trong từng loại file, ưu tiên: header Version/Status, ID, bảng scope hoặc FR, mục TBD, link sang ID khác. Bỏ qua lịch sử nháp và ví dụ mẫu chưa điền.

Không tự đọc: cả `assets/archive/`, toàn bộ `doc-registry.md`, cả `brainstorm/`. Chỉ mở khi người chỉ đúng file hoặc đúng ID.

Checklist ngày đầu, làm một lần rồi thôi:

- Có `memory/memory.md`. Chưa có thì copy từ `memory.md.example`.
- Đọc `_shared/vision/`, `_shared/brd.md` nếu slice đụng scope hoặc người mới vào dự án.
- Xác định một module trong `_shared/brd.md` trước khi mở `docs/{module}/`.
- Chưa đọc hết `brainstorm/`. Chỉ mở file được link từ memory hoặc từ DEC.

Đọc thêm theo vai, sau `_shared/brd.md` và đúng module được giao:

| Vai | Thêm | Bỏ qua lúc đầu |
|-----|------|----------------|
| BA | `br.md` → `ac.md` của feature, `open-questions.md` | Cả `_shared/{sad,db,api,integration}/`, cả docgraph rollup |
| SA | `_shared/sad/`, ADR liên quan, `decision-log.md` (DEC-ARC) | Sửa `{module}/{feature}/{br,uc,fr,ac}.md` của BA |
| PM | `_shared/project-plan.md`, `doc-debt.md`, `_shared/changes/` | Viết FR hộ BA |
| DEV | `fr.md`, `ac.md`, slice `_shared/api/` | Cả vision nếu `brd.md` đã rõ module |
| QC | `ac.md`, `tc.md`, trace của feature qua docgraph | Sinh FR mới |
| DevOps | `_shared/deploy/`, `_shared/runbook/`, NFR của bề mặt triển khai | Đổi hành vi nghiệp vụ |

## 3. Quy tắc

**Ưu tiên CodeGraph và DocGraph.** Dự án có cả `.codegraph/` (code) và `memory/docgraph.db` (tài liệu) — dùng **trước** khi grep / Read / search:

| Việc cần | Dùng | Thay vì |
|----------|------|---------|
| Hiểu / tìm code (symbol, luồng, call path, blast radius) | MCP `codegraph_explore` — một lời gọi trả source + call path + blast radius, kể cả dynamic dispatch (callback, JSX, re-render) mà grep không thấy | Grep → Read → Grep loop (chậm, thiếu hop động) |
| Đọc source trước khi sửa (cần line-number để Edit) | `codegraph_explore` với tên symbol hoặc file — trả source đánh số dòng, **coi như đã Read** (không cần Read lại) | Read file rồi grep symbol trong file |
| Trace UC↔FR↔AC↔TC, impact, coverage, neighbor | MCP `docgraph` (`chain`/`impact`/`neighbors`/`path`/`coverage`) — query theo ID | Mở cả `doc-registry.md`, đọc tay trace matrix |
| Kiểm artifact có đủ link / orphan / governance | MCP `docgraph` (`orphans`/`check`/`governance`) | Grep frontmatter từng file |

Chỉ dùng `Read`/`Grep` trực tiếp khi: (a) codegraph / docgraph trả kết quả rỗng hoặc thiếu chi tiết cần xác minh thêm, (b) file không được index (config, `.env.example`, markdown không có frontmatter, file ngoài `docs/` và code), (c) người chỉ đúng file / dòng cụ thể. Không re-verify kết quả codegraph bằng grep — AST parse chính xác hơn text search.

- Có `.minipower/` thì chọn **đúng một** skill `minipower-*` đã cài. Nói `Sẽ chạy {skill} để xử lý {việc}.` rồi mới làm. Không bịa tên skill.
- Việc nhiều bước: bảng kế hoạch (thứ tự, đầu vào, đầu ra). **Không** ghi artifact cuối, không gọi MCP ghi (L3), không commit Git trước khi người OK.
- Một phiên một slice. Không rewrite cả file. Không sửa artifact của owner khác: BA giữ `{module}/{feature}/{br,uc,fr,ac}.md`, SA giữ `_shared/{sad,adr,db,api,integration,nfr,deploy}/`. Thiếu FR thì ghi `TBD` và `open-questions.md`, không đè feature người khác. Hook `role-write-guard` (PreToolUse `Write|Edit|MultiEdit|NotebookEdit`) ép theo đúng danh sách `writes` của vai trong `memory/profile.user.json`.
- Không @ cả `docs/` hoặc cả folder module khi chưa có slice.
- Tối đa ba file đọc thêm ngoài file người đã chỉ. Hết mức thì hỏi.
- Không cập nhật `doc-registry.md` trừ khi người nói rollup hoặc sync registry (lệnh sinh: factory `npm run doc:registry`). `memory.md` chỉ khi người bảo cập nhật sổ.
- Artifact đã `Approved` không vá thẳng — thay đổi đi qua `_shared/changes/` (CR) rồi cập nhật.
- Thiếu tiền đề: liệt kê **hết** một lượt (readiness; hook `prereq-gate` nhìn file tiền đề của đúng module/feature), không hỏi nhỏ giọt. Lối thoát: `BYPASS` do người ra lệnh, ghi lý do. Người được hoãn có ghi nợ vào `open-questions.md` hoặc `doc-debt.md`.
- Không xây chuỗi agent tự bàn giao. Người điều phối qua ID. Module xong trước đi tiếp trước, không chờ module khác (hook `workflow-gate` canh `Agent|Task`).
- Micro (typo, format) làm thẳng. Đụng artifact đã `Approved`, scope mới, hoặc đổi hướng thì đủ gate. Không chắc thì coi là light: có kế hoạch ngắn, không bỏ gate của việc đụng artifact đã duyệt.
- Provider là `outline` thì body tài liệu sống ở Outline, không nhân bản SRS vào `docs/` rồi sửa hai nơi. Provider task là `none` thì việc đội là hàng trong SQLite, không tạo `memory/tasks/`. Provider `local` trên code nghĩa là git trên đĩa, không gọi GitLab hộ.
- Init và đổi profile, cài hook/agent/skill là việc của CLI (`minipower init` / `minipower install`). Không phỏng vấn thay script, không ghi `profile.json` bằng tay, không tự sửa `.claude/settings.json` / `.cursor/hooks.json` tay — lệch thì chạy lại `minipower install`, không vá.

## 4. Nguyên tắc

1. **Người quyết, AI chuẩn bị.** Phỏng vấn, soạn, phản biện, nêu trade-off. Người chốt từng chặng. Thiếu dữ kiện thì `TBD`, không bịa số liệu, không bịa hành vi hệ thống.
2. **Truy vết được.** UC → FR → AC → TC nối bằng ID, đọc qua MCP `docgraph` (không chép tay ma trận trace). Cross-ref bằng ID, không copy nội dung FR sang module khác.
3. **Giữ cách làm, không giữ dữ liệu.** Quy trình nằm ở skill đã cài. Nghiệp vụ nằm ở `docs/` hoặc công cụ docs (`outline` khi provider là outline). Việc nằm ở provider task hoặc SQLite. Code nằm ở git. `memory/` không trở thành kho SRS.
4. **Một owner một artifact.** Một feature một owner. Một boundary một producer. Consumer bắt đầu khi đủ input tối thiểu của **đúng module/feature đó**.
5. **Chi phí tương xứng.** Chuẩn áp dụng như nhau cho mọi module, chỉ khác mức độ sẵn sàng của từng module tại thời điểm đó. Khoản bỏ qua ghi `doc-debt.md` ngay trong phiên.
6. **Tài liệu nghiệp vụ viết cho người dùng Platform, là SSOT nghiệp vụ.** Gạch đầu dòng ngắn, mục độc lập, mỗi chức năng kèm use case; không chi tiết kỹ thuật, không thuật ngữ đặc thù. AI tuân tài liệu này khi code và viết docs; lệch với code là câu hỏi, không tự sửa. Chi tiết: `docs/_governance/docs-convention.md`.
7. **Tài liệu — thảo luận trước, ghi sau.** Trong lúc đang trao đổi, agent phân tích và thảo luận trong chat (phương án, trade-off, nháp nội dung) cho đến khi người **xác nhận chốt**; sau đó mới cập nhật `docs/` hoặc artifact. Không ghi vào file nội dung còn đang mở hoặc chưa được người duyệt.
8. **Code — chưa chốt thì không sửa.** Khi người chỉ ra điểm chưa rõ và đặt câu hỏi, agent trả lời và thảo luận trong chat; **không** sửa `frameworks/`, `modules/`, `Sample/`, `UnitTest/`, `autotest/` hay artifact code khác cho đến khi người xác nhận hướng xử lý. Micro đã thống nhất (typo, format) vẫn theo mục 3 khi không nằm trong luồng làm rõ đang mở.
9. **Doc-first — tài liệu là SSOT, code viết theo tài liệu.** Quy trình bắt buộc: **(1)** viết/cập nhật `docs/` (BR → UC → FR → AC, SAD, API spec) trước; **(2)** người duyệt tài liệu; **(3)** code hiện thực theo đúng tài liệu đã duyệt. Code lệch tài liệu → sửa code, **không** sửa tài liệu để khớp code. Code có trước tài liệu (legacy, as-built) → khai quật thành tài liệu, người duyệt, rồi sửa code nếu tài liệu quyết định khác. Khi rà soát code: đối chiếu từng FR/BR, code thiếu hoặc sai so với docs → ghi finding, sửa code; code có thêm hành vi ngoài docs → đặt câu hỏi (bổ sung docs hay bỏ code). **Không bao giờ** lấy hành vi code hiện tại làm căn cứ để viết tài liệu mà không qua bước xác nhận của người.

Khái niệm chế độ dự án (`mvp`/`standard`/`maintain`) đã bỏ — xem §0.

## 5. Quy ước

**ID.** `{MOD}-{UC|FR|BR|AC|NFR|TC}-NNN` với `MOD` viết hoa, 3–6 ký tự, lấy từ `_shared/brd.md`. Quyết định: `DEC-{DIS|REQ|ARC|PLN|DLV|CHG}-NNN` hoặc prefix vai `DEC-BE-` / `DEC-QA-` / `DEC-OPS-` khi pack code dùng. Kiến trúc: một file một quyết định trong `docs/_shared/adr/`. CR: dưới `docs/_shared/changes/`.

**DEC** trong `memory/decision-log.md`: Status `proposed` | `accepted` | `superseded-by`, Context / Options / Decision / Why, Trace tới artifact và ID, Confidence. `proposed` là nháp chờ người. `accepted` mới là quyết định đã ghi.

**Version DOC.** Trước duyệt: Version `—`, Status `Draft` hoặc `Review`. Sau duyệt: Status `Approved`, ghi `approved_by`/`approved_at` (frontmatter) và dòng Change Log. Không tăng version cho mỗi lần sửa nháp. ADR dùng `Draft` → `Accepted` → `Superseded`.

**Handoff theo module/feature**, không theo cả dự án. Input tối thiểu:

| Mốc | Đủ để đi tiếp khi feature có |
|-----|-----------------------------|
| H1 Discovery → Requirements | `brd.md` đã review; module có trong bảng |
| H2 Requirements → Architecture | `fr.md` + `nfr.md` draft của feature |
| H3 Requirements → Planning | `fr.md` Must-have của feature |
| H4 Architecture → Code | `sad.md` (feature hoặc `_shared/sad/`) + `_shared/db/` + slice `_shared/api/` |
| H5 → QA | `ac.md` + `tc.md` |
| H6 → Ops | Artifact build + `_shared/deploy/` |

Phần thiếu ghi `TBD`. Không trả cả lô vì một feature chưa xong.

**Song song.** Sau `brd.md`, nhiều phase có thể tiến theo từng feature độc lập. SA không chờ SRS đủ mới được ghi `TBD` trên kiến trúc. Review theo chiều hoặc theo module; agent chính gộp finding theo `{file}#{section/ID}`, không tự sửa artifact của owner khác.

**Quy ước kỹ thuật.** Trước khi soạn hoặc sửa artifact kỹ thuật, đối chiếu bảng dưới — đọc dòng *Bảo mật* trước. Phần cứng do analyzer / lint / `ArchitectureTests` / `role-write-guard` gác; phần còn lại là lời, lệch có chủ đích ghi ADR hoặc DEC. Cột *Riêng dự án* chỉ điền khi dự án có file đó.

| Việc | Chung (skill đã cài) | Riêng dự án |
|------|----------------------|-------------|
| Bảo mật — mọi slice | Mục 7 file này; review bảo mật thiết kế trong `minipower-architecture-review` | — |
| Code backend `.cs` | `minipower-backend-convention-dotnet` + `minipower-backend-architecture-dotnet` | — Code .NET đang ở `frameworks/`, `modules/`, `Sample/`. Hồ sơ không chọn bề mặt `backend`. |
| Code frontend `.ts` / `.tsx` | `minipower-frontend-convention-react` + `minipower-frontend-architecture-react` | — Kit React ở `frameworks/frontend/`. Hồ sơ không chọn bề mặt `frontend`. |
| Tài liệu nghiệp vụ `br/uc/fr/ac.md`, README module | Khung `_template/feature/` của skill `minipower-analyze-srs` | `docs/_governance/docs-convention.md` — gạch đầu dòng, mục độc lập, có use case, cho người dùng Platform đọc, không kỹ thuật; là SSOT nghiệp vụ |
| ERD, `_shared/db/` | Khung template; chiều ERD của `minipower-architecture-review` | — |
| API, `_shared/api/` | Khung template; chiều API của `minipower-architecture-review` | — |
| UI / prototype | `[code] message`, số căn phải — trong skill frontend | — |
| Autotest | — | `autotest/README.md` |
| Phân rã việc, work package | `minipower-plan-project` › `_shared/wbs/`; ánh xạ công cụ trong lá kênh `tasks` | — tasks `none`: việc đội trong SQLite |

**Ngôn ngữ.** Tiếng Việt trong tài liệu và hội thoại. ID, tên field, tên skill giữ nguyên tiếng Anh như trong file.

**Skill.** Tên `minipower-{module}-{capability}`. Gọi đúng lá đã cài. Không đọc mọi SKILL.md trong một phiên.

**Từ vựng.** Thuật ngữ nghiệp vụ thống nhất theo `docs/_governance/business-glossary.md`. Từ chưa có trong glossary thì ghi vào glossary khi người OK, không đặt tên mới trong từng file.

**Trạng thái DOC.** `Draft` đang soạn, `Review` sẵn sàng người duyệt, `Approved` đã duyệt (ghi `approved_by`/`approved_at`). ADR dùng `Accepted` khi đã chốt, `Superseded` khi có bản kế nhiệm.

## 6. Cổng quyết định

Ba cổng đều **mềm**: verdict là phán đoán của người, không có hook nào khoá vì verdict. Máy chỉ kiểm được điều kiện cứng (profile, tiền đề file, link, write theo vai).

| Cổng | Việc của AI | Verdict của người |
|------|-------------|-------------------|
| Premise | Skill deliberation: việc này có đáng làm không, trade-off, phương án | PROCEED / RESHAPE / STOP |
| Execution | Readiness: liệt kê mọi thiếu sót của slice một lượt | Làm / hoãn có ghi nợ / dừng |
| QC | Review trong pack nghề, finding theo ID | PASS / BLOCK duyệt — người ký, không phải máy |

Điểm nên chốt (advisory, không phải khoá máy): `brd.md` mở BR theo module; `br.md` mở prototype; `fr.md` mở kiến trúc; `sad.md` mở việc triển khai; `project-plan.md` mở test và code; `tc.md` mở code. Chốt một feature không chốt hộ feature khác.

Tại mỗi điểm chốt: AI soạn DEC nháp (đã làm, cần quyết, rủi ro, TBD) trong `decision-log.md`, người duyệt / sửa / trả lại. Chưa duyệt thì hỏi: chốt bây giờ hay đi tiếp và ghi nợ. Không tự dừng việc người đã giao. Không có DEC nghĩa là thiếu dấu vết, không nghĩa là cấm đi tiếp.

Mở cổng theo việc, không mở cả ba cho mọi prompt:

| Việc | Cổng |
|------|------|
| Scope mới, đổi hướng, "có nên làm" | Premise trước. Chưa PROCEED thì chưa viết FR. |
| Sắp viết code, test, deploy, hoặc artifact cuối | Execution. Liệt kê thiếu một lượt. |
| Sắp duyệt (Approved) hoặc bàn giao | QC. PASS là người ký. |
| Typo, format, sửa đúng section đã chốt | Không mở cổng. Vẫn không vá artifact đã `Approved`. |

## 7. Bảo mật

- Không ghi token, mật khẩu, connection string, khoá API, nội dung `.env` vào `docs/`, `memory/`, `AGENTS.md`, `brainstorm/`, hay hội thoại. Thấy secret trong repo thì nói vị trí file, không dán giá trị.
- Không commit `memory/profile.user.json`, `memory/memory.md`, `memory/docgraph.db`, file SQLite trong `.minipower/`. Những file này là dữ liệu máy.
- Không lấy danh bạ, nội dung chat, hay ticket từ MCP để nhét vào tài liệu khi người chưa chỉ đúng bản ghi.
- Ghi ra ngoài máy (Outline, Lark, GitLab, git push) là L3: kế hoạch nêu đích, người OK rồi mới gọi.
- Log và ví dụ trong DOC dùng dữ liệu giả. Không dùng dữ liệu khách thật để minh hoạ.
- Không đưa nội dung `profile.user.json` (tên, máy) vào file commit được. Persona trên git chỉ trỏ về file local.

## 8. Definition of Done

Một slice xong khi tất cả dòng dưới đúng:

- Đúng module, đúng feature, đúng file hoặc ID đã thống nhất trong phiên.
- ID mới theo quy ước mục 5; ID cũ không đổi nghĩa. Cross-ref bằng ID.
- Chỗ chưa biết ghi `TBD` và, nếu cần người trả lời, một dòng trong `open-questions.md`.
- Nội dung chốt nằm trong `docs/` (hoặc đích provider docs). Nháp còn trong `brainstorm/` hoặc `workflows/` thì chưa xong.
- Không sửa file ngoài slice, không vá artifact đã `Approved`, không sửa artifact owner khác.
- Nếu có điểm cần chốt: DEC nháp đã trình, người đã chọn duyệt hoặc ghi nợ.
- Việc nhiều bước hoặc có L3/Git: người đã OK kế hoạch trước khi ghi.
- Bỏ qua một phần việc trong lõi của slice: đã có dòng `doc-debt.md` trong cùng phiên.
- FR mới trong slice có AC tương ứng, hoặc AC được ghi nợ rõ ID. Không tuyên bố trace khép khi chưa có AC.
- Header DOC vẫn đúng versioning: nháp giữ Version `—`.

Chưa xong nếu còn giả định chưa nói, còn secret trong diff, hoặc còn phạm vi module không có trong `_shared/brd.md`.

Một phiên làm việc xong khi:

- Đã nói skill sẽ chạy, hoặc đã hỏi vì hai skill ngang nhau.
- Slice có kết quả nằm đúng file, hoặc đã dừng với danh sách thiếu sót đầy đủ.
- Nợ phát sinh trong phiên có chỗ ghi (`open-questions.md` hoặc `doc-debt.md`).
- Không còn thay đổi ngoài slice, không còn lệnh L3 hoặc Git chưa được OK.
