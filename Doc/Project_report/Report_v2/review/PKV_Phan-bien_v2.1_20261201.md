# Phản biện Reports 1–7 v2.1 (vai hội đồng) – 01–02/12/2026

Phạm vi: 7 báo cáo trong `Doc/Project_report/Report_v2` (bản dựng 01/12/2026 23:08), 2 workbook kiểm thử và toàn bộ 48 sơ đồ (45 hình v2 và 3 hình kế thừa từ v1).

Cách soi:
- Đọc toàn văn Reports 1–6 và phần riêng của Report 7.
- Đối chiếu số liệu chéo giữa các báo cáo, với mã nguồn (`git`, `src/`) và với bằng chứng.
- Đo cỡ chữ in thực tế của mọi sơ đồ, theo ngưỡng của dự án là ≥ 6 pt khi in.

Mức độ:
- **Nghiêm trọng**: hội đồng có thể đánh trượt hoặc yêu cầu làm lại.
- **Lớn**: sai sự thật, mâu thuẫn hoặc thiếu nội dung bắt buộc.
- **Nhỏ**: không nhất quán, lỗi thời.
- **Hình thức**.

Cột "Xử lý" ghi kết quả của đợt sửa v2.2 (02/12/2026). Mỗi báo cáo có thêm dòng v2.2 trong Record of Changes.

## Nghiêm trọng

| ID | Vị trí | Lỗi | Bằng chứng | Xử lý |
|---|---|---|---|---|
| N-01 | R3 §4.4 (3 hình state machine) | Ba sơ đồ state machine rối: cạnh cong cắt nhau, ba cạnh PLAYING → FINISHED chồng lên nhau, nhãn nằm xa mũi tên, hộp trạng thái có ngăn trống, cạnh "Abandoned" trông như hai chiều. Không có mã TR-xx nên không đối chiếu được với bảng chuyển trạng thái và 17 ca kiểm thử TR-01…TR-17. Chữ in ≈ 5,9 pt | `Report/diagrams/png/r4_sm_*.png` (PlantUML v1) | **Đã sửa:** vẽ lại bằng `build/vpstate.py` theo ký pháp Visual Paradigm. Nhãn dạng "TR-xx sự kiện [điều kiện] / hành động" nằm sát cạnh, không cạnh nào cắt nhau, chữ 7,2 pt khi in. Thêm cột ID vào 3 bảng chuyển trạng thái |
| N-02 | R3 Hình 2–5, 8; R6 (3 hình hoạt động) | Sơ đồ hoạt động của các workflow lõi không đọc được khi in: WF-03 chữ 4,2 pt, WF-01 4,7–4,9 pt, luồng tổng thể 4,9 pt, tổng quan use case 5,3 pt, WF-02 5,3–5,4 pt | Đo từ kích thước ảnh và khung ảnh trong .docx | **Đã sửa:** WF-01 và WF-03 tách thành 2 phần, nối bằng nút (A)/(B). WF-02 và luồng tổng thể được xuống dòng nhãn. Tổng quan use case được cho cao 23 cm. Kết quả 6,0–8,2 pt trong R3 và R6 |
| N-03 | R6 §2–§3 (30 ảnh game); R4 §3.5 | Hướng dẫn sử dụng chụp giao diện cũ (30 ảnh game, trước 2d3c2b9, commit giao diện mới gồm 179 tệp), trong khi bản build được kiểm thử và bàn giao là 2d3c2b9. Hướng dẫn cài đặt bảo mở dự án bằng Unity 6000.6.2f1, trong khi main yêu cầu 6000.6.4f1 từ commit 65d484e | R6 "Developer PC: Unity Hub with Unity 6000.6.2f1"; ảnh trong `Report/screenshots/*` | **Sửa một phần:** đổi sang Unity 6000.6.4f1. Thay 25 ảnh game của R6 và 3 ảnh của R4 bằng ảnh bản build 2d3c2b9 (chụp 01–02/12, `Report_v2/screenshots/`). 5 ảnh còn lại (khung cửa sổ, 2 ảnh hướng dẫn, ngăn bạn bè, bảng xếp hạng) được ghi rõ là giao diện cũ; ngăn bạn bè và bảng xếp hạng cần đăng nhập để chụp lại |
| N-04 | R5 §3 bảng ngưỡng; R7 VIII.2 | Ghi "Automated in CI 63,0 % – Met: Yes", nhưng các job tạo ra con số này chỉ nằm trên PR #9 chưa merge: EditMode trong CI và các nhóm lifecycles, feature-http, online-social, shared-replays, password-recovery, membership, replay-launch | `.github/workflows/dockerhub.yml` trên main không có job Unity | **Đã ghi rõ:** R5 và R7 nêu 63,0 % khi PR #9 đã merge, chỉ **16,7 %** trên main hiện tại. Nhóm cần quyết định merge PR #9 trước khi nộp |

## Lớn

| ID | Vị trí | Lỗi | Bằng chứng | Xử lý |
|---|---|---|---|---|
| L-01 | R1 §1, R2 §9, R7 VIII.4 | Mâu thuẫn trạng thái main: R1/R2 ghi main @ 2d3c2b9 với 399 commit (Thuận 6, Đạt 137), còn R7 ghi main @ 95add70 (Thuận 15, Đạt 139). Thực tế main có thêm 11 commit tối 01/12 chưa được nhắc | `git log 2d3c2b9..origin/main` | **Đã sửa:** R2 tính trạng thái bằng git. Đoạn baseline mô tả 11 commit mới; phần C# chỉ là chú thích (đã kiểm `git diff -w`), cộng thêm màu chữ nút Play; chưa kiểm thử lại |
| L-02 | R3 §4.6, R4 §1.4, §3.6 | Thành phần AI mới – bộ xếp hạng bài tập all-MiniLM-L6-v2 (ONNX Runtime, commit 7aa156f, bật mặc định trong image Docker) – không được đặc tả và không có trong bảng công nghệ | `src/AiService/app/minilm.py`, `Dockerfile`, `README.md` | **Đã sửa:** thêm AI-04 vào R3 §4.6 (đủ 6 mục: đầu vào/ra, ngưỡng, dự phòng, vai trò người, dữ liệu gửi ra ngoài) và R4 §3.6; bảng công nghệ thêm ONNX Runtime 1.32 và tokenizers 0.23 |
| L-03 | R4 §3.6 | Thiết kế bot thích nghi (AI-03) bị chuyển sang "§3.4 of Report 4 v1.7", tài liệu không nằm trong bộ nộp | R4 §3.6 câu đầu | **Đã sửa:** viết thiết kế AI-03 ngay trong R4: đồ thị Unity Behavior, 3 bậc theo Elo với thời gian phản xạ, sai số ngắm, độ tấn công, và các bộ test liên quan |
| L-04 | R4 Hình 20 | Sơ đồ lớp máy chủ chuyên dụng lỗi thời: ghi "single-slot design", trái với ADR-02 (pool container); tên phương thức không khớp mã hiện tại | `r4_cls_dedicated.png`, ADR-02 | **Đã sửa (v2.3):** vẽ lại cả 2 sơ đồ lớp bằng `build/vpclass.py` theo mã của main @ 95add70, ký pháp Visual Paradigm |
| L-05 | R1 FE-10; R3 BR-50; R4 §3.6; R2 R-03 | Dẫn sai mã NFR: độ chính xác AI là NFR-04 (không phải NFR-06); kiểm thử tải là NFR-03 (không phải NFR-04) | So với R3 §7 Bảng 17 | **Đã sửa** cả 4 chỗ |
| L-06 | R3 BR-44 so với SM-11 | BR-44 viết rằng báo cáo đi từ PENDING qua CHECKING rồi mới tới ACCEPTED/DECLINED, nhưng SM-11 và TR-15 cho phép quyết định thẳng từ PENDING | R3 Bảng 3 và bảng SM-11 | **Đã sửa** BR-44 |
| L-07 | R1 Bảng 12; R2 Bảng 6, §7 | Nội dung lỗi thời sau đợt kiểm thử 01/12: "not load-tested", "k6 planned", "EditMode … not yet a CI step" | EV-26, EV-27, EV-31 | **Đã sửa** |
| L-08 | R1 §7 so với R6 §1 | Danh mục bàn giao hứa APK Android (ARM64) hạn 06/12, nhưng R6 ghi "Android: None usable" | R1 Bảng 10, R6 Bảng 1 | **Đã sửa:** R1 nêu rõ chưa có APK dùng được (rủi ro R-06) |
| L-09 | R3 §4.4 | Bảng chuyển trạng thái của R3 không có mã TR-xx, trong khi R5 truy vết theo TR-01…TR-17 | R3 §4.4 so với R5 §7 | **Đã sửa:** thêm cột ID |
| L-10 | R5 §3 | Tỉ lệ đạt 94,7 % gộp kết quả trên nhiều bản dựng; chưa có một lượt hồi quy đầy đủ trên một release candidate; NFR đo trên laptop phát triển | R5 §3, sheet Test Runs | **Đã ghi** dưới bảng ngưỡng của R5; hồi quy đầy đủ trên release candidate dự kiến ở M08 |
| L-11 | R2 §4 so với R7 VIII.4 | RACI giao kiểm thử và Report 5 cho Trần Nguyễn Hiếu Thuận, nhưng 126 kết quả kiểm thử do Nguyễn Gia Huy thực hiện, Thuận không có kết quả nào | R7 Bảng 83 | Không sửa được bằng văn bản; R7 VIII.4 đã nêu |
| L-12 | R1 §10 | Bảng mang tên "Changes from approved register" nhưng đăng ký chưa được duyệt (Review 2: Re-review); cả 16 thay đổi đều không ghi nhận sự đồng ý của GVHD | R1 Bảng 12 | Giữ "Not recorded" theo quyết định của nhóm |

## Nhỏ

| ID | Vị trí | Lỗi | Xử lý |
|---|---|---|---|
| m-01 | R2 Bảng 6, R4 Bảng 9, R6, sơ đồ triển khai | Ghi Unity 6000.6.2f1, trong khi main dùng 6000.6.4f1 | **Đã sửa** |
| m-02 | R1 Bảng 8 | Mã LI nhảy cóc (LI-03, 05–08, 10, 11 chỉ có ở §10) | **Đã sửa:** thêm câu giải thích |
| m-03 | R2 Hình 1 | Gantt: mỗi vòng lặp 12 ngày trong khi Bảng 4 ghi 2 tuần; đường trạng thái 25/11 trong tài liệu ngày 01/12 | Chưa sửa |
| m-04 | R2 Bảng 4, Bảng 9 | M07 vẫn "In progress" sau hạn 22/11; M09 "Done (v1.0)"; It-6 "Planned" dù đã bắt đầu 30/11 | **Đã sửa** |
| m-05 | R2 §5, §9 | Ghi "Every diagram is a PlantUML source", trong khi các sơ đồ kiểu VP được sinh bằng Python | **Đã sửa** |
| m-06 | R3 Hình 14 | UC-72 «include» UC-29 kèm điều kiện "(shared replay)"; include không có điều kiện, phải là «extend» | Chưa sửa |
| m-07 | R3 Bảng 4 | UC-37…UC-40 gán WF-02, nhưng F13 thuộc WF-01 (R1 Bảng 6) | Chưa sửa |
| m-08 | R4 | Trộn hai ký pháp: sơ đồ kiểu VP và sơ đồ lớp PlantUML v1 | **Đã sửa (v2.3)** |
| m-09 | R2 Bảng 10, §7 | Chỉ liệt kê PR #2–#8, thiếu #9 | **Đã sửa** |
| m-10 | Bản build 2d3c2b9 và 95add70 | Chữ nút Play ở menu không đọc được (trắng trên nền sáng). Đính chính v2.2: commit 2cfbd20 **không** sửa được – bản build mới từ 95add70 vẫn lỗi | Ghi thành lỗi **D-51** (Minor) trong R5 v2.3 |

## Hình thức

| ID | Vị trí | Lỗi | Xử lý |
|---|---|---|---|
| h-01 | R1 Bảng 2 | Email GVHD viết hoa "Hungld5@" | **Đã sửa** |
| h-02 | R3 Hình 15, 17 | Cỡ chữ các sơ đồ use case không đều (hình nhỏ bị phóng to) | Chưa sửa |

## Còn lại cần nhóm quyết định hoặc làm tiếp
1. Merge PR #9. Đây là điều kiện để tuyên bố tự động hóa ≥ 50 % (N-04) và đóng D-49.
2. Chụp lại 5 ảnh game còn lại (N-03): ngăn bạn bè và bảng xếp hạng cần đăng nhập; hướng dẫn và khung cửa sổ có thể chụp ngoại tuyến.
3. Vẽ lại sơ đồ lớp của R4 (L-04, m-08).
4. Build lại release candidate từ main mới nhất để có bản sửa nút Play (m-10), rồi chạy hồi quy đầy đủ (L-10).

## Đợt soi thứ hai (02/12/2026, bản v2.2 → v2.3)

| ID | Mức | Vị trí | Lỗi | Xử lý |
|---|---|---|---|---|
| N-05 | Nghiêm trọng | R4 §1.2, R6 §1–§2 | CI của main **đỏ** từ run 124: bước "Build, push and smoke test the release" lỗi với 6 commit chú thích tối 01/12 (35823d4 – 95add70). Backend checks, build server và publish API cục bộ đều đạt; log job cần đăng nhập GitHub nên chưa đọc được nguyên nhân. Staging vẫn chạy main @ 92c40d2 (run 122). Báo cáo không nêu | **Đã ghi** vào R4 và R6 (trạng thái pipeline, máy chủ đang chạy bản nào); cần người có quyền đọc log job 142735877162 để sửa |
| L-13 | Lớn | R6 §1 | Gói bàn giao trỏ tới baseline 3a4457a và bản build 03cada5, không phải bản mới nhất | **Đã sửa:** release candidate dựng từ main @ 95add70 (02/12, 240,5 MB, SHA-256 2DE4CC15…F5BC0092, 14 scene, 0 lỗi), mã nguồn trỏ 95add70 |
| L-14 | Lớn | R4 Bảng 8 | Quyết định "AI tier" và "một phiên mỗi tài khoản" vẫn dẫn NFR-06/NFR-04 sai (đúng là NFR-04/NFR-03); R6 ghi máy tham chiếu của NFR-03 (đúng: NFR-02) | **Đã sửa** |
| L-15 | Lớn | R4 §1.5 | Cây thư mục sinh từ nhánh PR #9 (216a376) chứ không phải main; số file test lệch | **Đã sửa:** sinh từ origin/main |
| L-16 | Lớn | R2, R6 | Câu "Hướng dẫn cài đặt dùng Unity 6000.6.2f1", "Note on 25/11/2026 Android…", "pipeline passes… run 103" lỗi thời | **Đã sửa** |
| m-11 | Nhỏ | R4 Bảng 11 | "31 controller classes in 27 files" (thực tế 28 tệp); dấu chấm thừa trong ADR | **Đã sửa** |
| m-12 | Nhỏ | R6 | Ảnh game còn lại của giao diện cũ | **Đã sửa:** chụp 11 ảnh trên release candidate 95add70 (khung cửa sổ, menu, 2 bước hướng dẫn, ngăn bạn bè, bảng xếp hạng, nhiệm vụ, bộ sưu tập, 3 trang cài đặt); 35/35 ảnh game của R6 là giao diện mới; 8 ảnh admin web giữ nguyên (giao diện admin không đổi) |
