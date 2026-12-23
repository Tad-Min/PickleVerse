"""flipbook EXRs -> cache/fx/books.npz (half floats): dust = right, left, top, bottom, front, back, alpha; ball and wall = rgb + alpha"""
import glob, os
os.environ['OPENCV_IO_ENABLE_OPENEXR'] = '1'
import cv2
import numpy as np
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))) + '/cache/fx/'
rd = lambda f: cv2.imread(f, -1)[..., [2, 1, 0, 3]].astype(np.float32)
a = np.stack([rd(f) for f in sorted(glob.glob(R + 'dust/r0_*.exr'))])
b = np.stack([rd(f) for f in sorted(glob.glob(R + 'dust/r1_*.exr'))])
d = np.stack([a[..., 0], b[..., 0], a[..., 1], b[..., 1], b[..., 2], a[..., 2], (a[..., 3] + b[..., 3]) / 2], -1)
h, w = d.shape[1:3]
yy, xx = np.mgrid[0:h, 0:w]
edge = np.clip(np.minimum.reduce([xx, w - 1 - xx, yy, h - 1 - yy]) / (w * .09), 0, 1)[None, ..., None]      # nothing may touch the border
edge = edge * edge * (3 - 2 * edge)
d = np.maximum(d * edge, 0)
k = [np.percentile(d[3:12, ..., i][d[3:12, ..., 6] > .8], 97) for i in range(6)]
print('dust', d.shape, 'p97 of each side', np.round(k, 3), 'alpha max per frame', d[..., 6].max((1, 2)).round(2)[::4])
d[..., :6] /= np.array(k)
f = np.stack([rd(f) for f in sorted(glob.glob(R + 'ball/r0_*.exr'))])
f = np.maximum(f * edge if f.shape[1] == h else f * cv2.resize(edge[0, ..., 0].astype(np.float32), f.shape[2:0:-1])[None, ..., None], 0)
E2 = lambda q: cv2.resize(edge[0, ..., 0].astype(np.float32), q.shape[2:0:-1])[None, ..., None]
q = np.stack([rd(x) for x in sorted(glob.glob(R + 'blast/r0_*.exr'))]) if glob.glob(R + 'blast/r0_*.exr') else f
q = np.maximum(q * E2(q), 0)
print('blast', q.shape, 'max', q[..., 0].max((1, 2)).round(1)[::4], 'p50', [round(float(np.median(x[..., 0][x[..., 3] > .5])), 2) for x in q[::4]])
np.save(R + 'blast.npy', np.ascontiguousarray(q.astype(np.float32)))
print('ball', f.shape, 'max', f[..., 0].max((1, 2)).round(1)[::4])
w = np.stack([rd(f) for f in sorted(glob.glob(R + 'wall/r0_*.exr'))])
n, L = 12, len(w) - 12                                           # cross-fade the end into the start: a loop
for i in range(n):
    u = (i + 1) / (n + 1)
    w[i] = w[i] * u + w[L + i] * (1 - u)
w = w[:L]
x = np.linspace(0, 1, w.shape[2])
m = np.clip(np.minimum(x, 1 - x) / .22, 0, 1)
y = np.linspace(1, 0, w.shape[1])
w = np.maximum(w * (m * m * (3 - 2 * m))[None, None, :, None] * np.clip(y / .16, 0, 1)[None, :, None, None] ** 1.5 * np.clip((1 - y) / .06, 0, 1)[None, :, None, None], 0)
print('wall', w.shape, 'max', w[..., 0].max((1, 2)).round(1)[::10])
for k, v in (('dust', d), ('ball', f), ('wall', w)):              # separate files: the comp processes map them and share the memory
    np.save(R + k + '.npy', np.ascontiguousarray(v.astype(np.float32)))
