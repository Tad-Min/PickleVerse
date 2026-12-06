# Review Reports 1–7 (Word_V3, v3.0) theo checklist SEP490 · SET490 – 05/12/2026

**Bản được review:** 7 file trong `Doc/Project_report/Word_V3/`. Đây là bản chính theo quyết định ngày 05/12/2026.

**Tài liệu đối chiếu:**
- Hai workbook `Report_v2/SEP490_Report5_Test_Cases.xlsx` (Cover 2.3) và `SEP490_Report5_Unit_Test.xlsx` (Cover 2.1). R5 v3.0 ghi "the workbooks are unchanged".
- Template SEP490 v2 (`NewReportTemplete/…_v2.docx`).
- Phiếu đăng ký `Doc/Proposal/PickleVerse_Capstone_Proposal.md`, BM04 V1.0 và Student Guide.
- Repo và GitHub, vì checklist yêu cầu mở link, đối chiếu mã nguồn và tag. Những ô ghi **(repo)** là dữ kiện kiểm trên `origin/main @ 03ac51e`, trên GitHub Releases/Actions hoặc bằng request HTTP ngày 05/12/2026, không lấy từ báo cáo.

**Cách chấm:** Đạt = 1 điểm, Cần sửa = 0,5, Không đạt = 0. Không có mục nào phải ghi "Không đủ thông tin".

**Quét tự động:** không có run chữ màu xanh 0000FF của hướng dẫn template và không có chuỗi `<<`/`Sample` trong 7 file. Số hình và số bảng liên tục ở cả 7 báo cáo.

---

## Report 1 – Project Introduction

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | Tên đề tài đúng phiếu; link mở được | Cần sửa | Tên đề tài trùng phiếu đăng ký §3.1. Bốn link đều trả HTTP 200 **(repo)**. Tuy vậy Table 1 ghi "Pickleverse.zip of the GitHub pre-release PickleverseV0.8 (…/releases/tag/Window)", trong khi tag Window hiện trỏ 03ac51e, release tên **PickleVerseV0.8.1** và không còn là pre-release **(repo)** | Mô tả lại release và commit đúng như trên GitHub. |
| 2 | §2: mỗi thành viên một mảng chính | Đạt | "Each member has one main area" (Table 2) | |
| 3 | §3: 2–4 PB, có nguyên nhân/hậu quả/minh chứng, chưa nêu giải pháp | Đạt | Table 4 có 3 PB, đủ các cột Cause/Impact/Evidence; "how PickleVerse answers these needs is described in §4" | |
| 4 | Context diagram: một hộp đen; mũi tên ghi dữ liệu | Đạt | Hình 1: process 0 nằm giữa; mọi mũi tên ghi tên dữ liệu, ví dụ "verification and password-reset codes" | |
| 5 | §4: mỗi PB có giải pháp và giá trị kỳ vọng | Đạt | Table 5 có đủ 3 dòng PB-01…PB-03, mỗi dòng có cột "Expected value" | |
| 6 | §5: MVP, 2–4 WF, loại trừ cụ thể có lý do, ngưỡng ở R3 §7 | Cần sửa | Có MVP, WF-01…04 và lý do cho từng LI; §5.2 dẫn "Report 3 §7". Riêng LI-12 vẫn viết "The Android build has no video picker", trong khi commit 4dab135 (có trong V0.8.1) đã thêm VideoPicker cho Android **(repo)** | Cập nhật LI-12 theo release V0.8.1. |
| 7 | §6: 3–5 OBJ gắn PB, có chỉ số, mục tiêu, cách đo kiểm chứng được trong kỳ | Cần sửa | Có 5 OBJ đủ các cột. Nhưng OBJ-03 cần đo "≥ 30 FPS on the reference Android phone", trong khi R2 Table 6 ghi "no Android test phone yet" | Đổi điều kiện đo OBJ-03 thành điều kiện làm được trong kỳ, hoặc ghi rõ kế hoạch có điện thoại tham chiếu. |
| 8 | §7: Deliverable · Format · Location · Due, chỉ thứ bàn giao thật | Cần sửa | Dòng Test suite đặt workbook ở "src/Testing", nhưng hai workbook nằm ở `Doc/Project_report/Report_v2` **(repo)**. Báo cáo ghi "No Android APK is delivered with the release candidate", trong khi release Android có PickleVerse.apk 227,7 MB **(repo)** | Sửa vị trí workbook và trạng thái release Windows/Android. |
| 9 | §8: 4–6 gói theo phần sản phẩm, mỗi gói một người phụ trách | Cần sửa | Có 6 WP, mỗi WP một lead. Riêng mục WBS 10.2 bị tính hai lần: "WP3 … (WBS 6, 8, 10.2)" và "WP4 … (WBS 7, 10, 15)" | Bỏ 10.2 khỏi một gói. |
| 10 | §10: mọi khác biệt có lý do và ngày GVHD đồng ý | Cần sửa | Dòng "Beta test" để trống ngày đồng ý. Dòng "Membership statistics" ghi đồng ý 13/11/2026, trong khi tính năng có "since 03/12/2026". Record of Changes v3.0 lại ghi "a supervisor agreement date in every row of Table 12" | Điền ngày đồng ý thật cho dòng Beta test và kiểm lại ngày của dòng Membership statistics. |
| 11 | Đã xóa hướng dẫn xanh và <<Sample>> | Đạt | Quét không thấy run màu 0000FF hay chuỗi "<<" | |
| 12 | Record of Changes ghi lần nộp này | Đạt | Có dòng "05/12/2026 … v3.0" | |
| 13 | Mã định danh khớp các report khác | Đạt | BR-23, BR-24, BR-31, NFR-01…08, TC-N01, TC-F14-02 và AI-02 đều có trong R3/R5 | |
| 14 | Hình/bảng có số, chú thích; ký pháp đúng; nguồn trong repo | Cần sửa | Hình 1 ghi "Source: r1_context.svg", nhưng file này không có trên `origin/main` **(repo)**. §9 viết "diagrams written in PlantUML", trong khi Hình 1 vẽ bằng SVG và phần lớn sơ đồ R4 sinh bằng Python | Đưa r1_context.svg vào repo và sửa câu §9 về công cụ vẽ. |
| 15 | Khai báo AI theo R2 §8 | Đạt | v3.0 ghi "with Anthropic Claude Code (Report 2 §8)"; R2 Table 8 có dòng v3.0 | |

**Kết quả: 8 Đạt, 7 Cần sửa, 0 Không đạt → 76,7 %.**

## Report 2 – Project Management Plan

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: dẫn OBJ của R1; QO có ngưỡng và nguồn số liệu | Đạt | "OBJ-01 to OBJ-05 are defined in Report 1 §6"; Table 1 có QO-01…08 với cột Threshold và Data source | |
| 2 | §2: task từ WP, có phương pháp ước lượng, so với năng lực | Đạt | "by analogy"; tổng "333 person-days … capacity … 280" (đã cộng lại khớp) | |
| 3 | §3: iteration có ngày, mục tiêu demo; Gantt có mốc report | Cần sửa | Có ngày và demo goal cho từng iteration. Gantt vẫn có "red line marks the status date of the schedule (25/11/2026)". It-6 còn ghi "committee review of the reports (v2.2)" | Cập nhật ngày trạng thái của Gantt và tiến độ It-6 theo v3.0. |
| 4 | §4: mỗi dòng một người làm chính; review khác người làm | Đạt | "every row has exactly one D, and the reviewer is never the doer"; đã kiểm đủ 23 dòng | |
| 5 | §5: chỉ công cụ dùng thật; AI có tên và mục đích | Cần sửa | Dòng Testing còn câu thừa "formerly planned for the load test (NFR-03)". Dòng Diagramming chưa có công cụ vẽ SVG của Hình 1 và vẫn xếp class diagram vào nhóm "PlantUML" | Xóa câu thừa và cập nhật dòng công cụ vẽ. |
| 6 | §6: ≤ 8 rủi ro, đủ thuộc tính, có rủi ro AI | Cần sửa | Có 8 rủi ro đủ cột; R-04 là rủi ro do AI. Nhưng R-07 ghi "the pipeline copies Database.sql … checks three older objects", trong khi f009a01 (05/12) đã thêm migration và bước áp migration khi deploy **(repo)** | Cập nhật R-07 theo pipeline có migration. |
| 7 | §7: DoD, quy tắc review, cổng CI đúng cách đang làm | Cần sửa | Báo cáo ghi "#9 … is open" và "they become CI gates of main only when the pull request is merged". Thực tế PR #9 đã merge ngày 05/12 (1be5727), nhưng workflow của main không có job EditMode **(repo)** | Mô tả lại trạng thái PR #9 và các cổng CI thật của main. |
| 8 | §8: bảng AI theo hoạt động, người kiểm và cách kiểm để lại dấu vết; có danh sách không dùng AI | Cần sửa | Có danh sách "Activities without AI". Nhưng hai dòng "Requirements writing" và "Diagrams / documents" chỉ ghi "Text read in full", không chỉ ra dấu vết | Ghi dấu vết kiểm chứng (file review, commit, PR) cho hai dòng này. |
| 9 | §9: tên nhánh, bảo vệ nhánh chính, tag mỗi lần nộp là tên thật | Không đạt | "Main is not protected by a branch rule". Tag chỉ có Window, được mô tả là "(main @ 2da584c)" trong khi thực tế trỏ 03ac51e; tag Android không được nhắc **(repo)**. Không có tag cho từng lần nộp. Câu "the folder of v2.x and v3.0 is still to be added" sai, vì Report_v2 đã có trên main từ 1be5727 **(repo)** | Bật bảo vệ nhánh main, tạo tag cho mỗi lần nộp và ghi đúng tên trong repo. |
| 10 | §10 khớp R1 §7 và Student Guide; §11 là link bản ghi do công cụ sinh | Cần sửa | Hạn nộp M01–M10 khớp Student Guide (tuần 1 = 13/09 … tuần 15 = 20/12). Nhưng M09 vẫn ghi "In progress (v2.5…)". Ở §11, sổ lỗi là workbook do nhóm tự duy trì, dừng ở "49 defects up to 25/11/2026" | Cập nhật trạng thái các mốc và trỏ §11 tới công cụ theo dõi thật (GitHub Issues/Actions) hoặc cập nhật sổ lỗi. |
| 11 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 12 | Record of Changes | Đạt | Có dòng v3.0 ngày 05/12/2026 | |
| 13 | Mã định danh khớp | Đạt | FE-10 Membership và WBS 13–15 khớp R1 §8 | |
| 14 | Hình/bảng, ký pháp, nguồn | Cần sửa | Có nguồn `…/r2_gantt.puml` trên main **(repo)**, nhưng hình vẫn vẽ đường trạng thái ngày 25/11/2026 | Vẽ lại Gantt theo ngày nộp v3.0. |
| 15 | Khai báo AI | Đạt | Table 8 có dòng v3.0 (Claude Code, Huỳnh Trung Kiên) | |

**Kết quả: 7 Đạt, 7 Cần sửa, 1 Không đạt → 70,0 %.**

## Report 3 – Software Requirement Specification

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: phạm vi dẫn R1 §5; thuật ngữ nghiệp vụ; dẫn context diagram | Đạt | "the feature groups and the four core workflows … of Report 1 §5"; Table 1 chỉ có thuật ngữ nghiệp vụ; có lại Hình 1 | |
| 2 | §2: actor là vai trò, có hệ thống ngoài và tác nhân thời gian; stakeholder ghi riêng | Cần sửa | Đủ các loại actor, có "Background workers – Time actor", stakeholder ghi riêng. Riêng dòng Administrator vẫn còn mục tiêu "label sessions", dù tính năng gán nhãn đã bị bỏ | Xóa "label sessions" khỏi mục tiêu của Administrator. |
| 3 | §3: mỗi BR một câu, có số, nguồn, loại; không có yêu cầu giao diện | Cần sửa | BR-28, BR-58 và BR-66 mỗi rule gồm nhiều câu. Một số BR chứa yêu cầu giao diện hoặc kỹ thuật: BR-17 "Shot keys: J drive…", BR-25 "the client plays the match-found intro", BR-58 "the client shows a lock", BR-62 "Clients check their session every 3 seconds" | Tách mỗi BR thành một câu và chuyển phần giao diện/kỹ thuật sang FR, UI hoặc NS. |
| 4 | §4.1: swimlane, mã BR ở điểm rẽ, nhánh ngoại lệ | Cần sửa | Hình 8 có lane cho từng actor và Web API, điểm rẽ ghi "[report accepted, BR-44]". Nhưng bước "Validate reporter and target (BR-41)" không có nhánh bị từ chối | Thêm nhánh ngoại lệ cho các bước kiểm tra BR. |
| 5 | §4.2: tên UC động-tân ngữ; đặc tả đủ cho UC lõi; exception dẫn BR; không tách CRUD | Cần sửa | Tên UC đúng dạng; UC lõi có bảng đặc tả. Nhưng exception chỉ dẫn MSG, không dẫn BR, ví dụ "E2 – Resend is requested within 60 seconds…: HTTP 429 and MSG10" không nhắc BR-03 | Ghi mã BR vào từng exception flow. |
| 6 | §4.3: FR một ý, có UC/BR; Must có G/W/T; có ma trận phân quyền | Cần sửa | Có G/W/T và Table 6. Nhưng FR-17, FR-29, FR-31 và FR-32 mỗi FR gồm nhiều ý; FR-18 và FR-20 (Must) có cột UC là "–"; phần mở đầu vẫn còn câu "Could marks the expert-review tool" | Tách FR ghép, gán UC cho FR-18 và FR-20, xóa câu về Could. |
| 7 | §4.4: trạng thái nghiệp vụ; guard là mã BR; có danh sách chuyển bị cấm | Cần sửa | Có danh sách "Forbidden transitions". Nhưng mã TR-08 dùng cho hai dòng, TR-15 cũng dùng cho hai dòng. Guard của TR-02 "A trial was played", TR-03 và TR-08 "Start failed" không có mã BR | Đặt mã TR riêng cho mỗi chuyển và ghi BR vào mọi guard. |
| 8 | §4.5–4.6: trigger của chức năng không màn hình; AI có ngưỡng và cách xử lý khi sai | Cần sửa | NS-01…22 có trigger; AI-01…03 có ngưỡng và fallback. Riêng AI-04 ghi "No accuracy threshold against expert data has been set yet" | Đặt ngưỡng đo được cho AI-04. |
| 9 | §5: mỗi UI gắn FR; screen flow khớp ma trận phân quyền | Cần sửa | UI-13 có FR là "–" (giải thích là "missing requirement"), và bảng ghi FE-01 trong khi lời văn nói FE-06. Hình 25 (screen flow admin) vẫn có ô "Coaching Review" và không có trang thống kê thành viên, trong khi Table 6 có "View membership statistics" | Thêm FR cho UI-13, thêm UI-xx cho trang thống kê và vẽ lại Hình 25. |
| 10 | §6: External Interfaces khớp context diagram | Đạt | Photon Cloud, Gmail SMTP và PayOS khớp ba mũi tên của Hình 1; các dòng thiết bị được giải thích | |
| 11 | §7: 4–8 NFR đủ chỉ số/ngưỡng/điều kiện/cách đo | Đạt | Table 18 có NFR-01…08 đủ các cột | |
| 12 | §8: ràng buộc có nguồn; không ghi lựa chọn công nghệ | Đạt | C-01…C-08 có cột Source; "technology choices … recorded as ADRs" | |
| 13 | §9: mỗi BR có mặt; Must FR có UC; ô trống giải thích | Cần sửa | Lời văn viết "every Must FR has at least one use case", nhưng FR-18 và FR-20 không có UC. BR-33 và BR-37 có UC "–" mà không có lời giải thích sau bảng, dù câu dẫn có hứa | Bổ sung UC hoặc lời giải thích cho các ô trống. |
| 14 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 15 | Record of Changes | Đạt | Có dòng v3.0 | |
| 16 | Mã định danh khớp | Cần sửa | R3 đánh số lại thành UC-01…79 và FR-01…35, nhưng workbook R5 vẫn có FR-36 (15 dòng), TC-X01-01/02 và "81" use case **(workbook)** | Đồng bộ workbook với số hiệu v3.0. |
| 17 | Hình/bảng có số và chú thích; ký pháp; nguồn trong repo | Không đạt | Hình 10, 13–16, 18 và 20 "still shows the use case numbers before the renumbering" (Hình 20 còn 2 UC expert review). Hình 25 còn "Coaching Review". Nguồn r1_context.svg không có trong repo. 31 bảng đặc tả UC không có số "Table" (52 bảng, chỉ 20 chú thích) | Vẽ lại 8 hình, đưa file SVG vào repo và đặt số, chú thích cho các bảng đặc tả. |
| 18 | Khai báo AI | Đạt | v3.0 dẫn Report 2 §8 | |

**Kết quả: 7 Đạt, 10 Cần sửa, 1 Không đạt → 66,7 %.**

## Report 4 – Software Design Document

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1.1: khối chạy riêng có trách nhiệm, công nghệ, giao thức, đồng bộ/bất đồng bộ; khớp context | Cần sửa | Table 1 có đủ trách nhiệm và công nghệ; người dùng và hệ thống ngoài "are those of the context diagram". Nhưng chỉ dòng client và AI ghi "synchronous/asynchronous"; dedicated server, background workers, admin web và các kho dữ liệu không ghi | Ghi đồng bộ/bất đồng bộ cho mọi kênh. |
| 2 | §1.2: deployment khớp triển khai thật và R6 §2 | Cần sửa | Báo cáo ghi "runs 130 and 131 … deployed main @ 19dbdb1 and ab7a797, which staging runs now", trong khi R6 §1 ghi run 142 đã deploy 2da584c. Câu "it does not change the schema" đã cũ, vì pipeline của main hiện áp migration (f009a01) **(repo)** | Cập nhật trạng thái triển khai và bước migration. |
| 3 | §1.3: 2–5 ADR đủ bối cảnh, quyết định, phương án loại và lý do, hệ quả | Cần sửa | Có 5 ADR đủ trường. Nhưng ADR-02 không nêu lý do loại phương án. ADR-04 "without migrations" đã bị thay bằng `src/Migrations` **(repo)**. Câu "All five are implemented in main @ 3a4457a" đã cũ | Thêm lý do loại cho ADR-02, chuyển ADR-04 sang Superseded và cập nhật commit. |
| 4 | §1.4–1.5: công nghệ/phiên bản khớp mã nguồn; cấu trúc sinh từ mã, có công cụ và ngày | Đạt | Unity 6000.6.4f1, Fusion 2.1.3, Behavior 1.0.16, StackExchange.Redis 3.4.5, MailKit 4.17, BCrypt 4.2, React 18, Vite 5, onnxruntime ≥ 1.32 khớp manifest, csproj, package.json và requirements **(repo)**. Cây thư mục ghi "build/tree.py on 03/12/2026" | |
| 5 | §2.1: ERD khái niệm không kiểu, khóa, bảng trung gian; bản số đọc được | Cần sửa | Hình không có kiểu dữ liệu và bản số rõ. Nhưng quan hệ ghi tên bảng nối, ví dụ "participates (GameMatchPlayers)"; Table 13 có cột "Key columns" (RoleId…) | Bỏ tên bảng nối và khóa vật lý khỏi mô hình khái niệm. |
| 6 | §2.2–2.3: bảng có PK/FK/UNIQUE và ràng buộc từ BR; giải thích khác biệt schema | Đạt | Table 15 có các cột PK, FK, UNIQUE và CHECK; có đoạn giải thích "main @ 154da85 has 57 tables" | |
| 7 | §3.1: class diagram miền lõi, tên khớp code, ghi BR | Đạt | Table 17 có cột "BR implemented"; "Names match the source code" | |
| 8 | §3.2: 3–5 sequence, message là hàm/API thật, alt cho BR và lỗi | Đạt | 5 tương tác (7 hình); "guards name the business rule they check" | |
| 9 | §3.3: bài toán, pseudocode đánh số, độ phức tạp, xử lý đầu vào xấu | Cần sửa | Có 3 thuật toán với dòng đánh số và đoạn "Complexity". Không nêu cách xử lý đầu vào xấu hay khi thất bại, ví dụ n = 0 ở DrillStars | Thêm mục xử lý đầu vào xấu cho mỗi thuật toán. |
| 10 | §3.4–3.6: endpoint có FR và quyền, link đặc tả sinh tự động; UI-xx có trạng thái; AI có guardrail | Cần sửa | Table 18 có cột FR và Access; có Guardrails và Fallback. Nhưng chỉ ghi "documentation is produced by the API itself", không có link; `https://tad-min.io.vn/swagger` trả về trang admin web **(repo)**. Hình 31 lấy ảnh cũ `Doc/Project_report/Report/screenshots/45_admin_moderation.png` | Thêm link OpenAPI mở được và chụp lại Hình 31. |
| 11 | §4: ma trận mở rộng từ R3 §9 với Class/Service, Entity | Cần sửa | Bảng bắt đầu từ FR, không có cột BR/UC. FR-32 chỉ có entity "GameMatches", dù trang thống kê thành viên đọc MembershipOrders | Thêm cột BR và UC, bổ sung entity cho FR-32. |
| 12 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 13 | Record of Changes | Đạt | Có dòng v3.0 | |
| 14 | Mã định danh khớp | Đạt | FR-33…35 và MSG01…89 khớp R3 | |
| 15 | Hình/bảng, ký pháp, nguồn | Cần sửa | v3.0 tự ghi "The figures still describe main @ 3a4457a"; Hình 8 và 17 còn ExpertReviews; Hình 31 lấy từ thư mục v1 | Vẽ lại các hình theo bản release. |
| 16 | Khai báo AI | Đạt | v3.0 dẫn Report 2 §8 | |

**Kết quả: 8 Đạt, 8 Cần sửa, 0 Không đạt → 75,0 %.**

## Report 5 – Test Documentation

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: môi trường, công cụ, level, lệnh chạy toàn bộ, dữ liệu test, không dữ liệu thật, phạm vi không test | Cần sửa | Có đủ các mục khác. Riêng mục lệnh ghi "Command to run all tests ‖ There is no single command yet" | Viết một lệnh hoặc script chạy toàn bộ test. |
| 2 | §2: mỗi TC có ID, Covers, loại, level, kỹ thuật, owner; ID khớp workbook | Cần sửa | Table 2 có TC ID, Level, Technique, Covers và Auto/Manual nhưng **không có cột Owner và Type** (workbook có). ID khớp 227 dòng workbook | Thêm cột Owner và Type vào Table 2. |
| 3 | §2: có TC cho workflow, mọi BR, mọi chuyển trạng thái kể cả bị cấm | Cần sửa | Báo cáo ghi "66 of 66 business rules, 17 of 17 transitions". Sheet Commitment chỉ có TR-01…17, không có dòng nào cho 12 chuyển bị cấm của R3 §4.4 | Thêm TC cho từng chuyển bị cấm. |
| 4 | §2: kỹ thuật thiết kế đúng loại; test do AI sinh đã rà soát | Cần sửa | Kỹ thuật được ghi cho từng TC. R5 không nói TC nào do AI sinh và ai đã rà soát | Ghi TC do AI sinh và người rà soát. |
| 5 | §2: sheet Commitment đủ 7 test mỗi tính năng, mục thiếu có lý do | Cần sửa | Commitment ghi "Covered: No" cho F02, F04, F05, F11, F12, F13, F14 (thiếu alternative flow). Báo cáo chỉ nêu hiện trạng, không nêu lý do. 7 trên 8 dòng NFR có Passed = 0 | Thêm test còn thiếu hoặc ghi lý do cho từng mục. |
| 6 | Unit Test: mỗi hàm hiện thực BR, chuyển trạng thái, thuật toán có một sheet; đủ N/B/A; giữ vòng cũ | Cần sửa | Chỉ có 10 sheet (UT-01…10) cho 66 BR và 17 chuyển trạng thái. Sheet UT-09 để trống "Created By" và "Test file in repo" **(workbook)** | Bổ sung sheet cho các hàm BR và chuyển trạng thái còn thiếu, điền đủ UT-09. |
| 7 | Hai workbook trong repo; Cover ghi phiên bản phần mềm và ngày | Cần sửa | Cả hai có trên main, Cover có "Software version" và "Issue Date". Nhưng R5 dẫn "Test_Cases.xlsx v2.1" và "v2.2", trong khi Cover ghi 2.3. Workbook vẫn có FR-36 và TC-X01 | Đồng bộ phiên bản và số hiệu workbook với v3.0. |
| 8 | §3: bảng ngưỡng từ Test Statistics; Test Runs có ngày, phiên bản, link CI; fail có lý do; so với QO | Cần sửa | Sheet Test Runs có link CI; có kết luận so với QO-01…08. Nhưng Table 4 ghi "79" use case, còn sheet Test Statistics ghi 81 | Tính lại sheet Test Statistics theo số hiệu v3.0. |
| 9 | §3: ≥ 75 % đạt; ≥ 75 % tính năng có luồng chính đạt; ≥ 50 % tự động trong CI; số UC đạt | Không đạt | Table 4 ghi "Automated in CI ‖ 50.0% ‖ 63.0% ‖ Yes", nhưng lời văn viết "in the CI of main alone the share is 16.7%". PR #9 đã merge nhưng workflow main không có job EditMode và 7 nhóm kiểm tra **(repo)** | Đưa các job CI vào workflow của main rồi tính lại, hoặc ghi "No". |
| 10 | §4: mức nghiêm trọng định nghĩa một lần; lỗi mở có tác động và lý do chấp nhận; ≤ 1 Critical, ≤ 3 Major | Cần sửa | Đang mở 0 Critical và 2 Major. Nhưng "No decision to accept any of them for the release has been taken yet". D-22 vẫn mô tả bản Windows và Android không tải được video | Ghi lý do chấp nhận cho từng lỗi mở và cập nhật D-22. |
| 11 | §5: mọi NFR có kết quả; điều kiện khớp R3 hoặc nêu khác biệt | Cần sửa | NFR-01, NFR-04 và NFR-07 ghi "Not run…"; NFR-05 "Running – result after 15/12/2026" | Đo đủ các NFR hoặc ghi Không đạt kèm lý do. |
| 12 | §6: kết quả demo chính và ngoại lệ trên staging, người tham gia, so với OBJ | Cần sửa | DS-01b và DS-03a ở trạng thái "Pending"; "the supervisor has not yet witnessed a run"; không có trích dẫn phản hồi | Chạy hai kịch bản còn lại cùng GVHD và ghi phản hồi. |
| 13 | §7: ma trận có TC và kết quả; bao phủ theo số điều kiện | Không đạt | Báo cáo ghi "coverage through the requirement, not by condition" | Tính bao phủ theo số điều kiện được kiểm. |
| 14 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 15 | Record of Changes | Đạt | Có dòng v3.0 | |
| 16 | Mã định danh khớp | Cần sửa | Workbook còn FR-36 và TC-X01. §2 vẫn ghi "13 cases of extension features (… expert review)" | Đồng bộ mã và bỏ phần expert review. |
| 17 | Hình/bảng | Đạt | 11 bảng có số và chú thích | |
| 18 | Khai báo AI | Đạt | v3.0 dẫn Report 2 §8 | |

**Kết quả: 4 Đạt, 12 Cần sửa, 2 Không đạt → 55,6 %.**

## Report 6 – Software User Guides

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: mọi artefact có phiên bản/tag và link mở được; tag trùng bản bảo vệ | Không đạt | Dòng "Reports 1–7 and test workbooks" để trống cột Location. Ba bản build ghi "Team PC … not in the repository". Dòng Android ghi "None usable", trong khi release Android có APK **(repo)**. Tag Window được mô tả là 2da584c nhưng thực tế trỏ 03ac51e. Chưa có tag v1.0 | Điền link cho mọi artefact và mô tả đúng tag/release. |
| 2 | §2: yêu cầu hệ thống, bước đánh số kèm lệnh chạy được | Cần sửa | Có bước đánh số kèm lệnh. Nhưng bước A.1 "Copy the Windows release folder (PickleVerse_Windows)" không nhắc tải Pickleverse.zip từ release ở §1 | Sửa bước A.1 theo gói release. |
| 3 | §2: biến môi trường có giải thích, không lộ bí mật; tài khoản demo theo actor; seed; script reset | Cần sửa | Table 3 không ghi giá trị; Table 4 có tài khoản theo actor. Phần reset chỉ mô tả thao tác tay, không nêu script, dù repo có `scripts/reset-development-database.sh` **(repo)** | Dẫn script reset. |
| 4 | §2: cách kiểm cài đặt thành công; đã thử máy sạch, có ngày | Không đạt | Có đoạn "Check that the installation succeeded". Nhưng "they have not yet been tried by a person outside the team on a clean machine" | Cài thử trên máy sạch và ghi ngày. |
| 5 | §2 khớp deployment R4 §1.2 | Đạt | Cùng các bước plan/check/build/publish/deploy, cùng site pgAdmin và các cổng | |
| 6 | §3: mỗi WF có ai, khi nào, bước, kết quả, lỗi thường gặp | Đạt | Mỗi mục 3.1–3.4 có "Who and when", các Step, "Expected result" và "Common errors" | |
| 7 | §3: ngôn ngữ người dùng; ảnh dùng dữ liệu demo | Đạt | Nhãn tiếng Việt kèm nghĩa; Hình 46 ghi "the figures are sample data" | |
| 8 | §4: giám sát, sao lưu và khôi phục, cập nhật phiên bản | Cần sửa | Có đủ các mục. Nhưng câu "Schema changes are never applied by the deployment" đã cũ so với f009a01 **(repo)** | Cập nhật quy trình cập nhật schema. |
| 9 | §5: lỗi lấy từ lỗi thật khi cài đặt và demo | Cần sửa | Table 7 không ghi lỗi nào nhóm đã gặp, khi nào. Dòng video Android đã cũ | Gắn mỗi lỗi với sự cố hoặc defect thật. |
| 10 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 11 | Record of Changes | Đạt | Có dòng v3.0 | |
| 12 | Mã định danh khớp | Đạt | FR-29, R-02, D-33… khớp | |
| 13 | Hình/bảng, ký pháp, nguồn | Cần sửa | Dòng "Diagram sources" chỉ trỏ `Doc/Project_report/Report/diagrams (v1.x sources)`, dù các hình lấy nguồn từ Report_v2; r1_context.svg không có trong repo | Sửa vị trí nguồn hình. |
| 14 | Khai báo AI | Đạt | v3.0 dẫn Report 2 §8 | |

**Kết quả: 7 Đạt, 5 Cần sửa, 2 Không đạt → 67,9 %.**

## Report 7 – Final Report và Software Product

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | Abstract: vấn đề → giải pháp → kết quả có số → nghiên cứu; không viết tắt chưa định nghĩa | Cần sửa | Abstract vẫn nêu vấn đề đã bị bỏ: "or a court when they want to practise". Nó coi "AI accuracy" là mục tiêu chưa đo, dù OBJ-02 đã bỏ phần độ chính xác. Dùng "API", "p95", "OBJ-01" mà chưa định nghĩa | Viết lại Abstract theo v3.0 và bỏ viết tắt. |
| 2 | Thứ tự chương I–VII | Đạt | I, II, III, IV, V, VI, VII, VIII đúng thứ tự | |
| 3 | Mọi mục theo sản phẩm cuối; xóa tính năng đã bỏ | Cần sửa | Vẫn ghi "pre-release PickleverseV0.8 (main @ 2da584c)". Các hình use case và screen flow admin còn expert review hoặc "Coaching Review" | Cập nhật theo V0.8.1 và vẽ lại hình. |
| 4 | Bỏ RoC; số hình/bảng xuyên suốt; tham chiếu chéo đúng | Cần sửa | RoC đã bỏ; 109 hình và 85 bảng đánh số liên tục. Nhưng còn 78 chỗ ghi "Report N §x" chưa đổi sang số chương | Đổi tham chiếu sang số chương. |
| 5 | Chương IV trả lời câu hỏi nghiên cứu | Đạt | "Not applicable – the project has no research component" | |
| 6 | VIII.1: mỗi OBJ có kết quả, đánh giá, link minh chứng | Cần sửa | Có đủ 5 OBJ và đánh giá. Minh chứng chỉ là mã EV, không có link; OBJ-05 dẫn "Test Cases workbook v2.1" trong khi Cover ghi 2.3 | Thêm link minh chứng và sửa phiên bản. |
| 7 | VIII.2: 2–3 giới hạn, nối kết quả, có bước tiếp | Cần sửa | Table 83 có 4 giới hạn. Dòng 4 "pull request #9, which is not merged" và dòng 2 "No Android build can be released" đã cũ **(repo)** | Rút còn 2–3 giới hạn và cập nhật. |
| 8 | VIII.3: AI theo phần việc, người kiểm, điểm khác chính sách | Đạt | Table 84 có cột "Verified by"; "The declaration is the same as the policy" | |
| 9 | VIII.4: đóng góp sinh từ repo và issue, có công cụ và ngày | Cần sửa | Table 85 ghi Thuận 20 commit, nhưng lời văn ngay dưới viết "the repository holds 6 commits of his account (anhbathung)". Ngày lấy số liệu lẫn lộn (03/12 và 05/12) | Sinh lại bảng và thống nhất một ngày lấy số liệu. |
| 10 | References: chỉ tài liệu đã trích, một kiểu | Cần sửa | [15] Photon Fusion 2 Documentation không được trích ở đâu trong thân bài | Bỏ [15] hoặc trích nó. |
| 11 | Software Product: tag trùng bản bảo vệ; dữ liệu demo đúng chương VII | Cần sửa | "Release 1.0 will be tagged v1.0 on the commit used at the defence": chưa có tag v1.0; tag Window thực tế trỏ 03ac51e **(repo)** | Tạo tag v1.0 cho bản bảo vệ và ghi vào VII.1. |
| 12 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 13 | Hình/bảng, ký pháp, nguồn | Cần sửa | Các hình use case chưa đánh số lại; screen flow admin cũ; thiếu r1_context.svg | Vẽ lại và đưa nguồn vào repo. |
| 14 | Khai báo AI | Đạt | VIII.3 có dòng v3.0 của Huỳnh Trung Kiên | |
| 15 | Mỗi mã giữ một nghĩa, không trùng | Cần sửa | Mã TR-08 và TR-15 mỗi mã dùng cho hai chuyển trạng thái; workbook còn mã cũ | Đánh số lại TR và đồng bộ workbook. |
| 16 | Bảng thuật ngữ hợp nhất khớp chương III §1 | Cần sửa | "Definition and Acronyms" chỉ có từ viết tắt, thiếu các thuật ngữ nghiệp vụ của III §1 (Dink, Drill, Rally, Side-out…) | Gộp bảng thuật ngữ nghiệp vụ vào. |
| 17 | Phạm vi/WF chương I khớp UC/FR, hướng dẫn VII và demo | Đạt | WF-01…04 khớp từ I §5 đến III §4, VII §3 và DS-01a…04b | |
| 18 | Deliverables I.7 = II.10 = VII.1 | Cần sửa | Vị trí Reports: I.7 ghi "FPT University LMS; GitHub", còn VII.1 để trống. Slides: I.7 ghi "FPT University LMS", còn VII.1 là link Canva "/edit". Workbook ghi ở "src/Testing" | Thống nhất vị trí ở ba chương. |
| 19 | Mọi OBJ có trong VIII.1; VIII.1 khớp VI và Abstract | Cần sửa | Abstract viết "OBJ-01 to OBJ-03 remain open", trong khi VIII.1 ghi OBJ-02 Partly, OBJ-04 Partly và OBJ-05 Not met | Đồng bộ Abstract với VIII.1. |
| 20 | Ngưỡng NFR III khớp kết quả VI | Đạt | Ngưỡng được chép nguyên; khác biệt điều kiện ghi ở cột "Actual condition" | |
| 21 | External Interfaces ↔ context ↔ component | Đạt | Cả ba đều có Photon Cloud, Gmail SMTP và PayOS | |
| 22 | State machine ↔ status ERD ↔ phương thức class ↔ test | Cần sửa | Trạng thái khớp GameMatches.Status và ReportPlayerInMatch.Status. Nhưng vòng đời báo cáo (SM-11) không có class/phương thức nào trong class diagram của chương V | Thêm class diagram cho phần moderation. |
| 23 | Screen flow/UI ↔ UI Design ↔ ảnh VII | Cần sửa | Screen flow admin còn "Coaching Review"; trang thống kê thành viên có ảnh (Hình 46 của R6) nhưng không có mã UI và không có trong screen flow | Thêm UI-xx và vẽ lại screen flow. |
| 24 | Mỗi nhánh alt của sequence có TC | Cần sửa | Không tìm thấy TC nào trong register cho alt "refused admission" (dedicated part 1) và cho đơn PayOS "cancelled or expired" **(workbook)** | Thêm TC cho các nhánh alt này. |
| 25 | Deployment V ↔ cài đặt VII; tech stack ↔ công cụ II ↔ code | Cần sửa | Tech stack khớp code. Nhưng V §1.2 và VII §2.2 C ghi "staging runs ab7a797", còn VII §1 ghi run 142 đã deploy 2da584c | Thống nhất trạng thái triển khai. |
| 26 | Kết luận chương IV ↔ ADR ↔ TC | Đạt | Không có phần nghiên cứu nên không áp dụng | |
| 27 | AI VIII.3 ↔ II.8 ↔ rủi ro AI II.6 | Đạt | Cùng công cụ; R-04 là rủi ro do AI | |
| 28 | Truy vết BR→UC→FR→UI→Class→Entity→TC; ô trống giải thích | Cần sửa | Chuỗi truy vết bị tách thành ba bảng; BR-33 và BR-37 có ô UC trống không giải thích; bao phủ tính theo FR | Gộp chuỗi truy vết và giải thích các ô trống. |

**Kết quả: 10 Đạt, 18 Cần sửa, 0 Không đạt → 67,9 %.**

---

## Danh sách vấn đề theo mức ảnh hưởng

### Nghiêm trọng
1. **R5 §3, Table 4 (và R7 VIII.2):** ngưỡng tự động hoá ≥ 50 % được ghi "Met: Yes" với 63,0 %, trong khi chính báo cáo viết main chỉ đạt 16,7 %. PR #9 đã merge (1be5727), nhưng workflow của main không có job EditMode và 7 nhóm kiểm tra. Đây là một điều kiện đủ điều kiện bảo vệ.
2. **Mô tả release sai ở R1, R2, R5, R6, R7:** cả bộ ghi "GitHub pre-release PickleverseV0.8 (tag Window, main @ 2da584c)". Thực tế tag Window và Android trỏ **03ac51e**, release tên **PickleVerseV0.8.1**, không còn là pre-release, và có cả APK Android. Hệ quả: mục Deliverables, Software Product và câu "No Android APK" đều sai.
3. **Hình không khớp nội dung sau khi đánh số lại:** R3 Hình 10, 13–16, 18, 20 và các bản chép trong R7 mang số UC cũ và còn 2 UC expert review. Screen flow admin (R3 Hình 25) còn "Coaching Review".
4. **Workbook R5 lệch báo cáo v3.0:** FR-36 xuất hiện ở 15 dòng, còn TC-X01-01/02, sheet Test Statistics ghi 81 UC. Cover ghi 2.3 trong khi R5 dẫn v2.1/v2.2.
5. **R5 §7 tính bao phủ "through the requirement, not by condition"**, trái với yêu cầu của checklist.

### Lớn
6. R6 §1: một số artefact thiếu link (dòng Reports để trống, các build "Team PC"); R6 §2: chưa cài thử trên máy sạch.
7. Trạng thái triển khai mâu thuẫn: R4 §1.2 và R6 §2.2 C ghi "staging runs ab7a797", còn R6 §1 ghi run 142 đã deploy 2da584c. Các mục "deployment không đổi schema" (R2 R-07, R4 ADR-04, R6 §2.2 C bước 6 và §4) đã cũ so với migration f009a01.
8. R2 §9: nhánh main không được bảo vệ; không có tag cho từng lần nộp; câu "folder v2.x/v3.0 still to be added" sai.
9. Video Android: LI-12, BR-53, D-22, R3 §6 và R6 §5 vẫn viết Android không chọn được video, dù commit 4dab135 (có trong V0.8.1) đã thêm tính năng này.
10. R3 §4.3 và §9: FR-18 và FR-20 (Must) không có UC, trái với câu "every Must FR has at least one use case"; ô trống của BR-33 và BR-37 không được giải thích.
11. R3 §4.4: TR-08 và TR-15 trùng mã; một số guard không có mã BR.
12. R5 §5: NFR-01, NFR-04 và NFR-07 chưa có kết quả, NFR-05 đang chạy. R5 §6: DS-01b và DS-03a còn Pending, chưa có buổi chạy cùng GVHD.
13. R5 §4: 19 lỗi đang mở nhưng chưa có lý do chấp nhận.
14. R1 §10: dòng Beta test không có ngày đồng ý; dòng Membership statistics ghi ngày đồng ý (13/11) trước khi tính năng có (03/12); dòng RoC v3.0 lại khẳng định mọi dòng đều có ngày.
15. R7 VIII.4: số commit của Thuận là 20 trong bảng nhưng 6 trong lời văn.
16. R7 Abstract: còn vấn đề đã bỏ và mục tiêu "AI accuracy"; dùng viết tắt chưa định nghĩa; tóm tắt OBJ không khớp VIII.1.
17. R7: còn 78 tham chiếu dạng "Report N §"; tài liệu [15] không được trích.
18. Nguồn của context diagram `r1_context.svg` không có trong repo (R1, R3, R7).

### Nhẹ
19. R3 §3: nhiều BR viết nhiều câu và chứa chi tiết giao diện/kỹ thuật (BR-17, BR-25, BR-28, BR-58, BR-62, BR-66).
20. R3: các FR ghép (FR-17, FR-29, FR-31, FR-32); câu "Could marks the expert-review tool" còn sót; mục tiêu "label sessions" của Administrator còn sót.
21. R3: exception flow của UC không dẫn BR; Hình 8 thiếu nhánh bị từ chối của BR-41; 31 bảng đặc tả UC chưa có số và chú thích.
22. R3: AI-04 chưa có ngưỡng; UI-13 không có FR và ghi FE-01 thay vì FE-06; trang thống kê thành viên chưa có mã UI.
23. R4: §1.1 thiếu đồng bộ/bất đồng bộ ở nhiều kênh; ADR-02 thiếu lý do loại phương án; câu "All five … main @ 3a4457a" đã cũ.
24. R4: §2.1 Table 13 có khóa vật lý và tên bảng nối; §3.3 chưa nêu xử lý đầu vào xấu; §3.4 không có link OpenAPI; §4 thiếu cột BR/UC và entity MembershipOrders cho FR-32; Hình 31 dùng ảnh cũ.
25. R2: câu thừa "formerly planned for the load test"; danh sách công cụ vẽ chưa đúng; Gantt còn ngày trạng thái 25/11; M08/M09 đã cũ; hai dòng ở §8 không có dấu vết kiểm chứng; sổ lỗi ở §11 dừng ngày 25/11.
26. R1: vị trí workbook ghi "src/Testing"; mục WBS 10.2 tính ở cả WP3 và WP4; OBJ-03 cần điện thoại tham chiếu mà nhóm chưa có; câu "written in PlantUML" ở §9.
27. R5: chưa có lệnh chạy toàn bộ test; Table 2 thiếu cột Owner và Type; workbook Unit Test chỉ có 10 sheet, UT-09 thiếu thông tin; 7 tính năng thiếu luồng thay thế mà không có lý do; chưa có TC cho các chuyển bị cấm; chưa nêu việc rà soát test do AI sinh.
28. R6: bước A.1 không nhắc Pickleverse.zip; không nêu script reset; bảng troubleshooting không gắn với sự cố thật; link Canva là link "/edit".
29. R7: VIII.2 có 4 giới hạn (checklist yêu cầu 2–3); minh chứng ở VIII.1 không có link.

---

## Đánh giá toàn diện

| Report | Đạt | Cần sửa | Không đạt | Điểm |
|---|---|---|---|---|
| R1 | 8 | 7 | 0 | 76,7 % |
| R2 | 7 | 7 | 1 | 70,0 % |
| R3 | 7 | 10 | 1 | 66,7 % |
| R4 | 8 | 8 | 0 | 75,0 % |
| R5 | 4 | 12 | 2 | 55,6 % |
| R6 | 7 | 5 | 2 | 67,9 % |
| R7 | 10 | 18 | 0 | 67,9 % |
| **Tổng (124 mục)** | **51** | **67** | **6** | **84,5 / 124 = 68,1 %** |

**Kết luận: Không đạt ở trạng thái hiện tại; đạt khoảng 68 %.**
- Không report nào sạch: R2, R3, R5 và R6 mỗi bản có ít nhất một mục Không đạt.
- Ba vấn đề kéo điểm xuống nhiều nhất:
  - Ngưỡng tự động hoá trong CI được ghi "Đạt" nhưng main không có job tương ứng.
  - Mô tả release và tag không đúng với GitHub.
  - Hình và workbook chưa theo kịp việc đánh số lại của v3.0.
- Nếu sửa 5 vấn đề nghiêm trọng và các mục "Cần sửa" về trạng thái cũ (release, triển khai, video Android, APK), phần lớn các mục Cần sửa của R1, R4, R6 và R7 sẽ chuyển thành Đạt.

---

## Cập nhật: đã sửa 5 lỗi nghiêm trọng (v3.1, 05/12/2026)

Đã sửa trực tiếp trong `Word_V3/` và workbook `Report_v2/SEP490_Report5_Test_Cases.xlsx`. Bản gốc lưu ở `D:/pkvtemp/wordv3_backup_20261205/`. Mỗi report có thêm dòng v3.1 trong Record of Changes; R7 không có bảng này nên ghi ở VIII.3.

1. **Tỉ lệ tự động hoá CI:** R5 Table 4 và QO-03, cùng bản chép trong R7, nay ghi **16,4 % – Không đạt**. Lý do: tỉ lệ được tính trên CI của main (run 147), mà merge 1be5727 đã giữ nguyên workflow của main nên các job của PR #9 không chạy. Nếu có các job đó thì tỉ lệ là 63,1 %. R2 §7, §9 và R4/R6 (số nhóm kiểm tra trên main là 15) được cập nhật theo.
2. **Release:** R1, R2, R5, R6 và R7 nay ghi đúng **PickleVerseV0.8.1**, tag Window và Android cùng trỏ main @ 03ac51e (05/12/2026), có Pickleverse.zip 252,5 MB và PickleVerse.apk 227,7 MB (APK chưa thử trên điện thoại).
   - Các câu "after the release 252124f" được đổi, vì commit này nằm trong release: bản cài mới có 57 bảng, migration 202612040001_email_otp.sql áp cho cơ sở dữ liệu cũ.
   - Cập nhật trạng thái triển khai (run 147) và bước migration khi deploy ở R4 §1.2 và R6 §2.2, §4.
   - Sửa bước cài A.1/B.1 ở R6.
3. **Hình:** vẽ lại 7 hình use case (R3 Hình 10, 13–16, 18, 20 và bản chép trong R7) theo số UC của v3.0, không còn expert review. Vẽ lại screen flow admin (`r3v2_screenflow_admin.puml`), thêm trang thống kê thành viên. Bỏ chú thích "to be regenerated". Nguồn PlantUML nằm ở `Report_v2/diagrams/src`, bản gốc lưu ở thư mục backup.
4. **Workbook Test Cases 2.4:** đổi số FR, MSG và UC theo v3.0; TC-X01-01 và TC-X01-02 ghi N/A. Use case còn 79, dòng Automated in CI là giá trị gõ tay 16,4 %, Excel đã tính lại. Theo đó tỉ lệ đạt chung là 95,1 % và Table 5 ghi Integration 99/1, System 59/9. R5 và R7 dẫn bản 2.4.
5. **R5 §7 (và R7 VI.7):** bao phủ tính theo điều kiện được kiểm.
   - BR: 29 đạt, 29 một phần, 8 chưa có test (BR-01, BR-02, BR-08, BR-09, BR-11, BR-16, BR-33, BR-54).
   - Chuyển trạng thái hợp lệ: 17/17.
   - Chuyển bị cấm: thêm 12 dòng vào bảng; 6 đạt, 3 một phần, 3 chưa có test.
   - Tiêu chí chấp nhận của FR Must: 40/47; 24/31 FR Must đạt đủ tiêu chí.
   - Cột Result ghi rõ điều kiện nào chưa được kiểm.

**Kiểm tra sau khi sửa:**
- Cả 7 file mở được bằng python-docx; R3, R5 và R7 mở được bằng Word (71, 35 và 223 trang).
- So với bản backup, chỉ các đoạn kể trên thay đổi.
- Mục lục và số trang cần cập nhật trong Word (chọn toàn bộ, F9) trước khi xuất PDF.

**Chưa sửa (không thuộc 5 lỗi nghiêm trọng):** các mục "Lớn" và "Nhẹ" ở trên, ví dụ:
- LI-12, BR-53 và D-22 vẫn ghi Android chưa có trình chọn video, trong khi 4dab135 đã thêm.
- R2 §9 chưa có bảo vệ nhánh và tag cho từng lần nộp.
- R6 chưa thử trên máy sạch.
- R7 VIII.4 lệch số commit của Thuận.
- R3 còn BR viết nhiều câu và FR gộp nhiều ý.

### v3.2 (05/12/2026, tối)
- **R4 §2 chuyển sang schema của release** (57 bảng, `src/Database.sql` @ 03ac51e). ERD vẽ lại bằng `build/diagrams_vp.py`; `schema.py` nhận biến `PKV_SCHEMA_SQL` để đọc schema của commit release.
  - Hình 7: hai đường nối từ ReportPlayerInMatch đều chạm PlayerProfiles.
  - Hình 8 và 17: bỏ ExpertReviews và CoachingDemoSessions.
  - Hình 3 và 10: bỏ PasswordResetChallenges; VerificationEmail theo khoá (UserId, Purpose); thêm Users.IsVerified.
  - Bảng 13–16 bỏ 7 dòng của các bảng đã xoá; số liệu: 31 thực thể + 14 bảng nối + 12 bảng không vẽ = 57.
  - Tóm tắt schema: 57 bảng, 393 cột, 86 khoá ngoại, 20 UNIQUE, 69 CHECK, 24 index.
  - FR-03 trong ma trận truy vết trỏ tới VerificationEmail.
  - Bản chép trong R7 sửa theo.
- **Test Cases 2.5:** mọi test case của WF-01…WF-04 có Owner và Tester (các kết quả chạy tay) là chủ workflow, theo quyết định của nhóm; kết quả CI giữ "GitHub Actions (CI)". R5 §1 và R7 VIII.4 sửa theo: Thuận 37, Huy 21, Đạt 40, Kiên 18 kết quả; 11 kết quả NFR/mở rộng do Huy; CI 92. Số commit của Thuận đã sửa thành 20.
- **Unit Test 2.2:** bìa ghi release candidate; UT-09 điền người tạo (Nguyễn Văn Thành Đạt) và file test (`Shop/LocalEconomyTests.cs`).
- File trong `D:/pkvtemp/wordv3_backup_20261205/` là **bản gốc trước khi sửa**, cố ý giữ nguyên. File đang dùng: `Report_v2/SEP490_Report5_*.xlsx` và `Word_V3/*.docx`.
