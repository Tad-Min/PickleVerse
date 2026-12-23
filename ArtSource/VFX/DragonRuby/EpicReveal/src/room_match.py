"""room_match.py <game shot, room and paddle without the HUD> <plates dir> <n>: how much light the shop's own room has on each wall and the floor, against the
plate's: cache/room_match.npz, read by comp.py in the last shot so the film ends in the real room's light. The game's picture and the plate share the camera."""
import os; os.environ['OPENCV_IO_ENABLE_OPENEXR'] = '1'
import sys, cv2, numpy as np
sys.path.insert(0, 'src'); import timeline as T, comp as C
g, pd, n = sys.argv[1], sys.argv[2], int(sys.argv[3]); t = n / T.SUB / T.FPS
G = cv2.imread(g)[..., ::-1].astype(np.float32) / 255; G = np.where(G <= .04045, G / 12.92, ((G + .055) / 1.055) ** 2.4)
B = cv2.imread('%s/bg_%04d.exr' % (pd, n), -1)[..., [2, 1, 0]].astype(np.float32); A = cv2.imread('%s/fg_%04d.exr' % (pd, n), -1)[..., 3]
zb = cv2.imread('%s/z_%04d.exr' % (pd, n), -1)[..., 1].astype(np.float32)
H, W = zb.shape; S = C.surfaces(C.Cam(t, W, H), zb, W, H)
free = cv2.dilate((A > .01).astype(np.uint8), np.ones((25, 25), np.uint8)) == 0
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32); x, y = xx / W * 2 - 1, yy / H * 2 - 1
Q = np.stack([np.ones_like(x), x, y, x * x, x * y, y * y], -1); out = {}
for s in range(int(S.max()) + 1):
    m = (S == s) & free & (cv2.erode((S == s).astype(np.uint8), np.ones((15, 15), np.uint8)) > 0)
    if m.sum() < 5000: continue
    fit = []
    for I in (G, B):
        L = I.mean(2); med = cv2.dilate(cv2.medianBlur(L.astype(np.float32), 5), np.ones((9, 9), np.uint8)); k = m & (L > .93 * med); k[::2] = 0; k[:, ::3] = 0          # the tiles, not the lines
        for _ in range(3):
            c = np.linalg.lstsq(Q[k], I[k], rcond=None)[0]; r = (L - (Q @ c).mean(-1)) / L.clip(.02); k &= np.abs(r) < .05
        fit.append(c); rr = np.abs((L - (Q @ c).mean(-1)))[k]
        print('surface', s, 'pixels', int(k.sum()), 'mean', (I[k]).mean(0).round(3), 'misfit', rr.mean().round(4))
    dark = [np.percentile((I.mean(2) / (Q @ c).mean(-1))[m], .5) for I, c in zip((G, B), fit)]
    out['g%d' % s], out['b%d' % s], out['d%d' % s] = fit[0], fit[1], np.array(dark); print('   lines, share of the tile:', np.round(dark, 3))
np.savez('cache/room_match.npz', **out)
