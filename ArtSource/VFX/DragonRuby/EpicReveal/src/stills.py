import sys, cv2, numpy as np, shutil
sys.path.insert(0, 'src'); import timeline as T
from PIL import Image, ImageDraw, ImageFont
P = 'out/f60/f_%04d.png'
for n, f in (('01_ToanThanRong', 614), ('02_CanCanhMat', 890), ('03_CanCanhVay', 500), ('04_CanCanhLong', 788), ('05_RongGam', 714), ('07_VotHoanChinh', 1766)):
    shutil.copy(P % f, 'final/%s.png' % n)
bar = np.full((1080, 12, 3), 12, np.uint8)
a = cv2.imread('out/v1/art.png'); b = cv2.imread(P % 740)
cv2.imwrite('final/06_RongTrenVot_va_Rong3D.png', np.hstack([a, bar, b[:, 150:1770]]))
old = cv2.imread('out/v1/f_0370.png'); new = cv2.imread(P % 740)
if old is not None:
    q = Image.fromarray(np.hstack([old, bar, new])[..., ::-1]); d = ImageDraw.Draw(q); f = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 44)
    d.text((40, 30), 'Đầu rồng bản trước', font=f, fill=(240, 235, 225)); d.text((1972, 30), 'Đầu rồng mới', font=f, fill=(240, 235, 225)); q.save('final/08_DauRong_TruocSau.jpg', quality=93)
pick = {'S01': 2.2, 'S02': 3.77, 'S03': 6.2, 'S04': 8.2, 'S05': 9.8, 'S06': 11.85, 'S07': 14.9, 'S08': 17.6, 'S09': 19.4, 'S10': 21.3, 'S11': 26.6, 'S12': 29.0}
W, H, G = 620, 349, 34
F = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf', 20)
S = Image.new('RGB', (3 * W + 40, 4 * (H + G) + 10), (18, 18, 22)); d = ImageDraw.Draw(S)
name = {'S01': 'Sét bắn lên từ sàn', 'S02': 'Vòng lửa, sàn vỡ thành lỗ', 'S03': 'Rồng trồi lên', 'S04': 'Vảy lướt sát ống kính', 'S05': 'Bay xoáy lên cao', 'S06': 'Quay ra gầm', 'S07': 'Cận cảnh mắt', 'S08': 'Vợt đen trồi lên', 'S09': 'Rồng nhập vào vợt', 'S10': 'Họa tiết hiện ra', 'S11': 'Nổ, lửa tràn màn hình', 'S12': 'Vợt trong phòng xem'}
k = {}
for s, x, y in T.SHOTS: k.setdefault(s[:3], [x, y]); k[s[:3]][1] = max(y, k[s[:3]][1])
for i, (s, t) in enumerate(pick.items()):
    x, y = 10 + (i % 3) * (W + 10), 10 + i // 3 * (H + G)
    S.paste(Image.open(P % round(t * 60)).convert('RGB').resize((W, H), Image.LANCZOS), (x, y))
    d.text((x + 2, y + H + 2), ('%d. %s  (%.1f–%.1f s)' % (i + 1, name[s], *k[s])).replace('.', ',').replace(',', '.', 1), font=F, fill=(225, 222, 215))
S.save('final/00_BangPhanCanh.jpg', quality=93)
