# Kiểm tra đồng bộ Reports 1–7 và hai workbook – 06/12/2026

**Bản kiểm tra:** main @ c4aef27 (sau khi PR #14 được merge):
- `Word_V3/SEP490_Report1…7_*.docx`
- `Report_v2/SEP490_Report5_Test_Cases.xlsx` (Cover 2.8)
- `Report_v2/SEP490_Report5_Unit_Test.xlsx` (Cover 2.2)

**Cách làm:** đối chiếu bằng script (`D:/pkvtemp/sync/check_wb.py`, `check_ids.py`, `check_more.py`, `check_r7.py`):
- So từng ô của bảng trong report với workbook.
- Đối chiếu mọi mã định danh với định nghĩa ở R3 và với workbook.
- So từng đoạn và dòng bảng của R7 với R1–R6, sau khi chuẩn hóa số chương, số bảng, số hình và số tài liệu tham khảo.

## Đã khớp (không xung đột)

| Đối chiếu | Kết quả |
|---|---|
| Workbook Test Cases | 235 case, không trùng mã; 224 case tính vào cam kết; 159 Auto; 217 Passed / 3 Failed / 15 Pending |
| R5 Table 2 và bản chép ở R7 ↔ sheet Test Cases | 224/224 dòng khớp từng ô: mô tả, level, kỹ thuật, Covers và Related, kết quả mong đợi, Auto/Manual |
| R5 Table 3 (và R7) ↔ sheet Commitment | 47/47 dòng khớp |
| R5 Table 4 (và R7) ↔ Test Statistics §1 | 11/11 ngưỡng khớp (100 %, 79, 0, 1, 94,4 %, 224, 100 %, 92,3 %, 67,7 %, 75 %, 75 %) |
| R5 Table 5 (và R7) ↔ Test Statistics §3 | Khớp (Component 52/52, Integration 101/101, System 78/60/3/15, Acceptance 4/4, UAT 8/6/0/2) |
| R5 Table 10 (và R7) ↔ sheet Demo Scenarios | 8/8 kịch bản khớp kết quả và ngày |
| R5 §7 ↔ kết quả trong workbook | Mọi case được nêu ở một dòng "Covered" đều Passed |
| Mã định danh | R3 định nghĩa đủ UC-01…79, FR-01…35, BR-01…66, UI-01…49, NFR-01…08, MSG01…89, TR-01…17, không thiếu số nào. R1, R2, R4–R7 và hai workbook không dùng mã nào ngoài các mã này (trừ "Earlier NFR-09/11/12 (Report 3 v1.7)" trong cột Note, là ghi chú lịch sử) |
| Mã TC trong report | Đều có trong workbook. TC-F04-R1, TC-F11-A1 và TC-S03-03 chỉ xuất hiện trong câu ghi việc chúng đã bị bỏ |
| Mã EV trong report | Đều có trong workbook |
| Workbook Unit Test | 10 sheet UT-01…UT-10 với 65 case (23 normal, 16 abnormal, 26 boundary); khớp R5 "10 functions, 65 unit test cases". UT-01, 02, 04, 05 mà R4 nhắc tới đều có |
| Phiên bản workbook | Mọi report ghi Test Cases 2.8 và Unit Test 2.2, khớp sheet Cover |
| R7 ↔ R1–R5 | Giống nhau, chỉ khác số chương, số hình, số bảng và số tài liệu tham khảo |

## Chỗ lệch

| # | Mức | Vị trí | Lệch | Cách sửa |
|---|---|---|---|---|
| 1 | Lớn | R7 VIII.4, đoạn "Documents and testing" | Ghi "Nguyễn Văn Thành Đạt 23 (WF-03) and Huỳnh Trung Kiên 17 (WF-04)", "the 11 manual results of the NFR and extension cases", "GitHub Actions (CI) 92 results". Workbook 2.8 (sau khi PR #12 tự động hóa 15 case): Thuận 15, Huy 10, **Đạt 19, Kiên 7** kết quả chạy tay của workflow; Huy **10** kết quả chạy tay NFR/mở rộng và 51 kết quả EditMode; **CI 89**; **local test stack 13** (EV-36 – EV-38); 6 case admin web đã tự động hóa vẫn mang kết quả chạy tay của Kiên. Tổng 220 = 217 + 3 | Cập nhật đoạn văn theo số của workbook 2.8. |
| 2 | Nhẹ | R7 VII §3 (bản chép R6 §3) và V §3.5 (bản chép R4 §3.5) | R6 §3 có nghĩa tiếng Anh sau nhãn tiếng Việt (ví dụ "ĐĂNG NHẬP (Sign in)", "Tạo tài khoản (Create an account)"); khoảng 28 bước trong R7 VII không có, dù chính R7 ghi "quotes the labels … with their English meaning". R7 V §3.5 thiếu "(Try again)" mà R4 có | Chép lại các bước của R6 §3 và câu của R4 §3.5 sang R7. |
| 3 | Nhẹ | Workbook Test Cases: Cover (Software version) và Test Statistics (Software version) | Ghi "release candidate PickleVerseV0.8.1 … not yet retested", nhưng EV-40 (TC-N10) đã chạy trên APK của release | Thêm "Android APK of the release for EV-40". |
| 4 | Nhẹ | Workbook Test Cases | 6 case đã tự động hóa (TC-F15-01, TC-F15-03, TC-F15-E1, TC-F16-03, TC-F18-02, TC-F18-03) vẫn ghi kết quả chạy tay của Kiên (EV-15, EV-32) làm kết quả cuối. Vài dòng có tester "Local test stack" vẫn giữ ghi chú của lần chạy tay cũ (EV-15, EV-17). Report lại ghi kết quả tự động được ghi theo người hoặc công cụ chạy | Ghi kết quả của lần chạy tự động (EV-38/EV-39) cho 6 case này, hoặc ghi chú rõ. |
| 5 | Nhẹ | Sheet Test Runs | Không có dòng riêng cho EV-09, EV-13, EV-15, EV-16, EV-17, EV-20, EV-21, dù R2, R5, R7 có nhắc; các mã này chỉ nằm trong dòng Round và cột Note | Thêm dòng cho các lần chạy này, hoặc để nguyên vì đã có trong dòng Round. |
| 6 | Cần nhóm xác nhận | Workbook Unit Test ↔ R5 §1 | Cả 10 sheet ghi "Created By: Nguyễn Văn Thành Đạt" (kể cả ShotInput, SinglesRules và TrainingEngine), trong khi R5 §1 ghi component test được viết "by each module owner" | Sửa "Created By" theo người viết thật, hoặc sửa câu ở R5 §1. |

## Đã sửa (06/12/2026, nhánh fix/report-workbook-sync)
- **#1 – R7 VIII.4:** đoạn số kết quả theo người ghi nay theo workbook 2.8. Thuận 15, Huy 10, Đạt 19, Kiên 7 kết quả chạy tay của workflow; Huy 51 kết quả EditMode và 10 kết quả chạy tay NFR/mở rộng; CI 89; local test stack 13; 6 case admin web mang kết quả chạy tay của Kiên. Tổng 220, gồm 217 Passed và 3 Failed.
- **#2 – R7 VII §3 và V §3.5:** 29 đoạn được chép lại theo R6 §3 và R4 §3.5, có đủ nghĩa tiếng Anh sau nhãn tiếng Việt. Sau khi chạy lại script so R7 với R1–R6, các đoạn chỉ còn khác ở số chương, số hình và số tài liệu tham khảo.
- **#3 – Workbook Test Cases:** Cover B7 nay ghi "retested only with the smoke test TC-N10 of its Android APK (EV-40, 06/12/2026)". Test Statistics C3 lấy giá trị từ Cover!B7 nên tự cập nhật. Đã ghi thêm vào dòng 2.8 của Record of change và tính lại bằng Excel.
- **Chạy lại script:** các bảng của R5 và R7 vẫn khớp workbook 100 %.
- **Chưa sửa:** #4, #5 (nhẹ) và #6 (cần nhóm xác nhận người viết unit test).

## Lỗi đánh số lại hai lần (phát hiện và sửa ngày 06/12/2026, nhánh fix/workbook-id-renumber)
- **Nguyên nhân:** khi gộp workbook với PR #12, bước đánh số lại chạy thêm một lần lên cả các ô đã theo số v3.
- **Đã sửa 29 ô** (cột Covers, Related, Expected, Note) bằng Excel:
  - TC-F19-03, TC-F19-04, TC-F19-06 (tin nhắn): FR-33 → FR-34.
  - TC-F20-01 – TC-F20-05 (membership): FR-34 → FR-35.
  - TC-F01-10: MSG82 → MSG83.
  - TC-F17-05: MSG83 → MSG84.
  - TC-F20-02, TC-F20-05: MSG77 → MSG78.
  - TC-F20-03: MSG81 → MSG82.
  - Đã ghi vào dòng 2.8 của Record of change.
- **R5 Table 2 và bản chép ở R7:** đã sửa mã MSG của TC-F01-10 và TC-F17-05; có ghi chú ở dòng v3.4 của R5.
- **Kiểm lại:** so mọi ô với workbook gốc (main 2.3, đánh số lại một lần) thì không còn lỗi đánh số. Các bảng của R5 và R7 vẫn khớp workbook 100 %.
- **Bốn chỗ khác biệt còn lại** là nội dung do PR #12 sửa, không phải lỗi đánh số; cần nhóm (Đạt) xác nhận:
  - TC-F15-02: Related đổi từ FR-29 thành "BR-04, FR-02".
  - TC-F15-03, TC-F16-03, TC-F18-02: kết quả mong đợi viết lại, không còn mã MSG58, MSG60, MSG62.
