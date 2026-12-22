"""Dragon Ruby - epic reveal ("Hoa Long Xuat The"): one timeline for the animatic, the simulations, the Blender plates and the comp.

numpy only, so Blender's Python and the system Python both import it.
World: 1 unit = 1/3 of a paddle metre (the shop's grid room is 4.2 x 4.2 x 2.8 m, here 12.6 x 12.6 x 8.4), z up, the paddle
faces -y, the hole is at the origin on the floor z = 0.
t = film seconds (camera, cuts), tau = story seconds (action): tau stands still in a hit-stop.
"""
import math
import os
import numpy as np

FPS = 30
SUB = int(os.environ.get('PKV_SUB', '1'))          # pictures per film frame: 2 = 60 a second (files are then numbered by picture)
SHOTS = [                                   # name, start, end (seconds)
    ('S01_diem_bao', 0.0, 2.6),
    ('S02_vong_lua', 2.6, 5.0),
    ('S03_troi_day', 5.0, 7.0),
    ('S04_can_vay', 7.0, 8.8),
    ('S05_loc_xoay', 8.8, 10.4),
    ('S06_gam', 10.4, 13.2),
    ('S07_mat_rong', 13.2, 15.8),
    ('S08_vot_den', 15.8, 18.0),
    ('S09_nhap_vot', 18.0, 20.6),
    ('S10a_dau_rong', 20.6, 21.6),
    ('S10b_vay', 21.6, 22.5),
    ('S10c_sung_mat_troi', 22.5, 23.3),
    ('S10d_can_vot', 23.3, 24.1),
    ('S10e_chuoi_vot', 24.1, 25.0),
    ('S11_dai_hoa', 25.0, 27.0),
    ('S12_hien_dien', 27.0, 29.5),
]
LENGTH = SHOTS[-1][2]
FRAMES = int(round(LENGTH * FPS))

# story events (tau = t outside the hit-stops; the stops are short, so the events are given in film time)
T_BREAK = 3.60                              # the floor blows open
T_HEAD_OUT = 5.35                           # the head leaves the hole
T_ROAR = 11.35                              # the jaw snaps open
T_PADDLE = 15.9                             # the black paddle starts to rise
T_ENTRY = 19.55                             # the head enters the face
T_IN = 20.5                                 # the tail is in
T_CHARGE = 25.35                            # the pull-out ends, the fire is drawn in
T_BOOM = 25.95                              # the explosion
T_ROOM = 27.0                               # the white room is behind the fire

ROOM_HALF, ROOM_H, CELL, LINE = 6.3, 8.4, .45, .0195
HOLE_R = .56
PS = 3.0                                    # paddle scale
PADDLE_Z = .90                              # pommel bottom when it hovers
FACE = np.array([0, -.03, PADDLE_Z + .285 * PS])
BODY = 8.4                                  # neck joint to tail tip
HS = .51                                    # head sculpt units -> world


# ---- curves ------------------------------------------------------------------------------------------------------------------
def sstep(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def lin(a, b, x):
    return np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)


def ease_out(a, b, x, p=3):
    return 1 - (1 - lin(a, b, x)) ** p


def ease_in(a, b, x, p=3):
    return lin(a, b, x) ** p


def env(t, keys):
    """smoothstep through (time, value) keys, holds the ends"""
    ts = [k[0] for k in keys]
    if t <= ts[0]:
        return np.asarray(keys[0][1], float)
    for i in range(len(ts) - 1):
        if t <= ts[i + 1]:
            u = float(sstep(ts[i], ts[i + 1], t))
            a, b = np.asarray(keys[i][1], float), np.asarray(keys[i + 1][1], float)
            return a + (b - a) * u
    return np.asarray(keys[-1][1], float)


def pchip(keys):
    """monotone cubic through (time, value) keys: continuous speed, no overshoot"""
    xs = np.array([k[0] for k in keys], float)
    ys = np.array([k[1] for k in keys], float)
    one = ys.ndim == 1
    if one:
        ys = ys[:, None]
    h = np.diff(xs)
    d = np.diff(ys, axis=0) / h[:, None]
    m = np.zeros_like(ys)
    for i in range(1, len(xs) - 1):
        for j in range(ys.shape[1]):
            if d[i - 1, j] * d[i, j] > 0:
                w1, w2 = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]
                m[i, j] = (w1 + w2) / (w1 / d[i - 1, j] + w2 / d[i, j])
    m[0], m[-1] = d[0] * .5, d[-1] * .5

    def f(x):
        i = int(np.clip(np.searchsorted(xs, x) - 1, 0, len(h) - 1))
        t = float(np.clip((x - xs[i]) / h[i], 0, 1))
        h00, h10, h01, h11 = 2 * t ** 3 - 3 * t ** 2 + 1, t ** 3 - 2 * t ** 2 + t, -2 * t ** 3 + 3 * t ** 2, t ** 3 - t ** 2
        r = h00 * ys[i] + h10 * h[i] * m[i] + h01 * ys[i + 1] + h11 * h[i] * m[i + 1]
        return float(r[0]) if one else r
    return f


# hit-stops: (film time, how long the action holds). After a hold the action runs 1.6x until it has caught up.
STOPS = [(T_BREAK + .034, .10), (T_ROAR + .10, .10), (T_BOOM - .10, .10)]


def tau(t):
    """film time -> story time"""
    s = t
    for a, d in STOPS:
        if t > a:
            lost = min(t - a, d) * .94                      # the action creeps at 6 % during the hold
            back = max(0., t - a - d) * .6
            s -= max(0., lost - back)
    return s


# ---- paths -------------------------------------------------------------------------------------------------------------------
STEP = .01


def spline(P):
    """centripetal Catmull-Rom, resampled every STEP; also the arc length at each control point"""
    P = np.asarray(P, float)
    E = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]])
    out, starts, count = [], [], 0
    for i in range(1, len(E) - 2):
        p0, p1, p2, p3 = E[i - 1:i + 3]
        t0 = 0.
        t1 = t0 + max(np.linalg.norm(p1 - p0), 1e-6) ** .5
        t2 = t1 + max(np.linalg.norm(p2 - p1), 1e-6) ** .5
        t3 = t2 + max(np.linalg.norm(p3 - p2), 1e-6) ** .5
        n = max(int(np.linalg.norm(p2 - p1) / STEP * 2), 4)
        t = np.linspace(t1, t2, n, endpoint=False)[:, None]
        A1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1
        A2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2
        A3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3
        B1 = (t2 - t) / (t2 - t0) * A1 + (t - t0) / (t2 - t0) * A2
        B2 = (t3 - t) / (t3 - t1) * A2 + (t - t1) / (t3 - t1) * A3
        starts.append(count)
        out.append((t2 - t) / (t2 - t1) * B1 + (t - t1) / (t2 - t1) * B2)
        count += n
    starts.append(count)
    out.append(P[-1][None])
    out = np.vstack(out)
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(out, axis=0), axis=1))])
    Lu = np.arange(0, L[-1], STEP)
    return np.stack([np.interp(Lu, L, out[:, j]) for j in range(3)], 1), L[starts]


def smooth(a, w):
    k = np.hanning(w + 2)[1:-1]
    k /= k.sum()
    return np.stack([np.convolve(np.pad(a[:, j], (w // 2, w - 1 - w // 2), mode='edge'), k, 'valid') for j in range(a.shape[1])], 1)


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


class Path:
    """positions with a direction field for the dragon's back"""

    def __init__(self, pts, marks, backs, soft=61):
        self.P, knot = spline(pts)
        self.P = smooth(self.P, soft)
        self.knot = {k: float(knot[i]) for k, i in marks.items()}
        Ls = np.arange(len(self.P)) * STEP
        self.back = np.stack([np.interp(Ls, knot, np.array(backs, float)[:, j]) for j in range(3)], 1)
        self.back = smooth(self.back, 121)
        self.length = len(self.P) * STEP

    def sample(self, L):
        f = np.asarray(L, float) / STEP
        i = np.clip(np.floor(f).astype(int), 0, len(self.P) - 2)
        u = np.clip(f - i, 0, 1)[..., None]
        P = self.P[i] * (1 - u) + self.P[i + 1] * u
        t0 = unit(self.P[8] - self.P[0])
        t1 = unit(self.P[-1] - self.P[-9])
        P = P + t0 * np.minimum(f, 0)[..., None] * STEP + t1 * np.maximum(f - (len(self.P) - 1), 0)[..., None] * STEP
        return P, self.back[i] * (1 - u) + self.back[i + 1] * u


def polar(r, deg, z):
    a = math.radians(deg)
    return np.array([r * math.cos(a), r * math.sin(a), z])


def outward(deg, up=.75, out=.75):
    a = math.radians(deg)
    return np.array([out * math.cos(a), out * math.sin(a), up])


def path_rise():
    """out of the hole, 1.6 turns up the vortex, then out of the turn toward the camera (-y)"""
    pts, backs, marks = [], [], {}
    d0 = -330.
    for z in (-10, -7, -4, -2, -1):
        pts.append(polar(.05, d0, z))
        backs.append(outward(d0 - 20, .2, 1))
    marks['floor'] = len(pts)
    pts.append(polar(.10, d0, 0.))
    backs.append(outward(d0, .3, 1))
    turns = 1.62
    n = 30
    for i in range(1, n + 1):
        u = i / n
        deg = d0 + 360 * turns * u
        r = .10 + .88 * float(sstep(0, .30, u)) - .06 * u
        z = .55 * float(sstep(0, .16, u)) + 2.62 * u
        pts.append(polar(r, deg, z))
        backs.append(outward(deg, .80, .60))
    end = d0 + 360 * turns                                       # = -106.8 - 360 -> front left, heading +x
    marks['helix_end'] = len(pts) - 1
    last = pts[-1]
    pts += [last + np.array([.30, -.16, .12]), np.array([.16, -1.42, last[2] + .20]), np.array([.10, -1.80, last[2] + .20]),
            np.array([.08, -2.15, last[2] + .16]), np.array([.08, -2.6, last[2] + .10])]
    backs += [np.array([0, -.2, 1.])] + [np.array([0, 0, 1.])] * 4
    marks['hero'] = len(pts) - 3
    marks['hero2'] = len(pts) - 2
    return Path(pts, marks, backs)


def path_dive():
    """circles high over the hole, winds down around the paddle once and dives into the face from the front"""
    pts, backs, marks = [], [], {}
    d0 = -560.
    n0 = 16
    for i in range(n0):                                          # the high circle
        u = i / n0
        deg = d0 + 400 * u
        pts.append(polar(1.50, deg, 3.35 + .10 * math.sin(u * 9)))
        backs.append(outward(deg, 1, .35))
    marks['dive'] = len(pts)
    n1 = 18
    s0 = d0 + 400
    for i in range(n1 + 1):                                      # down around the paddle
        u = i / n1
        deg = s0 + 372 * u
        r = 1.50 - .55 * float(sstep(0, .65, u))
        z = 3.35 - .85 * float(sstep(0, 1, u))
        pts.append(polar(r, deg, z))
        backs.append(outward(deg, .8, .6))
    F = FACE
    # swing out in front of the face, over the top and in
    pts += [np.array([.98, -1.05, 2.46]), np.array([.66, -1.62, 2.50]), np.array([.18, -1.72, 2.42]), np.array([.0, -1.16, 2.12]), F + np.array([0, -.5, .16])]
    backs += [np.array([.5, -.5, 1]), np.array([.2, -.4, 1]), np.array([0, -.2, 1]), np.array([0, 0, 1.]), np.array([0, 0, 1.])]
    marks['entry'] = len(pts)
    pts += [F, F + np.array([0, .5, -.12]), F + np.array([0, 1.2, -.3])]
    backs += [np.array([0, 0, 1.])] * 3
    return Path(pts, marks, backs)


RISE, DIVE = path_rise(), path_dive()
SNOUT = 1.09 * HS                                                # the snout is this far ahead of the neck joint
_f, _he, _h1, _h2 = (RISE.knot[k] for k in ('floor', 'helix_end', 'hero', 'hero2'))
HEAD_RISE = pchip([(4.2, _f - 2.4), (T_HEAD_OUT, _f - SNOUT * .6), (7.0, _f + 2.9), (8.8, _f + 6.1), (10.3, _he + .15), (10.95, _h1 - .10), (T_ROAR + .25, _h1 + .12),
                   (13.2, _h1 + .20), (16.0, _h2)])
_d, _e = DIVE.knot['dive'], DIVE.knot['entry']
HEAD_DIVE = pchip([(15.0, _d - 5.6), (18.0, _d - .4), (18.6, _d + 1.9), (T_ENTRY, _e - SNOUT * .5), (T_IN, _e + BODY + .1), (T_IN + .5, _e + BODY + 1)])

SEGS = {'A': (144, 476), 'B': (472, 622)}                        # film frames of the two flights (cut at 15.8 s)
SPINE_N = 256                                                    # samples over the body
SPINE_S = np.linspace(0, BODY, SPINE_N)


def radius(s):
    """trunk radius along the body (s from the neck joint)"""
    S = np.array([0, .25, .7, 1.5, 2.6, 4.0, 5.4, 6.6, 7.6, 8.4])
    R = np.array([.136, .132, .140, .158, .166, .156, .128, .089, .046, .008])
    return np.interp(s, S, R)


def path_at(t):
    return (RISE, HEAD_RISE) if t < 15.8 else (DIVE, HEAD_DIVE)


def rot_axis(v, axis, ang):
    """rotate rows of v about unit axis by ang (scalar or per row)"""
    ang = np.asarray(ang, float)
    c, s = np.cos(ang)[..., None], np.sin(ang)[..., None]
    axis = np.broadcast_to(axis, v.shape)
    return v * c + np.cross(axis, v) * s + axis * (axis * v).sum(-1, keepdims=True) * (1 - c)


# head acting: pitch/yaw/roll of the head on top of the path (radians, + pitch = up), the recoil and the thrust of the roar
HEAD_ACT = {
    'pitch': [(4, 0), (9.6, 0), (10.6, .10), (T_ROAR - .28, .10), (T_ROAR - .02, .62), (T_ROAR + .16, -.10), (T_ROAR + .6, .02), (12.5, -.06), (13.2, -.12), (15.8, -.12)],
    'yaw': [(4, 0), (10.0, 0), (11.0, .10), (T_ROAR - .1, -.06), (T_ROAR + .2, .10), (13.0, .34), (15.8, .36)],
    'roll': [(4, 0), (10.4, -.12), (T_ROAR - .1, .10), (T_ROAR + .3, -.06), (13.2, .0)],
    'reach': [(4, 0), (T_ROAR - .5, 0), (T_ROAR - .04, -.34), (T_ROAR + .14, .24), (T_ROAR + .7, .12), (12.6, .02), (13.2, 0)],
    'jaw': [(4, .10), (5.2, .30), (6.2, .12), (T_ROAR - .30, .10), (T_ROAR - .05, .16), (T_ROAR + .10, 1.0), (T_ROAR + .55, .90), (T_ROAR + .95, 1.0), (12.45, .42), (12.9, .13), (18.7, .10), (19.2, .75), (T_ENTRY, .95)],
}


def spine(t, force=None):
    """P, T, D (back), B (left) of the body samples at film time t, plus the channels of the head"""
    ts = tau(t)
    path, head = {None: path_at(t), 'A': (RISE, HEAD_RISE), 'B': (DIVE, HEAD_DIVE)}[force]
    Lh = head(ts)
    P, back = path.sample(Lh - SPINE_S)
    # life: a slow travelling wave, stronger toward the tail; small while it rushes
    fast = 1 - .75 * float(sstep(18.2, 18.9, t))
    A = (.012 + .085 * sstep(.6, 5.5, SPINE_S)) * fast
    ph = SPINE_S * 1.55 - ts * 2.3
    T = unit(np.gradient(P, axis=0) * -1)
    side = unit(np.cross(back, T))
    upv = np.cross(T, side)
    under = sstep(-.6, .5, P[:, 2]) if path is RISE else np.ones(SPINE_N)
    P = P + (side * (np.sin(ph) * A)[:, None] + upv * (np.cos(ph * .8 + 1) * A * .7)[:, None]) * under[:, None]
    ch = {k: float(env(ts, v)) for k, v in HEAD_ACT.items()}
    T = unit(np.gradient(P, axis=0) * -1)
    if path is RISE:
        # the neck: distribute the head's turn over the first 1.5 m, forward integration from the shoulder
        b = -sstep(1.55, .1, SPINE_S)
        b = 1 - sstep(.1, 1.5, SPINE_S)                          # 1 at the head, 0 at the shoulder
        up = unit(back)
        lat = unit(np.cross(up, T))
        seg = -np.diff(P, axis=0)                                # from sample j+1 to j
        n = np.linalg.norm(seg, axis=1)
        d = seg / n[:, None]
        # recoil: the neck base leans back while the head stays level (an S), the thrust does the opposite
        lean = -ch['reach'] * 1.55 * np.sin(np.pi * np.clip((1.5 - SPINE_S) / 1.4, 0, 1))
        angp = -(ch['pitch'] * b) + 0 * lean
        d2 = rot_axis(d, lat[:-1], (angp - lean * np.cos(np.pi * np.clip((1.5 - SPINE_S) / 1.4, 0, 1)))[:-1] * 1.0)
        d2 = rot_axis(d2, unit(back[:-1]), (ch['yaw'] * b)[:-1])
        out = P.copy()
        j1 = int(np.searchsorted(SPINE_S, 1.55))
        for j in range(j1 - 1, -1, -1):
            out[j] = out[j + 1] + d2[j] * n[j]
        P = out
        T = unit(np.gradient(P, axis=0) * -1)
    # frames: the back direction made square to the spine, smoothed along the body
    D = back - (back * T).sum(1, keepdims=True) * T
    D = unit(D)
    D = unit(smooth(D, 9) - (smooth(D, 9) * T).sum(1, keepdims=True) * T)
    if abs(ch['roll']) > 1e-4 and path is RISE:
        D = rot_axis(D, T, ch['roll'] * (1 - sstep(.1, 1.6, SPINE_S)))
    B = np.cross(D, T)                                           # left
    ch['Lh'] = Lh
    ch['Le'] = path.knot.get('entry', 1e3)
    return P, T, D, B, ch


def head_frame(t):
    P, T, D, B, ch = spine(t)
    return P[0], T[0], D[0], B[0], ch


def head_point(t, x, y, z):
    """world position of a point of the head sculpt (x forward, y left, z up, in head units, pivot at x = -.15, z = .05)"""
    P, T, D, B, _ = head_frame(t)
    return P + (T * (x + .15) + B * y + D * (z - .05)) * HS


# ---- the paddle ----------------------------------------------------------------------------------------------------------------
def paddle(t):
    """pommel height, yaw (rad), tilt (rad)"""
    ts = tau(t)
    z = float(env(ts, [(T_PADDLE, -1.55), (T_PADDLE + 1.75, PADDLE_Z)]))
    if ts < T_PADDLE + 1.75:
        u = lin(T_PADDLE, T_PADDLE + 1.75, ts)
        z = -1.55 + (PADDLE_Z + 1.55) * (1 - (1 - u) ** 2.2)
    yaw = float(env(ts, [(T_PADDLE, math.radians(-150)), (18.3, math.radians(0))])) if ts < 27 else 0.
    kick = 0.
    if ts > T_ENTRY:                                             # the hit pushes it back, it swings and settles
        k = ts - T_ENTRY
        kick = -.16 * math.exp(-k * 2.2) * math.cos(k * 8) * float(sstep(0, .05, k))
    bob = .012 * math.sin(ts * 1.7) * float(sstep(17.5, 18.5, ts))
    if t >= T_ROOM:
        return PADDLE_Z, math.radians(15) + math.radians(16) * max(0., t - T_ROOM - .9) ** 2 / 2 * .8, 0.
    return z + bob, yaw, kick


# ---- camera --------------------------------------------------------------------------------------------------------------------
# per shot: keys (time, pos, look, lens mm, roll deg, f-stop); 36 mm sensor; look may be a function of t
V = np.array


def _fixed(keys):
    pos = pchip([(k[0], tuple(k[1]) + tuple(k[2]) + (k[3], k[4], k[5])) for k in keys])
    return pos


def face_pt(x, z, y=-.03):
    """a point of the paddle's face, given in paddle metres (x right, z up from the pommel)"""
    return V([x * PS, y, PADDLE_Z + z * PS])


def eye_world(t, side=-1):
    return head_point(t, *EYE_C[:1], EYE_C[1] * side, EYE_C[2])


EYE_C = (.275, .165, .185)                                       # the eyeball's centre in the head sculpt (y: left +)

CAM = {
    'S01_diem_bao': _fixed([(0, V([1.5, -4.6, .34]), V([0, 0, .42]), 24, 0, 5.6), (1.4, V([1.2, -4.1, .34]), V([0, 0, .42]), 24, 0, 5.6), (2.6, V([.7, -3.3, .40]), V([0, 0, .36]), 24, 0, 5.6)]),
    'S02_vong_lua': _fixed([(2.6, V([-1.8, -3.7, 3.5]), V([0, 0, .05]), 28, 0, 5.6), (T_BREAK, V([-1.4, -3.3, 3.0]), V([0, 0, .1]), 28, 0, 5.6),
                            (T_BREAK + .35, V([-1.7, -4.2, 2.7]), V([0, 0, .7]), 26, 2, 5.6), (5.0, V([-1.75, -4.6, 2.3]), V([0, 0, .9]), 26, 2, 5.6)]),
    'S03_troi_day': _fixed([(5.0, V([1.35, -2.35, .26]), V([0, 0, .42]), 28, -3, 4), (5.8, V([1.32, -2.32, .40]), V([0, .1, .72]), 30, -3, 4), (6.4, V([1.25, -2.22, .75]), V([-.45, .05, 1.12]), 33, -2, 4), (7.0, V([1.0, -2.10, 1.10]), V([-.30, -.62, 1.42]), 34, 0, 4)]),
    'S04_can_vay': None,
    'S05_loc_xoay': _fixed([(8.8, V([-1.6, -5.0, .9]), V([0, 0, 1.9]), 31, -2, 5.6), (9.6, V([-1.0, -5.0, 1.4]), V([0, -.1, 2.3]), 31, 0, 5.6), (10.4, V([-.3, -4.9, 2.0]), V([0, -.4, 2.75]), 32, 0, 5.6)]),
    'S06_gam': None,
    'S07_mat_rong': None,
    'S08_vot_den': _fixed([(15.8, V([-1.35, -2.7, .34]), V([0, 0, .50]), 36, 3, 2.8), (16.55, V([-1.13, -2.76, .50]), V([0, 0, .97]), 39.5, 1.6, 2.8), (17.0, V([-1.0, -2.8, .62]), V([0, 0, 1.27]), 40.5, 1, 2.8), (17.4, V([-.83, -2.85, .75]), V([0, 0, 1.465]), 41, .5, 3.2), (18.0, V([-.5, -2.95, .95]), V([0, 0, 1.535]), 42.5, 0, 4)]),
    'S09_nhap_vot': _fixed([(18.0, V([-2.0, -4.7, .66]), V([0, .1, 2.62]), 25, 2, 5.6), (18.9, V([-1.9, -4.7, 1.05]), V([0, -.2, 2.46]), 24.5, -3, 5.6), (T_ENTRY, V([-2.1, -3.5, 1.55]), V([0, -.55, 1.95]), 29, -2, 5.6),
                            (20.6, V([-.75, -2.75, 1.8]), V([0, 0, 1.72]), 34, 0, 5.6)]),
    'S10a_dau_rong': _fixed([(20.6, face_pt(.085, .345, -.62), face_pt(.030, .350), 60, 8, 2.8), (21.6, face_pt(.055, .335, -.52), face_pt(.036, .343), 60, 4, 2.8)]),
    'S10b_vay': _fixed([(21.6, face_pt(-.075, .335, -.50), face_pt(-.035, .335), 60, -10, 2.8), (22.5, face_pt(.055, .235, -.50), face_pt(.025, .235), 60, -2, 2.8)]),
    'S10c_sung_mat_troi': _fixed([(22.5, face_pt(.095, .235, -.46), face_pt(.062, .262), 60, 6, 2.8), (23.3, face_pt(.080, .290, -.52), face_pt(.052, .285), 60, 0, 2.8)]),
    'S10d_can_vot': _fixed([(23.3, face_pt(.055, .165, -.55), face_pt(.0, .155), 58, 6, 2.8), (24.1, face_pt(.035, .070, -.58), face_pt(.0, .080), 58, 2, 2.8)]),
    'S10e_chuoi_vot': _fixed([(24.1, face_pt(.075, .040, -.64), face_pt(.002, .028), 62, -6, 5.6), (25.0, face_pt(.040, .030, -.56), face_pt(.002, .026), 62, 0, 5.6)]),
    'S11_dai_hoa': _fixed([(25.0, face_pt(.020, .10, -1.3), face_pt(0, .15), 34, 0, 5.6), (T_CHARGE, V([.6, -4.6, 1.35]), V([0, 0, 1.50]), 28, 0, 5.6), (T_BOOM, V([.65, -4.9, 1.35]), V([0, 0, 1.50]), 28, 0, 5.6), (27.0, V([.7, -5.1, 1.4]), V([0, 0, 1.50]), 28, 0, 5.6)]),
}
END_POS, END_LOOK, END_LENS = V([.52, -1.36, .62]) * PS, V([0, 0, .555]) * PS, 43.0


def _noise(t, seed, f=1.):
    return sum(math.sin(t * f * w + seed * p) * a for w, p, a in ((2.1, 1.7, .5), (3.7, 2.9, .3), (6.1, 4.3, .2)))


SHAKES = [(T_BREAK, .10, 2.6), (T_ROAR + .10, .055, 1.0), (T_ENTRY, .07, 3.2), (T_BOOM, .14, 2.2)] + [(x, .022, 7.) for x in (.55, 1.05, 1.42, 1.72, 1.96, 2.16, 2.34, 2.48)]


def shake(t):
    a = 0.
    for t0, amp, k in SHAKES:
        if t >= t0:
            a += amp * math.exp(-(t - t0) * k)
    if T_ROAR + .1 < t < 12.4:
        a += .016
    return a


def shot_at(t):
    for i, (n, a, b) in enumerate(SHOTS):
        if t < b - 1e-6:
            return i, n, a, b
    return len(SHOTS) - 1, *SHOTS[-1]


STILL = __import__('os').environ.get('PKV_CAM', '')


def camera(t):
    """pos, look, lens, roll (rad), focus distance, f-stop"""
    if STILL:                                                    # a still from another place: PKV_CAM = x,y,z,tx,ty,tz,lens,fstop (h:, head units, when it starts with h)
        q = [float(x) for x in STILL.strip('h:').split(',')]
        f = (lambda v: head_point(t, *v)) if STILL[0] == 'h' else V
        p_, l_ = f(q[:3]), f(q[3:6])
        return p_, l_, q[6], 0., float(np.linalg.norm(l_ - p_)), q[7]
    i, name, a, b = shot_at(t)
    focus = None
    if name == 'S06_gam':
        k = env(t, [(10.4, (-2.6, -4.55, 2.25, 30)), (T_ROAR - .1, (-2.25, -4.05, 2.60, 34)), (T_ROAR + .14, (-1.75, -3.72, 2.85, 31)), (12.4, (-1.75, -3.45, 3.0, 38)), (13.2, (-1.55, -3.10, 3.15, 46))])
        hp = head_point(10.4 + (t - 10.4) * .999, .35, 0, .05)
        w = float(sstep(10.4, 11.0, t))
        look = V([0, -.6, 2.75]) * (1 - w) + (hp * .82 + V([0, -.9, 2.6]) * .18) * w
        w2 = float(sstep(12.3, 13.2, t))
        look = look * (1 - w2) + head_point(t, .2, -.1, .15) * w2
        pos, lens, roll, fs = V(k[:3]), float(k[3]), math.radians(float(env(t, [(10.4, 3), (T_ROAR, -2), (13.2, 0)]))), 4.
        focus = float(np.linalg.norm(head_point(t, .5, 0, .1) - pos))
    elif name == 'S04_can_vay':                                  # beside the flight path: the flank streams past the lens
        u = float(lin(7.0, 8.8, t))
        c, bk = RISE.sample(_f + 1.30 + 2.15 * u)
        out = unit(np.array([c[0], c[1], 0.]))
        pos = c + out * (.98 - .16 * u) + np.array([.0, 0, .20 - .02 * u])
        look = c + out * .10 + np.array([0, 0, .015])
        lens, roll, fs = 40. + 6 * u, math.radians(7 - 9 * u), 2.2
        focus = float(np.linalg.norm(c + out * .13 - pos))
    elif name == 'S07_mat_rong':
        e = eye_world(t)
        P, T, D, B, _ = head_frame(t)
        R = -B                                                   # the dragon's right side, toward the lens
        d = float(env(t, [(13.2, .80), (14.0, .345), (15.8, .235)]))
        u = float(sstep(13.2, 14.6, t))
        dirn = unit(R * .92 + T * (.42 - .05 * u) + D * (.02 + .05 * u))
        pos = e + dirn * d
        look = e + T * .012 * (1 - u) + D * .006
        lens, roll, fs = 58., math.radians(float(env(t, [(13.2, -4), (15.8, 3)]))), 8.
        focus = d - .028
    elif name == 'S12_hien_dien':
        pos, look, lens, roll, fs = END_POS + V([.0, -.10, 0]) * float(1 - ease_out(27, 28.8, t)), END_LOOK, END_LENS, 0., 11.
    else:
        k = CAM[name](t)
        pos, look, lens, roll, fs = k[:3], k[3:6], float(k[6]), math.radians(float(k[7])), float(k[8])
    if name.startswith('S10'):
        focus = float(np.linalg.norm(look + V([0, -.055 if name[3] == 'e' else -.035 if name[3] == 'd' else 0, 0]) - pos))
    if focus is None:
        focus = float(np.linalg.norm(look - pos))
    amp = shake(t)
    hand = .006 if name[:3] in ('S10', 'S12') or name.startswith('S07') else .018
    hand *= 0 if name.startswith('S12') else 1
    if name.startswith('S07') or name.startswith('S10'):
        hand, amp = .0016, amp * .1
    d = np.linalg.norm(look - pos)
    off = V([_noise(t, 1.3, .7), _noise(t, 2.7, .7), _noise(t, 4.1, .7)]) * hand
    j = V([math.sin(t * 71) + .5 * math.sin(t * 113), math.sin(t * 83 + 1) + .5 * math.sin(t * 131), math.sin(t * 77 + 2) + .5 * math.sin(t * 127)]) * amp * .7
    look = look + (off + j) * d / 3.5
    pos = pos + off * .5 + j * .25
    roll = roll + amp * .22 * math.sin(t * 59)
    return pos, look, lens, roll, focus, fs


# ---- light and effect levels (read by the plates and the comp) ----------------------------------------------------------------------
STRIKES = [(.55, .55), (1.05, .7), (1.42, .8), (1.72, .85), (1.96, .95), (2.16, 1.), (2.34, 1.1), (2.48, 1.25), (T_BREAK - .30, .6), (T_BREAK - .12, .9), (T_BREAK + .0, 1.6),
           (5.9, .5), (8.95, .8), (9.7, .55), (T_ROAR + .12, 1.1), (T_ROAR + .52, .7), (12.2, .5), (16.6, .45), (19.0, .6)]
DECAY = [1., .42, .78, .30, .50, .22, .12, .05]                          # a return stroke flickers, one value per frame


SOFT = [1., .80, .62, .47, .34, .23, .14, .07]                         # the room answers with one swell: only the thin bolts flicker
STORM = [[(1.40, 0), (1.45, .50), (2.50, .98), (2.599, .98)], [(3.28, 0), (3.34, .42), (3.59, .88)]]


def strike_level(t):
    """light of the lightning on the room and the smoke; at most three screen-wide flashes in any second (WCAG 2.3.1)"""
    v = 0.
    for t0, a in STRIKES:
        k = (t - t0) * FPS + 1e-4
        if 0 <= k < len(SOFT):
            v = max(v, a * SOFT[int(k)])
    for q in STORM:                                              # strikes that follow too fast: the light stays up between them
        if q[0][0] <= t <= q[-1][0]:
            return float(env(t, q)) + .16 * v
    return v


ENV = {
    'room': [(0, 1), (.10, .25), (.14, .8), (.22, .1), (.30, .35), (.42, 0), (T_ROOM - .01, 0), (T_ROOM, 1)],
    'ring': [(2.62, 0), (3.0, .7), (T_BREAK, 1), (T_BREAK + .2, 1.5), (5, 1), (15.8, .9), (25.2, .9), (T_BOOM - .1, .25), (T_BOOM, 1)],
    'char': [(2.62, 0), (3.2, .9), (T_BREAK + .4, 3.2), (5, 4.2)],
    'hole': [(T_BREAK - .25, 0), (T_BREAK, 1.6), (T_BREAK + .5, 1), (5.2, 1.5), (6.5, .9), (15.8, 1.1), (17.6, 1.0), (T_CHARGE, .9), (T_BOOM - .1, .2), (T_BOOM, 3)],
    'vortex': [(4.6, 0), (5.6, .5), (7.2, 1), (10.4, 1), (T_ROAR + .1, .75), (13.2, .6), (16, .45), (18, .5), (19.2, .7), (20.4, .1), (T_CHARGE, .1), (T_BOOM - .1, .6)],
}


ENV.update({
    'pupil': [(4, .34), (13.2, .55), (14.35, .50), (14.52, .17), (14.95, .20), (15.65, .46), (15.8, .47), (18, .30)],                # the slit snaps shut on the light
    'glow': [(4, .55), (10.4, .7), (T_ROAR, 1.7), (13.05, 1.35), (13.2, .55), (14.4, .6), (14.6, 1.5), (15.8, 1.9), (18, 1.6)],
    'blink': [(13.62, 0), (13.72, 1), (13.78, 1), (14.02, 0)],
    'pad': [(14.7, 0), (15.75, 1)],                                                        # the black paddle rises in the reflection
    'ringa': [(2.62, 0), (3.05, 1)],
    'crack': [(.5, 0), (1.05, .12), (1.7, .25), (2.5, .5), (T_BREAK - .05, 1.), (T_BREAK + .1, 2.2), (4.6, 1.1), (7, .8), (15.8, .8), (T_BOOM, .9)],
    'hot': [(T_BREAK - .02, 0), (T_BREAK, 1.5), (T_BREAK + .35, .55), (4.6, .2), (5.0, .12), (5.4, .4), (7, .10), (T_BOOM, .12)],
    'charedge': [(2.62, 0), (2.8, 1), (4.2, 1), (5., .15), (6, .0)],
})


def level(name, t):
    return float(env(tau(t), ENV[name]))


if __name__ == '__main__':
    print('frames', FRAMES, 'rise', round(RISE.length, 2), {k: round(v, 2) for k, v in RISE.knot.items()}, 'dive', round(DIVE.length, 2), {k: round(v, 2) for k, v in DIVE.knot.items()})
    for t in (5.4, 7, 8.8, 10.4, 11.3, 11.6, 13.2, 15.7, 18, 19, 19.55, 20):
        P, T, D, B, ch = spine(t)
        print(t, 'head', P[0].round(2), 'T', T[0].round(2), 'D', D[0].round(2), 'jaw', round(ch['jaw'], 2), 'min gap', round(float(np.abs(np.linalg.norm(np.diff(P, axis=0), axis=1)).min()), 4))
