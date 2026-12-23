"""general flashes per second (WCAG 2.3.1): pairs of opposing changes of relative luminance >= .10, darker side < .80, over a quarter of the picture"""
import os, sys, cv2, numpy as np
from multiprocessing import Pool
D = sys.argv[1]
SUB = int(os.environ.get('PKV_SUB', '1')); FPS = 30 * SUB
def f(n):
    im = cv2.resize(cv2.imread('%s/f_%04d.png' % (D, n)), (64, 36), interpolation=cv2.INTER_AREA).astype(np.float32) / 255
    l = np.where(im <= .04045, im / 12.92, ((im + .055) / 1.055) ** 2.4)
    return l @ np.array([.0722, .7152, .2126], np.float32)
if __name__ == '__main__':
    with Pool(5) as p: L = np.stack(p.map(f, range(885 * SUB), chunksize=20))
    H, W = L.shape[1:]
    flips = np.zeros(L.shape, np.int8)
    for y in range(H):
        for x in range(W):
            v = L[:, y, x]; ref = v[0]; lo = hi = v[0]; d = 0
            for n in range(1, len(v)):
                lo, hi = min(lo, v[n]), max(hi, v[n])
                if d <= 0 and v[n] - lo >= .10 and lo < .8: flips[n, y, x] = 1; d = 1; hi = v[n]; lo = v[n]
                elif d >= 0 and hi - v[n] >= .10 and v[n] < .8: flips[n, y, x] = -1; d = -1; lo = v[n]; hi = v[n]
    A = float(sys.argv[2]) if len(sys.argv) > 2 else .10          # share of the picture that has to jump together (within two frames)
    up, dn = (flips > 0).mean((1, 2)), (flips < 0).mean((1, 2))
    up, dn = sum(np.roll(up, i) for i in range(2 * SUB)), sum(np.roll(dn, i) for i in range(2 * SUB))
    ev, last = [], 0
    for n in range(len(up)):
        for d, v in ((1, up[n] - 2 * dn[n]), (-1, dn[n] - 2 * up[n])):          # together, not a moving texture
            if v >= A and d != last: ev.append((n, d)); last = d
    t = np.array([n for n, _ in ev])
    k = [((t >= n) & (t < n + FPS)).sum() / 2 for n in range(len(up))]
    print('flashes in the worst second:', max(k), 'at', int(np.argmax(k)) / FPS, 's')
    print(' | '.join('%.1f: %.1f' % (n / FPS, k[n]) for n in range(0, 870 * SUB, 15 * SUB) if k[n] >= 1.5))
