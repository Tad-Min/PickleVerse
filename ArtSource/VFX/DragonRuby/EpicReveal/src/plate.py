"""quick look at plates without the compositor: plate.py <dir> <out.jpg> <cols> <width> n n n"""
import os; os.environ['OPENCV_IO_ENABLE_OPENEXR'] = '1'; os.environ['OPENBLAS_NUM_THREADS'] = '1'
import sys, cv2, numpy as np
d, o, c, w = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]); R = []
for n in map(int, sys.argv[5:]):
    f = cv2.imread('%s/fg_%04d.exr' % (d, n), -1); b = cv2.imread('%s/bg_%04d.exr' % (d, n), -1)
    h = w * 9 // 16
    if f is None: f = np.zeros(b.shape[:2] + (4,), np.float32)
    f = cv2.resize(np.minimum(np.nan_to_num(f.astype(np.float32)), 20), (w, h), interpolation=cv2.INTER_AREA); b = cv2.resize(np.minimum(np.nan_to_num(b.astype(np.float32)), 20), (w, h), interpolation=cv2.INTER_AREA)
    x = (f[..., :3] + b[..., :3] * (1 - f[..., 3:4])) * 1.2
    x = (np.clip(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)
    R.append(cv2.putText(x.copy(), '%d %.2fs' % (n, n / 60), (6, 18), 0, .5, (255, 255, 255), 1, cv2.LINE_AA))
while len(R) % c: R.append(np.zeros_like(R[0]))
cv2.imwrite(o, np.vstack([np.hstack(R[i:i + c]) for i in range(0, len(R), c)]), [1, 92])
