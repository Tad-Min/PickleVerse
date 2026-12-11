# Vợt Sakura, hiệu ứng Anh Đào Theo Gió và màn trình diễn Hoa Anh Đào Lốc Xoáy — 09/12/2026

Mã skin: `paddle.sakura`. Ảnh gốc: `ArtSource/Paddles/Sakura/reference.png` (Vợt Sakura mộng mơ hoa anh đào.png của người dùng). Bản demo Blender
của model, hiệu ứng bóng và màn trình diễn (v2, 12 giây) đã được người dùng duyệt trước khi đưa vào game.

## Model 3D (Blender 5.1, chỉ dùng script, chạy nền)

1. `ArtSource/Paddles/Sakura/make_sakura_maps.py`: đo đường viền vợt theo từng hàng ảnh, nắn và phóng ảnh lên 2048, tách vùng hoa hồng, hoa
   đậm, trắng, xanh, thân cây và vàng, ghép độ cao chạm nổi. Kết quả: bản đồ màu, độ cao, normal và mask (R kim loại, G che khuất, B phát
   sáng, A độ bóng) cho mặt vợt và bộ cán (dải quấn, hoa nhỏ, tim hoa, mẫu màu).
2. `ArtSource/Paddles/Sakura/build_sakura.py`: khung ống hồng quét theo đường viền, mặt trước và mặt sau chạm nổi theo bản đồ độ cao (giảm
   còn khoảng 4.600 tam giác mỗi mặt), cổ vợt 6 sợi dây hồng, cán quấn lụa hồng trắng 4 dải có hoa nhỏ, chuôi là chóp tròn với hai vòng
   hoa anh đào năm cánh có khía. 29.310 tam giác. Chế độ `build`, `render`, `thumbnail`, `export` như Blue Phoenix.
3. Unity: shader `PickleVerse/Paddle/Sakura` (PBR, clear coat, ánh hồng thở và trôi xuống trên các bông hoa, vài đốm lấp lánh, viền
   sáng hồng). Texture mặt 2048, bộ cán 1024, mask 1024; PNG không kênh alpha thừa. **PickleVerse > Shop > Rebuild Sakura paddle, effect and
   reveal** tạo vật liệu, prefab shop/thi đấu/replay, thumbnail, mục catalog (giá gợi ý 850 ELITE TOKEN, mới nhất trong shop), hiệu ứng
   bóng và màn trình diễn.

## Hiệu ứng đánh bóng "Anh Đào Theo Gió"

Nguồn duyệt: `ArtSource/VFX/Sakura/ball_demo.py`. Trong game (`PaddleSkinVfxBuilder.BuildSakura`):

- Bóng phát sáng hồng (quầng sáng mang một đèn hồng soi xuống sân qua module Lights, tối đa một đèn), dải sáng hồng sau bóng.
- Cánh hoa anh đào (4 dạng cánh) rụng theo quãng bay, xoay 3 trục, chao theo trường nhiễu, rơi chậm có lực cản, sáng hồng lúc rời bóng
  rồi nguội dần; đốm lấp lánh nhỏ.
- Lúc chạm: một làn cánh hoa bung ra, chớp sáng hồng và đốm lấp lánh.
- Chỉ người cầm vợt này mới tạo hiệu ứng (như các skin khác). Tối đa 180 hạt mỗi hệ.

## Màn trình diễn "Hoa Anh Đào Lốc Xoáy" (Cửa hàng và Bộ sưu tập)

12 giây, 9 cảnh quay như bản demo v2: toàn cảnh cây đang rụng hoa, cận chùm hoa, góc thấp ngang rễ cây bám mỏm đá, toàn cảnh dòng cánh hoa
cuộn thành lốc, trong lốc, cận vợt hiện ra, cánh hoa bung, cảnh hero, rồi một đợt gió cánh hoa quét qua ống kính và cảnh trở về phòng lưới
trắng. Âm thanh: `SFX_Sakura_Intro` (12 giây, stereo) do người dùng làm, phát từ giây 0. Bấm, chạm, phím hoặc kéo để bỏ qua.

- Blender: `sakura_reveal.py ... export <thư mục>` bake đá thủ tục thành bản đồ màu 2048 và normal 1024 trên lưới 6.000 tam giác, xuất lưới
  cảnh (`sakura_land.bytes`: đá, gỗ có UV vỏ cây, thẻ hoa, chùm hoa cận cảnh, khối hoa, 4 dãy núi) và dòng thời gian, cảnh quay, vị trí
  (`sakura_reveal.json`). `make_sakura_vfx_textures.py` vẽ cánh hoa, bông hoa, vỏ cây anh đào lát liền, quầng sáng, đốm sáng, dải sáng và
  nhiễu.
- Unity: **PickleVerse > VFX > Build Sakura reveal** tạo mesh (nén khi build, không giữ bản đọc trên CPU), vật liệu và dữ liệu
  `Resources/VFX/Reveals/paddle.sakura.asset`. `SakuraReveal` dựng bầu trời (mặt trời thấp, sương hồng), đồng cỏ, cỏ (uốn theo gió trên
  GPU) và dải gió bằng mã khi mở lần đầu; cánh hoa mô phỏng trên CPU đúng 60 Hz như bản demo trong một lưới động 6 đỉnh mỗi cánh, không cấp
  phát bộ nhớ mỗi khung hình. Phong cảnh dùng shader riêng (`Sakura Land`, `Sakura Grass`, `Sakura Petal`, `Sakura Sky`) với ánh sáng đặt
  qua uniform, không tạo bóng đổ.
- Camera: lớp `SkinReveal` có thêm hook cảnh quay và tiêu cự; Sakura đặt near/far của camera xem vợt trong lúc diễn rồi trả lại.

## Đăng bán trên trang quản trị

Vợt **không** được thêm vào `src/Database.sql`. `PaddleSkins` của backend đã có `paddle.sakura`, nên trang **Vật phẩm cửa hàng** liệt kê
SAKURA trong danh sách vợt có model; admin nhập giá và đăng bán như Blue Phoenix. Chỉ đăng bán sau khi bản game có model đã đến tay người
chơi (D-48).

## Kiểm thử (09/12/2026, Unity 6000.6.4f1 batch trên laptop RTX 3050 4 GB, 16 GB RAM)

- **EditMode 798/798** đạt, không bỏ qua test nào; **PlayMode 2/2**. Test mới: `SakuraOfferTests` (mục cửa hàng, model, kích thước, chạm nổi, mô tả
  hiệu ứng, mới nhất trong shop), `SakuraRevealTests` (dữ liệu, thứ tự câu chuyện, 9 cảnh quay kết thúc đúng góc xem của shop, ngân sách cảnh vật,
  cỏ, cánh hoa, âm thanh stereo 12 giây, và chạy trọn 12 giây: không lỗi, tối đa 7.676 cánh hoa, **0 byte cấp phát mỗi khung hình**, CPU trung
  bình 2,2 ms/khung hình trong Editor, trả lại phòng lưới, camera và vợt như cũ), `PaddleSkinVfxTests` (hiệu ứng bóng Sakura). Thứ tự "mới nhất"
  trong `DragonRubyOfferTests` và `BluePhoenixOfferTests` cập nhật theo Sakura.
- Backend: `dotnet build` 0 lỗi/0 cảnh báo; `--check-api-contract` **85/85** (không dùng database). Web admin: `npm run type-check` đạt.
- Hiệu năng trong cảnh Shop thật (Play Mode batch, 1080p, sau lần mở đầu): reveal Sakura p50 8,33 ms, p95 9,1 ms, p99 10,8 ms, chậm nhất 11,5 ms
  lúc đỉnh 7.500 cánh hoa; vợt không có reveal p50 8,33 ms, p95 8,4 ms. Khung đầu tiên làm nóng shader của vợt, dải gió và quầng sáng để không
  giật khi chúng xuất hiện.
- Bản exe Windows `artifacts/windows/PickleVerse-sakura-20261209` (Direct3D 12, 633 MB, không lỗi shader): Sakura chiếm khoảng 26,5 MB (vợt
  16,6 MB, màn trình diễn 9,5 MB, hiệu ứng bóng 0,4 MB). Chạy thử 30 giây, log không có lỗi.

Chưa chạy:
- `--check-content` (đăng bán, mua Sakura trên PostgreSQL tạm): máy không có Docker. Khi có Docker: `./scripts/Invoke-FunctionalChecks.ps1 -Build -Check content`.
- Mở Shop trong bản exe (cần người dùng đăng nhập) và trận online hai máy với vợt này; FPS trên máy yếu/mobile.
- Editor có cửa sổ bị treo/crash vì hết bộ nhớ khi biên dịch compute shader ray tracing của URP (không liên quan Sakura); mọi bước trên chạy
  bằng Unity batch.
