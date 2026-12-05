# Review lần 2 – Reports 1–7 (Word_V3, v3.2) theo checklist SEP490 · SET490 – 05/12/2026

**Bản được review:** 7 file `Word_V3/SEP490_Report1…7_*.docx`, bản v3.2 ngày 05/12/2026 (tối).

**Tài liệu đối chiếu:**
- `Report_v2/SEP490_Report5_Test_Cases.xlsx` (Cover 2.5) và `SEP490_Report5_Unit_Test.xlsx` (Cover 2.2).
- Template SEP490 v2, phiếu đăng ký, BM04 và Student Guide.
- Repo và GitHub tại `origin/main @ 03ac51e`, dùng cho các mục checklist bắt mở link, đối chiếu mã nguồn và tag. Những ô ghi **(repo)** là dữ kiện kiểm trong repo hoặc trên GitHub, không lấy từ report.

**Cách chấm:** Đạt = 1 điểm, Cần sửa = 0,5, Không đạt = 0.

**Quét tự động:**
- Không có chữ màu xanh 0000FF của template, không có chuỗi `<<`/`Sample`.
- Số hình và số bảng liên tục ở cả 7 report.
- Các file mở được bằng Word (R1 18 trang, R2 19, R3 71, R4 57, R5 35, R6 47, R7 223).

So với lần review trước (v3.0, 68,1 %), những điểm đã được sửa có đánh dấu **[đã sửa]** trong cột Bằng chứng.

---

## Report 1 – Project Introduction

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: tên đề tài đúng phiếu; link mở được | Đạt | Tên đề tài trùng phiếu §3.1. Table 1: "installed from Pickleverse.zip and the Android client from PickleVerse.apk of the GitHub release PickleVerseV0.8.1". Các link trả HTTP 200 **(repo)** [đã sửa] | |
| 2 | §2: mỗi người một mảng chính | Đạt | "Each member has one main area" (Table 2) | |
| 3 | §3: 2–4 PB có nguyên nhân, hậu quả, minh chứng; chưa nêu giải pháp | Đạt | Table 4 có PB-01…PB-03; "described in §4" | |
| 4 | Context diagram: một hộp đen, mũi tên ghi dữ liệu | Đạt | Hình 1: process 0, ví dụ mũi tên "verification and password-reset codes" | |
| 5 | §4: mỗi PB có giải pháp và giá trị kỳ vọng | Đạt | Table 5 có cột "Expected value" | |
| 6 | §5: MVP, WF, loại trừ có lý do, ngưỡng ở R3 §7 | Cần sửa | LI-12: "The Android build has no video picker", trong khi release V0.8.1 có commit 4dab135 thêm VideoPicker **(repo)** | Cập nhật LI-12 theo release. |
| 7 | §6: OBJ đo kiểm được trong kỳ | Cần sửa | OBJ-03: "≥ 30 FPS on the reference Android phone", trong khi R2 Table 6 ghi "no Android test phone yet" | Đổi điều kiện đo hoặc nêu kế hoạch có điện thoại. |
| 8 | §7: chỉ thứ bàn giao thật | Cần sửa | Dòng Test suite: "Test Cases and Unit Test workbooks ‖ src/Testing", nhưng workbook nằm ở `Doc/Project_report/Report_v2`. APK đã ghi đúng [đã sửa] | Sửa vị trí workbook. |
| 9 | §8: 4–6 gói, mỗi gói một lead | Cần sửa | "WP3 … (WBS 6, 8, 10.2)" và "WP4 … (WBS 7, 10, 15)": mục 10.2 tính hai lần | Bỏ 10.2 khỏi một gói. |
| 10 | §10: mọi khác biệt có lý do và ngày GVHD đồng ý | Cần sửa | Dòng "Beta test" để trống ngày; dòng "Membership statistics" ghi "13/11/2026" cho tính năng có "since 03/12/2026" | Điền và kiểm lại ngày đồng ý. |
| 11 | Xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 12 | Record of Changes | Đạt | Có dòng "v3.1 – Corrections after the checklist review…" | |
| 13 | Mã định danh khớp | Đạt | BR-23/24/31, NFR, TC-N01, TC-F14-02 khớp R3/R5 | |
| 14 | Hình/bảng, ký pháp, nguồn trong repo | Cần sửa | "Source: r1_context.svg", nhưng file này không có trong repo **(repo)**. §9 viết "diagrams written in PlantUML" | Đưa file SVG vào repo và sửa câu §9. |
| 15 | Khai báo AI | Đạt | Dòng v3.0 và v3.1 dẫn "Report 2 §8" | |

**R1: 9 Đạt, 6 Cần sửa, 0 Không đạt → 80,0 %.**

## Report 2 – Project Management Plan

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: dẫn OBJ; QO có ngưỡng và nguồn số liệu | Đạt | "defined in Report 1 §6"; Table 1 có QO-01…08 | |
| 2 | §2: task từ WP, phương pháp, so với năng lực | Đạt | "by analogy … 333 person-days … 280" | |
| 3 | §3: iteration có ngày và demo; Gantt có mốc | Cần sửa | "the red line marks the status date of the schedule (25/11/2026)"; It-6 vẫn ghi "committee review of the reports (v2.2)" | Vẽ lại Gantt và cập nhật It-6. |
| 4 | §4: một người làm chính; review khác người làm | Đạt | "every row has exactly one D, and the reviewer is never the doer" | |
| 5 | §5: công cụ dùng thật; AI có tên và mục đích | Cần sửa | Còn câu thừa "formerly planned for the load test (NFR-03)"; dòng công cụ vẽ chưa có công cụ vẽ SVG | Xóa câu thừa và cập nhật dòng công cụ vẽ. |
| 6 | §6: ≤ 8 rủi ro đủ thuộc tính, có rủi ro AI | Cần sửa | R-07 mở đầu "Schema changes are not deployed: the pipeline copies Database.sql…", nhưng câu cuối lại ghi "since f009a01 (05/12/2026) the deployment applies the versioned migrations" (mâu thuẫn trong cùng một ô) | Viết lại R-07 theo pipeline có migration. |
| 7 | §7: DoD, review, cổng CI đúng thực tế | Đạt | "#9 … was merged on 05/12/2026 without a recorded review"; "the EditMode job and the seven groups are not CI gates of main" [đã sửa] | |
| 8 | §8: bảng AI có người kiểm và dấu vết; danh sách không dùng AI | Cần sửa | Dòng "Requirements writing" và "Diagrams / documents" chỉ ghi "Text read in full" | Ghi dấu vết kiểm chứng (file review, commit). |
| 9 | §9: tên nhánh, bảo vệ main, tag mỗi lần nộp là tên thật | Không đạt | "Main is not protected by a branch rule"; không có tag cho từng lần nộp; "the folder of v2.x and v3.0 is still to be added", trong khi Report_v2 đã có trên main **(repo)** | Bật bảo vệ nhánh main, tạo tag mỗi lần nộp, sửa câu về thư mục. |
| 10 | §10 khớp R1 §7 và Student Guide; §11 do công cụ sinh | Cần sửa | Hạn M01–M10 khớp Student Guide; M08 đã cập nhật [đã sửa]. Còn M09 ghi "In progress (v2.5 of 03/12/2026)" và sổ lỗi ở §11 dừng ở "49 defects up to 25/11/2026" | Cập nhật M09 và sổ lỗi. |
| 11 | Xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 12 | Record of Changes | Đạt | Có dòng v3.1 và v3.2 | |
| 13 | Mã định danh khớp | Đạt | FE-10, WBS 13–15 khớp R1 | |
| 14 | Hình/bảng, nguồn | Cần sửa | Gantt (Hình 1) vẫn vẽ ngày trạng thái 25/11/2026 | Vẽ lại Gantt. |
| 15 | Khai báo AI | Đạt | Table 8 có dòng v3.0 và v3.1 | |

**R2: 8 Đạt, 6 Cần sửa, 1 Không đạt → 73,3 %.**

## Report 3 – Software Requirement Specification

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: phạm vi, thuật ngữ, context diagram | Đạt | "the four core workflows WF-01 to WF-04 of Report 1 §5"; có Table 1 và Hình 1 | |
| 2 | §2: actor là vai trò, có hệ thống ngoài và tác nhân thời gian | Cần sửa | Dòng Administrator vẫn có mục tiêu "label sessions" | Xóa "label sessions". |
| 3 | §3: mỗi BR một câu, có số, nguồn, loại; không có yêu cầu giao diện | Cần sửa | BR-28, BR-58, BR-66 viết nhiều câu; BR-17 "Shot keys: J drive…", BR-58 "the client shows a lock", BR-62 "Clients check their session every 3 seconds" | Tách câu, chuyển phần giao diện/kỹ thuật sang FR/UI/NS. |
| 4 | §4.1: swimlane, BR ở điểm rẽ, nhánh ngoại lệ | Cần sửa | Hình 8: bước "Validate reporter and target (BR-41)" không có nhánh bị từ chối | Thêm nhánh ngoại lệ. |
| 5 | §4.2: tên UC, đặc tả, exception dẫn BR, không tách CRUD | Cần sửa | "E2 – Resend is requested within 60 seconds…: HTTP 429 and MSG10" không nhắc BR-03 | Ghi BR vào từng exception. |
| 6 | §4.3: FR một ý, có UC/BR, Must có G/W/T, ma trận quyền | Cần sửa | FR-17, FR-29, FR-31, FR-32 gồm nhiều ý; FR-18 và FR-20 (Must) có UC "–"; còn câu "Could marks the expert-review tool" | Tách FR, gán UC, xóa câu thừa. |
| 7 | §4.4: guard là BR, có danh sách chuyển bị cấm | Cần sửa | TR-08 và TR-15 mỗi mã dùng cho hai dòng; guard "A trial was played", "Start failed" không có BR | Đánh số TR riêng và ghi BR cho mọi guard. |
| 8 | §4.5–4.6: trigger; AI có ngưỡng và xử lý khi sai | Cần sửa | AI-04: "No accuracy threshold against expert data has been set yet" | Đặt ngưỡng cho AI-04. |
| 9 | §5: UI gắn FR; screen flow khớp ma trận | Cần sửa | Screen flow admin (Hình 25) đã vẽ lại, có trang thống kê thành viên [đã sửa]. Còn UI-13 có FR "–" và ghi FE-01 trong khi lời văn nói FE-06; trang thống kê thành viên chưa có mã UI | Thêm FR cho UI-13 và mã UI cho trang thống kê. |
| 10 | §6: External Interfaces khớp context | Đạt | Photon Cloud, Gmail SMTP, PayOS khớp ba mũi tên | |
| 11 | §7: 4–8 NFR đủ thuộc tính | Đạt | NFR-01…08 đủ cột | |
| 12 | §8: ràng buộc có nguồn | Đạt | C-01…C-08 có cột Source | |
| 13 | §9: BR đủ; Must FR có UC; ô trống giải thích | Cần sửa | Văn bản viết "every Must FR has at least one use case", nhưng FR-18, FR-20 không có; ô UC của BR-33, BR-37 để "–" mà không giải thích | Thêm UC hoặc lời giải thích. |
| 14 | Xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 15 | Record of Changes | Đạt | Có dòng v3.1 | |
| 16 | Mã định danh khớp | Đạt | UC-01…79, FR-01…35 khớp R4, R5 và workbook 2.5 [đã sửa] | |
| 17 | Hình/bảng, ký pháp, nguồn | Cần sửa | 7 hình use case đã vẽ lại theo số mới [đã sửa]. Còn thiếu `r1_context.svg` trong repo; 31 bảng đặc tả UC không có số "Table" (52 bảng, 20 chú thích) | Đưa SVG vào repo, đặt số và chú thích cho bảng đặc tả. |
| 18 | Khai báo AI | Đạt | Dòng v3.1 dẫn Report 2 §8 | |

**R3: 8 Đạt, 10 Cần sửa, 0 Không đạt → 72,2 %.**

## Report 4 – Software Design Document

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1.1: trách nhiệm, công nghệ, giao thức, đồng bộ/bất đồng bộ | Cần sửa | Chỉ dòng client và AI ghi "synchronous/asynchronous" | Ghi cho mọi kênh. |
| 2 | §1.2: deployment khớp thực tế và R6 §2 | Đạt | "run 147 deployed the release candidate main @ 03ac51e … which staging runs now"; "applies the pending versioned migrations of src/Migrations" [đã sửa] | |
| 3 | §1.3: ADR đủ trường | Cần sửa | ADR-02 không nêu lý do loại phương án. ADR-04 "Single schema file src/Database.sql without migrations during development" mâu thuẫn với §1.2/§2.3 (nay có migration). Câu "All five are implemented in main @ 3a4457a" đã cũ | Bổ sung lý do, chuyển ADR-04 sang Superseded, cập nhật commit. |
| 4 | §1.4–1.5: phiên bản khớp code; cây thư mục sinh tự động | Đạt | Phiên bản khớp manifest, csproj, package.json **(repo)**; "build/tree.py on 03/12/2026" | |
| 5 | §2.1: ERD khái niệm không kiểu, khóa, bảng trung gian | Cần sửa | Hình ghi tên bảng nối, ví dụ "participates (GameMatchPlayers)"; Table 13 có cột "Key columns" | Bỏ tên bảng nối và khóa vật lý. |
| 6 | §2.2–2.3: PK/FK/UNIQUE; giải thích khác biệt schema | Đạt | "57 tables, 393 columns, 86 foreign keys…"; "The figures and tables of this section describe the 57 tables of the release"; Hình 7, 8, 10, 17 vẽ lại [đã sửa] | |
| 7 | §3.1: class diagram, tên khớp code, ghi BR | Đạt | Table 17 có cột "BR implemented" | |
| 8 | §3.2: 3–5 sequence, message thật, alt cho BR và lỗi | Đạt | 5 tương tác; "guards name the business rule" | |
| 9 | §3.3: xử lý đầu vào xấu | Cần sửa | 3 thuật toán có pseudocode và độ phức tạp, nhưng không có phần đầu vào xấu | Bổ sung phần xử lý đầu vào xấu. |
| 10 | §3.4–3.6: endpoint có FR và quyền, link đặc tả; UI có trạng thái; AI có guardrail | Cần sửa | Chỉ ghi "documentation is produced by the API itself", không có link (`/swagger` trên staging trả về admin web **(repo)**). Hình 31 dùng ảnh cũ `…/Report/screenshots/45_admin_moderation.png` | Thêm link OpenAPI và chụp lại Hình 31. |
| 11 | §4: ma trận có Class/Service và Entity | Cần sửa | Không có cột BR/UC; dòng FR-32 chỉ có entity "GameMatches" | Thêm cột và entity MembershipOrders. |
| 12 | Xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 13 | Record of Changes | Đạt | Có dòng v3.1 và v3.2 | |
| 14 | Mã định danh khớp | Đạt | FR-33…35, MSG01…89 khớp | |
| 15 | Hình/bảng, nguồn | Cần sửa | Hình 31 lấy ảnh từ thư mục v1 | Chụp lại Hình 31 từ bản release. |
| 16 | Khai báo AI | Đạt | Dòng v3.1/v3.2 dẫn Report 2 §8 | |

**R4: 9 Đạt, 7 Cần sửa, 0 Không đạt → 78,1 %.**

## Report 5 – Test Documentation

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: môi trường, lệnh chạy toàn bộ, dữ liệu, phạm vi không test | Cần sửa | "Command to run all tests ‖ There is no single command yet" | Viết một lệnh hoặc script chạy toàn bộ. |
| 2 | §2: TC có Covers, loại, level, kỹ thuật, owner; ID khớp workbook | Cần sửa | Table 2 không có cột Owner và Type. **Mới:** workbook ghi tester là chủ workflow (ví dụ 22 kết quả Component của Thuận, 17 của Đạt), trong khi sheet Test Runs ghi "EV-01 … EV-23 … by: Nguyễn Gia Huy", "EV-32 … by: Nguyễn Gia Huy" và §1 ghi "Nguyễn Gia Huy ran EV-01 to EV-23" | Thêm cột Owner/Type; thống nhất người chạy giữa Test Cases, Test Runs và §1. |
| 3 | §2: test cho WF, mọi BR, mọi chuyển kể cả bị cấm | Cần sửa | §7: "forbidden transitions 6 of 12 covered, 3 partly covered and 3 not covered"; "8 not covered" BR | Viết test cho các chuyển và BR còn thiếu. |
| 4 | §2: kỹ thuật đúng; test do AI sinh đã rà soát | Cần sửa | R5 không ghi test case nào do AI sinh và ai rà soát | Ghi rõ. |
| 5 | §2: Commitment đủ 7 test mỗi tính năng; thiếu có lý do | Cần sửa | "F02, F04, F05, F11, F12, F13, F14 have no alternative-flow test case" nhưng không nêu lý do | Thêm test hoặc lý do. |
| 6 | Unit Test: sheet cho mỗi hàm BR/chuyển trạng thái/thuật toán | Cần sửa | Chỉ có 10 sheet UT-01…10 cho 66 BR và 17 chuyển trạng thái. UT-09 đã điền đủ [đã sửa] | Bổ sung sheet. |
| 7 | Hai workbook lưu trong repo; Cover có phiên bản và ngày | Cần sửa | Cover ghi bản 2.5/2.2, ngày 05/12/2026 [đã sửa]. Nhưng bản này chưa commit; repo main vẫn chứa workbook bản 2.3/2.1 **(repo)** | Commit hai workbook (và Word_V3). |
| 8 | §3: số liệu từ Test Statistics, Test Runs có link CI, fail có lý do, so với QO | Đạt | "v2.5 (recalculated on 05/12/2026)"; Table 4 ghi 79 use case, khớp sheet [đã sửa]; Test Runs có link CI | |
| 9 | §3: ≥ 50 % tự động trong CI và các ngưỡng khác | Không đạt | "Automated in CI ‖ 50.0% ‖ 16.4% ‖ No" (đã ghi trung thực [đã sửa], nhưng ngưỡng chưa đạt) | Đưa job EditMode và 7 nhóm kiểm tra vào workflow của main. |
| 10 | §4: định nghĩa mức lỗi; lý do chấp nhận; ≤ 1 Critical, ≤ 3 Major | Cần sửa | "No decision to accept any of them for the release has been taken yet"; D-22 vẫn mô tả "Windows and Android builds show…" | Ghi lý do chấp nhận và cập nhật D-22. |
| 11 | §5: mọi NFR có kết quả | Cần sửa | NFR-01, NFR-04, NFR-07 ghi "Not run…"; NFR-05 "Running" | Đo hoặc ghi Không đạt. |
| 12 | §6: demo chính và ngoại lệ, người tham gia, so với OBJ | Cần sửa | DS-01b và DS-03a ở trạng thái "Pending"; "the supervisor has not yet witnessed a run" | Chạy với GVHD và ghi phản hồi. |
| 13 | §7: TC và kết quả; bao phủ theo điều kiện; ô trống giải thích | Đạt | "Coverage is counted by the conditions that a passed test case checks"; cột Result nêu từng điều kiện chưa kiểm [đã sửa] | |
| 14 | Xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 15 | Record of Changes | Đạt | Có dòng v3.1 và v3.2 | |
| 16 | Mã định danh khớp | Đạt | Workbook 2.5 đã dùng mã v3.0; hai case X01 ghi N/A [đã sửa] | |
| 17 | Hình/bảng | Đạt | 11 bảng có số | |
| 18 | Khai báo AI | Đạt | Dòng v3.1/v3.2 dẫn Report 2 §8 | |

**R5: 7 Đạt, 10 Cần sửa, 1 Không đạt → 66,7 %.**

## Report 6 – Software User Guides

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | §1: artefact có tag/phiên bản và link; tag trùng bản bảo vệ | Không đạt | Release, tag và APK đã đúng [đã sửa]. Nhưng dòng "Reports v3.1 … ‖  ‖" để trống vị trí; ba bản build ghi "Team PC … not in the repository"; chưa có tag v1.0; link Canva dạng "/edit" | Điền link cho mọi artefact, tạo tag v1.0, đổi link Canva sang chỉ xem. |
| 2 | §2: bước cài đặt đánh số kèm lệnh | Cần sửa | A.1 "Copy the Windows release folder (PickleVerse_Windows)" không nhắc Pickleverse.zip của release; B.1 đã sửa [đã sửa] | Sửa A.1. |
| 3 | §2: biến môi trường, tài khoản demo, seed, script reset | Cần sửa | Phần reset chỉ mô tả thao tác tay, không nêu script, dù repo có `scripts/reset-development-database.sh` **(repo)** | Dẫn script reset. |
| 4 | §2: kiểm tra cài đặt; thử máy sạch, có ngày | Không đạt | "they have not yet been tried by a person outside the team on a clean machine" | Cài thử trên máy sạch, ghi ngày. |
| 5 | §2 khớp deployment R4 §1.2 | Đạt | Cùng run 147, cùng bước migration [đã sửa] | |
| 6 | §3: mỗi WF có ai, khi nào, bước, kết quả, lỗi | Đạt | Có đủ "Who and when", các Step, "Expected result", "Common errors" | |
| 7 | §3: ngôn ngữ người dùng; ảnh dữ liệu demo | Đạt | Hình 46: "the figures are sample data" | |
| 8 | §4: giám sát, sao lưu, cập nhật | Đạt | Có đủ; bước cập nhật schema bằng migration [đã sửa] | |
| 9 | §5: lỗi lấy từ thực tế | Cần sửa | Không lỗi nào gắn với sự cố thật; còn dòng "Tải video hiện có trên bản Windows. Bản Android chưa hỗ trợ…" đã cũ | Gắn với sự cố hoặc defect thật. |
| 10 | Xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 11 | Record of Changes | Đạt | Có dòng v3.1 và v3.2 | |
| 12 | Mã định danh khớp | Đạt | Khớp | |
| 13 | Hình/bảng, nguồn | Cần sửa | Dòng "Diagram sources" trỏ "Doc/Project_report/Report/diagrams (v1.x sources)"; thiếu file SVG | Sửa vị trí nguồn. |
| 14 | Khai báo AI | Đạt | Dòng v3.1 | |

**R6: 8 Đạt, 4 Cần sửa, 2 Không đạt → 71,4 %.**

## Report 7 – Final Report và Software Product

| # | Mục checklist | Kết quả | Bằng chứng | Cách sửa |
|---|---|---|---|---|
| 1 | Abstract | Cần sửa | Vẫn còn "or a court when they want to practise" và "AI accuracy … have not been measured yet, so the project objectives OBJ-01 to OBJ-03 remain open"; dùng "API", "p95", "OBJ" chưa định nghĩa | Viết lại Abstract. |
| 2 | Thứ tự chương | Đạt | I → VIII đúng thứ tự | |
| 3 | Cập nhật theo sản phẩm cuối | Cần sửa | Release, hình UC và ERD đã sửa [đã sửa]. Còn LI-12/D-22 (video Android); câu "The repository figures and diagrams of Reports 2 and 4 still describe main @ 3a4457a" sai một phần (V §2 nay theo release); ADR-04 | Cập nhật các câu này. |
| 4 | Bỏ RoC; đánh số; tham chiếu chéo | Cần sửa | Còn 73 chỗ "Report N §" | Đổi sang số chương. |
| 5 | Chương IV | Đạt | "Not applicable" | |
| 6 | VIII.1 | Cần sửa | Minh chứng chỉ là mã EV, không có link | Thêm link. |
| 7 | VIII.2: 2–3 giới hạn | Cần sửa | Table 83 có 4 giới hạn | Rút còn 2–3. |
| 8 | VIII.3 | Đạt | Có dòng v3.0 (Kiên) và v3.1 (Huy) | |
| 9 | VIII.4: sinh từ repo, có công cụ và ngày | Cần sửa | Table 85 ghi "247" commit cho Huy, "142" cho Đạt ("commit counts updated to main @ 154da85"), trong khi II.9 ghi "main is at 03ac51e with 444 commits: 258 … 146 …". Số commit của Thuận đã sửa thành 20 [đã sửa] | Sinh lại Table 85 tại 03ac51e. |
| 10 | References | Cần sửa | Tài liệu [15] không được trích ở đâu | Bỏ hoặc trích [15]. |
| 11 | Software Product: tag trùng bản bảo vệ | Cần sửa | "Release 1.0 will be tagged v1.0 on the commit used at the defence": chưa có tag v1.0 | Tạo tag v1.0. |
| 12 | Xóa hướng dẫn xanh, <<Sample>> | Đạt | Quét không thấy | |
| 13 | Hình/bảng, nguồn | Cần sửa | Thiếu file SVG; ảnh của Hình 31 (R4) cũ | Sửa nguồn và ảnh. |
| 14 | Khai báo AI | Đạt | VIII.3 | |
| 15 | Mỗi mã một nghĩa | Cần sửa | TR-08 và TR-15 mỗi mã dùng cho hai chuyển trạng thái | Đánh số lại. |
| 16 | Bảng thuật ngữ hợp nhất | Cần sửa | "Definition and Acronyms" chỉ có từ viết tắt | Gộp thuật ngữ nghiệp vụ của III §1. |
| 17 | Phạm vi/WF khớp UC, FR, VII, demo | Đạt | WF-01…04 khớp | |
| 18 | Deliverables I.7 = II.10 = VII.1 | Cần sửa | Vị trí Reports: I.7 ghi "FPT University LMS; GitHub", VII.1 để trống. Slides: I.7 ghi "FPT University LMS", VII.1 là link Canva. Workbook ghi ở "src/Testing" | Thống nhất. |
| 19 | VIII.1 khớp VI và Abstract | Cần sửa | Abstract ghi "OBJ-01 to OBJ-03 remain open", VIII.1 ghi OBJ-02 Partly, OBJ-04 Partly, OBJ-05 Not met | Đồng bộ. |
| 20 | NFR III khớp VI | Đạt | Ngưỡng chép nguyên | |
| 21 | External Interfaces ↔ context ↔ component | Đạt | Khớp | |
| 22 | State machine ↔ ERD ↔ class ↔ test | Cần sửa | SM-11 không có class nào ở chương V | Thêm class diagram moderation. |
| 23 | Screen flow/UI ↔ UI Design ↔ ảnh VII | Cần sửa | Screen flow admin đã sửa [đã sửa]; trang thống kê thành viên chưa có mã UI | Thêm UI-xx. |
| 24 | Nhánh alt có TC | Cần sửa | Không có TC cho "refused admission" và cho đơn PayOS "cancelled or expired" (workbook) | Thêm TC. |
| 25 | Deployment V ↔ VII; tech stack ↔ II ↔ code | Đạt | Cùng run 147 và migration [đã sửa]; phiên bản khớp code **(repo)** | |
| 26 | IV ↔ ADR ↔ TC | Đạt | Không áp dụng | |
| 27 | AI VIII.3 ↔ II.8 ↔ II.6 | Đạt | Khớp; R-04 là rủi ro AI | |
| 28 | Chuỗi truy vết đủ, ô trống giải thích | Cần sửa | Chuỗi bị tách thành ba bảng (III.9, V.4, VI.7); ở III.9, ô UC của BR-33 và BR-37 để "–" không giải thích | Gộp chuỗi hoặc giải thích ô trống. |

**R7: 11 Đạt, 17 Cần sửa, 0 Không đạt → 69,6 %.**

---

## Danh sách vấn đề theo mức ảnh hưởng

### Nghiêm trọng
1. **R5 §3:** tỉ lệ tự động hoá trong CI 16,4 %, dưới ngưỡng 50 %. Báo cáo đã ghi đúng là "No", nhưng điều kiện đủ để bảo vệ vẫn chưa đạt; cách gỡ là đưa job EditMode và 7 nhóm của PR #9 vào workflow của main.
2. **Hồ sơ người chạy test mâu thuẫn (mới, do bản 2.5).** Sheet Test Cases ghi tester là chủ workflow (Thuận, Đạt, Kiên). Trong khi đó:
   - Sheet Test Runs ghi "Run by: Nguyễn Gia Huy" cho EV-01…EV-23 (EditMode) và EV-32 (chạy E2E).
   - R5 §1 vẫn viết "Nguyễn Gia Huy ran EV-01 to EV-23".
   - Ví dụ: 22 kết quả mức Component ghi tester là Thuận, dù chính bộ EditMode đó do Huy chạy (EV-23).
   - Hội đồng đối chiếu ba chỗ này sẽ thấy ngay.
3. **R6 §1 và §2 (Không đạt):** có artefact chưa có link (Reports, ba bản build "Team PC"), chưa có tag v1.0, chưa cài thử trên máy sạch.
4. **R2 §9 (Không đạt):** nhánh main không được bảo vệ, không có tag cho từng lần nộp.
5. **Workbook 2.5/2.2 và thư mục Word_V3 chưa commit:** repo main vẫn chứa bản cũ (workbook 2.3/2.1, Report_v2 v2.5).

### Lớn
6. **Video Android:** LI-12 (R1), BR-53 và §6 (R3), D-22 (R5), §5 (R6) và các bản chép trong R7 vẫn ghi Android không chọn được video, trái với release V0.8.1 (commit 4dab135).
7. **R7 VIII.4:** số commit ghi tại 154da85 (Huy 247, Đạt 142), lệch với R2 §9 tại 03ac51e (444 commit; Huy 258, Đạt 146).
8. **Câu và quyết định đã cũ sau v3.2:**
   - R1 §1, R2 §9 và R7 vẫn viết "The repository figures and diagrams of Reports 2 and 4 still describe main @ 3a4457a", trong khi R4 §2 nay theo release.
   - ADR-04 vẫn ghi "without migrations", trái với R4 §1.2/§2.3.
   - R2 R-07 tự mâu thuẫn trong cùng một ô.
9. **R3:** FR-18 và FR-20 (Must) không có UC; ô trống của BR-33/BR-37 không giải thích; TR-08 và TR-15 trùng mã.
10. **R5:** NFR-01/04/07 chưa đo; DS-01b và DS-03a còn Pending; 19 lỗi mở chưa có lý do chấp nhận; 3 chuyển bị cấm và 8 BR chưa có test.
11. **R1 §10:** dòng Beta test không có ngày đồng ý; ngày của dòng Membership statistics (13/11) có trước khi tính năng tồn tại (03/12).
12. **R7:** Abstract chưa khớp VIII.1; còn 73 tham chiếu dạng "Report N §"; tài liệu [15] không được trích.
13. **Thiếu file nguồn** `r1_context.svg` trong repo (R1, R3, R6, R7).

### Nhẹ
14. **R3:** BR viết nhiều câu và chứa chi tiết giao diện; FR gộp nhiều ý; câu "Could marks…" còn sót; mục tiêu "label sessions" còn sót; exception không dẫn BR; Hình 8 thiếu nhánh BR-41; AI-04 chưa có ngưỡng; UI-13 chưa có FR; trang thống kê thành viên chưa có mã UI; 31 bảng đặc tả UC chưa có số.
15. **R4:** §1.1 thiếu đồng bộ/bất đồng bộ; ADR-02 thiếu lý do loại; ERD khái niệm còn tên bảng nối và cột khóa; §3.3 thiếu xử lý đầu vào xấu; không có link OpenAPI; Hình 31 dùng ảnh cũ; §4 thiếu cột BR/UC và entity của FR-32.
16. **R2:** Gantt còn ngày trạng thái 25/11 và It-6 cũ; câu thừa ở Table 6; M09 chưa cập nhật; hai dòng ở §8 không có dấu vết; sổ lỗi ở §11 dừng ngày 25/11.
17. **R1:** vị trí workbook ghi "src/Testing"; WBS 10.2 tính hai lần; OBJ-03 cần điện thoại tham chiếu; câu "PlantUML" ở §9.
18. **R5:** chưa có lệnh chạy toàn bộ test; Table 2 thiếu cột Owner/Type; workbook Unit Test chỉ có 10 sheet; 7 tính năng thiếu luồng thay thế không có lý do; chưa nêu việc rà soát test do AI sinh.
19. **R6:** bước A.1; không có script reset; troubleshooting không gắn sự cố thật; link Canva dạng /edit; dòng nguồn hình.
20. **R7:** 4 giới hạn ở VIII.2; minh chứng không có link; bảng thuật ngữ chỉ có viết tắt; vị trí deliverable chưa thống nhất; SM-11 không có class; chuỗi truy vết bị tách; nhánh alt chưa có TC.

---

## Đánh giá toàn diện

| Report | Đạt | Cần sửa | Không đạt | Điểm | Lần trước (v3.0) |
|---|---|---|---|---|---|
| R1 | 9 | 6 | 0 | 80,0 % | 76,7 % |
| R2 | 8 | 6 | 1 | 73,3 % | 70,0 % |
| R3 | 8 | 10 | 0 | 72,2 % | 66,7 % |
| R4 | 9 | 7 | 0 | 78,1 % | 75,0 % |
| R5 | 7 | 10 | 1 | 66,7 % | 55,6 % |
| R6 | 8 | 4 | 2 | 71,4 % | 67,9 % |
| R7 | 11 | 17 | 0 | 69,6 % | 67,9 % |
| **Tổng (124 mục)** | **60** | **60** | **4** | **90 / 124 = 72,6 %** | 68,1 % |

**Kết luận: vẫn Không đạt ở trạng thái hiện tại; đạt khoảng 72,6 % (tăng từ 68,1 %).**
- Còn 4 mục Không đạt: R2 §9 (tag, bảo vệ nhánh), R5 §3 (CI 16,4 %), R6 §1 (link artefact, tag v1.0) và R6 §2 (máy sạch).
- Bản 2.5 phát sinh thêm một mâu thuẫn nghiêm trọng về người chạy test.
- Năm việc sẽ nâng điểm nhiều nhất:
  1. Đưa các job CI vào main.
  2. Thống nhất hồ sơ tester giữa Test Cases, Test Runs và R5 §1.
  3. Tạo tag và bảo vệ nhánh main.
  4. Cài thử trên máy sạch.
  5. Commit Word_V3 và hai workbook vào repo, sau đó điền link vào R6 §1.
- Các mục "Lớn" chủ yếu là sửa văn bản (video Android, số commit, ADR-04, R-07, câu baseline) và có thể làm ngay.

---

## Cập nhật v3.3 (06/12/2026) – đã sửa tester và các mục "Lớn"

**Tester (workbook Test Cases 2.6):**
- 40 kết quả **tự động** (bộ Unity EditMode, Huy chạy bằng Unity CLI, EV-01…EV-23) trả về người chạy thật. Đây là phần bản 2.5 đổi nhầm.
- 55 kết quả **chạy tay** của WF-01…04 giữ chủ workflow: Thuận 15, Huy 10, Đạt 23, Kiên 17.
- Sheet Test Runs: EV-32 ghi do các chủ workflow chạy. Từ đó R5 §1, R7 VIII.3 và VIII.4 khớp với workbook.

**Android:**
- Chọn video MP4 đã có (4dab135, đã kiểm trong code trên main): bỏ LI-12; BR-53 không còn ngoại lệ; MSG69 định nghĩa lại theo câu mới trong code ("Tải video hiện có trên bản Windows và Android."); sửa dòng Android ở R3 Table 17 và hướng dẫn bảng tin ở R6; bỏ dòng troubleshooting cũ.
- D-22 đóng; lỗi Major đang mở còn 1 (D-17). Cập nhật R5 Table 4, Table 7, QO-04, R7 VIII.1, Abstract và ô D10 của sheet Test Statistics.
- APK của V0.8.1 đã cài trên một máy Vivo của nhóm (theo nhóm báo). Ghi vào R1 §7, R2 Table 6 và R-06, R5 §1/§5, R6 Table 1/§2.2 B, R7. TC-N10 vẫn ghi là chưa có kết quả.

**Migration:**
- ADR-04 viết lại thành "Schema in src/Database.sql with versioned SQL migrations".
- Sửa R4 §1.3 và §2.3, R2 R-07 (hết mâu thuẫn trong ô), quy tắc code ở R2 §7, D-48 ở R5.

**Câu đã cũ:**
- Câu "figures of Reports 2 and 4 still describe 3a4457a" (R1, R2, R7) thay bằng mô tả đúng theo R4.
- Sửa vị trí thư mục tài liệu v2.x/v3.x (R2 §9), trạng thái It-6 và M09, dòng "Diagram sources" ở R6.

**R3:**
- FR-18 có UC-16, UC-25; FR-20 có UC-12, UC-16, UC-25, UC-38; cột UC của BR-33 và BR-37 điền theo đó, kèm câu giải thích ô UI trống của BR-37.
- TR-08 và TR-15 mỗi mã chỉ còn một dòng.
- Trích dẫn [4] Photon trong Table 17.
- Bỏ "label sessions" và câu "Could marks…".

**R7:**
- Viết lại Abstract: không còn vấn đề đã bỏ, không dùng viết tắt chưa định nghĩa, tóm tắt mục tiêu khớp VIII.1.
- Đổi 137 tham chiếu "Report N §" / "(Report N, …)" / "of/in Report N" sang "Chapter I…VII".
- Trích dẫn [15].

**Sự cố:**
- R7 bị ghi thành file 0 byte khi phiên bị ngắt giữa lúc lưu.
- Đã dựng lại từ bản gốc v3.0 bằng cách chạy lại toàn bộ chuỗi sửa (`D:/pkvtemp/wordv3_cmp/rebuild_r7.py`). Văn bản khớp 100 % với bản trích lưu ngay sau v3.3 (3.156/3.156 dòng).
- Bản sao an toàn của cả 7 report và 2 workbook: `D:/pkvtemp/wordv3_snapshot_v33_20261206/`.

**Chưa làm:**
- **Bảo vệ nhánh main.** GitHub (kiểm 06/12) vẫn báo `protected: false`. Ruleset "Restrict deletions Main" (chặn xoá và force-push) có trạng thái **Disabled**, nên R2 §9 giữ nguyên.
- **R1 §10:** ngày GVHD đồng ý cho dòng Beta test, và ngày của dòng Membership statistics. Cần nhóm cung cấp.
- **R5:** NFR-01/04/07 chưa đo; DS-01b, DS-03a chưa chạy; chưa có lý do chấp nhận cho 18 lỗi mở; còn 8 BR và 3 chuyển bị cấm chưa có test. Các mục này cần chạy thật hoặc nhóm quyết định.
- **File nguồn `r1_context.svg`:** không có trên máy, cần anh Kiên gửi.
- **Số commit ở R7 VIII.4:** giữ nguyên theo ý nhóm.

### Bổ sung 06/12/2026 (sau v3.3)
- **Bảo vệ nhánh main.** Ruleset "Restrict deletions Main" đã Active (GitHub API 06/12/2026) với 4 luật: không xoá, không force-push, bắt buộc PR có 1 người duyệt, check "Validate .NET, FastAPI and admin web" phải xanh. Đã cập nhật R2 §7 và §9 cùng bản chép trong R7. Vẫn chưa có tag cho từng lần nộp.
- **Beta test:** GVHD đồng ý ngày 03/12/2026. Đã điền vào Table 12 của R1 và R7.
- **Android:** ảnh chụp của nhóm cho thấy APK V0.8.1 khởi động trên máy Vivo, hiện màn hình Login và gõ được bằng bàn phím ảo. Ảnh lưu ở `Report_v2/evidence/android/`. Đã ghi vào R2 R-06, R5 §1 và NFR-07, R6 Table 1 và §2.2 B, R7, workbook (TC-N10 vẫn Pending vì chưa có đăng nhập và drill).
- **TC-N10 Passed (06/12/2026, EV-36).** Nhóm chụp ảnh đăng nhập thành công vào Menu trên máy Vivo và xác nhận đã chơi drill. Tỉ lệ đạt chung 95,6 % (215/225); bảng System 60/3/8. NFR-07 vẫn ghi "chưa chạy ở phiên bản tối thiểu" (Windows 10, Android 8.0).
- **Thư mục:** 7 report chuyển về `Doc/Project_report/Word_V3`. Link này đã điền vào cột Location của R6 Table 1, R7 VII.1 và R1 §7; chỉ mở được sau khi PR được merge vào main.

## Cập nhật v3.4 (06/12/2026) – ghi nhận CI run 148 của PR #12

**Nguồn:** GitHub Actions run 148 (id 47553078663) của pull request #12 do Nguyễn Văn Thành Đạt mở, commit b64e8c3 dựa trên main @ 03ac51e. Mọi job đều xanh (9 phút 53 giây):
- 34 nhóm IntegrationChecks: 15 nhóm của main, 7 nhóm của PR #9, nhóm auth và 11 nhóm mới.
- Check trình duyệt cho admin web (Chromium).
- Test FastAPI và type check của admin web.
- Bộ Unity EditMode và PlayMode, có artifact kết quả.

Log của job cần đăng nhập GitHub mới đọc được, nên báo cáo không ghi số test từng job.

**Workbook Test Cases 2.8 (gộp ba chiều):**
- Gốc là main 2.3, bên kia là PR #12 2.7, bên này là nhánh 2.6. Chỉ có một ô xung đột (ghi chú của TC-F20-04); đã giữ chữ của Đạt và đổi số hiệu.
- Giữ thay đổi của Đạt: bỏ TC-F04-R1, TC-F11-A1, TC-S03-03 (trùng lặp); tự động hoá 15 case; thêm 13 case, trong đó có TC-S03-07/08 và TC-S08-05 – 07; giữ EV-36 – EV-38 (chạy local).
- Giữ thay đổi của nhánh này: số hiệu v3, tester theo chủ workflow, D-22 đóng, TC-N10 Passed.
- Đổi số: lần chạy Android thành **EV-40**; run 148 là **EV-39**. Đã khôi phục các dòng Round 1 – 3 mà PR #12 ghi đè.
- Kết quả: 235 case, 224 được đếm, 159 Auto. Có 217 Passed, 3 Failed, 15 Pending (7 NFR và 8 case giao diện viết ngày 05/12).

**Báo cáo:**
- **R5:** Table 2 dựng lại (224 dòng), Table 3 – 5, §3, QO-02 (17/18 vì TC-F04-E1 chưa chạy), QO-03 và ma trận §7 (chuyển bị cấm: 7 phủ, 2 phủ một phần, 3 chưa phủ). Các bản chép của R5 trong R7 cũng sửa theo.
- **R7:** tóm tắt (217/3/15, 159 case = 67,7 %, 17/18 main path), VIII.1, VIII.2.
- **R2 §7, R4 §1.2, R6 §2.2 C:** thêm câu về PR #12. Số phiên bản v3.0 – v3.4 trong kế hoạch, bảng AI và danh mục bàn giao.
- Dòng RoC v3.4 trong R2, R4, R5 và R6.

**Ảnh hưởng đến checklist:**
- **R5 §3 (≥ 50 % tự động trong CI):** từ Không đạt lên **Đạt có điều kiện**. CI của PR #12 chạy 67,7 %; CI của main hiện chỉ chạy 17,4 % (41/235) cho đến khi PR #12 được merge.
- Tỉ lệ đạt chung giảm từ 95,6 % xuống 92,3 % vì thêm 8 case giao diện còn Pending; vẫn trên ngưỡng 75 %.

**PR #12 đã vào main (06/12/2026, 04:04 GMT+7).** Huy19N duyệt (review APPROVED trên b64e8c3) và merge bằng merge commit `63fb2b7`; issue #11 đóng theo PR. Nhánh `docs/reports-v3.3` đã merge main mới (giữ workbook 2.8), nên PR #13 chỉ còn phần báo cáo. Các câu "khi PR #12 được merge" trong R2, R4 – R7 và ô I15 của workbook đã đổi thành "đã merge vào main ngày 06/12/2026 (63fb2b7)". R5 §3 (≥ 50 % tự động trong CI) giờ **Đạt** trên main. Run 150 của main (push `63fb2b7`) đang chạy lúc ghi; kết quả của nó chưa được ghi vào báo cáo.
