# Review lần 3 – Reports 1–7 (Word_V3, v3.3–v3.4) theo checklist SEP490 · SET490 – 06/12/2026

**Bản được review:** 7 file `Doc/Project_report/Word_V3/SEP490_Report1…7_*.docx` trên nhánh `docs/reports-v3.3` @ 195bceb (PR #13): R1 và R3 ở v3.3, R2, R4, R5, R6 ở v3.4, R7 không có Record of Changes.

**Tài liệu đối chiếu:**
- `Report_v2/SEP490_Report5_Test_Cases.xlsx` (Cover 2.8) và `SEP490_Report5_Unit_Test.xlsx` (Cover 2.2).
- Repo và GitHub: main @ 63fb2b7, sau khi PR #12 merge ngày 06/12/2026. Ô ghi **(repo)** là dữ kiện kiểm trên repo hoặc GitHub, không lấy từ report.

**Cách chấm:** Đạt = 1 điểm, Cần sửa = 0,5, Không đạt = 0.

**Quét tự động:**
- Không còn chữ màu xanh của template, không còn `<<`/`Sample`.
- Số hình và số bảng liên tục ở cả 7 report.
- Cả 7 file mở được bằng Word: R1 18 trang, R2 20, R3 71, R4 59, R5 37, R6 46, R7 226.

Những điểm đã sửa so với lần review trước (v3.2, 72,6 %) có ghi **[đã sửa]**.

---

## Report 1 – Project Introduction

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: tên đề tài đúng phiếu; link repo, bản chạy, thư mục tài liệu mở được | Cần sửa | Tên và các link đúng (Table 1). Nhưng ghi chú baseline ở §1 vẫn viết "Reports 1–7 v3.1 describe…" và "no manual test of the release build is recorded yet", trong khi chính §7 ghi "smoke test TC-N10 passed on 06/12/2026" | Cập nhật ghi chú baseline theo v3.4 và lần chạy EV-40. |
| 2 | §2: mỗi người một mảng chính | Đạt | "Each member has one main area" (§2, Table 2) | |
| 3 | §3: 2–4 PB có nguyên nhân, hậu quả, minh chứng; chưa nêu giải pháp | Đạt | Table 4: PB-01…PB-03 có cột Cause, Impact, Evidence; "how PickleVerse answers these needs is described in §4" | |
| 4 | Context diagram: một hộp đen, mũi tên ghi dữ liệu | Đạt | "PickleVerse is one process (0) with no internal detail, and each arrow is a flow of data" (§3, Hình 1) | |
| 5 | §4: mỗi PB có giải pháp và giá trị kỳ vọng | Đạt | Table 5 có cột "Expected value" cho cả ba PB | |
| 6 | §5: MVP, 2–4 WF, loại trừ có lý do, ngưỡng ở R3 §7 | Đạt | Table 6 có cột "MVP / Extension" và WF-01…WF-04; mỗi LI có "Reason:"; "thresholds are written in Report 3 §7". LI-12 đã bỏ [đã sửa] | |
| 7 | §6: 3–5 OBJ gắn PB, đo kiểm được trong kỳ | Cần sửa | OBJ-03 cần "≥ 30 FPS on the reference Android phone", nhưng R2 Table 6 ghi "Reference PC and reference phone of NFR-02 not yet confirmed" | Chốt máy tham chiếu và lịch đo trong It-6, hoặc đổi điều kiện đo. |
| 8 | §7: chỉ thứ bàn giao thật | Đạt | Workbook ghi đúng "Doc/Project_report/Report_v2" [đã sửa]. Lưu ý: vị trí "GitHub (Doc/Project_report/Word_V3)" chỉ có trên main sau khi PR #13 được merge **(repo)** | |
| 9 | §8: 4–6 gói theo phần sản phẩm, mỗi gói một lead | Cần sửa | WP3 "(WBS 6, 8, 10.2)" và WP4 "(WBS 7, 10, 15)": mục 10.2 nằm trong cả hai gói | Bỏ 10.2 khỏi một trong hai gói. |
| 10 | §10: mọi khác biệt có lý do và ngày GVHD đồng ý | Cần sửa | Dòng Beta test đã có "03/12/2026" [đã sửa]. Dòng "Membership statistics" ghi ngày đồng ý "13/11/2026" cho một trang có "since 03/12/2026" | Ghi đúng ngày GVHD đồng ý (từ 03/12/2026 trở đi). |
| 11 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 12 | Record of Changes | Đạt | Có dòng "v3.3 – APK of release PickleVerseV0.8.1 installed on a Vivo phone…" (06/12/2026) | |
| 13 | Mã định danh khớp | Đạt | TC-N01, TC-N05, TC-N11, TC-F14-02 có trong workbook 2.8; BR-23, BR-24, BR-31 khớp R3 | |
| 14 | Hình/bảng, ký pháp, nguồn trong repo | Cần sửa | "Source: r1_context.svg" nhưng file này không có trong repo **(repo)**. §9 viết các diagram UML "written in PlantUML", trong khi R2 Table 6 ghi kiến trúc, ERD, sequence và state machine được vẽ bằng "Python with Pillow" | Đưa r1_context.svg vào repo và sửa câu ở §9. |
| 15 | Khai báo AI | Đạt | Các dòng v3.0, v3.1, v3.3 ghi "With Anthropic Claude Code (Report 2 §8)" | |

**R1: 10 Đạt, 5 Cần sửa, 0 Không đạt → 83,3 %.**

## Report 2 – Project Management Plan

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: dẫn OBJ; QO có ngưỡng và nguồn số liệu | Đạt | "defined in Report 1 §6"; Table 1: QO-01…QO-08 có Threshold và Data source | |
| 2 | §2: task từ WP, phương pháp ước lượng, so với năng lực | Đạt | "by analogy with the actual effort"; "totals 333 person-days… capacity … 280 person-days" | |
| 3 | §3: iteration có ngày và mục tiêu demo; Gantt có mốc nộp | Cần sửa | Table 4 có ngày và demo goal, It-6 đã cập nhật [đã sửa]. Nhưng "the red line marks the status date of the schedule (25/11/2026)", và It-5 vẫn ghi "Open: … Unity tests in CI; … Android device test" | Vẽ lại Gantt theo ngày trạng thái mới và cập nhật danh sách Open của It-5. |
| 4 | §4: một người làm chính; người review khác người làm | Đạt | "every row has exactly one D, and the reviewer is never the doer" | |
| 5 | §5: công cụ dùng thật; AI có tên và mục đích | Cần sửa | Dòng Testing vẫn còn "…EV-26, EV-27); formerly planned for the load test (NFR-03)" và chưa có Playwright, trong khi R5 §1 có. Dòng Devices ghi "the Android smoke test TC-N10 is pending (R-06)", trái với R-06: "passed the smoke test TC-N10 on 06/12/2026" | Xóa đoạn thừa, thêm Playwright và sửa dòng Devices. |
| 6 | §6: ≤ 8 rủi ro đủ thuộc tính; có rủi ro AI | Đạt | 8 rủi ro có Likelihood, Impact, Mitigation, Signal; có "R-04 (AI)"; R-07 hết mâu thuẫn [đã sửa] | |
| 7 | §7: DoD, review, cổng CI đúng thực tế | Đạt | "since 06/12/2026 a GitHub ruleset of main enforces it"; "it was merged into main on 06/12/2026 (63fb2b7), so these jobs are now CI gates of main" [đã sửa] | |
| 8 | §8: bảng AI có người kiểm và dấu vết; danh sách không dùng AI | Cần sửa | Có "Activities without AI". Nhưng dòng "Requirements writing" và "Diagrams / documents" chỉ ghi "Text read in full…", không trỏ tới dấu vết nào (file review, commit hay PR) | Ghi file review hoặc PR làm dấu vết kiểm chứng. |
| 9 | §9: tên nhánh, bảo vệ main, tag mỗi lần nộp là tên thật | Cần sửa | Bảo vệ main là thật: "the GitHub ruleset "Restrict deletions Main" is active" [đã sửa]. Nhưng quy tắc "a branch named feature/<item-id>-<short-name> or fix/<defect-id>" không khớp nhánh thật của PR #12 (`11-add-many-people-clapping-to-grandstand`) và PR #13 (`docs/reports-v3.3`) **(repo)**. Chưa có tag cho từng lần nộp: "Release 1.0 is to be tagged v1.0…, and the Review 2 package retrospectively" | Ghi quy tắc đặt tên theo đúng thực tế (hoặc đổi tên nhánh) và tạo tag cho các lần nộp. |
| 10 | §10 khớp R1 §7 và Student Guide; §11 là link bản ghi do công cụ sinh | Cần sửa | M01–M10 khớp. Nhưng M08 ghi "test results of the release build pending"; vẫn còn câu "Version 3.1 of Reports 1–7 was issued on 05/12/2026"; §11 ghi "GitHub pull requests #2–#9" và "49 defects up to 25/11/2026" | Cập nhật M08, phiên bản report, dải PR và sổ lỗi. |
| 11 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 12 | Record of Changes | Đạt | "v3.4 – CI run 148 of pull request #12 … merged into main on 06/12/2026 (63fb2b7)" | |
| 13 | Mã định danh khớp | Đạt | WBS, FE-10, QO khớp R1 và R5 | |
| 14 | Hình/bảng, nguồn | Cần sửa | Hình 1 (Gantt) vẫn lấy ngày trạng thái 25/11/2026 | Vẽ lại Gantt. |
| 15 | Khai báo AI | Đạt | Table 8; dòng RoC "With Anthropic Claude Code (§8)" | |

**R2: 9 Đạt, 6 Cần sửa, 0 Không đạt → 80,0 %.**

## Report 3 – Software Requirement Specification

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: phạm vi dẫn R1 §5; thuật ngữ nghiệp vụ; context diagram | Đạt | "the four core workflows WF-01 to WF-04 of Report 1 §5"; có Table 1 và Hình 1 | |
| 2 | §2: actor là vai trò; có hệ thống ngoài và tác nhân thời gian | Đạt | Table 2 có "External system, secondary" (Email Service, Photon Cloud, PayOS) và "Background workers ‖ Time actor"; mục tiêu "label sessions" đã bỏ [đã sửa] | |
| 3 | §3: mỗi BR một câu, có số, nguồn, loại; không có yêu cầu giao diện | Cần sửa | BR-17: "Shot keys: J drive (and serve), K dink…"; BR-58: "the client shows a lock"; BR-62: "Clients check their session every 3 seconds"; BR-28, BR-58, BR-66 viết thành nhiều câu | Mỗi BR một câu; chuyển phần giao diện và kỹ thuật sang FR, UI hoặc NS. |
| 4 | §4.1: swimlane, BR ở điểm rẽ, nhánh ngoại lệ | Cần sửa | Hình 8: bước "Validate reporter and target (BR-41)" không có nhánh bị từ chối (nguồn `r3v2_act_wf04a.puml` **(repo)**) | Thêm nhánh từ chối của BR-41. |
| 5 | §4.2: tên UC, đặc tả, exception dẫn BR, không tách CRUD | Cần sửa | FR-01: "E2 – Resend is requested within 60 seconds of the previous code: HTTP 429 and MSG10"; FR-03: "E2 – Resend within 60 seconds: MSG10" – cả hai không dẫn BR | Ghi mã BR (BR-03) vào từng exception. |
| 6 | §4.3: FR một ý, có UC/BR; Must có G/W/T; ma trận quyền | Cần sửa | FR-18 và FR-20 đã có UC [đã sửa]. FR-29 gồm "search accounts, assign roles, verify e-mails, apply or revoke sanctions and reset progress, and shall audit"; FR-31 và FR-32 cũng gộp nhiều ý | Tách FR-29, FR-31, FR-32. |
| 7 | §4.4: guard là BR; có danh sách chuyển bị cấm | Cần sửa | Trùng mã TR-08/TR-15 đã sửa [đã sửa]. Guard của TR-02 "A trial was played" và TR-03 "Another attempt of the player was started" không có BR. Chuyển cấm "A Completed or Abandoned attempt cannot become Active again" và "A FINISHED or CANCELLED match cannot return to PLAYING" cũng không dẫn BR | Gắn BR cho mọi guard và mọi chuyển bị cấm. |
| 8 | §4.5–4.6: trigger; AI có ngưỡng đo và xử lý khi sai | Cần sửa | AI-04: "No accuracy threshold against expert data has been set yet; it is measured with the AI-01 holdout of NFR-04", trong khi R1 LI-15 ghi độ chính xác không đo được trong release 1.0 | Đặt ngưỡng đo được cho AI-04, hoặc ghi rõ không đo trong release 1.0. |
| 9 | §5: UI gắn FR; screen flow khớp ma trận quyền | Cần sửa | UI-13 ghi "– (music player of the lobby; no FR, see below)". Trang thống kê thành viên có trong ma trận quyền ("View membership statistics") và Hình 25 nhưng chưa có mã UI | Cấp mã UI cho trang thống kê thành viên. |
| 10 | §6: External Interfaces khớp context | Đạt | "Each row of Table 17 matches an arrow of the context diagram" | |
| 11 | §7: 4–8 NFR đủ thuộc tính | Đạt | NFR-01…NFR-08 đủ Metric, Threshold, Condition, Method | |
| 12 | §8: ràng buộc có nguồn; không ghi lựa chọn công nghệ | Đạt | C-01…C-08 có Source; "technology choices of the team are recorded as ADRs in Report 4 §1.3" | |
| 13 | §9: BR đủ; Must FR có UC; ô trống giải thích | Đạt | "every Must FR has at least one use case"; có giải thích cho ô UI trống của BR-37 [đã sửa] | |
| 14 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 15 | Record of Changes | Đạt | Có dòng v3.3 (06/12/2026) | |
| 16 | Mã định danh khớp | Đạt | UC-01…UC-79 và FR-01…FR-35 khớp R4, R5 và workbook 2.8 | |
| 17 | Hình/bảng, ký pháp, nguồn | Cần sửa | Không có `r1_context.svg` trong repo **(repo)**. R3 có 52 bảng nhưng chỉ 20 chú thích: 31 bảng đặc tả UC không có số "Table" | Đưa SVG vào repo; đánh số và chú thích cho các bảng đặc tả UC. |
| 18 | Khai báo AI | Đạt | Các dòng v3.0, v3.1, v3.3 dẫn Report 2 §8 | |

**R3: 10 Đạt, 8 Cần sửa, 0 Không đạt → 77,8 %.**

## Report 4 – Software Design Document

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1.1: trách nhiệm, công nghệ, giao thức, đồng bộ/bất đồng bộ | Cần sửa | Table 1 chỉ ghi "synchronous/asynchronous" cho game client và AI service. Kênh dedicated server → Web API ("HTTP with a service key") và Web API → PostgreSQL, Redis, S3 không ghi | Ghi đồng bộ hay bất đồng bộ cho mọi kênh. |
| 2 | §1.2: deployment khớp thực tế và R6 §2 | Đạt | Cùng các bước và migration với R6 §2.2 C. Lưu ý: câu "run 147 deployed … main @ 03ac51e … which staging runs now" phải cập nhật khi run 150 (main @ 63fb2b7) chạy xong **(repo)** | |
| 3 | §1.3: 2–5 ADR đủ trường | Cần sửa | ADR-04 đã viết lại theo migration [đã sửa]. ADR-02: "Rejected alternatives ‖ One server process hosting many matches; a managed game-server service" không nêu lý do loại từng phương án | Thêm lý do loại cho ADR-02. |
| 4 | §1.4–1.5: phiên bản khớp code; cây package sinh tự động | Đạt | Phiên bản khớp code **(repo)**; "build/tree.py on 03/12/2026" | |
| 5 | §2.1: ERD khái niệm không có kiểu, khóa, bảng trung gian | Cần sửa | "Every entity carries the name of its table"; Table 13 có cột "Key columns" | Bỏ cột khóa khỏi mô hình khái niệm, chuyển sang §2.2. |
| 6 | §2.2–2.3: PK, FK, UNIQUE; giải thích khác biệt schema | Đạt | "57 tables, 393 columns, 86 foreign keys, 20 UNIQUE constraints, 69 CHECK constraint…" | |
| 7 | §3.1: class diagram, tên khớp code, ghi BR | Đạt | Table 17 có cột BR | |
| 8 | §3.2: 3–5 sequence, message thật, alt cho BR và lỗi | Đạt | 5 tương tác ở §3.2 | |
| 9 | §3.3: pseudocode, độ phức tạp, đầu vào xấu, flowchart | Cần sửa | 3 thuật toán có pseudocode đánh số dòng và độ phức tạp, nhưng không có phần xử lý đầu vào xấu hay thất bại, và không có flowchart | Bổ sung xử lý đầu vào xấu (và flowchart nếu dùng). |
| 10 | §3.4–3.6: endpoint có FR và quyền, link đặc tả; UI có trạng thái; AI có guardrail, fallback | Cần sửa | Trạng thái loading, empty, error và guardrail, fallback của AI đã có. Nhưng chỉ ghi "Swagger/OpenAPI documentation is produced by the API itself", không có link; Hình 31 lấy ảnh "Doc/Project_report/Report/screenshots/45_admin_moderation.png" (thư mục v1) | Thêm link OpenAPI và chụp lại Hình 31 từ bản release. |
| 11 | §4: ma trận có Class/Service và Entity; ô trống giải thích | Cần sửa | Table 20 chỉ có FR → UI → Class → Entity, không có BR và UC. FR-32 có "Membership statistics page … IMembershipStatisticsService" nhưng entity chỉ là "GameMatches" | Thêm cột BR/UC và entity MembershipOrders cho FR-32. |
| 12 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 13 | Record of Changes | Đạt | Có dòng v3.3 và v3.4 | |
| 14 | Mã định danh khớp | Đạt | FR, UI, ADR khớp R3 | |
| 15 | Hình/bảng, nguồn | Cần sửa | Hình 31 lấy ảnh trong thư mục v1 | Chụp lại Hình 31. |
| 16 | Khai báo AI | Đạt | Các dòng v3.x dẫn Report 2 §8 | |

**R4: 9 Đạt, 7 Cần sửa, 0 Không đạt → 78,1 %.**

## Report 5 – Test Documentation

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: môi trường, phiên bản, level, lệnh chạy toàn bộ, dữ liệu, reset, phạm vi không test | Cần sửa | Có đủ các mục, kể cả "Not tested and why". Nhưng: "Command to run all tests ‖ There is no single command yet" | Thêm một script chạy toàn bộ test trên máy local. |
| 2 | §2: TC có Covers, loại, level, kỹ thuật, owner; ID khớp workbook | Cần sửa | Table 2 có cột "TC ID ‖ Objective ‖ Level ‖ Technique ‖ Covers … ‖ Test data ‖ Expected result ‖ Auto / Manual": thiếu Owner và Type, dù workbook có | Thêm cột Owner và Type. |
| 3 | §2: test cho WF, mọi BR, mọi chuyển kể cả bị cấm | Cần sửa | §7: "business rules 29 of 66 covered, 29 partly covered and 8 not covered (BR-01, BR-02, …)"; "forbidden transitions 7 of 12 covered, 2 partly covered and 3 not covered" | Viết test cho 8 BR và 5 chuyển cấm còn thiếu. |
| 4 | §2: kỹ thuật đúng loại; test do AI sinh đã rà soát | Cần sửa | Mỗi TC có kỹ thuật thiết kế. Nhưng R5 không ghi test nào do AI soạn và ai đã rà soát (chỉ R2 §8 có dòng "Test generation") | Ghi rõ nhóm test do AI soạn và người rà soát. |
| 5 | §2: Commitment đủ 7 test mỗi tính năng; thiếu có lý do | Đạt | "All 18 features have at least 7 test cases and the full mix…"; case chưa chạy được nêu rõ: "still to be run, so the column Covered counts planned cases" [đã sửa] | |
| 6 | Unit Test: sheet cho mỗi hàm BR, chuyển trạng thái, thuật toán; giữ vòng cũ | Cần sửa | "SEP490_Report5_Unit_Test.xlsx v2.2 (10 f…": chỉ có 10 sheet UT-01…UT-10 cho 66 BR, 17 chuyển và 3 thuật toán | Thêm sheet cho các hàm còn thiếu. |
| 7 | Hai workbook lưu trong repo; Cover có phiên bản và ngày | Cần sửa | Cover ghi "2.8", "06/12/2026" và bản phần mềm được test. Nhưng bản 2.8 và Unit Test 2.2 mới chỉ có trên nhánh `docs/reports-v3.3` (PR #13); main đang giữ bản 2.7 của PR #12 và Unit Test 2.1 **(repo)** | Merge PR #13. |
| 8 | §3: số liệu từ Test Statistics; Test Runs có ngày, phiên bản, link CI; fail có lý do; so với QO | Đạt | "copied from the sheet Test Statistics … v2.8 (recalculated on 06/12/2026)"; EV-39 có link run 148; có kết luận theo QO-01…QO-04 | |
| 9 | §3: các ngưỡng (số TC, ≥ 75 % đạt, luồng chính, ≥ 50 % CI, use case) | Đạt | Table 4: 224 ≥ 116; 92.3 %; 94.4 %; "Automated in CI ‖ 50.0% ‖ 67.7% ‖ Yes"; 79 use case, 100 % [đã sửa]. Run 150, lần chạy đầu tiên trên main có các job mới, chưa xong lúc review **(repo)** | |
| 10 | §4: định nghĩa mức lỗi; lý do chấp nhận; ≤ 1 Critical, ≤ 3 Major | Cần sửa | Định nghĩa mức lỗi một lần; 0 Critical và 1 Major đang mở. Nhưng Table 8 chỉ có cột Impact, không có lý do chấp nhận cho 18 lỗi đang mở | Thêm lý do chấp nhận cho từng lỗi mở. |
| 11 | §5: mọi NFR có kết quả; không đạt ghi không đạt | Cần sửa | NFR-01 "Not run"; NFR-04 chưa đo độ chính xác; NFR-07 "Windows 10 and Android 8.0 not tried"; NFR-05 vẫn đang chạy | Đo các NFR còn thiếu, hoặc ghi Không đạt. |
| 12 | §6: demo chính và ngoại lệ; người tham gia; so với OBJ | Cần sửa | DS-01b "Pending", DS-03a "Pending"; "the supervisor has not yet witnessed a run" | Chạy DS-01b và DS-03a với GVHD, ghi phản hồi. |
| 13 | §7: TC và kết quả; phủ theo điều kiện; ô trống giải thích | Đạt | "Coverage is counted by the conditions that a passed test case checks"; cột Result giải thích từng ô | |
| 14 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 15 | Record of Changes | Đạt | "v3.4 – CI run 148 of pull request #12 recorded as EV-39…" | |
| 16 | Mã định danh khớp | Đạt | 224 TC ID của Table 2 khớp workbook 2.8 | |
| 17 | Hình/bảng | Đạt | 11 bảng có số | |
| 18 | Khai báo AI | Đạt | Các dòng v3.x dẫn Report 2 §8 | |

**R5: 9 Đạt, 9 Cần sửa, 0 Không đạt → 75,0 %.**

## Report 6 – Software User Guides

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: artefact có phiên bản/tag và link; tag trùng bản bảo vệ | Đạt (sau khi nhóm sửa, 06/12/2026) | Lúc review: Không đạt. Nhóm đã sửa Table 1: mã nguồn, test và database trỏ link đầy đủ (ví dụ "https://github.com/Tad-Min/PickleVerse/tree/main/src/Backend"); Reports và workbook trỏ một thư mục Google Drive. Các link mở được không cần đăng nhập (HTTP 200) **(repo)**. Link Canva "…/edit" để nguyên vì slide đang được chỉnh, nhóm sẽ sửa sau; chấm Đạt theo quyết định của nhóm. Ba bản build trên máy nhóm vẫn ghi "not in the repository"; tag v1.0 theo dõi ở R7 #11 | |
| 2 | §2: bước cài đặt đánh số kèm lệnh | Cần sửa | B.1 đã dẫn release [đã sửa]. A.1 vẫn ghi "Copy the Windows release folder (PickleVerse_Windows)", không nói tải Pickleverse.zip của release | Sửa A.1. |
| 3 | §2: biến môi trường, tài khoản demo, seed, script reset | Cần sửa | Biến môi trường có giải thích, không ghi giá trị bí mật; Table 4 có tài khoản theo actor. Nhưng reset chỉ là thao tác tay, không dẫn `scripts/reset-development-database.sh` **(repo)** | Dẫn script reset. |
| 4 | §2: cách kiểm tra cài đặt; thử máy sạch, có ngày | Đạt (sau khi sửa, 06/12/2026) | Lúc review: Không đạt ("they have not yet been tried … on a clean machine"). Nay có cách kiểm tra cài đặt và câu "The installation was tried on a clean machine on 03/12/2026" (ngày do nhóm xác nhận) | |
| 5 | §2 khớp deployment R4 §1.2 | Đạt | Cùng các bước, cùng migration và nhóm check của PR #12 | |
| 6 | §3: mỗi WF có ai, khi nào, bước, kết quả, lỗi | Đạt | §3.1–§3.4 có đủ "Who and when", các bước, "Expected result", "Common errors" | |
| 7 | §3: ngôn ngữ người dùng; ảnh dữ liệu demo | Đạt | Hình 46: "the figures are sample data" | |
| 8 | §4: giám sát, sao lưu, cập nhật | Đạt | §4 có Monitoring, Backup and restore, Updating versions, AI service | |
| 9 | §5: lỗi lấy từ thực tế | Cần sửa | Không dòng nào trong Table 7 dẫn tới sự cố hay defect thật | Gắn mỗi lỗi với defect hoặc sự cố đã gặp. |
| 10 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 11 | Record of Changes | Đạt | Có dòng v3.4 | |
| 12 | Mã định danh khớp | Đạt | WF, UI, TC khớp | |
| 13 | Hình/bảng, nguồn | Cần sửa | Dòng Diagram sources: "since v3.0 the context diagram … is drawn from r1_context.svg", nhưng file không có trong repo **(repo)** | Đưa SVG vào repo. |
| 14 | Khai báo AI | Đạt | Các dòng v3.x dẫn Report 2 §8 | |

**R6: 10 Đạt, 4 Cần sửa, 0 Không đạt → 85,7 %** (lúc review: 8 / 4 / 2 → 71,4 %).

## Report 7 – Final Report và Software Product

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | Abstract: vấn đề, giải pháp, kết quả có số, nghiên cứu | Đạt | Đủ bốn ý theo thứ tự; có số liệu "217 passed, 3 failed and 15 are pending", "159 of the test cases (67.7%)"; "The project has no research component" [đã sửa] | |
| 2 | Thứ tự chương | Đạt | I → VIII đúng thứ tự, IV "Research Component" | |
| 3 | Cập nhật theo sản phẩm cuối | Cần sửa | Còn câu đã cũ sau ngày 06/12: dòng Devices ở II §5 ghi "the Android smoke test TC-N10 is pending"; II §10 ghi "test results of the release build pending" và "Version 3.1 of Reports 1–7"; VIII.1 ghi "has not been retested manually yet"; VIII.4 ghi "No pull request has a recorded review", trong khi PR #12 có review APPROVED ngày 06/12 **(repo)** | Cập nhật các câu này. |
| 4 | Bỏ RoC; đánh số xuyên suốt; tham chiếu chéo đúng | Đạt | Không còn RoC; 109 hình và 85 bảng đánh số liên tục; "Report N §" đã đổi thành "Chapter …" [đã sửa]; chỉ còn tên phiên bản như "Report 5 v2.1" | |
| 5 | Chương IV | Đạt | "Not applicable" | |
| 6 | VIII.1: kết quả, đánh giá, link minh chứng | Cần sửa | Table 82 có kết quả và trạng thái, nhưng minh chứng chỉ là mã EV và TC, không có link | Thêm link (workbook, run CI). |
| 7 | VIII.2: 2–3 giới hạn | Cần sửa | Table 83 có 4 giới hạn | Gộp còn 2–3. |
| 8 | VIII.3: AI theo phần việc, người kiểm, khác biệt với chính sách | Đạt | Table 84; "The declaration is the same as the policy" | |
| 9 | VIII.4: sinh từ repo, có công cụ và ngày | Cần sửa | "commit counts updated to main @ 154da85" (Huy 247, Đạt 142) lệch với II §9: "main is at 03ac51e with 444 commits: 258 … 146 …"; cột PRs reviewed bằng 0 nay đã sai | Sinh lại Table 85 tại main hiện tại. |
| 10 | References | Đạt | Cả 15 tài liệu [1]–[15] đều được trích, cùng một kiểu trích dẫn [đã sửa] | |
| 11 | Software Product: tag trùng bản bảo vệ | Cần sửa | "Release 1.0 will be tagged v1.0 on the commit used at the defence": chưa có tag v1.0 **(repo)** | Tạo tag v1.0. |
| 12 | Đã xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 13 | Hình/bảng, nguồn | Cần sửa | Thiếu `r1_context.svg`; ảnh UI-48 ở V §3.5 lấy từ thư mục v1 | Đưa SVG vào repo và chụp lại ảnh. |
| 14 | Khai báo AI | Đạt | VIII.3 | |
| 15 | Mỗi mã một nghĩa | Đạt | TR-08 và TR-15 đã tách [đã sửa]; EV-36…EV-40 mỗi mã là một lần chạy | |
| 16 | Bảng thuật ngữ hợp nhất khớp III §1 | Cần sửa | "Definition and Acronyms" chỉ có từ viết tắt; dòng "SM ‖ State machine of Report 4 v1.7" trỏ sai chỗ (state machine nằm ở III §4.4) | Gộp thuật ngữ nghiệp vụ của III §1 và sửa dòng SM. |
| 17 | Phạm vi và WF khớp UC, FR, VII, demo | Đạt | WF-01…WF-04 khớp nhau ở I, III, VI, VII | |
| 18 | Deliverables I.7 = II.10 = VII.1 | Đạt (sau khi sửa, 06/12/2026) | Lúc review: Cần sửa. Nay Reports trỏ cùng thư mục Google Drive và slide trỏ cùng link Canva ở I.7, VII.1 và R1 §7; ba dòng bản build trên máy nhóm đã bỏ khỏi VII.1 và R6 Table 1 | |
| 19 | VIII.1 khớp VI và Abstract | Cần sửa | Abstract khớp VIII.1 ("two are partly met and three are not met") [đã sửa]. Nhưng VI §6 ghi "OBJ-02 is not met yet", còn VIII.1 ghi "Partly met" | Thống nhất trạng thái của OBJ-02. |
| 20 | NFR III khớp VI | Đạt | Ngưỡng chép nguyên | |
| 21 | External Interfaces ↔ context ↔ component | Đạt | Photon Cloud, Gmail SMTP, PayOS khớp nhau ở cả ba chỗ | |
| 22 | State machine ↔ ERD ↔ class ↔ test | Cần sửa | V §3.1 chỉ có class diagram cho huấn luyện và dedicated server; SM-11 (player report) không có class nào ở chương V | Thêm class diagram cho moderation. |
| 23 | Screen flow/UI ↔ UI Design ↔ ảnh VII | Cần sửa | Trang thống kê thành viên có ở VII (Hình 104) và V §4 nhưng không có mã UI ở III §5 | Cấp mã UI cho trang này. |
| 24 | Mỗi nhánh alt có TC | Cần sửa | Workbook 2.8 không có TC cho nhánh "refused admission" và cho đơn PayOS bị hủy hoặc hết hạn | Thêm TC. |
| 25 | Deployment V ↔ VII; tech stack ↔ II ↔ code | Đạt | Cùng pipeline, migration và nhóm check của PR #12; phiên bản khớp code **(repo)** | |
| 26 | IV ↔ ADR ↔ TC | Đạt | Không áp dụng | |
| 27 | AI VIII.3 ↔ II.8 ↔ II.6 | Đạt | Cùng ba công cụ; có rủi ro AI R-04 | |
| 28 | Chuỗi truy vết đủ; ô trống giải thích | Cần sửa | Chuỗi bị tách thành ba bảng: III §9 (BR → UC → FR → UI), V §4 (FR → UI → Class → Entity), VI §7 (BR/TR/FR → TC); VI §7 không có cột UC, UI, Class, Entity | Đưa bảng truy vết đủ chuỗi vào VI §7. |

**R7: 15 Đạt, 13 Cần sửa, 0 Không đạt → 76,8 %.**

---

## Danh sách vấn đề theo mức ảnh hưởng

### Nghiêm trọng
1. **R6 §1 (lúc review Không đạt; đã sửa link ngày 06/12/2026, nay Đạt theo quyết định của nhóm): artefact chưa có link mở được và chưa có tag bảo vệ.**
   - Ba bản build Windows ghi "Team PC … not in the repository".
   - Link Reports trỏ tới `Word_V3` trên main, nhưng thư mục này chỉ có sau khi PR #13 được merge.
   - Link slide là Canva dạng "/edit".
   - Chưa có tag v1.0 (liên quan R2 §9 và R7 Software Product).
2. **R6 §2 (lúc review Không đạt; nay Đạt):** chưa cài thử trên máy sạch. Nhóm xác nhận đã cài trên máy sạch ngày 03/12/2026, và đã ghi vào R6 §2 và R7 VII §2.
3. **PR #13 chưa merge.** Main thiếu `Word_V3`, workbook Test Cases 2.8 và Unit Test 2.2 (ảnh hưởng R1 §7, R5 mục 7, R6 §1). PR cần một thành viên khác duyệt.

### Lớn
4. **Câu đã cũ sau các sự kiện ngày 06/12:**
   - R2 Table 6 (và R7 II §5): "TC-N10 is pending".
   - R2 §10 (và R7): M08 "test results of the release build pending" và "Version 3.1 of Reports 1–7".
   - R2 §11: "pull requests #2–#9", "49 defects up to 25/11/2026".
   - R1 §1: "no manual test of the release build is recorded yet" và "Reports 1–7 v3.1".
   - R7 VIII.1: "has not been retested manually yet".
   - R7 VIII.4: "No pull request has a recorded review" và số commit tính tại 154da85.
5. **R4 §1.2 và R6 §2.2 C** ghi "run 147 … which staging runs now". Câu này phải cập nhật theo kết quả run 150 (main @ 63fb2b7), hiện vẫn đang chạy.
6. **R5 còn kết quả chưa có:**
   - NFR-01, NFR-04 (độ chính xác) và NFR-07 (Windows 10, Android 8.0) chưa đo.
   - DS-01b và DS-03a còn Pending; GVHD chưa xem demo.
   - 8 case giao diện còn Pending, trong đó có main path của F04.
   - 18 lỗi mở chưa có lý do chấp nhận.
7. **Phủ test còn thiếu:**
   - 8 BR chưa có test.
   - 3 chuyển cấm chưa có test, 2 chuyển cấm mới phủ một phần.
   - Nhánh alt "refused admission" và đơn PayOS bị hủy/hết hạn chưa có TC.
8. **OBJ-02 ghi hai trạng thái khác nhau:** "not met yet" ở R5 §6 / VI §6, "Partly met" ở VIII.1.
9. **Thiếu file nguồn `r1_context.svg`** trong repo (ảnh hưởng R1, R3, R6, R7).
10. **R1 §10:** ngày đồng ý của dòng Membership statistics (13/11) có trước khi tính năng tồn tại (03/12).
11. **R2 §9:** quy tắc tên nhánh `feature/…`, `fix/…` không khớp các nhánh thật của PR #12 và PR #13; chưa có tag cho từng lần nộp.

### Nhẹ
12. **R3:** BR nhiều câu và có chi tiết giao diện; FR-29, FR-31, FR-32 gộp nhiều ý; exception E2 không dẫn BR-03; Hình 8 thiếu nhánh BR-41; guard của TR-02, TR-03 và hai chuyển cấm không có BR; AI-04 chưa có ngưỡng; trang thống kê thành viên chưa có mã UI; 31 bảng đặc tả UC chưa đánh số.
13. **R4:** §1.1 thiếu đồng bộ/bất đồng bộ cho một số kênh; ADR-02 thiếu lý do loại; ERD khái niệm còn cột khóa; §3.3 thiếu xử lý đầu vào xấu; không có link OpenAPI; Hình 31 dùng ảnh cũ; §4 thiếu cột BR/UC và entity của FR-32.
14. **R2:** Gantt còn ngày trạng thái 25/11; danh sách Open của It-5 đã cũ; Table 6 còn đoạn thừa và thiếu Playwright; hai dòng ở §8 không có dấu vết kiểm chứng.
15. **R1:** WBS 10.2 tính hai lần; OBJ-03 phụ thuộc điện thoại tham chiếu chưa chốt; câu "PlantUML" ở §9.
16. **R5:** chưa có lệnh chạy toàn bộ test trên máy local; Table 2 thiếu cột Owner và Type; workbook Unit Test chỉ có 10 sheet; chưa nêu test do AI soạn và người rà soát.
17. **R6:** bước A.1 chưa dẫn Pickleverse.zip; không dẫn script reset; troubleshooting không gắn với sự cố thật.
18. **R7:** VIII.2 có 4 giới hạn; VIII.1 không có link minh chứng; bảng thuật ngữ chỉ có từ viết tắt và dòng SM trỏ sai; danh sách deliverable chưa thống nhất; SM-11 không có class; chuỗi truy vết bị tách.

---

## Đánh giá toàn diện

| Report | Lúc review 3 | Sau khi sửa (06/12/2026) | Đạt / Cần sửa / Không đạt sau khi sửa | Lần trước (v3.2) |
|---|---|---|---|---|
| R1 | 83,3 % | 90,0 % | 12 / 3 / 0 | 80,0 % |
| R2 | 80,0 % | 86,7 % | 11 / 4 / 0 | 73,3 % |
| R3 | 77,8 % | 77,8 % | 10 / 8 / 0 | 72,2 % |
| R4 | 78,1 % | 78,1 % | 9 / 7 / 0 | 78,1 % |
| R5 | 75,0 % | 75,0 % | 9 / 9 / 0 | 66,7 % |
| R6 | 71,4 % | 85,7 % | 10 / 4 / 0 | 71,4 % |
| R7 | 76,8 % | 82,1 % | 18 / 10 / 0 | 69,6 % |
| **Tổng (124 mục)** | **96 / 124 = 77,4 %** | **101,5 / 124 = 81,9 %** | **79 / 45 / 0** | 72,6 % |

**Kết luận: lúc review đạt 77,4 %. Sau các sửa đổi ngày 06/12/2026 đạt 81,9 % và không còn mục Không đạt, nên đạt có điều kiện: còn 45 mục Cần sửa.**
- Lúc review còn 2 mục Không đạt ở R6. R6 §1 được chấm Đạt sau khi nhóm sửa link, theo quyết định của nhóm (link Canva sửa sau). R6 §2 được chấm Đạt sau khi ghi lần cài trên máy sạch ngày 03/12/2026.
- Mọi ngưỡng của syllabus ở R5 Table 4 đã đạt, kể cả "Automated in CI" 67,7 %, vì các job test đã vào main ngày 06/12/2026. Run 150 (lần chạy đầu tiên trên main có các job này) chưa xong lúc review.
- Năm việc nâng điểm nhiều nhất:
  1. Merge PR #13.
  2. Tạo tag v1.0 (và tag cho các lần nộp), điền link mở được cho mọi artefact ở R6 §1.
  3. Cài thử trên máy sạch và ghi ngày.
  4. Sửa các câu đã cũ ở mục 4–5 (chỉ là sửa văn bản, làm được ngay).
  5. Chạy DS-01b, DS-03a, 8 case giao diện còn chờ và các NFR còn thiếu, có GVHD xem demo.

---

## Đã sửa sau review 3 (06/12/2026)

**Vấn đề 4 – câu đã cũ:**
- R1 §1 và R7 I §1: ghi chú baseline nêu "Reports 1–7 v3.1 – v3.4", run 148, run 150 và TC-N10 trên APK của release.
- R2 Table 6 (và R7): dòng Testing có Playwright, bỏ đoạn "formerly planned…"; dòng Devices ghi TC-N10 passed.
- R2 §7: PR #12 là PR đầu tiên merge theo ruleset, sau khi Nguyễn Gia Huy duyệt.
- R2 §9: thêm câu về việc merge PR #12 và run 150.
- R2 §10: M08 và câu về phiên bản report.
- R2 §11: ghi PR #2–#9, #12, #13 và issue #1, #10, #11.
- R7 VIII.1: câu về release build.
- R7 VIII.4: câu dẫn và các cột PR, issue của Table 85, lấy từ GitHub REST API ngày 06/12/2026. Số commit giữ nguyên theo quyết định của nhóm.

**Vấn đề 5 – run 150:** run 150 (main @ 63fb2b7) xanh toàn bộ và đã deploy lên staging lúc 04:32 ngày 06/12/2026. Đã ghi vào R4 §1.2, R6 Table 1 và §2.2 C (trạng thái ngày 06/12/2026), R5 §3, cùng các bản chép trong R7.

**Vấn đề 8 – OBJ-02:** R5 §6 và R7 VI §6 nay ghi "OBJ-02 is partly met", khớp VIII.1 và Abstract.

**Vấn đề 10 – ngày đồng ý của dòng Membership statistics:** nhóm xác nhận ngày GVHD đồng ý là 13/11/2026. Cột New content nay ghi "agreed before it was built and implemented on 03/12/2026" (R1 Table 12 và R7).

**Record of Changes:** R1 có thêm dòng v3.4; các dòng v3.4 của R2, R4, R5, R6 được bổ sung nội dung trên.

**Điểm ước tính sau khi sửa:** 99/124 = 79,8 %.
- Các mục lên Đạt: R1 #1, #10; R2 #5, #10; R7 #3, #19.
- R7 #9 vẫn Cần sửa vì số commit tính tại 154da85.
- 2 mục Không đạt của R6 không đổi ở bước này.

### Cập nhật R6 §1 (06/12/2026, sau khi nhóm sửa)
- **Link trong R6 Table 1:** nhóm đã sửa thành link đầy đủ. Mã nguồn, test và database trỏ tới các thư mục trên GitHub; Reports và workbook trỏ tới thư mục Google Drive. Tất cả trả HTTP 200 khi không đăng nhập.
- **Link Canva:** vẫn là link "/edit" vì slide đang được chỉnh; nhóm sẽ sửa sau.
- **Kết quả:** theo quyết định của nhóm, R6 §1 chấm **Đạt**. Điểm mới là **100/124 = 80,6 %**.
- **R6 §2 (máy sạch) vẫn Không đạt:** câu "not yet been tried … on a clean machine" đã bị xóa, nhưng report vẫn không ghi lần thử trên máy sạch và ngày thử.
- **Chưa đồng bộ:** R7 VII.1 (bản chép Table 1 của R6) và vị trí Reports ở R1 §7 / R7 I.7 ("GitHub (Doc/Project_report/Word_V3)") vẫn dùng link cũ, nên chưa khớp với R6.

### Cập nhật R6 §2 và đồng bộ link (06/12/2026)
- **Máy sạch:** nhóm xác nhận đã cài trên máy sạch ngày 03/12/2026. R6 §2 và bản chép ở R7 VII §2 nay ghi "The installation was tried on a clean machine on 03/12/2026". R6 §2 chấm **Đạt**.
- **R7 VII.1:** cột Location của 7 dòng (mã nguồn, test, database, Reports và workbook) được chép từ R6 Table 1, kèm hyperlink.
- **R1 §7 và R7 I §7:** vị trí Reports 1–7 là "FPT University LMS; Google Drive …", khớp R6.
- **Record of Changes:** ghi thêm vào dòng v3.4 của R1 và R6.
- **Điểm mới: 101/124 = 81,5 %.** Không còn mục Không đạt.
- **R7 #18 vẫn Cần sửa:** slide ở I.7 là "FPT University LMS", ở VII.1 là link Canva; VII.1 còn ba bản build trên máy nhóm không có trong I.7.

### Ghi nhận thêm (06/12/2026)
- **R7 I.7 do nhóm sửa:** Reports trỏ Google Drive, slide trỏ link Canva, khớp VII.1.
  - Ô Due của dòng Reports bị gõ nhầm thành "(Chapter II VII.1§10)".
  - R1 §7 (bản gốc của I.7) vẫn ghi "FPT University LMS; Google Drive …" cho Reports và "FPT University LMS" cho slide.
  - R7 #18 vẫn Cần sửa: VII.1 còn ba bản build trên máy nhóm không có trong I.7.
- **Tag v1.0:** checklist (R6 #1, R7 #11) chỉ yêu cầu bản dùng khi bảo vệ có tag trùng đúng commit đó; không bắt buộc tên "v1.0". Tên v1.0 là cam kết của chính nhóm trong R2 §9 và R7. R7 #11 giữ Cần sửa (chờ tag lúc chốt bản bảo vệ).

### Tag v0.8.1 và deliverable (06/12/2026)
- **Tag:** nhóm đổi tag của bản Windows thành `v0.8.1`; bản Android giữ tag `Android`.
  - Trên GitHub, `v0.8.1` đang trỏ vào 63fb2b7, trong khi Pickleverse.zip được tải lên lúc 13:34 ngày 05/12, tức build từ 03ac51e.
  - Nhóm chọn dời `v0.8.1` về 03ac51e để tag trùng bản build. Báo cáo đã ghi theo trạng thái này (R1 §1, §7; R2 §9, §10; R5 §3; R6 §1; R7). Cần dời tag trên GitHub thì báo cáo mới khớp.
- **Deliverable:**
  - Đã sửa lỗi gõ "(Chapter II VII.1§10)" ở R7 I.7.
  - R1 §7 khớp R7 I.7: Reports trỏ Google Drive, slide trỏ Canva.
  - Đã bỏ ba dòng bản build trên máy nhóm khỏi R6 Table 1 và R7 VII.1.
  - R7 #18 lên **Đạt**.
- **Điểm mới: 101,5/124 = 81,9 %.** R7 #11 (tag trùng bản bảo vệ) vẫn Cần sửa cho đến khi gắn tag cho bản bảo vệ.
