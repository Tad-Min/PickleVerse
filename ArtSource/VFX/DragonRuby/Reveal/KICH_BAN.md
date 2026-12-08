# Dragon Ruby — "Hỏa Long Nhập Vợt" v2 (VFX khi mở xem vợt trong Cửa hàng / Bộ sưu tập)

Bản demo dựng trong Blender để duyệt trước khi đưa vào game. Video 60 fps, dài 10 giây.
Trong game, hiệu ứng chạy một lần mỗi khi người chơi mở xem Dragon Ruby. Nhấn hoặc kéo xoay vợt sẽ bỏ qua đến cảnh cuối.

v2 (08/12): thêm đoạn rồng cuộn mình thành hình số 8 nằm ngang (∞), đầu ở giữa nhìn thẳng ống kính rồi gầm, sau đó cắm đầu lao vào vợt.
Màu sắc giữ như v1 (người dùng đã duyệt màu). Thân rồng dài thêm 1,7 lần (`sculpt_long.py`) để đủ cuộn hai vòng.

## Sân khấu chung (mọi vợt)
- Phòng lưới trắng: sàn và các tường trắng, kẻ ô vuông 15 cm bằng nét xám đậm, ánh sáng dịu từ trên xuống, góc phòng nằm sau bên trái vợt.
- Vợt lơ lửng ở giữa phòng, quay chậm như hiện tại. Camera đặt ở góc 3/4 bên phải.

## Phân cảnh Dragon Ruby v2

| # | Thời gian | Nhịp | Hình ảnh | Ánh sáng / camera |
|---|-----------|------|----------|-------------------|
| 1 | 0,0–0,5 s | Tĩnh | Phòng trắng như mọi vợt. Vòng lửa nhỏ bén dưới chân vợt. | Sáng bình thường. |
| 2 | 0,5–1,0 s | Bay ra | Đèn phòng tắt dần. Cột lửa bùng ở sàn, rồng trồi lên xuyên qua sàn. | Phòng tối, lửa là nguồn sáng chính. |
| 3 | 1,0–3,0 s | Bay một vòng | Rồng bay xoắn ốc một vòng quanh vợt, rắc tàn lửa theo đường bay. | Camera đẩy vào chậm. |
| 4 | 3,0–4,8 s | Uốn lượn, cuộn lại | Rồng vút lên phía trước vợt, uốn lượn vẽ hình số 8 nằm ngang. Thân cuộn thành hai vòng ∞, đầu về giữa nút giao. | Camera lùi và ngẩng lên để thấy cả vòng cuộn lẫn vợt. |
| 5 | 4,8–5,15 s | Nhìn thẳng | Rồng quay đầu nhìn thẳng ống kính, thân cuộn ∞ phía sau. | Camera đẩy vào cận cảnh. |
| 6 | 5,15–6,15 s | Gầm | Ngóc đầu, há miệng gầm: ba vòng sóng lửa nở ra phía ống kính, vòng lửa dưới sàn bùng cao, thân cuộn rung lên. | Rung camera. |
| 7 | 6,15–6,55 s | Cắm đầu | Rồng gập đầu xuống, cắm thẳng vào tâm mặt vợt. | Camera hạ xuống bám theo. |
| 8 | 6,55–7,1 s | Nhập vợt | Chớp sáng, tia lửa văng. Thân rồng tháo vòng cuộn, tuôn theo đầu chui hết vào mặt vợt. | Rung nhẹ. |
| 9 | 7,1–8,6 s | Hiện thân, tỏa lửa | Chớp lần hai. Các nét vàng của con rồng vẽ trên mặt vợt bừng sáng từ tâm ra viền rồi xuống cán. Lửa tỏa khắp sàn, leo lên tường, nét lưới đỏ rực. | Đèn phòng sáng lại sau làn lửa. |
| 10 | 8,6–10 s | Kết | Phòng trắng trở lại, mặt vợt còn ánh than hồng, vợt quay chậm. | Góc xem mặc định của cửa hàng. |

## Ghi chú đưa vào Unity (sau khi duyệt)
- Con rồng dùng mô hình tạc (`ArtSource/VFX/DragonRuby`, bản thân dài cho màn này). Thân bám theo một đường spline, đuôi đi đúng vết đầu.
- Lửa, tàn lửa, sóng xung kích, chớp sáng: particle và mesh có shader phát sáng. Đèn phòng và nét lưới phát sáng điều khiển bằng script theo dòng thời gian trên.
- Phòng lưới là shader procedural (không cần texture), dùng chung cho mọi vợt.
