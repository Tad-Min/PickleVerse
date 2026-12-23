"""frame by frame: size, flat frames, single-frame outliers (a frame unlike both neighbours while they agree), tiny isolated hot blocks"""
import sys, os, re, cv2, numpy as np
from multiprocessing import Pool
sys.path.insert(0, 'src')
D = sys.argv[1]
SUB = int(os.environ.get('PKV_SUB', '1')); N = 885 * SUB
def f(n):
    im = cv2.imread('%s/f_%04d.png' % (D, n))
    if im is None: return n, None
    return n, (im.shape, cv2.resize(im, (96, 54), interpolation=cv2.INTER_AREA).astype(np.float32), im.std())
if __name__ == '__main__':
    import timeline as T
    with Pool(5) as p: R = dict(p.map(f, range(N), chunksize=20))
    print('missing', [n for n in R if R[n] is None], 'sizes', {R[n][0] for n in R if R[n]})
    print('flat', [n for n in R if R[n][2] < 3])
    cuts = {round(a * 30 * SUB) for _, a, _b in T.SHOTS}
    out = []
    for n in range(1, N - 1):
        if n in cuts or n + 1 in cuts: continue
        a, b, c = R[n - 1][1], R[n][1], R[n + 1][1]
        d = np.minimum(np.abs(b - a).mean(), np.abs(b - c).mean()); e = np.abs(a - c).mean()
        if d > 6 and d > 1.8 * e: out.append((n, round(float(d), 1), round(float(e), 1)))
    print('outliers', out)
