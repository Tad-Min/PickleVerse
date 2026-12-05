# Những chỗ nhóm cần tự điền – Reports 1–7 (cập nhật v2.4, 02/12/2026)

Danh sách này lấy từ lần quét toàn văn 7 báo cáo (thân bài, trang bìa, header/footer) và 2 workbook. Cột "Tìm (Ctrl+F)" là đoạn chữ đang đứng ở chỗ cần điền.

**Lưu ý quan trọng:** file .docx được sinh lại từ `Doc/Project_report/Report_v2/build`. Nếu sửa tay trong Word rồi chạy `build_all.ps1`, phần sửa tay sẽ mất. Có hai cách:
- gửi giá trị cho người chạy bộ sinh để đưa vào mã nguồn báo cáo; hoặc
- chỉ sửa tay trong Word sau lần dựng cuối cùng.

Các giá trị nhóm đã điền tay vào R1–R6 (bản 02/12, 13:42–15:09) đã được đưa vào bộ sinh ở v2.4, nên dựng lại không mất và Report 7 đã nhận theo. Bản Word nhóm sửa tay được lưu ở `D:/pkvtemp/user_edit_backup_0212_1523/`.

## A. Thông tin chỉ nhóm biết

| # | Thông tin | Trạng thái v2.4 | Còn cần làm |
|---|---|---|---|
| 1 | Mã lớp (class) | Nhóm bỏ lớp và học kỳ khỏi R1 Bảng 1 (chỉ còn "Group GFA26SE111"); R7 theo | – |
| 2 | Ngày Review 1 | Câu "the date of Review 1 … not recorded" đã bỏ khi điền ngày đồng ý | Không bắt buộc; nếu muốn ghi thì gửi ngày |
| 3 | Ngày GVHD đồng ý 16 thay đổi (R1 Bảng 12) | Đã điền đủ: 12 dòng 02/10/2026, 4 dòng 26/09/2026 (Onboarding self-assessment sửa thành 02/10/2026 lúc 15:42) | – |
| 4 | Link Figma | Nhóm bỏ câu "No Figma … recorded" ở R3 §5 và R4 §3.5; R7 theo | – |
| 5 | Phiên bản OpenAI Codex | Đã điền "Codex 6.2 sol" ở R2 (bảng công cụ và bảng AI usage) và R7 | Kiểm tra lại đúng tên model mà Đạt dùng |
| 6 | Người hướng dẫn ngoài (Ext Supervisor) | R7 bìa ghi "None" | Xác nhận |
| 6a | Dòng GVHD ở R1 Bảng 2 (Project team) | Nhóm đã xoá dòng; R7 theo. Câu mở đầu §2 vẫn ghi "four … students and one supervisor" | – |
| 6b | Người kiểm tra nội dung do AI tạo (R2 bảng AI usage) | Đã điền: thêm Huỳnh Trung Kiên (diagrams/documents), Trần Nguyễn Hiếu Thuận (3D assets) | Bản Word ghi "Thiếu Thuận" – đã sửa thành "Hiếu Thuận" theo danh sách nhóm |

## B. Điền sau khi sự kiện diễn ra

| # | Việc | Báo cáo / vị trí | Tìm (Ctrl+F) |
|---|---|---|---|
| 7 | Ngày và kết quả buổi chạy demo với GVHD | R5 §1 và §6; R7 VI.1, VI.6 | `planned for 07–11/12/2026` |
| 8 | Ngày nộp thực tế M07, M08, M10 (đang "(–)") | R2 §10 Bảng 9; R7 II.10 | `In progress (–)`, `Planned (–)` |
| 9 | Commit / tag v1.0 dùng ở buổi bảo vệ | R6 §1; R2 §9 (Tags) | `release will be tagged v1.0` |
| 10 | Slide bảo vệ | R6 §1 Bảng 1 dòng "Defence slides" | **Đã có link Canva**. Link đang là link **/edit** (ai có link được sửa); nên đổi sang link chỉ xem (Share → View only). Trạng thái vẫn "Planned" |
| 11 | Ghi nhận xét của hội đồng/GVHD (nếu có biên bản) | R1 §10, R2 §11 (Meeting records) | `Q&A` |

## C. Kết quả cần nhóm làm rồi mới điền được (R5)

| # | Việc cần làm | Ca kiểm thử / mục | Trạng thái v2.4 |
|---|---|---|---|
| 12 | Usability test với 10 sinh viên chưa chơi | TC-N01, NFR-01, OBJ-01 | Pending |
| 13 | Đo RTT 10 trận và FPS trên máy tham chiếu và điện thoại Android | TC-N02, TC-N03, NFR-02, OBJ-03 | **Đã đo lại 10 trận (EV-35, 02/12/2026): TC-N02 vẫn Failed.** RC 95add70, 1 cửa sổ game, 10 trận ranked 1v1 với bot trên dedicated server: RTT p95 180 ms trên 310 mẫu (từng trận 160–194 ms), cả 10 trận đều đi qua relay Photon; mục tiêu ≤ 100 ms. FPS trên laptop nhóm (i5-11400H, RTX 3050) trung bình 140,8 – nhưng không phải máy tham chiếu, nên TC-N03 vẫn Pending. Bằng chứng: `evidence/nfr02/nfr02_summary_20261202.txt`. Muốn đạt cần tìm vì sao client đi qua relay thay vì nối thẳng tới game server (lần nối thẳng duy nhất ở EV-32 có 48–56 ms). Phần Android cần APK mới (protocol 22) và một điện thoại |
| 14 | Đánh giá độ chính xác AI với nhãn chuyên gia; đo thời gian phân tích từ log worker trên staging | TC-N05, TC-N06, NFR-04, OBJ-02 | Pending |
| 15 | Diễn tập khôi phục (restore ≤ 1 h) và 20 lượt tập offline | TC-N08, TC-N11, NFR-05 | Pending; uptime tự đo đến 15/12 (TC-N07) |
| 16 | Đổi (rotate) các khoá bị lộ trong lịch sử Git và quét secret | TC-N09, D-17, R-02 | Pending |
| 17 | Chạy thử trên Windows 10 và Android 8+ | TC-N10, NFR-07 | Pending; cần APK mới (protocol 22) |
| 18 | Phòng riêng 2v2 với 4 tài khoản người thật; gửi lại attempt trùng trên staging | DS-03a, DS-01b | Pending |
| 19 | Mua gói thành viên qua PayOS (tiền thật) | TC-F20-03 | **Passed** (02/12/2026, chủ tài khoản Nguyễn Gia Huy). Bằng chứng: `evidence/payos/` (trang PayOS "Thanh toán thành công" 49,000 VND và trang "Quay lại game"). Kết quả trong game (MSG83, +3.000 Elite Token) chưa có ảnh – thêm nếu còn chụp được |
| 20 | Sửa D-51 (chữ nút Play), D-50 (admin web đá phiên game), CI main đỏ từ run 124 | R5 §4 | **Chưa đổi sang Fixed.** Lúc dựng v2.4, GitHub không có commit nào sau main @ 95add70 (01/12 21:35) trên mọi nhánh, và không có lượt CI nào sau run 129 (failure). Khi bản sửa được push và CI xanh thì ghi Fixed kèm mã commit và số run |

## D. Không cần điền (đã kiểm tra)
- Header/footer ghi "Page 1 of 1": đây là trường PAGE/NUMPAGES, Word tự cập nhật khi in hoặc mở.
- Trang bìa R1–R6 ("Ho Chi Minh City, December 2026"), bìa R7, tên nhóm, mã SV, GVHD: đã đủ.
- Cover và Test Statistics của 2 workbook: đã đủ (Creator, Issue Date, Version, chủ sở hữu). Test Cases workbook lên 2.2 (TC-F20-03).
- Mã SV của GVHD ghi "–" là đúng (không áp dụng).
- R7 §VIII.5 Acceptance Record ghi "Not applicable" (không có khách hàng thật) là đúng theo template.
