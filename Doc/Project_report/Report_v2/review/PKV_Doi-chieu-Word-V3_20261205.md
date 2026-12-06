# Đối chiếu Word_V3 với Report_v2 v2.5 (05/12/2026)

**So sánh:** 7 file trong `Doc/Project_report/Word_V3/` với 7 file `Doc/Project_report/Report_v2/*.docx` (v2.5, dựng ngày 03/12/2026). Bản v2.5 trên main (commit 1be5727) giống hệt bản trong worktree.

**Cách so:**
- Trích nội dung từng file theo thứ tự trong thân bài: đoạn văn (kèm style), bảng, header/footer, ảnh (SHA-1), comment và tracked change.
- So từng khối bằng `difflib`.
- Đối chiếu số liệu với `origin/main @ 03ac51e` (fetch lúc 05/12 19:50) và GitHub API (release, CI).

Script và kết quả diff nằm ở `D:/pkvtemp/wordv3_cmp/` (`extract.py`, `diff.py`, `diff_r1.txt` … `diff_r7.txt`, `img/`). Không file báo cáo nào bị sửa.

## 1. Word_V3 là gì

| | |
|---|---|
| Người sửa | Huỳnh Trung Kiên ("Kien" trong thuộc tính file), lưu lần cuối 05/12/2026 14:24–14:26 (giờ VN) |
| Phiên bản | **v3.0**. Mỗi báo cáo có thêm dòng 05/12/2026 trong *Record of Changes*, ghi "with Anthropic Claude Code". Bản này được sửa trên nền v2.5 (vẫn còn dòng v2.5) |
| Hình thức sửa | Sửa thẳng trong Word, không bật tracked changes, không có comment |
| Workbook | Không có trong Word_V3. R5 v3.0 tự ghi rằng hai workbook giữ nguyên v2.5 và phải cập nhật sau |
| Ảnh đã đổi | R1: logo và Hình 1 (sơ đồ ngữ cảnh mới). R3 và R7: Hình 1 cùng nội dung nhưng ảnh có độ phân giải khác bản của R1. R6: Hình 46 (thống kê gói thành viên, dữ liệu mock) |

**Hệ quả:** bộ sinh `Report_v2/build/` (đã lên main) vẫn ở v2.5. Nếu chạy `build_all.ps1`, toàn bộ phần sửa của v3.0 sẽ bị ghi đè.

## 2. Nội dung v3.0 đã thay đổi

| Báo cáo | Thay đổi chính |
|---|---|
| Cả bộ | **Bỏ FE-10 (expert review / gán nhãn coaching)** theo hai commit: `2da584c` (Kiên xoá trang admin, 04/12) và `252124f` (Đạt xoá API và bảng ExpertReviews, 04/12). **Đánh số lại liên tục:** FE-11 → FE-10; UC-01 – UC-79 (trước 81); FR-01 – FR-35 (trước 36); UI-01 – UI-49; MSG01 – MSG89; TC-X01-01/02 bỏ khỏi ma trận truy vết. Nguồn hình chỉ ghi tên file, không ghi thư mục. Mốc phát hành: "GitHub pre-release PickleverseV0.8 (tag Window, main @ 2da584c, 04/12/2026)", CI run 142–143 |
| R1 | Bìa: thêm lớp và học kỳ (SEP490, Fall 2026, 07/09–20/12/2026). Thêm link release. §2: mỗi thành viên một mảng chính. §3: bảng so sánh bỏ cột PickleVerse; bỏ vấn đề "luyện tập khi không có sân", PB-04 cũ thành PB-03; bằng chứng PB nêu rõ giới hạn; thêm tài liệu tham khảo [11] (Báo Ảnh Việt Nam). §4: thêm luyện tập offline vào giải pháp PB-03. Hình 1 vẽ lại, có tên dữ liệu trên mọi luồng (`r1_context.svg`). §5.1: MVP ghi theo từng phần tính năng; thêm dòng "Membership statistics". §5.3: thêm lý do cho LI-01, 02, 04, 09; thêm LI-15 (không đo được độ chính xác AI). §6: OBJ-02 chỉ còn thời gian phân tích ≤ 1 s. §7: sản phẩm bàn giao lấy theo release, báo cáo nộp qua LMS. §8: WP6 thành "Platform and release". §10: Bảng 12 đổi tên thành "Changes from the registered proposal"; thêm dòng Cloud storage, Beta test (chưa có ngày GVHD đồng ý), Membership statistics; bỏ dòng Expert review |
| R2 | Trạng thái repo ngày 05/12 (main @ 154da85, 429 commit). WBS mục 13 bỏ, mục 14–16 thành 13–15. Ước lượng còn 68 task / 333 ngày công (trước 69 / 337), mức vượt năng lực còn 53 ngày công. Thêm quy tắc tag. M08 ghi theo pre-release. R-07 nhắc 252124f. Backlog đổi "PB-xx" thành "no. xx". Bảng dùng AI thêm v3.0 |
| R3 | Bỏ UC-67/68 (expert review), FR-33, UI-50 và một message. UC-66 và FR-32 thêm thống kê gói thành viên. FR-30 và TR-15/16: không còn bước CHECKING trên admin web, chấp nhận báo cáo thì luôn kèm đình chỉ hoặc cấm. FR-03: ghi chú về 252124f. Bảng 18 bỏ cột "earlier NFR". AI-01/AI-02: vai trò con người khi không còn công cụ gán nhãn. 7 hình use case được ghi chú "to be regenerated" |
| R4 | Thêm trang và service thống kê gói thành viên. Bỏ dòng FR-33 cũ. Chú thích ExpertReviews, PasswordResetChallenges, VerificationEmail ghi "removed/changed after the release (252124f)". Thêm đoạn "main @ 154da85 has 57 tables". §3.6 Logging for evaluation: không còn đo được precision/recall |
| R5 | Đoạn "Release candidate": run 142 đã deploy 2da584c; chưa có lượt kiểm thử nào trên bản release. Liệt kê các ca bị ảnh hưởng (TC-F17-01, TC-S11-01..03 phải chạy lại trên admin web; trang thống kê thành viên chưa có ca; TC-N06 không chạy được). Use case còn 79. Ma trận truy vết đánh số lại. OBJ-02 theo định nghĩa mới |
| R6 | Bảng 1 lấy theo pre-release v0.8; thêm dòng "Windows game client – pre-release v0.8". §3.4 bước 3: quyết định báo cáo kèm đình chỉ hoặc cấm, danh sách tự làm mới mỗi 5 giây. Bước 6: thay gán nhãn coaching bằng thống kê gói thành viên (Hình 46, chú thích ghi rõ là dữ liệu mẫu). Ghi chú AI service bỏ phần export nhãn |
| R7 | Lặp lại các thay đổi của R1–R6 (khoảng 250 khối khác nhau) |

## 3. Đã kiểm chứng: khớp với repo

| Nội dung v3.0 | Bằng chứng |
|---|---|
| 60 bảng ở 2da584c, 57 bảng sau 252124f | `CREATE TABLE` trong `src/Database.sql`: 2da584c = 60, 154da85 = 57, 03ac51e = 57. Ba bảng bị bỏ là ExpertReviews, PasswordResetChallenges, CoachingDemoSessions |
| 28 commit từ 2d3c2b9 đến 2da584c | `git rev-list --count` = 28 |
| main @ 154da85: 429 commit (Huy 247, Đạt 142, Thuận 20, Kiên 20) | `git shortlog -sn 154da85` khớp |
| Run 142 (2da584c) đạt và deploy; run 143 (154da85) lỗi | GitHub Actions API |
| Admin web: báo cáo chỉ còn Chấp nhận/Từ chối, kèm Đình chỉ hoặc Cấm, làm mới mỗi 5 s | `Moderation.tsx`: dòng 368–369, 395–396; `refetchInterval: 5000` |
| Không còn sót số hiệu cũ (FE-11, FR-36, MSG90, UC-80/81, UI-50, PB-04, TC-X01) trong thân bài | Quét cả 7 file: các số hiệu cũ chỉ còn trong các dòng Record of Changes |

## 4. Đã cũ ngay trong ngày 05/12 (main đổi sau khi v3.0 được viết)

Hiện main ở **03ac51e** (05/12 12:27), sau 154da85 thêm 15 commit. Có vẻ Kiên viết v3.0 trên bản repo chưa fetch.

| # | v3.0 ghi | Thực tế | Chỗ cần sửa |
|---|---|---|---|
| 4.1 | "GitHub pre-release PickleverseV0.8 (tag Window, main @ 2da584c)" | Tag **Window** và **Android** đều trỏ tới **03ac51e**. Release tên **PickleVerseV0.8.1**, *không* còn là pre-release, phát hành 05/12 13:36. Tài sản: `Pickleverse.zip` 252.499.196 byte và `PickleVerse.apk` 227.670.904 byte. Link `releases/tag/Window` trong báo cáo giờ mở bản V0.8.1 | Mọi chỗ nhắc "PickleverseV0.8": R1 (4), R2 (4), R3 (1), R4 (1), R5 (2), R6 (3), R7 (11) |
| 4.2 | "No Android APK is delivered with the release candidate" (R1 §7); R6 "Android: none usable"; rủi ro R-06 | Release Android đã có APK (build 03ac51e). Chưa có bằng chứng đã cài thử trên điện thoại | R1 §7, R6 Bảng 1, R2 R-06, R7 |
| 4.3 | LI-12: "The Android build has no video picker" | `4dab135` thêm `VideoPicker.java` (chọn MP4 trên Android); release notes V0.8.1 cũng ghi "Share videos on Android" | R1 LI-12, R3, R5 (D-22), R7 |
| 4.4 | "The folder of v2.x and v3.0 is still to be added to the repository"; R6 Bảng 1 để trống vị trí; nguồn hình bỏ đường dẫn | `Doc/Project_report/Report_v2/` (v2.5 cùng bộ sinh, 261 file) đã lên main qua merge 1be5727 (05/12 10:09). Merge này còn đưa vào **file khoá Word `~$P490_Report7_Final_Project_Report.docx`**, nên xoá khỏi repo | R2 §9, R6 Bảng 1, các chú thích "Source:" |
| 4.5 | CI tới run 143 (lỗi), staging chạy 2da584c | Run 144 (f009a01) đạt. Run 145 (merge PR 9) **lỗi** ở "Backend integration checks". Run 146 (4dab135) và 147 (03ac51e) đạt và đã deploy; job deploy giờ tên "Deploy Linux (production)". Staging đang chạy **03ac51e** | R1, R2, R4, R5 §3, R6 |
| 4.6 | R5 QO-03: "only 16.7% in the CI of main until that pull request is merged" | PR 9 **đã merge**, nhưng `dockerhub.yml` trên main **không có job Unity EditMode** và không gọi 7 nhóm kiểm tra của PR 9 (lifecycles, feature-http, online-social, shared-replays, password-recovery, membership, replay-launch). Lúc merge, file workflow giữ bản của main. Vì vậy con số 63,0% vẫn **không đúng** trên main, và D-49 chưa đóng trên main | R5 §3, R7 VIII.2 |
| 4.7 | R2 R-07: "Schema changes are not deployed: the pipeline copies Database.sql…" | `f009a01` thêm migration có đánh số phiên bản (`src/Migrations/202612040001_email_otp.sql`), `postgres-migrations.sh` và bước kiểm tra. Lúc deploy, pipeline sao lưu PostgreSQL rồi áp các migration còn chờ. `AGENTS.md` cũng đổi theo quy định migration | R2 R-07 (đã có biện pháp, nên chuyển trạng thái), R4/R6 phần deploy |
| 4.8 | main @ 154da85, 429 commit | main @ 03ac51e, **444** commit: Huy 258, Đạt 146, Kiên 20, Thuận 20 | R2 §9, R7 VIII.4 |
| 4.9 | Thay đổi của 252124f ghi là "after the release"; 60 bảng là "the release" | 252124f đã nằm trong release **V0.8.1**, nên release hiện có **57 bảng**. Cách viết "after the release" giờ thành sai | R3 FR-03, R4 §2 (đoạn 57 bảng, chú thích ERD), R5, R6 Bảng 1 |

## 5. Lỗi nằm trong chính bản v3.0

| # | Chỗ | Vấn đề | Đề xuất |
|---|---|---|---|
| 5.1 | R3 Hình 10, 13–16, 18, 20 (và các bản chép trong R7) | Hình use case vẫn mang số cũ, Hình 20 còn 2 use case expert review. Chú thích có ghi "to be regenerated", nhưng hình và bảng vẫn lệch nhau, hội đồng sẽ thấy | Vẽ lại bằng bộ sinh (`diagrams_v2.py`) |
| 5.2 | R5 và hai workbook | Workbook vẫn dùng số FR/MSG cũ và vẫn đếm TC-X01-01/02 trong 227 ca và tỉ lệ 95,2%, trong khi văn bản R5 đã bỏ hai ca này. Thống kê của R5 không còn khớp workbook | Đánh số lại workbook, tính lại thống kê (`gen_xlsx.py`, `retest.py`) |
| 5.3 | R3 bảng tác nhân, dòng Administrator | Cột mô tả đã bỏ việc gán nhãn, nhưng cột Goals vẫn ghi "label sessions" | Bỏ "label sessions" |
| 5.4 | R3 FR-30 / §UC moderation | Câu "Appeals are handled in the same way" chưa đúng: báo cáo không còn bước CHECKING, nhưng kháng nghị vẫn có lựa chọn "Đang xem xét" (`Moderation.tsx:449`) | Ghi rõ kháng nghị vẫn có CHECKING |
| 5.5 | R6 Hình 46 | Ảnh chụp ở chế độ mock (146 thành viên, 7.154.000 đ). Chú thích đã ghi là dữ liệu mẫu, nhưng hội đồng có thể hỏi số thật | Nên chụp lại trên staging bằng tài khoản admin thật |
| 5.6 | Hình 1 (R1, R3, R7) | Nguồn `r1_context.svg` không có trong repo lẫn worktree, chỉ có trên máy Kiên. R1 và R3 nhúng hai ảnh khác độ phân giải. Nếu chạy bộ sinh, Hình 1 sẽ quay về PNG cũ | Xin file SVG, đưa vào `Report_v2/diagrams/src` và cho bộ sinh dùng nó |
| 5.7 | R6 Bảng 1 | Lẫn hai cách tính MB: "252 MB" là 10^6 byte (252.499.196 byte), còn "240.5 MB" của bản 95add70 là MiB | Thống nhất một đơn vị |

## 6. Bộ sinh và bản Word: cần chọn một nguồn chính

- **A. Đưa v3.0 vào bộ sinh** (giống lần v2.4), rồi dựng v3.1:
  - cập nhật theo V0.8.1 / 03ac51e (mục 4);
  - sửa các lỗi ở mục 5;
  - vẽ lại 7 hình use case;
  - đánh số lại hai workbook.

  Ưu điểm: hình, bảng và workbook luôn khớp nhau. Cần báo Kiên dừng sửa tay trong lúc làm, để tránh hai người cùng sửa.
- **B. Coi Word_V3 là bản chính** và sửa tay từ nay: các mục 4 và 5 phải sửa tay trong 7 file Word và 2 workbook. Hình use case vẽ lại riêng rồi chèn tay. Không chạy `build_all.ps1` nữa.
