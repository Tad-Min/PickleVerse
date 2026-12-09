# Sakura — vợt và hiệu ứng (bản demo Blender, chờ duyệt)

Ba phần, dựng trong Blender để duyệt trước khi đưa vào game:

1. **Mô hình vợt "Sakura"** (`ArtSource/Paddles/Sakura`): dựng từ tranh `reference.png`, cùng chiều cao 0,4118 m và cùng mức chi tiết như Dragon Ruby và Blue Phoenix.
2. **Hiệu ứng khi đánh bóng trong trận** (`ball_demo.py`, 3 giây, 60 fps).
3. **Màn trình diễn khi mở xem vợt trong Cửa hàng / Bộ sưu tập** (`Reveal/sakura_reveal.py`, 12 giây, 60 fps).

## 1. Mô hình vợt

| Phần | Cách dựng |
|------|-----------|
| Mặt vợt | Tranh làm phù điêu thật trên cả hai mặt (mặt sau là mặt trước xoay lại). Hoa anh đào và thân cây nổi cao nhất, dải ruy băng "Sakura" và chữ nổi, sóng và mây chạm nổi thấp, bầu trời và núi thấp, mặt trăng lõm nhẹ. |
| Viền | Ống tròn màu hồng bóng, có đường ngọc trai mảnh ở cạnh. |
| Cổ vợt | 6 vòng dây hồng quấn chặt, che chỗ nối mặt vợt. |
| Tay cầm | Ruy băng satin hồng và trắng quấn xoắn (4 dải, nghiêng ~33°), có hoa anh đào nhỏ và cánh hoa rải trên dải quấn. |
| Đuôi vợt | Một cụm hoa anh đào lớn: 5 hoa vòng trên (hoa phía trước to nhất), 5 hoa vòng dưới xen kẽ và 1 hoa ở đáy. Mỗi hoa 5 cánh khum có khía ở đầu cánh, nhụy vàng cam. |

Kích thước: khoảng 29,3 nghìn tam giác (mặt vợt 13,2 nghìn, tay cầm và hoa 16,1 nghìn). Texture: 6 tấm 2048 (màu, pháp tuyến, mặt nạ cho mặt vợt và tay cầm), giống hai vợt trước.

## 2. Hiệu ứng khi đánh bóng (trong trận)

| # | Thời gian | Hình ảnh |
|---|-----------|----------|
| 1 | 0,0–0,6 s | Bóng bay tới, vợt vung. |
| 2 | 0,62 s | Chạm bóng: chớp sáng hồng nhỏ, một chùm cánh hoa bung ra quanh điểm chạm. |
| 3 | 0,6–2,2 s | Bóng bay theo đường vòng cung, kéo theo dải sáng hồng (trắng hồng sát bóng, nhạt dần về hồng), quanh bóng có quầng hồng và đèn hồng hắt xuống sân. Dọc đường bay bóng rải cánh hoa anh đào và vài đốm lấp lánh. |
| 4 | 1,0–3,0 s | Cánh hoa lượn lờ, xoay và rơi chậm xuống sau đuôi bóng rồi mờ dần. |

## 3. Màn trình diễn khi mở xem vợt — "Hoa Anh Đào Lốc Xoáy" (v2, 12 giây)

v2 (09/12): ngay từ 0 giây cây đã rụng hoa, chính những cánh hoa rơi đó tụ lại thành lốc xoáy; cây có rễ bám chặt mỏm đá; đá có vân, vết nứt, địa y và rêu; mặt đất có cỏ lay theo gió; xen cảnh cận và toàn cảnh; kết thúc một cơn gió cánh hoa quét ngang ống kính và nền trở về phòng lưới trắng của cửa hàng.

Khung cảnh: cây hoa anh đào nở rộ, rễ ôm mỏm đá; đồng cỏ quanh chân đá; phía sau là dãy núi với đỉnh phủ tuyết và mặt trời thấp, trời hồng tím.

| # | Thời gian | Cảnh | Hình ảnh |
|---|-----------|------|----------|
| 1 | 0,0–2,0 s | Toàn cảnh | Cây trên mỏm đá, núi và mặt trời phía sau. Cánh hoa đang rụng theo gió, cỏ lay. |
| 2 | 2,0–3,2 s | Cận (xóa phông) | Cành hoa nở dày, từng bông năm cánh có nhụy; cánh hoa bứt ra bay đi. |
| 3 | 3,2–4,4 s | Góc thấp | Rễ cây bám chặt mỏm đá, thân cây vươn lên, cánh hoa bay qua thành dòng. |
| 4 | 4,4–5,8 s | Toàn cảnh | Dòng cánh hoa từ cây cuộn lại thành lốc xoáy phía trước, các dải gió hồng xoay. |
| 5 | 5,8–6,9 s | Trong lốc | Camera tiến vào giữa cơn lốc, cánh hoa quét sát ống kính, che kín màn hình. |
| 6 | 6,9–8,0 s | Cận (xóa phông) | Giữa mắt lốc quầng sáng hồng lớn dần, vợt hiện ra và xoay. |
| 7 | 8,0–9,3 s | Trung cảnh | Lốc bung ra, chớp sáng hồng, cánh hoa bay tung, lộ vợt trước cây và mặt trời. |
| 8 | 9,3–10,6 s | Cảnh vợt | Cánh hoa rơi nhẹ nhàng quanh vợt, vợt lơ lửng quay chậm. |
| 9 | 10,6–12,0 s | Về cửa hàng | Một cơn gió cánh hoa quét ngang ống kính; sau đó nền là phòng lưới trắng (như ảnh iStock), vài cánh hoa còn rơi; camera về đúng góc xem mặc định của cửa hàng. |

Trong game: khung cảnh này hiện ra khi mở xem vợt, chạy một lần, chạm để bỏ qua, và kết thúc ở phòng lưới trắng với góc xem mặc định (giống Dragon Ruby và Blue Phoenix).
