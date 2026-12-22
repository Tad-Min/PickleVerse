"""Compositor: plates + smoke, fire, embers and lightning by depth, then glow and grade (system Python, one process per share of the frames).

    python comp.py <plates dir> <out dir> <f0> <f1> <step> [procs] [list=f,f] [W=1920]
"""
import math, os, sys, time
os.environ['OPENCV_IO_ENABLE_OPENEXR'] = '1'
for _k in ('NUMBA_NUM_THREADS', 'OPENBLAS_NUM_THREADS', 'OMP_NUM_THREADS', 'MKL_NUM_THREADS'):
    os.environ.setdefault(_k, '1')
import cv2
import numpy as np
from numba import njit
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import timeline as T
import fxdefs as F

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S = T.sstep


@njit(fastmath=True, cache=True)
def splat(bB, bF, zf, zb, dust, ball, wall, blast, rows, kinds, lc):
    """rows: cx cy  ux uy  vx vy (pixels)  z soft alpha gain erode frame r g b;  lc: per sprite 6 x rgb light"""
    H, W = zf.shape
    for i in range(rows.shape[0]):
        cx, cy, ux, uy, vx, vy, z, soft, alpha, gain, er, fr, cr, cg, cb = rows[i]
        k = kinds[i]
        ex, ey = abs(ux) + abs(vx), abs(uy) + abs(vy)
        x0, x1 = max(0, int(cx - ex)), min(W - 1, int(cx + ex) + 1)
        y0, y1 = max(0, int(cy - ey)), min(H - 1, int(cy + ey) + 1)
        if x0 > x1 or y0 > y1:
            continue
        det = ux * vy - uy * vx
        if abs(det) < 1e-6:
            continue
        ia, ib, ic, id_ = vy / det, -vx / det, -uy / det, ux / det
        if k == 0:
            tex = dust
        elif k == 1:
            tex = ball
        elif k == 4:
            tex = blast
        else:
            tex = wall
        n, th, tw = tex.shape[0], tex.shape[1], tex.shape[2]
        nc = tex.shape[3]
        if k == 2:
            f0 = int(math.floor(fr)) % n
            f1 = (f0 + 1) % n
        else:
            f0 = min(max(int(math.floor(fr)), 0), n - 1)
            f1 = min(f0 + 1, n - 1)
        w1 = fr - math.floor(fr)
        s = np.zeros(7)
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                dx, dy = x + .5 - cx, y + .5 - cy
                u, v = ia * dx + ib * dy, ic * dx + id_ * dy
                if u <= -1 or u >= 1 or v <= -1 or v >= 1:
                    continue
                vis = (zb[y, x] - z) / soft + .5
                if vis <= 0:
                    continue
                if vis > 1:
                    vis = 1.
                if k == 3:
                    r2 = u * u + v * v
                    if r2 >= 1:
                        continue
                    q = (1 - r2) ** 2 * .35 + math.exp(-r2 * 9.) * .65 * (1 - r2)
                    a = 0.
                    r, g, b = q * gain * cr, q * gain * cg, q * gain * cb
                else:
                    tx, ty = (u * .5 + .5) * tw - .5, (v * .5 + .5) * th - .5
                    ix, iy = int(math.floor(tx)), int(math.floor(ty))
                    fx, fy = tx - ix, ty - iy
                    ix0, ix1 = min(max(ix, 0), tw - 1), min(max(ix + 1, 0), tw - 1)
                    iy0, iy1 = min(max(iy, 0), th - 1), min(max(iy + 1, 0), th - 1)
                    a00, a01, a10, a11 = (1 - fx) * (1 - fy), fx * (1 - fy), (1 - fx) * fy, fx * fy
                    for c in range(nc):
                        s[c] = (a00 * tex[f0, iy0, ix0, c] + a01 * tex[f0, iy0, ix1, c] + a10 * tex[f0, iy1, ix0, c] + a11 * tex[f0, iy1, ix1, c]) * (1 - w1) + \
                               (a00 * tex[f1, iy0, ix0, c] + a01 * tex[f1, iy0, ix1, c] + a10 * tex[f1, iy1, ix0, c] + a11 * tex[f1, iy1, ix1, c]) * w1
                    if k == 0:
                        a = min(s[6], 1.) * alpha * vis
                        m = alpha * vis
                        r = g = b = 0.
                        for c in range(6):
                            r += s[c] * lc[i, c, 0]
                            g += s[c] * lc[i, c, 1]
                            b += s[c] * lc[i, c, 2]
                        r, g, b = r * m, g * m, b * m
                    else:
                        a = min(s[3], 1.)
                        m = alpha * vis
                        if k == 2:                                # soft foot and sides
                            m *= min(1., (1. - v) * 1.7) * min(1., (1. - abs(u)) * 2.4)
                        if er > 0:                                # the flame is eaten away from its thin parts
                            q = (a * .55 + min(s[0] * .06, .45) - er) / .22
                            if q <= 0:
                                continue
                            m *= min(q, 1.)
                        a = min(a * m * (1.35 if k == 4 else 1. if k == 1 else .35), 1.)
                        r, g, b = s[0] * m * gain * cr, s[1] * m * gain * cg, s[2] * m * gain * cb
                        if k == 2:                                # bright flame hides what is behind it
                            a = max(a, .60 * (1. - math.exp(-1.3 * r)))
                w = (zf[y, x] - z) / soft + .5
                w = 0. if w < 0 else 1. if w > 1 else w
                if w > 0:
                    t = 1 - a * w
                    bF[y, x, 0] = bF[y, x, 0] * t + r * w
                    bF[y, x, 1] = bF[y, x, 1] * t + g * w
                    bF[y, x, 2] = bF[y, x, 2] * t + b * w
                    bF[y, x, 3] = bF[y, x, 3] * t
                t = 1 - a                                         # bB holds the whole air, as if no hero stood in it: no seam at the outline
                bB[y, x, 0] = bB[y, x, 0] * t + r
                bB[y, x, 1] = bB[y, x, 1] * t + g
                bB[y, x, 2] = bB[y, x, 2] * t + b
                bB[y, x, 3] = bB[y, x, 3] * t


@njit(fastmath=True, cache=True)
def lines(aB, aF, zf, zb, rows, halo, mode):
    """rows: x0 y0 x1 y1 z r g b width(px); soft capsules in front of or behind the FG plate. mode 0: added, a hot head and a thin tail; 1: the brightest wins"""
    H, W = zf.shape
    for i in range(rows.shape[0]):
        x0, y0, x1, y1, z, r, g, b, w = rows[i]
        R = w * (2.2 + halo)
        bx0, bx1 = max(0, int(min(x0, x1) - R)), min(W - 1, int(max(x0, x1) + R) + 1)
        by0, by1 = max(0, int(min(y0, y1) - R)), min(H - 1, int(max(y0, y1) + R) + 1)
        dx, dy = x1 - x0, y1 - y0
        L2 = dx * dx + dy * dy + 1e-9
        for y in range(by0, by1 + 1):
            for x in range(bx0, bx1 + 1):
                if zb[y, x] < z - .02:
                    continue
                px, py = x + .5 - x0, y + .5 - y0
                u = (px * dx + py * dy) / L2
                u = 0. if u < 0 else 1. if u > 1 else u
                qx, qy = px - u * dx, py - u * dy
                d2 = (qx * qx + qy * qy) / (w * w)
                if mode == 0:
                    q = 1. - .72 * u
                    e = math.exp(-d2 * 1.4 / (q * q)) * (1. - .90 * u) * 1.5
                else:
                    e = math.exp(-d2 * 1.4)
                if halo > 0:
                    e += .035 * max(0., 1 - d2 / (R * R / (w * w))) / (1 + d2 * .12)
                if e < .002:
                    continue
                A = aF if z < zf[y, x] else aB
                if mode == 0:
                    A[y, x, 0] += r * e
                    A[y, x, 1] += g * e
                    A[y, x, 2] += b * e
                else:
                    A[y, x, 0] = max(A[y, x, 0], r * e)
                    A[y, x, 1] = max(A[y, x, 1], g * e)
                    A[y, x, 2] = max(A[y, x, 2], b * e)


class Cam:
    def __init__(self, t, W, H):
        self.pos, look, self.lens, roll, self.focus, self.fs = T.camera(t)
        f = T.unit(look - self.pos)
        r = T.unit(np.cross(f, [0, 0, 1.]))
        u = np.cross(r, f)
        c, s = math.cos(roll), math.sin(roll)
        self.f, self.r, self.u = f, r * c + u * s, u * c - r * s
        self.k = W * self.lens / 36
        self.W, self.H = W, H

    def view(self, P):
        d = P - self.pos
        return d @ self.r, d @ self.u, d @ self.f

    def px(self, P):
        x, y, z = self.view(P)
        q = self.k / np.maximum(z, .02)
        return self.W / 2 + x * q, self.H / 2 - y * q, z

    def coc(self, z):
        """blur radius in pixels"""
        ap = self.lens / 1000 / (self.fs / 1.6)
        return np.abs(ap * (z - self.focus) / np.maximum(z, .02) / max(self.focus, .02)) * self.k * .5


WARM, HOTC, COOL, FLASH = np.array([1., .29, .050]), np.array([1., .42, .11]), np.array([.30, .50, 1.]), np.array([.62, .76, 1.])


def sprite_light(cam, P, t, alb, spin):
    """light from the ring, the hole, the sky, the strikes and the blast on each of the six sides of every puff"""
    n = len(P)
    ring, hole, st = T.level('ring', t), T.level('hole', t), T.strike_level(t)
    fk = (.9 + .1 * math.sin(t * 23) * math.sin(t * 13.7)) * {'S03': .34, 'S04': .5, 'S05': .62, 'S06': .8}.get(T.shot_at(t)[1][:3], 1.)      # behind the dragon the air stays dark, so the red stands out
    cool = {'S03': 1.7, 'S05': 1.3}.get(T.shot_at(t)[1][:3], 1.)
    boom = .95 * math.exp(-(t - T.T_BOOM) * 3.2) if t > T.T_BOOM else 1.0 * float(T.lin(T.T_CHARGE, T.T_BOOM, t)) ** 3
    rad = np.maximum(np.hypot(P[:, 0], P[:, 1]), 1e-3)
    near = np.column_stack([P[:, 0] / rad * F.R_RING, P[:, 1] / rad * F.R_RING, np.full(n, .30)])
    src = [(near, WARM * ring * fk * 1.35, .55), (np.tile([0, 0, .1], (n, 1)), HOTC * hole * 1.6, .80), (P + np.array([-1.5, 3.4, 3.]), COOL * .26 * cool, 'sky'), (P + np.array([2.5, 1.5, 3.]), COOL * .10, 'sky'), (np.column_stack([P[:, 0] * .2, P[:, 1] * .2, np.full(n, .1)]), WARM * ring * fk * .40, 2.1),
           (np.tile([0, 0, 1.2], (n, 1)), FLASH * st * 2.4, 2.0), (P + np.array([2., 2., 4.]), FLASH * st * .75, None), (np.tile([0, -.6, 1.55], (n, 1)), HOTC * boom * 5., 1.9)]
    if T.T_ENTRY - .1 < t < 20.6:
        e = float(S(T.T_ENTRY - .08, T.T_ENTRY + .04, t)) * (1.1 * math.exp(-max(0, t - T.T_ENTRY) * 1.5) + 1.3 * math.exp(-abs(t - T.T_IN) * 7)) * (.9 + .1 * math.sin(t * 71))
        src.append((np.tile(T.FACE + np.array([0, -.10, .05]), (n, 1)), HOTC * e * 5.5, .42))
    if T.T_ROAR + .05 < t < 13.2:
        e = float(S(T.T_ROAR + .06, T.T_ROAR + .2, t) * (1 - S(T.T_ROAR + .95, T.T_ROAR + 1.4, t)))
        src.append((np.tile(T.head_point(t, 1.0, 0, -.2), (n, 1)), HOTC * e * 3.0, .6))
    if t >= T.T_ROOM:
        src.append((P + np.array([0, -1., 3.]), np.array([.8, .8, .8]), None))
    LC = np.zeros((n, 6, 3))
    c, s = np.cos(spin), np.sin(spin)
    for q, col, r0 in src:
        d = q - P
        L = np.maximum(np.linalg.norm(d, axis=1), 1e-3)
        d = d / L[:, None]
        E = np.ones(n) if r0 is None else .12 + .88 * S(.7, 3.2, P[:, 2]) if r0 == 'sky' else 1 / (1 + (L / r0) ** 2)
        x, y, z = d @ cam.r, d @ cam.u, -(d @ cam.f)
        x, y = x * c + y * s, y * c - x * s
        for i, v in enumerate((x, -x, y, -y, z, -z)):
            LC[:, i] += (np.maximum(v, 0) * E)[:, None] * col
        LC += (.045 * E)[:, None, None] * col                    # light that has bounced around
    return LC * alb[:, None, :]


BOOKS = None


def books():
    global BOOKS
    if BOOKS is None:
        BOOKS = [np.load(ROOT + '/cache/fx/%s.npy' % k, mmap_mode='r') for k in ('dust', 'ball', 'wall', 'blast')]
    return BOOKS


def gauss(im, s):
    return cv2.GaussianBlur(im, (0, 0), s, borderType=cv2.BORDER_REPLICATE)


def bloom(im, W, lo=.55, hi=1.6):
    """a pyramid of blurs: a tight core and a wide veil"""
    b = np.minimum(im, 24.)
    b = b * S(lo, hi, b.max(2))[..., None].astype(np.float32)
    out = np.zeros_like(im)
    lv = b
    for i, w in enumerate((.10, .11, .11, .10, .085, .07)):
        lv = cv2.pyrDown(lv)
        q = gauss(lv, 1.6)
        for j in range(i + 1):
            q = cv2.resize(q, None, fx=2, fy=2, interpolation=cv2.INTER_LINEAR)
        out += q[:im.shape[0], :im.shape[1]] * w if q.shape[0] >= im.shape[0] and q.shape[1] >= im.shape[1] else cv2.resize(q, im.shape[1::-1]) * w
    return out


def aces(x):
    """filmic curve on the luminance-coupled channels: bright fire goes to yellow-white, not to flat orange"""
    m1 = np.array([[.59719, .35458, .04823], [.07600, .90834, .01566], [.02840, .13383, .83777]], np.float32)
    m2 = np.array([[1.60475, -.53108, -.07367], [-.10208, 1.10813, -.00605], [-.00327, -.07276, 1.07602]], np.float32)
    v = x @ m1.T
    v = (v * (v + .0245786) - .000090537) / (v * (.983729 * v + .4329510) + .238081)
    return np.clip(v @ m2.T, 0, 1)


def neutral(x):
    """Khronos PBR Neutral, the shop's look"""
    s, d = .8 - .04, .15
    m = x.min(2, keepdims=True)
    x = x - np.where(m < .08, m - 6.25 * m * m, .04)
    p = x.max(2, keepdims=True)
    q = 1 - (1 - s) ** 2 / (np.maximum(p, s) + 1 - s - s)
    g = 1 - 1 / (d * (p - q) + 1)
    y = x * q / np.maximum(p, 1e-5)
    y = y * (1 - g) + q * g
    return np.clip(np.where(p < s, x, y), 0, 1)


def srgb(x):
    return np.where(x <= .0031308, x * 12.92, 1.055 * np.maximum(x, 1e-6) ** (1 / 2.4) - .055)


GRID = {}


def surfaces(cam, zb, W, H):
    """which surface of the room each pixel shows: 0 floor, 1.. the walls and the ceiling, by its place in the room"""
    x = (np.arange(W, dtype=np.float32) + .5 - W / 2) / cam.k
    y = (H / 2 - np.arange(H, dtype=np.float32) - .5) / cam.k
    P = [cam.pos[i] + zb * (cam.f[i] + x[None] * cam.r[i] + y[:, None] * cam.u[i]) for i in range(3)]
    h = T.ROOM_HALF
    return np.argmin(np.stack([np.abs(P[2]), np.abs(P[0] + h), np.abs(P[0] - h), np.abs(P[1] + h), np.abs(P[1] - h), np.abs(P[2] - T.ROOM_H)]), 0)


def real_room(bg, zb, cam, W, H):
    """the plate in the light of the shop's own room (cache/room_match.npz, room_match.py)"""
    if 'match' not in GRID:
        GRID['match'] = dict(np.load('cache/room_match.npz')) if os.path.exists('cache/room_match.npz') else None
    M = GRID['match']
    if not M:
        return bg
    s = surfaces(cam, zb, W, H)
    x, y = np.meshgrid(np.arange(W, dtype=np.float32) / W * 2 - 1, np.arange(H, dtype=np.float32) / H * 2 - 1)
    Q = np.stack([np.ones_like(x), x, y, x * x, x * y, y * y], -1)
    out = bg.copy()
    for i in range(6):
        if 'g%d' % i in M:
            m = s == i
            q = Q[m]
            have, want = np.maximum(q @ M['b%d' % i].astype(np.float32), .02), np.maximum(q @ M['g%d' % i].astype(np.float32), .02)
            dg, db = M['d%d' % i]
            out[m] = np.clip((bg[m] / have - db) / (1 - db), 0, 1.2) * (1 - dg) * want + dg * want + .04      # .04: what the shop's curve takes off
    r2 = x * x + (y * H / W) ** 2
    return out / (1 - .06 * S(.18, 1.25, r2))[..., None].astype(np.float32)      # the lens's own shading is in the shop's picture already




def frame(pd, f, out):                                           # f: number of the picture
    t = f / T.SUB / T.FPS
    nm = T.shot_at(t)[1][:3]
    rd = lambda n: cv2.imread('%s/%s_%04d.exr' % (pd, n, f), -1)
    bg = rd('bg')[..., [2, 1, 0]].astype(np.float32)
    H, W = bg.shape[:2]
    fgp = '%s/fg_%04d.exr' % (pd, f)
    fg = cv2.imread(fgp, -1)[..., [2, 1, 0, 3]].astype(np.float32) if os.path.exists(fgp) else np.zeros((H, W, 4), np.float32)
    zz = rd('z').astype(np.float32)                              # B = 0 plane, G = BG depth, R = FG depth
    zf, zb = zz[..., 2], zz[..., 1]
    fg = np.minimum(np.nan_to_num(fg), 60)
    bg = np.minimum(np.nan_to_num(bg), 60)
    zf = np.where(fg[..., 3] > .002, zf, 1e4)
    zf = np.where(zf > 900, 1e4, zf)
    zf = cv2.erode(zf, np.ones((7, 7), np.uint8)) if fg[..., 3].max() > 0 else zf
    zb = np.where(zb > 900, 40., zb)
    white = t >= T.T_ROOM
    cam = Cam(t, W, H)
    h2, w2 = H // 2, W // 2
    c2 = Cam(t, w2, h2)
    zf2 = zf[::2, ::2][:h2, :w2].astype(np.float32).copy()
    zb2 = zb[::2, ::2][:h2, :w2].astype(np.float32).copy()
    ring, hole, st = T.level('ring', t), T.level('hole', t), T.strike_level(t)

    # ---- haze by depth
    if not white:
        dk = float(S(.3, 3.8, t))
        dens = (.020 + .115 * dk) * (0 if nm == 'S10' else .5 if nm == 'S07' else 1)
        haze = lambda z: 1 - np.exp(-np.maximum(z - 1.2, 0) * dens)
        fc = np.array([.010, .015, .028]) * (.4 + .6 * dk) + WARM * .030 * ring + FLASH * .16 * st
        if t > T.T_BOOM:
            fc = fc + HOTC * .9 * math.exp(-(t - T.T_BOOM) * 2)
        hz = haze(np.minimum(zb, 14.))[..., None].astype(np.float32)
        bg = bg * (1 - hz) + fc.astype(np.float32) * hz
        hz = haze(np.minimum(zf, 14.))[..., None].astype(np.float32) * .55 * fg[..., 3:4]
        fg[..., :3] = fg[..., :3] * (1 - hz) + fc.astype(np.float32) * hz

    # ---- sprites, back to front at half size
    sp = F.Sprites()
    F.smoke(sp, t), F.flames(sp, t), F.fireballs(sp, t)
    q = sp.table()
    bB = np.zeros((h2, w2, 4), np.float32)
    bB[..., 3] = 1
    bF = bB.copy()
    if len(q):
        P = q[:, 1:4]
        cx, cy, z = c2.px(P)
        kinds = q[:, 0].astype(np.int64)
        keep = z > .12
        k = c2.k / np.maximum(z, .05)
        up = q[:, 14] > .5
        cs, sn = np.cos(q[:, 6]), np.sin(q[:, 6])
        rx, ry = q[:, 4] * k, q[:, 5] * k
        # right and up of the card on the screen (y down)
        U = np.column_stack([rx * cs, -rx * sn])
        V = np.column_stack([-ry * sn, -ry * cs])
        zu = np.column_stack([np.full(len(q), c2.r[2]), np.full(len(q), -c2.u[2])]) * ry[:, None]
        V = np.where(up[:, None], zu, V)
        rollv = np.column_stack([-zu[:, 1], zu[:, 0]]) / np.maximum(np.linalg.norm(zu, axis=1, keepdims=True), 1e-6) * rx[:, None]
        U = np.where(up[:, None], rollv, U)
        V = -V                                                   # texture v runs down
        soft = np.where(kinds == 0, np.maximum(.25, .55 * np.minimum(q[:, 4], q[:, 5])), np.where(kinds == 3, .8 * q[:, 4], np.maximum(.12, .3 * q[:, 4])))
        nearf = S(.25, 1.1, z) if nm not in ('S07', 'S10') else S(.04, .12, z)
        al = q[:, 8] * nearf
        # the air between the lens and the hero stays thin: smoke frames the subject, it does not cover it
        if nm in ('S03', 'S05', 'S06', 'S08', 'S09', 'S11') and t < T.T_BOOM:
            zs = cam.focus if nm != 'S11' else 5.4
            thin = {'S03': .10, 'S05': .16, 'S06': .10, 'S08': .14, 'S09': .14, 'S11': .16}[nm]
            fr = S(zs + .25, zs - .35, z)
            al = np.where(kinds == 0, al * (1 - fr * (1 - thin)), al)
        elif nm == 'S04':
            al = np.where(kinds == 0, al * (.12 + .88 * S(cam.focus, cam.focus + .5, z)), al)
        spin = np.where(up, 0, q[:, 6])
        LC = sprite_light(c2, P, t, q[:, 11:14], spin)
        rows = np.column_stack([cx, cy, U, V, z, soft, al, q[:, 9] * np.where(kinds == 0, 1, nearf), q[:, 10], q[:, 7], q[:, 11:14]])
        o = np.argsort(-z)
        o = o[keep[o] & (al[o] > .003)]
        if len(o):
            splat(bB, bF, zf2, zb2, *books(), np.ascontiguousarray(rows[o]).astype(np.float64), kinds[o], np.ascontiguousarray(LC[o]))
    upz = lambda b: cv2.resize(b, (W, H), interpolation=cv2.INTER_CUBIC)
    if nm in ('S07', 'S10'):
        bB, bF = gauss(bB, w2 / 160), gauss(bF, w2 / 160)
    bB, bF = np.maximum(upz(bB), 0), np.maximum(upz(bF), 0)

    # over the hero itself the smoke is thinned once more
    k = {'S03': .30, 'S04': .5, 'S05': .38, 'S06': .30, 'S08': .40, 'S09': .42}.get(nm, 1.) if t < T.T_BOOM else 1.
    if k < 1:
        bF[..., :3] *= k
        bF[..., 3:4] = 1 - (1 - bF[..., 3:4]) * k

    # ---- embers and lightning at full size
    aB, aF = np.zeros((H, W, 3), np.float32), np.zeros((H, W, 3), np.float32)
    pr = F.sparks(t)
    if len(pr):
        x, y, z = cam.px(pr[:, :3])
        dt = .45 / T.FPS
        x1, y1, _ = cam.px(pr[:, :3] - pr[:, 3:6] * dt)
        # the camera's own move in that time smears them a little as well
        w = np.maximum(pr[:, 6] * cam.k / np.maximum(z, .05), .55 * W / 1920)
        blur = cam.coc(z)
        ww = np.sqrt(w ** 2 + np.minimum(blur, 26 * W / 1920) ** 2)
        L = np.hypot(x1 - x, y1 - y)
        en = (w / ww) ** 2 * .8 * np.minimum(1., 1.6 * ww / (L * .5 + ww)) * np.minimum(1, pr[:, 6] * cam.k / np.maximum(z, .05) / w + .15)
        ok = (z > .06) & (ww < (6.5 if nm in ('S07', 'S10') else 15.) * W / 1920) & (x > -80) & (x < W + 80) & (y > -80) & (y < H + 80) & (L < W * .5)
        rows = np.column_stack([x, y, x1, y1, z, pr[:, 7:10] * en[:, None], ww])[ok]
        lines(aB, aF, zf, zb + .06, np.ascontiguousarray(rows).astype(np.float64), 0., 0)
    bo = F.bolts(t)
    if len(bo):
        x, y, z = cam.px(bo[:, :3])
        x1, y1, z1 = cam.px(bo[:, 3:6])
        ok = (z > .2) & (z1 > .2)
        w = np.maximum(bo[:, 6] * cam.k / np.maximum(z, .1), .7 * W / 1920)
        c = np.array([.55, .72, 1.]) * bo[:, 7:8] * 7.
        rows = np.column_stack([x, y, x1, y1, (z + z1) / 2, c, w])[ok]
        q0, q1 = np.zeros_like(aB), np.zeros_like(aF)
        lines(q0, q1, zf, zb + .12, np.ascontiguousarray(rows).astype(np.float64), 7., 1)
        aB += np.minimum(q0, 14.)
        aF += np.minimum(q1, 14.)

    # the room's lights come up only when the fire has cleared
    if white:
        k = .05 + .95 * float(S(T.T_ROOM + .15, T.T_ROOM + 1.05, t))
        bg = real_room(bg, zb, cam, W, H) * k / (1.1 * .99)
        fg[..., :3] *= .25 + .75 * k
    # ---- layers
    im = bB[..., :3] + bg * np.minimum(bB[..., 3:4], 1) + aB * (.35 + .65 * bB[..., 3:4])
    if not white:                                                # stones cut the smoke by one depth per pixel: their edges are smoothed here
        zq = np.minimum(zb, 14.)
        ed = (cv2.morphologyEx(zq, cv2.MORPH_GRADIENT, np.ones((3, 3), np.uint8)) > .35).astype(np.float32)
        ed = np.minimum(gauss(cv2.dilate(ed, np.ones((3, 3), np.uint8)), 1.0 * W / 1920), 1)[..., None]
        im = im * (1 - ed) + gauss(im, 1.5 * W / 1920) * ed
    al = fg[..., 3:4]
    im = fg[..., :3] * np.minimum(bF[..., 3:4], 1) + bF[..., :3] * al + im * (1 - al) + aF

    # ---- hot air over the ring, the shock of the break, the roar and the blast
    key = (H, W)
    if key not in GRID:
        yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
        r = np.random.default_rng(1)
        nz = [cv2.resize(gauss(r.normal(0, 1, (270, 240)).astype(np.float32), 5), (W, H * 2), interpolation=cv2.INTER_CUBIC) for _ in range(2)]
        nz = [n / n.std() for n in nz]
        GRID[key] = xx, yy, nz
    xx, yy, nz = GRID[key]
    dx = dy = None
    if ring > 0 and nm not in ('S07', 'S10') and not white:
        px0, py0, z0 = cam.px(np.array([[0, 0, .25], [0, 0, 1.6]]))
        if z0.min() > .5:
            rw = F.R_RING * 1.25 * cam.k / z0[0]
            m = np.exp(-((xx - px0[0]) / rw) ** 4) * S(py0[1] - .15 * H, py0[0] - .02 * H, yy) * S(py0[0] + .16 * H, py0[0] + .02 * H, yy)
            o = int(t * 300 * H / 1080) % H
            a = m * 2.2 * W / 1920 * min(ring, 1.4)
            dx, dy = nz[0][o:o + H] * a, nz[1][o:o + H] * a * .6
    ab = 0.
    for t0, P, sp_, am in ((T.T_BREAK + .02, np.array([0, 0, .2]), 1.5, 26.), (T.T_ROAR + .10, None, 1.25, 24.), (T.T_ROAR + .55, None, 1.25, 17.), (T.T_ENTRY, T.FACE, 1.6, 15.), (T.T_BOOM, T.FACE, 2.2, 40.)):
        u = (t - t0)
        if 0 <= u < .7:
            if P is None:
                P = T.head_point(t, .95, 0, -.05)
            sx, sy, sz = (v[0] for v in cam.px(P[None]))
            R = (.05 + sp_ * (1 - math.exp(-u * 4))) * W * .5
            d = np.hypot(xx - sx, yy - sy)
            wd = W * (.03 + .05 * u)
            e = np.exp(-((d - R) / wd) ** 2) * am * W / 1920 * (1 - u / .7) ** 1.5
            ex, ey = (xx - sx) / np.maximum(d, 1) * e, (yy - sy) / np.maximum(d, 1) * e
            dx = ex if dx is None else dx + ex
            dy = ey if dy is None else dy + ey
            ab = max(ab, (1 - u / .35)) if u < .35 else ab
    if dx is not None:
        im = cv2.remap(im, (xx - dx).astype(np.float32), (yy - dy).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)

    # ---- glow, lens, film
    lit = float(S(T.T_ROOM + .3, T.T_ROOM + 1.1, t)) if white else 0.
    im = im + bloom(im, W, .55 + 1.2 * lit, 1.6 + 2. * lit)
    if st > .3 or (T.T_BOOM - .5 < t < T.T_ROOM):                # a thin horizontal flare on the strongest lights
        b = np.maximum(im - 5, 0)[::4, ::4]
        b = cv2.GaussianBlur(np.minimum(b, 20), (0, 0), sigmaX=W / 38, sigmaY=.8)
        im = im + cv2.resize(b, (W, H)) * np.array([.35, .5, 1.], np.float32) * .22
    ex = float(T.env(t, [(0, 1.0), (.5, 1.), (2.6, 1.08), (3.6, 1.05), (5, 1.25), (13.2, 1.25), (15.8, 1.2), (20.6, 1.15), (25, 1.1)]))
    cx, cy = (xx - W / 2) / (W / 2), (yy - H / 2) / (W / 2)
    r2 = cx * cx + cy * cy
    vg = 1 - (.30 - .24 * float(S(T.T_ROOM + .3, T.T_ROOM + 1.3, t))) * S(.18, 1.25, r2)
    im = im * (ex * vg)[..., None].astype(np.float32)
    if ab > 0:                                                   # colour split at the impacts
        a = .006 * ab
        for c, s in ((0, 1 + a), (2, 1 - a)):
            im[..., c] = cv2.remap(im[..., c], ((xx - W / 2) / s + W / 2).astype(np.float32), ((yy - H / 2) / s + H / 2).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE)
    if True:
        rm = T.level('room', t) if not white else 0.
        g = aces(im * .92)
        if rm > 0:
            g = g * (1 - rm) + neutral(im) * rm
        # split tone: teal in the shadows, gold in the lights
        y = g @ np.array([.2126, .7152, .0722], np.float32)
        lo = (1 - S(0, .38, y))[..., None]
        g = g + lo * np.array([-.006, .002, .011], np.float32) * (1 - rm)
        g = g * (1 - .03 * lo) + .0
        im0 = im
        im = np.clip(g, 0, 1).astype(np.float32)
        if white:                                                # the shop's own look takes over from the film's
            k = float(S(T.T_ROOM + .40, T.T_ROOM + 1.2, t))
            im = im * (1 - k) + neutral(im0 * .99) * k
    im = srgb(np.clip(im, 0, 1)).astype(np.float32)
    r = np.random.default_rng(f)
    gr = cv2.resize(r.normal(0, 1, (H * 2 // 3, W * 2 // 3)).astype(np.float32), (W, H), interpolation=cv2.INTER_LINEAR)
    im = im + (gr * (.0075 if not white else .004))[..., None] + (r.random((H, W, 1), np.float32) - .5) / 255
    cv2.imwrite(out, (np.clip(im, 0, 1) * 255 + .5).astype(np.uint8)[..., ::-1])


def run(a):
    pd, od, fs = a
    cv2.setNumThreads(2)
    for f in fs:
        o = '%s/f_%04d.%s' % (od, f, 'png')
        t0 = time.time()
        frame(pd, f, o)
        print('COMP', f, round(time.time() - t0, 1), flush=True)


if __name__ == '__main__':
    kw = dict(x.split('=') for x in sys.argv[1:] if '=' in x)
    a = [x for x in sys.argv[1:] if '=' not in x]
    pd, od = a[0], a[1]
    os.makedirs(od, exist_ok=True)
    fs = [int(x) for x in kw['list'].split(',')] if 'list' in kw else list(range(int(a[2]), int(a[3]), int(a[4])))
    fs = [f for f in fs if os.path.exists('%s/z_%04d.exr' % (pd, f)) and (kw.get('redo') or not os.path.exists('%s/f_%04d.png' % (od, f)))]
    n = int(a[5]) if len(a) > 5 else 6
    n = max(1, min(n, len(fs)))
    if fs:                                                       # always in a pool: the compiled code is cached under the worker's module name
        import multiprocessing as mp
        with mp.Pool(n) as p:
            p.map(run, [(pd, od, fs[i::n]) for i in range(n)], chunksize=1)
