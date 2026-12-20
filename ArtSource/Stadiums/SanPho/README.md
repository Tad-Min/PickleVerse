# Sân phố: bối cảnh quanh sân, ngày và đêm

Khu phố Việt Nam bao quanh hai sân trong game. Dựng bằng Blender 5.1 (toàn bộ bằng script), ánh sáng ngày và đêm được nướng sẵn vào ảnh và vào đỉnh lưới, nên trong game khu phố không cần đèn thời gian thực và không đổ bóng thời gian thực.

## Các bước dựng lại
Làm trong `BlenderWork/san_pho/src` (chép các tệp ở đây vào đó; thư mục làm việc `work/` nặng nên không nằm trong git). Biến `NHE=1` dựng bản nhẹ cho game, không có biến này là bản đầy đủ để kết xuất phim. Các script dùng đường dẫn gốc `D:/Github/PickleVerse/`, đổi lại nếu repo nằm chỗ khác.

1. `NHE=1 TEN=nhe blender --background --python scene.py`, rồi `NHE=1 TEN=nhe_dem blender --background ../work/nhe.blend --python night.py`
2. `blender --background ../work/nhe.blend --python tach.py`: gom hình khối
3. `blender --background --factory-startup --python nhin.py`: mặt nào nhìn thấy được, từ đâu, gần bao nhiêu
4. `python lat.py`, `python trai.py`, `python chia.py`: quay đúng chiều, bỏ mặt khuất, xếp ảnh, chia mặt dài
5. `bash nuong.sh`: nướng màu và ánh sáng (khoảng một tiếng trên RTX 3050, có nghỉ để card nguội)
6. `bash phu.sh`: ảnh phản chiếu, mây, chùm lá; `python troi.py`: bảng màu trời; `blender --background ../work/nhe_dem.blend --python dem_them.py`: nón sáng, đèn xa
7. `python cay_tam.py`, `python xuat.py luoi anh`: ghi lưới và ảnh vào `work/xuat`
8. Unity: `-batchmode -executeMethod StreetInstaller.InstallAndQuit` (hoặc biến `PKV_STREET_EXPORT` trỏ tới thư mục xuất). Chạy lại được nhiều lần.

## Trong game
- `Assets/EnvironmentContent/SanPho`: lưới (một tệp nhị phân), ảnh, chất liệu, shader, prefab.
- 530 nghìn tam giác, 36 khối lưới, 12 chất liệu. Ba ảnh màu 4096, ảnh ánh sáng 2048 cho ngày và đêm.
- `StadiumEnvironment.streetSky` có giá trị thì sân dùng bối cảnh này: trời, ánh sáng nền và nắng lấy theo số đo trên nền gạch đã nướng (`MatchEnvironmentLighting.ApplyStreetAmbient`).
- Mặt sân chuyên nghiệp, vạch, lưới, mốc vào sân và giới hạn camera giữ nguyên. Sân ngoài trời giữ rào lưới, ghế và biển riêng; khu phố nâng thêm 0,29 m cho khớp nền.
- Nắng thấp 21° nên vật phía tây và nam đổ bóng dài: chiều cao phải nhỏ hơn (khoảng cách tới x = -4,5) × 0,435.
