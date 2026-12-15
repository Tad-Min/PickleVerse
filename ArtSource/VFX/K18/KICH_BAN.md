# Vợt K18 — kịch bản và ngân sách (bản demo Blender, chờ duyệt)

Ba phần, dựng trong Blender để duyệt trước khi đưa vào game:

1. **Mô hình vợt K18** (`ArtSource/Paddles/K18`): `make_k18_maps.py` (bản đồ màu, độ cao, mặt nạ), `build_k18.py` (model, bake, ảnh), `K18Paddle.blend`.
2. **Hiệu ứng khi đánh bóng** (`ball_demo.py`, 6,9 giây, 60 fps).
3. **Cinematic khi mở xem vợt "Lăng Cóc Thức Giấc"** (`Reveal/k18_reveal.py`, 25 giây): `sculpt_toad.py` và `build_toad.py` dựng linh vật, `make_reveal_textures.py` vẽ texture.

## 1. Mô hình vợt

| Phần | Cách dựng |
|------|-----------|
| Mặt vợt | Nền carbon đan chéo màu đen. Cóc chia thành 25 mảng, mỗi mảng phồng riêng theo tầng (lưng ba lô thấp, nắm tay và lông mày cao nhất, 2,2 mm). "K18" và nét cọ nổi 0,9 mm. Đường bo mạch khắc chìm 0,45 mm, có gờ nổi hai bên và phát sáng. Có thêm mạch chìm mờ, chỉ thấy khi ánh sáng lướt qua. |
| Viền | Vành đen bọc ngoài, ống neon chạy cam → xanh lá → xanh dương đúng như ảnh mẫu. |
| Cổ vợt | Cao su đen hai gờ. |
| Tay cầm | Dây thừng ba màu quấn xoắn, từng sợi là khối nổi thật. |
| Đuôi vợt | Dây xanh lá ôm hai bên, huy hiệu đen với ba ô FPT nổi, chữ nổi. |
| Bản đen tuyền | Cùng model: shader ẩn toàn bộ họa tiết, chạm nổi ép phẳng. |

Mô hình cao 0,4118 m, gốc ở đáy cán, giống mọi vợt khác. Bản cuối 29,8 nghìn tam giác (Dragon Ruby 25 nghìn, Sakura 29,3 nghìn). Chạm nổi lấy từ lưới dày 3,3 triệu tam giác bake vào bản đồ pháp tuyến.

**Bản đồ hiện dần** (`*_reveal.png`): mỗi điểm ảnh có mã bộ phận (bo mạch, cóc, K18, viền, dây quấn, F, P, T) và thứ tự 0–1 trong bộ phận đó. Một con số cho mỗi bộ phận là đủ để bo mạch chạy, cóc hiện, chữ K18 được viết theo đúng nét bút, từng chữ F-P-T được dập.

## 2. Hiệu ứng khi đánh bóng

| Thời gian | Hình ảnh |
|-----------|----------|
| Chạm bóng | Chớp sáng trắng, vòng sáng, tia lửa ba màu. |
| Bóng bay | Ba dải lụa #FF7518, #43D62C, #168BFF bện quanh đường bay: sát bóng thì gọn, càng xa càng uốn lượn rộng, mặt dải xoay nhẹ nên lúc rộng lúc hẹp. Bóng có ba quầng sáng quay quanh. |
| Cuối dải | Dải xơ dần, vỡ thành tia sáng bốn cánh lấp lánh, trôi nhẹ rồi tắt. |

## 3. Cinematic — 25 giây, bấm để bỏ qua

| # | Giây | Cảnh | Hình ảnh |
|---|------|------|----------|
| 1 | 0,0–4,3 | Toàn cảnh | Tối thui. Hai ngọn đuốc đầu bùng lên, rồi từng cặp phía sau cháy nhanh dần: 9 trái, 9 phải. Cuối đường là tượng cóc đá phủ rêu trên ngai đá. Máy quay tiến chậm. |
| 2 | 4,3–7,0 | Bay vào, cận mắt | Máy quay lao dọc hàng đuốc tới sát mặt tượng. Mắt chớp một lần rồi rực xanh. |
| 3 | 7,0–11,2 | Về góc đầu | Máy quay lùi về toàn cảnh. Đường bo mạch chạy dọc sàn, leo bậc thềm, lan trên tường và lưng ngai. Ba nguồn năng lượng xoáy vào thành lõi, lõi nhập vào ngực tượng. |
| 4 | 11,2–12,0 | Trung cảnh | Tượng rung, vết nứt sáng ba màu. |
| 5 | 12,0–14,4 | Vỡ tượng | Tượng nổ tung (có đoạn quay chậm). Cóc sống bật dậy, hạ thấp người vận sức, ba dải năng lượng quấn quanh, hai tay ép thành quả cầu. |
| 6 | 14,4–16,3 | Đúc vợt | Cóc giơ hai tay, vợt đen tuyền hiện ra. Ba nguồn năng lượng đổ vào vợt, cóc tan thành ánh sáng bay vào theo. |
| 7 | 16,3–20,3 | Cận vợt, từ đỉnh xuống | Bo mạch sáng dần ba màu, cóc hiện lên mặt vợt, "K18" được viết bằng ngọn bút lửa. |
| 8 | 20,3–22,9 | Tay cầm, đuôi vợt | Ba dải năng lượng xoáy ôm tay cầm tới đâu dây hiện màu tới đó. F, P, T dập xuống từng chữ. |
| 9 | 22,9–25,0 | Kết | Ba mảng năng lượng xanh dương, cam, xanh lá (theo dáng logo FPT) phủ kín màn hình rồi mở ra: vợt trong phòng lưới trắng, đúng góc xem mặc định của shop. |

## Ngân sách khi vào game

| Hạng mục | Bản demo | Trong game (12/12/2026) |
|----------|----------|-------------------------|
| Vợt | 29,8 nghìn tam giác; 8 ảnh 2048 | 29,8 nghìn tam giác; mặt 2048, cán 1024, mask 1024, bản đồ từng phần 1024 (đọc không lọc) |
| Cóc sống | 46,6 nghìn tam giác, màu theo đỉnh | 24,3 nghìn tam giác, màu theo đỉnh, 4 phần (thân, mắt, chữ trên băng đô, logo áo), 11 xương, clip 4,5 giây phát qua Animator |
| Tượng vỡ | 84 mảnh, 112 nghìn tam giác | 64 mảnh, 58,3 nghìn tam giác; mảnh bay tính trong shader đỉnh (CPU không tốn) |
| Lăng đá | khoảng 55 nghìn tam giác (rêu 20 nghìn) | 55 nghìn tam giác (đá 23,8 nghìn, rêu 20,2 nghìn, giá đuốc 6,5 nghìn, bo mạch 2,5 nghìn); ảnh đá và khối 1024, rêu 512, chiếu theo ba mặt |
| Đuốc | 18 đèn thật | 18 ngọn lửa flipbook (1 ảnh 1024×768); ánh sáng của lăng qua mảng tối đa 28 đèn trong shader, không đèn thật; điện thoại: hai đuốc cùng bên chung một đèn |
| Hiệu ứng ánh sáng | thẻ Blender | dựng lại mỗi khung hình trong 3 lưới động (tối đa 3.600 thẻ sáng, 9.000 đỉnh dải năng lượng), lúc đông nhất khoảng 650 thẻ; không cấp phát bộ nhớ |
| Âm thanh | — | `SFX_K18_Intro` 24,5 giây stereo, Vorbis |

Điện thoại: không xóa phông, bỏ lớp rêu thẻ, ít hạt hơn, đuốc gộp đèn theo cặp; giữ bloom và vignette nhẹ.
