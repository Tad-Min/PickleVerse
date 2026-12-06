# Review lần 4 – Reports 1–7 (Word_V3, v3.3–v3.4) theo checklist SEP490 · SET490 – 06/12/2026

**Bản được review:** 7 file `Doc/Project_report/Word_V3/SEP490_Report1…7_*.docx` trên nhánh `docs/reports-v3.3` @ 211e916 (PR #13). R3 ở v3.3; R1, R2, R4, R5, R6 ở v3.4; R7 không có Record of Changes.

**Tài liệu đối chiếu:**
- Workbook Test Cases 2.8 và Unit Test 2.2.
- Repo và GitHub: main @ 63fb2b7; tag `v0.8.1`, `Android` và `Window` cùng trỏ 03ac51e; PR #13 mở, check run 154 xanh, chưa có review.
- Ô ghi **(repo)** là dữ kiện kiểm trên repo hoặc GitHub, không lấy từ report.

**Cách chấm:** Đạt = 1, Cần sửa = 0,5, Không đạt = 0.

**Quét tự động:**
- Không còn chữ màu xanh của template hay `<<Sample>>`.
- Số hình và số bảng liên tục ở cả 7 report.
- Cả 7 file mở được bằng Word.

**So với review lần 3:** lần này chỉ R3 không đổi. Các mục được sửa từ review 3 có ghi **[đã sửa]**.

---

## Report 1 – Project Introduction

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: tên đề tài, link repo, bản chạy, thư mục tài liệu | Đạt | Tên trùng phiếu; Table 1 có repo, "https://tad-min.io.vn", "…/releases/tag/v0.8.1", "…/releases/tag/Android" và thư mục tài liệu. Ghi chú baseline có "run 150, which deployed main @ 63fb2b7" và "TC-N10 on the Android APK" [đã sửa] | |
| 2 | §2: mỗi người một mảng chính | Đạt | "Each member has one main area" (Table 2) | |
| 3 | §3: PB có nguyên nhân, hậu quả, minh chứng; chưa nêu giải pháp | Đạt | Table 4: PB-01…PB-03 có Cause, Impact, Evidence | |
| 4 | Context diagram | Đạt | "one process (0) with no internal detail, and each arrow is a flow of data" (Hình 1) | |
| 5 | §4: giải pháp và giá trị kỳ vọng | Đạt | Table 5 có cột "Expected value" | |
| 6 | §5: MVP, WF, loại trừ có lý do, ngưỡng ở R3 §7 | Đạt | Cột "MVP / Extension"; WF-01…WF-04; mỗi LI có "Reason:" | |
| 7 | §6: OBJ đo kiểm được trong kỳ | Cần sửa | OBJ-03 cần "≥ 30 FPS on the reference Android phone", nhưng R2 Table 6 ghi "Reference PC and reference phone of NFR-02 not yet confirmed" | Chốt máy tham chiếu và lịch đo, hoặc đổi điều kiện đo. |
| 8 | §7: chỉ thứ bàn giao thật | Đạt | Table 10: Reports "Google Drive https://drive.google.com/…", slide "https://www.canva.com/…", workbook "Doc/Project_report/Report_v2" [đã sửa] | |
| 9 | §8: 4–6 gói, mỗi gói một lead | Cần sửa | WP3 "(WBS 6, 8, 10.2)" và WP4 "(WBS 7, 10, 15)": mục 10.2 nằm trong cả hai gói | Bỏ 10.2 khỏi một gói. |
| 10 | §10: khác biệt có lý do và ngày GVHD đồng ý | Đạt | Mọi dòng có ngày; Beta test "03/12/2026"; Membership statistics "agreed before it was built and implemented on 03/12/2026 ‖ … ‖ 13/11/2026" [đã sửa] | |
| 11 | Xóa hướng dẫn xanh, Sample | Đạt | Quét không thấy | |
| 12 | Record of Changes | Đạt | Có dòng "v3.4 – Baseline note with the CI runs 148 and 150…" | |
| 13 | Mã định danh khớp | Đạt | TC-N01, TC-N05, TC-N11, TC-F14-02, BR-23/24/31 khớp R3 và workbook 2.8 | |
| 14 | Hình, ký pháp, nguồn trong repo | Cần sửa | "Source: r1_context.svg" nhưng file không có trong repo **(repo)**. §9 ghi các diagram UML "written in PlantUML", trong khi R2 Table 6 ghi kiến trúc, ERD, sequence, state machine vẽ bằng "Python with Pillow" | Đưa SVG vào repo và sửa câu ở §9. |
| 15 | Khai báo AI | Đạt | "With Anthropic Claude Code (Report 2 §8)" | |

**R1: 12 Đạt, 3 Cần sửa, 0 Không đạt → 90,0 %.**

## Report 2 – Project Management Plan

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: OBJ; QO có ngưỡng và nguồn số liệu | Đạt | "defined in Report 1 §6"; QO-01…QO-08 có Threshold và Data source | |
| 2 | §2: ước lượng, so với năng lực | Đạt | "totals 333 person-days … capacity … 280 person-days" | |
| 3 | §3: iteration có ngày, demo; Gantt có mốc nộp | Cần sửa | Gantt vẫn ghi "the status date of the schedule (25/11/2026)"; It-5 vẫn liệt kê "Open: … Unity tests in CI; … Android device test" | Vẽ lại Gantt theo ngày trạng thái mới, cập nhật Open của It-5. |
| 4 | §4: một D mỗi dòng; người review khác người làm | Đạt | "every row has exactly one D, and the reviewer is never the doer" | |
| 5 | §5: công cụ dùng thật; AI có tên và mục đích | Đạt | Testing có "Playwright"; Devices ghi "the Android smoke test TC-N10 passed on 06/12/2026 (R-06)" [đã sửa] | |
| 6 | §6: ≤ 8 rủi ro đủ thuộc tính; có rủi ro AI | Đạt | 8 rủi ro đủ 4 thuộc tính; có "R-04 (AI)" | |
| 7 | §7: DoD, review, cổng CI đúng thực tế | Đạt | "#12 … was the first pull request merged under the ruleset, after the approval of Nguyễn Gia Huy on 06/12/2026"; "these jobs are now CI gates of main" [đã sửa] | |
| 8 | §8: bảng AI có dấu vết kiểm chứng | Cần sửa | Dòng "Requirements writing" và "Diagrams / documents" chỉ ghi "Text read in full…", không trỏ dấu vết nào | Ghi file review hoặc PR làm dấu vết. |
| 9 | §9: tên nhánh, bảo vệ main, tag mỗi lần nộp | Cần sửa | Ruleset và tag release là thật: "tagged v0.8.1 … and Android …, both on main @ 03ac51e" **(repo)**. Nhưng quy tắc "feature/<item-id>-<short-name> or fix/<defect-id>" không khớp nhánh thật của PR #12 và PR #13 **(repo)**; chưa có tag cho các lần nộp trước ("the Review 2 package retrospectively") | Ghi quy tắc tên nhánh đúng thực tế và tạo tag cho các lần nộp. |
| 10 | §10 khớp R1 §7; §11 là link bản ghi do công cụ sinh | Đạt | M08 "smoke test TC-N10 of the APK passed on 06/12/2026…"; "corrected as v3.3 – v3.4 on 06/12/2026"; §11 "GitHub pull requests #2–#9, #12 and #13" [đã sửa] | |
| 11 | Xóa hướng dẫn xanh, Sample | Đạt | Quét không thấy | |
| 12 | Record of Changes | Đạt | Dòng v3.4 có "Review 3 corrections…" và "Tag v0.8.1…" | |
| 13 | Mã định danh khớp | Đạt | WBS, FE, QO khớp R1 và R5 | |
| 14 | Hình, nguồn | Cần sửa | Gantt (Hình 1) vẫn lấy ngày trạng thái 25/11/2026 | Vẽ lại Gantt. |
| 15 | Khai báo AI | Đạt | Table 8 | |

**R2: 11 Đạt, 4 Cần sửa, 0 Không đạt → 86,7 %.**

## Report 3 – Software Requirement Specification (không đổi so với review 3)

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: phạm vi, thuật ngữ, context | Đạt | "the four core workflows WF-01 to WF-04 of Report 1 §5"; có Table 1 và Hình 1 | |
| 2 | §2: actor là vai trò, hệ thống ngoài, tác nhân thời gian | Đạt | Có ba "External system" và "Background workers ‖ Time actor" | |
| 3 | §3: mỗi BR một câu, không có yêu cầu giao diện | Cần sửa | BR-17 "Shot keys: J drive (and serve), K dink…"; BR-58 "the client shows a lock"; BR-62 "Clients check their session every 3 seconds"; BR-28, BR-58, BR-66 viết nhiều câu | Mỗi BR một câu; chuyển phần giao diện sang FR, UI hoặc NS. |
| 4 | §4.1: nhánh ngoại lệ ở điểm rẽ | Cần sửa | Hình 8: "Validate reporter and target (BR-41)" không có nhánh bị từ chối **(repo)** | Thêm nhánh từ chối của BR-41. |
| 5 | §4.2: exception dẫn BR | Cần sửa | "E2 – Resend is requested within 60 seconds…: HTTP 429 and MSG10" và "E2 – Resend within 60 seconds: MSG10" không dẫn BR | Ghi BR-03 vào từng exception. |
| 6 | §4.3: FR một ý; Must có G/W/T; ma trận quyền | Cần sửa | FR-29 gồm "search accounts, assign roles, verify e-mails, apply or revoke sanctions and reset progress, and shall audit"; FR-31 và FR-32 gộp nhiều ý | Tách FR-29, FR-31, FR-32. |
| 7 | §4.4: guard là BR; chuyển bị cấm | Cần sửa | Guard của TR-02 "A trial was played" và TR-03 "Another attempt of the player was started" không có BR; hai chuyển bị cấm ("cannot become Active again", "cannot return to PLAYING") không dẫn BR | Gắn BR cho mọi guard và chuyển bị cấm. |
| 8 | §4.6: AI có ngưỡng đo | Cần sửa | AI-04: "No accuracy threshold against expert data has been set yet" | Đặt ngưỡng đo được, hoặc ghi rõ không đo trong release 1.0. |
| 9 | §5: UI gắn FR; screen flow khớp ma trận | Cần sửa | UI-13 có FR "–"; trang thống kê thành viên có trong ma trận ("View membership statistics") nhưng chưa có mã UI | Cấp mã UI cho trang thống kê thành viên. |
| 10 | §6: External Interfaces khớp context | Đạt | "Each row of Table 17 matches an arrow of the context diagram" | |
| 11 | §7: NFR đủ thuộc tính | Đạt | NFR-01…NFR-08 đủ 4 cột | |
| 12 | §8: ràng buộc có nguồn | Đạt | C-01…C-08 có Source | |
| 13 | §9: BR đủ; Must FR có UC; ô trống giải thích | Đạt | "every Must FR has at least one use case"; ô UI trống của BR-37 có giải thích | |
| 14 | Xóa hướng dẫn xanh, Sample | Đạt | Quét không thấy | |
| 15 | Record of Changes | Đạt | Dòng v3.3 | |
| 16 | Mã định danh khớp | Đạt | UC-01…UC-79, FR-01…FR-35 khớp R4, R5 và workbook 2.8 | |
| 17 | Hình, bảng, nguồn | Cần sửa | Không có `r1_context.svg` trong repo **(repo)**; 52 bảng nhưng chỉ 20 chú thích, 31 bảng đặc tả UC không có số Table | Đưa SVG vào repo; đánh số các bảng đặc tả UC. |
| 18 | Khai báo AI | Đạt | Dẫn Report 2 §8 | |

**R3: 10 Đạt, 8 Cần sửa, 0 Không đạt → 77,8 %.**

## Report 4 – Software Design Document

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1.1: đồng bộ hay bất đồng bộ | Cần sửa | Chỉ client và AI service ghi "synchronous/asynchronous"; kênh dedicated server → Web API và Web API → PostgreSQL, Redis, S3 không ghi | Ghi cho mọi kênh. |
| 2 | §1.2: deployment khớp thực tế và R6 §2 | Đạt | "run 150 deployed main @ 63fb2b7, the merge of pull request #12, on 06/12/2026, which staging runs now" khớp R6 §2.2 C và run 150 **(repo)** [đã sửa] | |
| 3 | §1.3: ADR đủ trường | Cần sửa | ADR-02 có "Rejected alternatives ‖ One server process hosting many matches; a managed game-server service" nhưng không nêu lý do loại | Thêm lý do loại. |
| 4 | §1.4–1.5: phiên bản, cây package | Đạt | "build/tree.py on 03/12/2026" | |
| 5 | §2.1: ERD khái niệm không có khóa | Cần sửa | Table 13 có cột "Key columns" | Chuyển cột khóa sang §2.2. |
| 6 | §2.2–2.3: PK, FK, UNIQUE | Đạt | "57 tables, 393 columns, 86 foreign keys, 20 UNIQUE constraints…" | |
| 7 | §3.1: class diagram ghi BR | Đạt | Table 17 có cột BR | |
| 8 | §3.2: sequence diagram | Đạt | 5 tương tác | |
| 9 | §3.3: xử lý đầu vào xấu, flowchart | Cần sửa | Có pseudocode đánh số và độ phức tạp, nhưng không có xử lý đầu vào xấu hay flowchart | Bổ sung. |
| 10 | §3.4–3.6: link API, UI, AI | Cần sửa | "Swagger/OpenAPI documentation is produced by the API itself", không có link; Hình 31 lấy ảnh "…/Report/screenshots/45_admin_moderation.png" (thư mục v1) | Thêm link OpenAPI, chụp lại Hình 31. |
| 11 | §4: ma trận có Class/Service, Entity | Cần sửa | Không có cột BR/UC; FR-32 có "Membership statistics page" nhưng entity chỉ "GameMatches" | Thêm cột BR/UC và entity MembershipOrders. |
| 12 | Xóa hướng dẫn xanh, Sample | Đạt | Quét không thấy | |
| 13 | Record of Changes | Đạt | Dòng v3.4 có "Run 150 deployed main @ 63fb2b7" | |
| 14 | Mã định danh khớp | Đạt | FR, UI, ADR khớp R3 | |
| 15 | Hình, nguồn | Cần sửa | Hình 31 lấy ảnh thư mục v1 | Chụp lại. |
| 16 | Khai báo AI | Đạt | Dẫn Report 2 §8 | |

**R4: 9 Đạt, 7 Cần sửa, 0 Không đạt → 78,1 %.**

## Report 5 – Test Documentation

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: lệnh chạy toàn bộ test | Cần sửa | "There is no single command yet" | Thêm script chạy toàn bộ test trên máy local. |
| 2 | §2: TC có owner, type | Cần sửa | Table 2 không có cột Owner và Type | Thêm hai cột. |
| 3 | §2: test cho mọi BR và chuyển trạng thái | Cần sửa | "8 not covered (BR-01, BR-02, …)"; "forbidden transitions 7 of 12 covered, 2 partly covered and 3 not covered" | Viết test cho các BR và chuyển còn thiếu. |
| 4 | §2: kỹ thuật đúng; test do AI sinh đã rà soát | Cần sửa | R5 không ghi test nào do AI soạn và ai rà soát | Ghi rõ. |
| 5 | §2: Commitment đủ 7 test mỗi tính năng | Đạt | "All 18 features have at least 7 test cases and the full mix…" | |
| 6 | Unit Test đủ sheet | Cần sửa | Chỉ 10 sheet UT-01…UT-10 cho 66 BR, 17 chuyển và 3 thuật toán | Thêm sheet. |
| 7 | Workbook trong repo; Cover có phiên bản | Cần sửa | Cover "2.8", "06/12/2026". Bản 2.8 và Unit Test 2.2 chỉ có trên nhánh của PR #13 (chưa được duyệt); main @ 63fb2b7 vẫn là 2.7 và 2.1 **(repo)** | Merge PR #13. |
| 8 | §3: số liệu từ Test Statistics, Test Runs có link CI | Đạt | "v2.8 (recalculated on 06/12/2026)"; EV-39 có link run 148 | |
| 9 | §3: các ngưỡng syllabus | Đạt | 224 ≥ 116 test case; 92,3 %; 94,4 %; "Automated in CI ‖ 50.0% ‖ 67.7% ‖ Yes"; 79 use case; "Run 150, the first run of main with these jobs, passed every job" [đã sửa] | |
| 10 | §4: lý do chấp nhận lỗi mở | Cần sửa | 0 Critical và 1 Major đang mở; Table 8 chỉ có cột Impact | Thêm lý do chấp nhận. |
| 11 | §5: mọi NFR có kết quả | Cần sửa | NFR-01 "Not run"; NFR-07 "Windows 10 and Android 8.0 not tried"; độ chính xác của NFR-04 chưa đo | Đo, hoặc ghi Không đạt. |
| 12 | §6: kịch bản demo | Cần sửa | DS-01b, DS-03a "Pending"; "the supervisor has not yet witnessed a run" | Chạy với GVHD. |
| 13 | §7: phủ theo điều kiện | Đạt | "Coverage is counted by the conditions that a passed test case checks" | |
| 14 | Xóa hướng dẫn xanh, Sample | Đạt | Quét không thấy | |
| 15 | Record of Changes | Đạt | Dòng v3.4 có "Run 150 on main (§3); OBJ-02 partly met (§6). Tag v0.8.1…" | |
| 16 | Mã định danh khớp | Đạt | 224 TC ID khớp workbook 2.8 | |
| 17 | Hình, bảng | Đạt | 11 bảng có số | |
| 18 | Khai báo AI | Đạt | Dẫn Report 2 §8 | |

**R5: 9 Đạt, 9 Cần sửa, 0 Không đạt → 75,0 %.**

## Report 6 – Software User Guides

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: link artefact mở được, tag | Đạt | Mỗi artefact có phiên bản/tag và link (ví dụ "…/tree/main/src/Backend", "…/releases/tag/v0.8.1", Google Drive cho Reports), mở được không cần đăng nhập **(repo)**; ba bản build trên máy nhóm đã bỏ; link Canva "/edit" giữ theo quyết định của nhóm [đã sửa] | |
| 2 | §2: bước cài đặt kèm lệnh | Cần sửa | A.1 "Copy the Windows release folder (PickleVerse_Windows)", không nói tải Pickleverse.zip | Sửa A.1. |
| 3 | §2: script reset | Cần sửa | Reset chỉ thao tác tay, không dẫn `scripts/reset-development-database.sh` **(repo)** | Dẫn script. |
| 4 | §2: kiểm tra cài đặt; thử máy sạch có ngày | Đạt | "The installation was tried on a clean machine on 03/12/2026"; "Check that the installation succeeded…" [đã sửa] | |
| 5 | §2 khớp R4 §1.2 | Đạt | Cùng các bước, migration và run 150 | |
| 6 | §3: mỗi WF đủ nội dung | Đạt | "Who and when", các bước, "Expected result", "Common errors" | |
| 7 | §3: ảnh dữ liệu demo | Đạt | "the figures are sample data" | |
| 8 | §4: vận hành | Đạt | Giám sát, sao lưu, cập nhật | |
| 9 | §5: lỗi lấy từ thực tế | Cần sửa | Không dòng nào gắn với sự cố hay defect thật | Gắn với defect. |
| 10 | Xóa hướng dẫn xanh, Sample | Đạt | Quét không thấy | |
| 11 | Record of Changes | Đạt | Dòng v3.4 có "installation on a clean machine on 03/12/2026", "Tag v0.8.1" | |
| 12 | Mã định danh khớp | Đạt | Khớp | |
| 13 | Hình, nguồn | Cần sửa | Ghi "drawn from r1_context.svg" nhưng file không có trong repo **(repo)** | Đưa SVG vào repo. |
| 14 | Khai báo AI | Đạt | Dẫn Report 2 §8 | |

**R6: 10 Đạt, 4 Cần sửa, 0 Không đạt → 85,7 %.**

## Report 7 – Final Report và Software Product

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | Abstract | Đạt | Đủ bốn ý; "217 passed, 3 failed and 15 are pending", "159 of the test cases (67.7%)"; "no research component" | |
| 2 | Thứ tự chương | Đạt | I → VIII | |
| 3 | Cập nhật theo sản phẩm cuối | Đạt | II §5 "TC-N10 passed on 06/12/2026"; VIII.1 "only the Android smoke test TC-N10 was run (EV-40…)"; VIII.4 "the only recorded review is the approval of pull request #12" [đã sửa] | |
| 4 | Bỏ RoC, đánh số, tham chiếu chéo | Đạt | Không còn RoC; hình và bảng đánh số liên tục; "Chapter …" | |
| 5 | Chương IV | Đạt | "Not applicable" | |
| 6 | VIII.1: link minh chứng | Cần sửa | Minh chứng chỉ là mã EV và TC | Thêm link. |
| 7 | VIII.2: 2–3 giới hạn | Cần sửa | Table 83 có 4 giới hạn | Gộp còn 2–3. |
| 8 | VIII.3 | Đạt | "The declaration is the same as the policy" | |
| 9 | VIII.4: bảng đóng góp | Cần sửa | Cột PR và issue đã cập nhật ngày 06/12 [đã sửa]. Nhưng cột Commits tính tại "154da85" (Huy 247, Đạt 142), khác II §9 ("444 commits: 258 … 146") | Sinh lại cột Commits tại cùng commit với II §9. |
| 10 | References | Đạt | [1]–[15] đều được trích, cùng một kiểu | |
| 11 | Tag trùng bản bảo vệ | Cần sửa | Tag v0.8.1 trỏ đúng commit build của release ứng viên **(repo)**. Nhưng bản bảo vệ chưa có tag: "Release 1.0 will be tagged v1.0 on the commit used at the defence" | Gắn tag cho bản bảo vệ khi chốt build. |
| 12 | Xóa hướng dẫn xanh, Sample | Đạt | Quét không thấy | |
| 13 | Hình, nguồn | Cần sửa | Thiếu SVG; ảnh UI-48 ở V §3.5 lấy từ thư mục v1 | Bổ sung SVG, chụp lại ảnh. |
| 14 | Khai báo AI | Đạt | VIII.3 | |
| 15 | Mỗi mã một nghĩa | Đạt | TR-08, TR-15 đã tách | |
| 16 | Bảng thuật ngữ hợp nhất | Cần sửa | Chỉ có từ viết tắt; "SM ‖ State machine of Report 4 v1.7" trỏ sai chỗ | Gộp thuật ngữ III §1, sửa dòng SM. |
| 17 | Phạm vi, WF khớp | Đạt | WF-01…04 khớp ở các chương | |
| 18 | Deliverables I.7 = II.10 = VII.1 | Đạt | Reports (Google Drive) và slide (Canva) giống nhau ở I.7 và VII.1; ba bản build trên máy nhóm đã bỏ [đã sửa] | |
| 19 | VIII.1 khớp VI và Abstract | Đạt | VI §6 "OBJ-02 is partly met" khớp VIII.1 "Partly met" và Abstract "two are partly met and three are not met" [đã sửa] | |
| 20 | NFR III khớp VI | Đạt | Ngưỡng chép nguyên | |
| 21 | External Interfaces khớp | Đạt | Khớp ở cả ba chỗ | |
| 22 | State machine khớp class | Cần sửa | SM-11 không có class ở chương V | Thêm class diagram cho moderation. |
| 23 | UI khớp ảnh VII | Cần sửa | Trang thống kê thành viên (Hình 104) chưa có mã UI | Cấp mã UI. |
| 24 | Nhánh alt có TC | Cần sửa | Không có TC cho "refused admission" và đơn PayOS bị hủy/hết hạn | Thêm TC. |
| 25 | Deployment, tech stack khớp | Đạt | Khớp; run 150 ở cả V và VII | |
| 26 | IV ↔ ADR ↔ TC | Đạt | Không áp dụng | |
| 27 | AI khớp chính sách và rủi ro | Đạt | Có R-04 | |
| 28 | Chuỗi truy vết đủ | Cần sửa | Chuỗi tách ở III §9, V §4, VI §7; VI §7 không có cột UC, UI, Class, Entity | Thêm bảng đủ chuỗi. |

**R7: 18 Đạt, 10 Cần sửa, 0 Không đạt → 82,1 %.**

---

## Danh sách vấn đề theo mức ảnh hưởng

### Nghiêm trọng
Không còn.

### Lớn
1. **PR #13 chưa merge:** check run 154 đã xanh, nhưng chưa có ai duyệt. Main thiếu `Word_V3`, workbook Test Cases 2.8 và Unit Test 2.2 (R5 mục 7).
2. **R5 còn kết quả chưa có:**
   - NFR-01, NFR-04 (độ chính xác) và NFR-07 (Windows 10, Android 8.0) chưa đo.
   - DS-01b và DS-03a còn Pending; GVHD chưa xem demo.
   - 8 case giao diện chưa chạy, trong đó có luồng chính của F04.
   - 18 lỗi mở chưa có lý do chấp nhận.
3. **Phủ test còn thiếu:** 8 BR chưa có test; 3 chuyển bị cấm chưa có test và 2 chuyển chỉ phủ một phần; 2 nhánh alt chưa có TC.
4. **Thiếu `r1_context.svg`** trong repo (R1, R3, R6, R7).
5. **Tag:**
   - Bản bảo vệ chưa có tag (R7 #11); tag này chỉ tạo được khi chốt build.
   - Chưa có tag cho các lần nộp trước.
   - Quy tắc tên nhánh `feature/…`, `fix/…` không khớp nhánh thật (R2 §9).
6. **R7 VIII.4:** cột Commits tính tại 154da85, lệch với II §9.

### Nhẹ
7. **Mới – câu về tag:** "published on 05/12/2026 with the tags v0.8.1 and Android" (R1 §1, R2 M08, R5 §3, R6 §1 và các bản chép ở R7). Ngày 05/12 bản Windows còn mang tag `Window`; `v0.8.1` mới gắn ngày 06/12. Chính câu kế tiếp ở R1 và R6 cũng ghi như vậy.
8. **Mới – link ở R6 Table 1 (và R7 VII.1):**
   - Cột phiên bản ghi "main @ 03ac51e", nhưng link trỏ `…/tree/main/…`, tức nhánh main hiện tại (63fb2b7), không phải bản release.
   - Dòng Database script trỏ `…/tree/main/src`, không trỏ tới `src/Database.sql`.
9. **R3:** BR nhiều câu và có chi tiết giao diện; FR gộp nhiều ý; exception E2 không dẫn BR-03; Hình 8 thiếu nhánh BR-41; guard của TR-02, TR-03 không có BR; AI-04 chưa có ngưỡng; trang thống kê thành viên chưa có mã UI; 31 bảng đặc tả UC chưa đánh số.
10. **R4:** §1.1 thiếu đồng bộ/bất đồng bộ cho một số kênh; ADR-02 thiếu lý do loại; ERD khái niệm còn cột khóa; §3.3 thiếu xử lý đầu vào xấu; không có link OpenAPI; Hình 31 dùng ảnh cũ; §4 thiếu cột BR/UC.
11. **R2:** Gantt còn ngày trạng thái 25/11; danh sách Open của It-5 đã cũ; hai dòng ở §8 không có dấu vết kiểm chứng.
12. **R1:** WBS 10.2 tính hai lần; OBJ-03 phụ thuộc điện thoại tham chiếu chưa chốt; câu "PlantUML" ở §9.
13. **R5:** chưa có lệnh chạy toàn bộ test; Table 2 thiếu cột Owner và Type; workbook Unit Test chỉ có 10 sheet; chưa nêu việc rà soát test do AI soạn.
14. **R6:** bước A.1 chưa dẫn Pickleverse.zip; không dẫn script reset; troubleshooting không gắn với sự cố thật.
15. **R7:** VIII.2 có 4 giới hạn; VIII.1 không có link minh chứng; bảng thuật ngữ chỉ có viết tắt; SM-11 không có class; trang thống kê thành viên chưa có mã UI; 2 nhánh alt chưa có TC; chuỗi truy vết bị tách.

---

## Đánh giá toàn diện

| Report | Đạt | Cần sửa | Không đạt | Điểm | Review 3 (lúc review) |
|---|---|---|---|---|---|
| R1 | 12 | 3 | 0 | 90,0 % | 83,3 % |
| R2 | 11 | 4 | 0 | 86,7 % | 80,0 % |
| R3 | 10 | 8 | 0 | 77,8 % | 77,8 % |
| R4 | 9 | 7 | 0 | 78,1 % | 78,1 % |
| R5 | 9 | 9 | 0 | 75,0 % | 75,0 % |
| R6 | 10 | 4 | 0 | 85,7 % | 71,4 % |
| R7 | 18 | 10 | 0 | 82,1 % | 76,8 % |
| **Tổng (124 mục)** | **79** | **45** | **0** | **101,5 / 124 = 81,9 %** | 77,4 % |

**Kết luận: đạt có điều kiện, 81,9 %.**
- Không còn mục Không đạt; mọi ngưỡng của syllabus ở R5 Table 4 đều đạt.
- Còn 45 mục Cần sửa.
- Bốn việc nâng điểm nhiều nhất:
  1. Merge PR #13.
  2. Chạy DS-01b, DS-03a, 8 case giao diện và các NFR còn thiếu, có GVHD xem.
  3. Bổ sung test cho 8 BR, các chuyển bị cấm và 2 nhánh alt.
  4. Đưa `r1_context.svg` vào repo.
- Các mục Nhẹ ở R3 và R4 chủ yếu là sửa văn bản và bảng.

---

## Đã sửa sau review 4 (06/12/2026, sau khi PR #13 được merge)
- **Vấn đề 7 – câu về tag:**
  - R1 §1, R6 §1 và các bản chép ở R7: "published on 05/12/2026, whose packages are tagged v0.8.1 (Windows) and Android (APK) on main @ 03ac51e".
  - R5 §3 (và R7): "its packages are tagged v0.8.1 (Windows, since 06/12/2026) and Android (APK)".
  - R2 M08 và trạng thái ở §9 (và R7): ghi rõ ngày 05/12 là tag Window, từ 06/12 là v0.8.1.
- **Vấn đề 8 – link ở R6 Table 1 và R7 VII.1:**
  - Sáu dòng (mã nguồn, test, database) trỏ tới tag `v0.8.1`, ví dụ "…/tree/v0.8.1/src/Backend".
  - Dòng database trỏ "…/blob/v0.8.1/src/Database.sql".
  - Tất cả đều mở được không cần đăng nhập.
  - Cột phiên bản ghi "Tag v0.8.1 (main @ 03ac51e)".
- **Record of Changes:** ghi thêm vào dòng v3.4 của R1, R2, R5 và R6.
- **Điểm không đổi: 101,5/124 = 81,9 %.** Hai vấn đề này là lỗi nhẹ, không làm đổi kết quả mục nào.
- **Nơi lưu sửa đổi:** nhánh `fix/report-tag-links`, tạo từ main @ e9bee91 (sau khi PR #13 được merge).
