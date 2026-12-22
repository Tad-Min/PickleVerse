"""Every particle of the film as a closed form of film time: sprites (dust, flames, fireballs, glows), embers and lightning.

Nothing is stepped, so any frame can be made on its own. Sprite rows: kind, x, y, z, size right, size up, spin, frame, alpha, warm-up of the
colour, erosion, albedo rgb, upright. kind 0 dust, 1 fireball, 2 flame line, 3 round glow.
"""
import math
import numpy as np
import timeline as T

S = T.sstep
R_RING = 1.30


def rnd(seed, n, k=1):
    r = np.random.default_rng(seed)
    return r.random(n) if k == 1 else r.random((n, k))


def pol(r, a, z):
    return np.stack([r * np.cos(a), r * np.sin(a), z], -1)


class Sprites:
    def __init__(self):
        self.rows = []

    def add(self, kind, P, sx, sy=None, spin=0., frame=0., alpha=1., gain=1., erode=0., col=(1, 1, 1), up=0.):
        P = np.atleast_2d(P)
        n = len(P)
        f = lambda v: np.broadcast_to(np.asarray(v, float), (n,))
        c = np.broadcast_to(np.asarray(col, float), (n, 3))
        sy = sx if sy is None else sy
        a = np.column_stack([f(kind), P, f(sx), f(sy), f(spin), f(frame), f(alpha), f(gain), f(erode), c, f(up)])
        self.rows.append(a[f(alpha) > .004])

    def table(self):
        return np.concatenate(self.rows) if self.rows else np.zeros((0, 15))


ASH, SOOT, PALE = np.array([.30, .27, .255]), np.array([.085, .078, .076]), np.array([.50, .49, .50])


def burst(sp, seed, n, t, t0, spread, life, r0, vout, vup, s0, s1, alpha, col, z0=.1, drag=2.2, buoy=.0, dirs=None, centre=(0, 0, 0)):
    """a one-shot puff cloud with drag"""
    if t < t0:
        return
    r = rnd(seed, n, 8)
    age = t - t0 - r[:, 0] * spread
    L = life * (.65 + .7 * r[:, 1])
    ok = (age > 0) & (age < L)
    if not ok.any():
        return
    r, age, L = r[ok], age[ok], L[ok]
    a = r[:, 2] * 2 * np.pi
    d = (1 - np.exp(-age * drag)) / drag
    vo, vu = vout * (.35 + 1.0 * r[:, 3]), vup * (.25 + 1.1 * r[:, 4] ** 1.5)
    P = pol(r0 * np.sqrt(r[:, 5]) + vo * d, a + .25 * age, z0 + vu * d + buoy * age)
    P[:, 2] = np.maximum(P[:, 2], .05)
    u = age / L
    s = s0 + (s1 - s0) * (1 - np.exp(-age * 2.4)) * (.7 + .6 * r[:, 6])
    al = alpha * S(0, .05, u) * (1 - S(.25, 1., u))
    sp.add(0, P + np.array(centre), s, spin=r[:, 7] * 6.28 + age * (r[:, 6] - .5) * 1.2, frame=np.clip(2 + 26 * u ** .7, 0, 30), alpha=al, col=np.asarray(col) * (.8 + .4 * r[:, 3:4]))


def smoke(sp, t):
    nm = T.shot_at(t)[1][:3]
    tt = T.tau(t)
    far = nm in ('S07', 'S10')
    # breath of dust from the cracks before the break
    if .5 < t < 5:
        n = 46
        r = rnd(1, n, 6)
        k = np.floor((tt + r[:, 0] * 1.6) / 1.6)
        age = (tt + r[:, 0] * 1.6) % 1.6
        q = np.random.default_rng(3).random((n, 40))[np.arange(n), k.astype(int) % 40]
        a = q * 6.28 + r[:, 1]
        lv = float(S(.5, 2.4, t)) * .30 * (1 - float(S(3.6, 4.2, t)))
        sp.add(0, pol(.3 + 2.0 * np.sqrt(r[:, 2]), a, .05 + .55 * age), .30 + .55 * age, spin=q * 6 + age, frame=4 + age * 14, alpha=lv * S(0, .3, age) * (1 - S(.6, 1.6, age)), col=PALE)
    # the floor bursts
    burst(sp, 11, 90, tt, T.T_BREAK, .10, 3.6, .45, 4.6, 1.3, .35, 1.75, .85, ASH * 1.1)
    burst(sp, 12, 60, tt, T.T_BREAK, .25, 3.0, .35, .9, 6.6, .40, 1.55, .85, ASH * .8, buoy=.2)
    burst(sp, 13, 44, tt, T.T_BREAK + .12, .9, 2.6, .30, .5, 4.2, .35, 1.3, .8, SOOT * 1.6, buoy=.5)
    # the dragon breaks out
    burst(sp, 14, 60, tt, T.T_HEAD_OUT - .12, .35, 2.4, .50, 2.6, 2.4, .30, 1.35, .72, ASH, buoy=.1)
    burst(sp, 15, 34, tt, 16.02, .5, 2.6, .45, 1.5, 1.0, .28, 1.2, .55, ASH * .9, buoy=.1)
    # smoke that keeps rolling over the floor
    lv = float(S(3.7, 4.8, t)) * (1. if t < T.T_CHARGE else 1 - .6 * float(S(T.T_CHARGE, T.T_BOOM, t)))
    if lv > 0 and t < T.T_BOOM + .5 and not far:
        n = 150
        r = rnd(21, n, 7)
        rad = 1.55 + 3.9 * r[:, 0] ** .8
        a = r[:, 1] * 6.28 + tt * .42 / rad ** .7
        z = .16 + .30 * r[:, 2] + .08 * np.sin(tt * .9 + r[:, 3] * 6)
        s = .75 + .75 * r[:, 4] + .10 * np.sin(tt * .7 + r[:, 5] * 6)
        sp.add(0, pol(rad, a, z), s, s * .72, spin=(r[:, 6] - .5) * 1.2 + .15 * np.sin(tt * .5 + r[:, 3] * 9), frame=12 + 14 * r[:, 3] + 3 * np.sin(tt * .8 + r[:, 4] * 6), alpha=lv * (.26 + .26 * r[:, 5]), col=ASH * (.7 + .5 * r[:, 2:3]))
    # the whirlwind: bands of dust climbing round the shaft
    lv = T.level('vortex', t)
    if lv > 0 and not far and t < T.T_BOOM + .3:
        n = 210
        r = rnd(22, n, 8)
        life = 5.2
        age = (tt + r[:, 0] * life) % life
        u = age / life
        arm = np.floor(r[:, 1] * 3) / 3 * 6.28
        z = .1 + 6.2 * u ** 1.15
        rad = (1.15 + .95 * u + 2.1 * r[:, 2] ** 2.2) * (1 - .35 * float(T.lin(T.T_CHARGE, T.T_BOOM, t)))
        a = arm + .9 * (r[:, 3] - .5) + z * .95 - tt * 1.15 * -1 / np.maximum(rad, .8) ** .5
        s = .42 + .62 * u + .30 * r[:, 4]
        band = .45 + .55 * np.sin(z * 2.1 - tt * 1.2 + arm) ** 2
        blow = float(S(0, .25, t - T.T_ROAR - .1)) * math.exp(-max(0., t - T.T_ROAR - .4) * .9) if t > T.T_ROAR else 0.
        rad = rad * (1 + .55 * blow)
        sp.add(0, pol(rad, a, z), s * 1.28, s * .80, spin=.15 + 1.1 * (r[:, 5] - .5), frame=4 + 14 * u + 12 * r[:, 6], alpha=.50 * lv * band * S(0, .10, u) * (1 - S(.62, 1., u)) * (1 - .5 * blow), col=ASH * (.75 + .5 * r[:, 6:7]))
    # haze that eats the walls
    lv = float(S(2.4, 4.6, t))
    if lv > 0 and t < T.T_ROOM:
        n = 54
        r = rnd(23, n, 6)
        a = r[:, 0] * 6.28 + tt * .06
        sp.add(0, pol(3.9 + 1.9 * r[:, 1], a, .2 + 6.4 * r[:, 2]), 1.9 + 1.3 * r[:, 3], spin=r[:, 4] * 6.28 + tt * .05, frame=20 + 9 * r[:, 5], alpha=.40 * lv, col=ASH * .55)
    # roar: the breath
    if T.T_ROAR + .08 < t < 13.4:
        n = 80
        r = rnd(24, n, 7)
        t0 = T.T_ROAR + .09 + r[:, 0] * 1.0
        age = tt - t0
        ok = (age > 0) & (age < .75)
        for i in np.flatnonzero(ok):
            tb = float(t0[i])
            m = T.head_point(tb, 1.02, 0, -.10)
            P, Tn, D, B, _ = T.head_frame(tb)
            d = T.unit(Tn - .16 * D + (r[i, 1] - .5) * .55 * B + (r[i, 2] - .5) * .5 * D)
            q = (1 - math.exp(-age[i] * 3.4)) / 3.4 * (4.4 + 3 * r[i, 3])
            u = age[i] / .75
            sp.add(0, m + d * q, .10 + .75 * (1 - math.exp(-age[i] * 4)), spin=r[i, 4] * 6 + age[i], frame=4 + 20 * u, alpha=.34 * float(S(0, .08, u) * (1 - S(.2, 1, u))), col=PALE * .9)
    # thin wisps in the close-ups
    if far and t < T.T_ROOM:
        pos, look, lens, *_ = T.camera(t)
        f = T.unit(look - pos)
        side = T.unit(np.cross(f, [0, 0, 1]))
        up = np.cross(side, f)
        d0 = float(np.linalg.norm(look - pos))
        n = 14
        r = rnd(25 + int(nm[1:]), n, 7)
        wid = d0 * 36 / lens
        x = ((r[:, 0] + tt * (.10 + .10 * r[:, 1])) % 1 - .5) * 2.4
        dep = np.where(r[:, 2] < .5, .62, 1.5 if nm == 'S07' else .8)
        P = pos + f * (d0 * dep)[:, None] + side * (x * wid * dep)[:, None] + up * ((r[:, 3] - .5) * wid * .7 * dep + .06 * wid * np.sin(tt + r[:, 4] * 6))[:, None]
        sp.add(0, P, wid * (.35 + .35 * r[:, 4]), spin=r[:, 5] * 6 + tt * .15, frame=18 + 10 * r[:, 6], alpha=(.10 if nm == 'S07' else .07) * S(1.2, .8, np.abs(x)), col=ASH)


def flames(sp, t):
    """the ring of fire and the fire in the hole"""
    nm = T.shot_at(t)[1][:3]
    tt = T.tau(t)
    lv = T.level('ring', t)
    if lv > 0 and t < T.T_ROOM and nm not in ('S07', 'S10'):
        kick = 1 + 1.3 * math.exp(-max(0., t - T.T_BREAK) * 3.2) * (t > T.T_BREAK) + .7 * math.exp(-max(0., t - T.T_HEAD_OUT) * 3) * (t > T.T_HEAD_OUT) + .5 * math.exp(-max(0., t - T.T_ROAR - .1) * 3) * (t > T.T_ROAR + .1)
        ra = T.level('ringa', t)
        for layer, (n, w, h, rr, g) in enumerate(((40, .92, .80, R_RING, .92), (29, 1.25, 1.12, R_RING + .02, .58))):
            a = np.arange(n) / n * 2 * np.pi + layer * .1
            back = np.abs((a - np.pi / 2 + np.pi) % (2 * np.pi) - np.pi) / np.pi
            on = S(-.02, .10, ra - back)
            r = rnd(31 + layer, n, 3)
            hh = h * (.75 + .5 * r[:, 0]) * min(1., .35 + .65 * lv) * kick * (.35 + .65 * on)
            lean = .0
            P = pol(rr + .03 * (r[:, 1] - .5), a, hh * .47)
            pos, look, *_ = T.camera(t)
            rt = T.unit(np.cross(look - pos, [0, 0, 1.]))
            face = np.abs(-np.sin(a) * rt[0] + np.cos(a) * rt[1])     # a curtain seen edge-on is narrow, or its foot shows as a step
            sp.add(2, P, w * .5 * (.85 + .3 * r[:, 1]) * (.30 + .70 * face), hh * .5, frame=(tt * 30 * (.95 + .2 * r[:, 2]) + r[:, 0] * 50), alpha=on, gain=(.125 + .15 * float(1 - S(T.T_BREAK - .05, T.T_BREAK + .5, t))) * g * min(1.3, .5 + .6 * lv), up=1.)
    hv = T.level('hole', t)
    if hv > 0 and nm not in ('S07', 'S10') and T.T_BREAK < t < T.T_ROOM:
        n = 9
        a = np.arange(n) / n * 6.28 + .4
        r = rnd(33, n, 3)
        k = min(hv, 1.8)
        hh = .85 * (.6 + .6 * r[:, 0]) * k
        sp.add(2, pol(.36 + .1 * r[:, 1], a, hh * .40 - .22), .34 + .1 * r[:, 1], hh * .5, frame=tt * 30 * (1 + .2 * r[:, 2]) + r[:, 0] * 50, alpha=.9, gain=.10 * k, up=1.)
        # the column of light over the hole
        sp.add(3, np.array([[0, 0, .25], [0, 0, 1.1], [0, 0, 2.3]]), [1.0, .75, .65], [.75, 1.5, 2.2], alpha=1., gain=np.array([.30, .09, .04]) * k, col=(1., .34, .07), up=1.)
        sp.add(3, np.array([[0, 0, .2]]), 2.6, .9, alpha=1., gain=.07 * lv, col=(1., .30, .05), up=1.)


def fireballs(sp, t):
    tt = T.tau(t)
    # the break: fire jumps out of the floor
    if T.T_BREAK < t < T.T_BREAK + 1.6:
        n = 26
        r = rnd(41, n, 6)
        age = tt - T.T_BREAK - r[:, 0] * .14
        ok = age > 0
        r, age = r[ok], age[ok]
        d = (1 - np.exp(-age * 3.)) / 3.
        P = pol(.25 * r[:, 1] + (.4 + 1.5 * r[:, 2]) * d, r[:, 3] * 6.28, .1 + (2.0 + 6.5 * r[:, 4] ** 1.4) * d)
        sp.add(1, P, (.30 + .85 * (1 - np.exp(-age * 5))) * (.6 + .7 * r[:, 5]), spin=r[:, 5] * 6.28 + age, frame=1 + age * 30 * .85, alpha=.95 * (1 - S(.75, 1.25, age)), gain=.55)
    # the entry: fire wraps the face
    if T.T_ENTRY - .05 < t < 21.0 and t < 20.6:
        # a crown of flame: curtains laid outward from the point of entry
        pos, look, *_ = T.camera(t)
        f = T.unit(look - pos)
        rt = T.unit(np.cross(f, [0, 0, 1]))
        upv = np.cross(rt, f)
        n = 34
        r = rnd(42, n, 6)
        e = float(S(T.T_ENTRY - .04, T.T_ENTRY + .06, t)) * (.62 + .55 * math.exp(-max(0., t - T.T_ENTRY) * 4) + .85 * math.exp(-((t - T.T_IN) / .11) ** 2)) * (1 - float(S(20.52, 20.6, t)))
        a = np.arange(n) / n * 6.28 + .5 * r[:, 0]
        L = (.34 + .62 * r[:, 1] ** 1.5 + .16 * np.maximum(np.sin(a), 0)) * e * (.88 + .16 * np.sin(t * 27 + r[:, 2] * 40))
        c = T.FACE + np.array([0, -.08, .05])
        d = np.cos(a)[:, None] * rt + np.sin(a)[:, None] * upv
        sp.add(2, c + d * (.10 + L * .46)[:, None] - f * .05, .07 + .11 * r[:, 3], L * .5, spin=np.arctan2(-np.cos(a), np.sin(a)), frame=t * 30 * (1.3 + .5 * r[:, 4]) + 52 * r[:, 5], alpha=min(1., e * 1.4), gain=.21, col=(1.05, .62, .30))
        r = rnd(47, 60, 8)                                       # and rolls away as lit smoke
        age = tt - (T.T_ENTRY + .02 + r[:, 0] * .95)
        ok = (age > 0) & (age < 1.3)
        r, age = r[ok], age[ok]
        a = r[:, 1] * 6.28
        d = (1 - np.exp(-age * 3.4)) / 3.4
        P = T.FACE + np.array([0, -.06, .05]) + np.stack([np.cos(a), .25 - .7 * r[:, 2], np.sin(a) * .9 + .15], 1) * ((.10 + (.9 + 2.3 * r[:, 3]) * d)[:, None])
        sp.add(0, P, (.09 + .52 * (1 - np.exp(-age * 3.2))) * (.6 + .7 * r[:, 4]), spin=r[:, 5] * 6.28 + age * (r[:, 6] - .5), frame=np.clip(2 + 22 * age, 0, 30), alpha=.62 * S(0, .06, age) * (1 - S(.35, 1.3, age)), col=ASH * (.7 + .5 * r[:, 6:7]))
        sp.add(3, T.FACE + np.array([[0, -.12, .05]]), .55, alpha=1., gain=.55 * math.exp(-max(0, t - T.T_IN) * 9), col=(1., .42, .12))
    # the roar: a jet of fire out of the throat, curtains of flame laid along the breath, torn balls where it breaks up
    if T.T_ROAR + .06 < t < T.T_ROAR + 1.75:
        lv = float(S(T.T_ROAR + .06, T.T_ROAR + .22, t) * (1 - S(T.T_ROAR + .95, T.T_ROAR + 1.35, t)))
        P, Tn, D, B, _ = T.head_frame(t)
        m = T.head_point(t, .50, 0, -.12)
        pos, look, *_ = T.camera(t)
        f = T.unit(look - pos)
        rt = T.unit(np.cross(f, [0, 0, 1]))
        upv = np.cross(rt, f)
        r = rnd(46, 22, 5)
        if lv > .02:
            for i in range(22):
                d = T.unit(Tn - .20 * D + (r[i, 0] - .5) * .50 * B + (r[i, 1] - .5) * .44 * D + .05 * math.sin(t * 23 + i * 2.4) * D)
                far_ = i % 2                                      # thin tongues at the lips, wide ones further out: a cone
                L = lv * (.8 + .7 * r[i, 2] + .7 * far_) * (.9 + .14 * math.sin(t * 31 + i * 1.7))
                c = m + d * (L * .48 + (.12 + .75 * r[i, 4]) * far_)
                dx, dy = float(d @ rt), -float(d @ upv)
                sp.add(2, c, (.07 + .06 * r[i, 3] + .17 * far_) * (.4 + .6 * lv), L * .5, spin=math.atan2(-dx, -dy), frame=tt * 30 * (1.5 + .5 * r[i, 3]) + 50 * r[i, 4], alpha=min(1., lv * 1.4), gain=.040 if far_ else .085, col=(1.1, .60, .28))
            sp.add(3, m + T.unit(Tn - .2 * D) * np.array([[.02], [.5], [1.1]]), np.array([.17, .42, .8]), alpha=1., gain=np.array([.55, .12, .06]) * lv, col=(1., .36, .08))
    # charge: a spark swells in the pattern
    if T.T_CHARGE - .1 < t < T.T_BOOM + .06:
        u = float(T.lin(T.T_CHARGE - .1, T.T_BOOM, t))
        c = T.FACE + np.array([0, -.10, .03])
        fl = 1 + .25 * math.sin(t * 90)
        sp.add(3, c[None], .25 + 1.5 * u ** 2, alpha=1., gain=1.4 * u ** 2 * fl, col=(1., .45, .14))
        sp.add(3, c[None], .06 + .22 * u ** 3, alpha=1., gain=9. * u ** 3 * fl, col=(1., .82, .55))
        sp.add(3, c[None], 1.0 + 4.0 * u ** 2, .03 + .03 * u, alpha=1., gain=1.8 * u ** 3 * fl, col=(1., .50, .20))
    # the explosion: three waves, the last ones right before the lens
    if t > T.T_BOOM:
        pos, look, lens, *_ = T.camera(min(t, 26.98))
        f = T.unit(look - pos)
        side = T.unit(np.cross(f, [0, 0, 1]))
        up = np.cross(side, f)
        age0 = tt - T.tau(T.T_BOOM)
        wipe = float(T.lin(T.T_ROOM, T.T_ROOM + .98, t))
        n = 74
        r = rnd(43, n, 8)
        age = age0 - r[:, 0] * .20
        ok = age > 0
        q, ag = r[ok], age[ok]
        z = 1 - 2 * q[:, 1]
        a = q[:, 2] * 6.28
        d3 = np.stack([np.sqrt(1 - z * z) * np.cos(a), np.sqrt(1 - z * z) * np.sin(a), z], 1)
        d3 += -f * .55
        D = (1 - np.exp(-ag * 3.6)) * (.6 + 3.6 * q[:, 3])
        P = np.array([0, -.1, 1.55]) + d3 * D[:, None] + np.array([0, 0, .5]) * ag[:, None]
        P[:, 2] = np.maximum(P[:, 2], .3)
        fr = 1 + ag * 30 * (.50 + .25 * q[:, 4])
        sp.add(4, P, (.45 + 1.75 * (1 - np.exp(-ag * 4.2))) * (.65 + .6 * q[:, 5]), spin=q[:, 6] * 6.28 + ag * .6, frame=np.minimum(fr, 19), alpha=1. - float(S(.52, .86, t - T.T_BOOM)), gain=(.5 + .5 * q[:, 7]) * (max(.38, .78 - 3. * (t - T.T_BOOM)) + 2.2 * min(max(0., t - T.T_BOOM - .20), .3)), col=(1.12, .60, .26), erode=np.maximum(float(T.lin(T.T_ROOM - .25, T.T_ROOM + .22, t)) * 1.1 - .2 * q[:, 7], S(.75, 1.7, ag) * .7))
        # from here on the fire hangs on the lens, so the change of camera behind it is not seen
        pos, look, lens, *_ = T.camera(t)
        f = T.unit(look - pos)
        side = T.unit(np.cross(f, [0, 0, 1]))
        up = np.cross(side, f)
        n = 62
        r = rnd(44, n, 8)
        t0 = .10 + .85 * r[:, 0]
        ag = age0 - t0
        ok = (ag > 0)
        r, ag = r[ok], ag[ok]
        dist = 1.7 + 2.3 * r[:, 1]
        wid = dist * 36 / lens
        P = pos + f * dist[:, None] + side * ((r[:, 2] - .5) * wid * 1.05)[:, None] + up * (((r[:, 3] - .5) * .62) * wid + .25 * ag)[:, None]
        rr = np.hypot(r[:, 2] - .5, (r[:, 3] - .5) * .6)
        er = np.clip(float(T.lin(T.T_ROOM + .02, T.T_ROOM + .46, t)) * 1.0 - .25 * r[:, 7], 0, 1.3)      # gone behind the curtains
        sp.add(4, P, wid * (.12 + .20 * (1 - np.exp(-ag * 3.4))) * (.8 + .5 * r[:, 4]), spin=r[:, 5] * 6.28 + ag * .5, frame=np.minimum(4 + 7 * r[:, 6] + ag * 30 * .42, 21), alpha=S(0, .10, ag), gain=.36 + .5 * r[:, 7], col=(1.10, .64, .30), erode=er)
        # curtains of flame right before the lens: they fill the picture, then burn away from the middle to the edges
        n = 64
        r = rnd(48, n, 7)
        tb = t - T.T_BOOM
        on = S(.20 + .22 * r[:, 0], .36 + .30 * r[:, 0], tb)
        open_ = float(T.lin(T.T_ROOM + .20, T.T_ROOM + 1.0, t))
        x, y = (r[:, 1] - .5) * 1.25, (r[:, 2] - .5) * .85
        rr = np.hypot(x, y * 1.2)
        gone = S(0, .26, open_ * 1.10 - .78 * rr - .10 * r[:, 3])
        dist = 1.0 + .5 * r[:, 4]
        wid = dist * 36 / lens
        P = pos + f * dist[:, None] + side * (x * wid)[:, None] + up * (y * wid + .05 * ag_(age0) - .10 * wid * gone)[:, None]
        sp.add(2, P, wid * (.17 + .10 * r[:, 5]), wid * (.24 + .16 * r[:, 6]) * (1 - .35 * gone), spin=(r[:, 3] - .5) * .5, frame=t * 30 * (1.1 + .4 * r[:, 4]) + 52 * r[:, 5], alpha=on * (1 - gone), gain=.115 + .125 * r[:, 6], col=(1., .70, .40))
        g = math.exp(-age0 * 3.0)
        sp.add(3, np.array([[0, -.3, 1.6]]), 5.5, alpha=1., gain=1.3 * g, col=(1., .45, .14))


def ag_(a):
    return min(a, 1.6)


# ---- embers and sparks: position, velocity, radius, colour ------------------------------------------------------------------------------------------
def heat(u):
    """white-gold when young, then orange, then a dull red"""
    u = np.clip(u, 0, 1)[:, None]
    a, b, c = np.array([1., .70, .30]), np.array([1., .27, .030]), np.array([.55, .035, .004])
    return np.where(u < .45, a + (b - a) * (u / .45), b + (c - b) * ((u - .45) / .55))


def sparks(t):
    """rows x y z vx vy vz radius r g b"""
    out = []
    tt = T.tau(t)
    nm = T.shot_at(t)[1][:3]

    def put(P, V, rad, col):
        out.append(np.column_stack([P, V, np.broadcast_to(rad, (len(P),)), col]))

    def rise(seed, n, life, r0, r1, vz, om, amp, bright, size, lv):
        r = rnd(seed, n, 9)
        L = life * (.6 + .8 * r[:, 0])
        age = (tt + r[:, 1] * L * 3) % L
        k = np.floor((tt + r[:, 1] * L * 3) / L)
        q = (r[:, 2] + k * .618) % 1
        on = r[:, 3] < lv

        def at(ag):
            u = ag / L
            rad = r0 + (r1 - r0) * r[:, 4] + .35 * ag * (r[:, 5] - .4)
            a = q * 6.28 + om * ag / np.maximum(rad, .5) ** .6
            z = .05 + vz * (.5 + r[:, 6]) * ag
            P = pol(rad, a, z)
            for j, (w, p) in enumerate(((2.3, 0.), (3.1, 2.), (1.7, 4.))):
                P[:, j] += amp * (np.sin(ag * w * 2 + r[:, 7] * 40 + p) + .5 * np.sin(ag * w * 5.3 + r[:, 8] * 60 + p)) * np.minimum(ag, 1)
            return P
        P, P2 = at(age), at(age + .01)
        u = age / L
        tw = .55 + .45 * np.sin(tt * 40 * (.5 + r[:, 5]) + r[:, 8] * 60)
        c = heat(u) * (bright * S(0, .05, u) * (1 - S(.6, 1, u)) * tw * (.35 + 1.3 * r[:, 6] ** 3))[:, None]
        put(P[on], ((P2 - P) / .01)[on], (size * (.5 + 1.1 * r[:, 7] ** 2))[on], c[on])

    lv = T.level('ring', t)
    if lv > 0 and t < T.T_ROOM:
        m = 1. - .75 * (nm in ('S07', 'S10')) - .55 * (nm == 'S03')
        rise(51, 420, 2.6, 1.15, 1.5, 1.05, .9, .10, 6., .0045, min(1, lv) * m)
        if t > T.T_BREAK:
            rise(52, 170, 1.9, .0, .5, 2.1, .8, .12, 7., .0045, m)
    lv = T.level('vortex', t)
    if lv > 0 and t < T.T_ROOM:
        rise(53, 520, 3.6, .9, 2.6, 1.5, 3.0, .10, 5., .0042, min(1, lv) * (1. - .8 * (nm in ('S07', 'S10')) - .5 * (nm == 'S03')))

    def shot(seed, n, t0, spread, life, make, g=-5.5, drag=1.1, bright=13., size=.0052, floor=True):
        if t < t0:
            return
        r = rnd(seed, n, 9)
        age = tt - T.tau(t0) - r[:, 0] * spread
        L = life * (.35 + .9 * r[:, 1])
        ok = (age > 0) & (age < L)
        if not ok.any():
            return
        r, age, L = r[ok], age[ok], L[ok]
        P0, V0 = make(r)

        def at(ag):
            d = (1 - np.exp(-ag * drag)) / drag
            P = P0 + V0 * d[:, None]
            P[:, 2] += .5 * g * ag ** 2 * .8
            if floor:
                P[:, 2] = np.abs(P[:, 2]) * np.where(P[:, 2] < 0, .35, 1.)
            return P
        P, P2 = at(age), at(age + .008)
        u = age / L
        put(P, (P2 - P) / .008, size * (.5 + 1.2 * r[:, 8] ** 2), heat(u) * (bright * (1 - S(.55, 1, u)) * (.3 + 1.4 * r[:, 7] ** 3))[:, None])

    def up_burst(vo, vu, r0=.4):
        def f(r):
            a = r[:, 2] * 6.28
            return pol(r0 * np.sqrt(r[:, 3]), a, 0 * a + .05), pol(vo * r[:, 4], a + .3, vu * (.2 + r[:, 5]))
        return f
    shot(61, 1300, T.T_BREAK, .22, 1.7, up_burst(4.2, 7.5))
    shot(62, 420, T.T_HEAD_OUT - .05, .25, 1.4, up_burst(3.0, 5.4))
    shot(66, 130, 16.02, .35, 1.4, up_burst(2.2, 4.0))
    if .3 < t < T.T_BREAK:                                       # each strike throws sparks off the floor
        for i, (ts, a) in enumerate(T.STRIKES):
            if ts <= t < ts + 1.2 and ts < T.T_BREAK:
                shot(70 + i, int(110 * a), ts, .05, .8, up_burst(2.6, 3.4, .25), bright=10., size=.006)
    if T.T_ROAR < t < 13.2:                                      # the roar drives the embers away
        m = T.head_point(T.T_ROAR + .15, .9, 0, -.05)
        P, Tn, D, B, _ = T.head_frame(T.T_ROAR + .15)

        def f(r):
            d = T.unit(Tn + (r[:, 2:3] - .5) * 1.3 * B + (r[:, 3:4] - .5) * 1.2 * D)
            return m + d * (.15 + .5 * r[:, 5:6]), d * (2 + 5 * r[:, 4:5])
        shot(63, 520, T.T_ROAR + .10, .9, .9, f, g=-.3, drag=2.2, bright=5., size=.0030, floor=False)
    if T.T_ENTRY - .1 < t < 21:
        c = T.FACE + np.array([0, -.02, .06])

        def f(r):
            a = r[:, 2] * 6.28
            d = np.stack([np.cos(a) * (.5 + r[:, 3]), -.35 - 1.1 * r[:, 4], np.sin(a) * (.5 + r[:, 3]) + .3], 1)
            return c + d * [.12, 0, .12], d * (1.6 + 4.2 * r[:, 5:6])
        shot(64, 1500, T.T_ENTRY - .02, 1.0, .95, f, g=-3.4, bright=13., size=.0065)
    if nm == 'S10':                                              # molten specks leave the pattern as it forms
        pos, look, lens, *_ = T.camera(t)
        n = 80
        r = rnd(65, n, 8)
        L = .5 + .6 * r[:, 0]
        ag = (tt + r[:, 1] * 9) % L
        P = look + np.stack([(r[:, 2] - .5) * .34, -.005 - .30 * ag * r[:, 3], (r[:, 4] - .5) * .24 + .16 * ag + .02 * np.sin(ag * 9 + r[:, 5] * 9)], 1)
        put(P, np.stack([0 * ag, -.30 * r[:, 3], .16 + 0 * ag], 1), .0004 + .0007 * r[:, 6] ** 2, heat(ag / L) * (7. * (1 - S(.6, 1, ag / L)))[:, None])
    if T.T_CHARGE - .1 < t < T.T_BOOM:                           # everything is drawn in
        n = 700
        r = rnd(67, n, 7)
        t0 = T.T_CHARGE - .1 + r[:, 0] * .45
        L = .22 + .25 * r[:, 1]
        ag = tt - t0
        ok = (ag > 0) & (ag < L)
        r, ag, L = r[ok], ag[ok], L[ok]
        z = 1 - 2 * r[:, 2]
        a = r[:, 3] * 6.28
        d = np.stack([np.sqrt(1 - z * z) * np.cos(a), np.sqrt(1 - z * z) * np.sin(a), z], 1)
        R0 = 1.2 + 2.4 * r[:, 4]
        c = T.FACE + np.array([0, -.05, .03])
        k = lambda x: (R0 * (1 - (x / L) ** 2.2))[:, None]
        put(c + d * k(ag), d * (k(ag + .005) - k(ag)) / .005, .006 + .004 * r[:, 5], heat(1 - ag / L) * (9. * S(0, .2, ag / L))[:, None])

    def out_all(r):
        z = 1 - 2 * r[:, 2]
        a = r[:, 3] * 6.28
        d = np.stack([np.sqrt(1 - z * z) * np.cos(a), np.sqrt(1 - z * z) * np.sin(a) - .5, z], 1)
        return T.FACE + d * .1, d * (3 + 11 * r[:, 4:5])
    shot(68, 1500, T.T_BOOM, .08, 1.3, out_all, g=-3., drag=1.4, bright=18., size=.010, floor=False)
    if t > T.T_ROOM - .2:                                        # embers sink through the white room
        n = 150
        r = rnd(69, n, 8)
        ag = tt - (T.T_ROOM - .3) - .5 * r[:, 0]
        L = 1.0 + 1.5 * r[:, 1]
        ok = (ag > 0) & (ag < L)
        r, ag, L = r[ok], ag[ok], L[ok]
        a = r[:, 2] * 6.28
        f = lambda x: np.stack([np.cos(a) * (.6 + 2.2 * r[:, 3]) * (1 + .25 * x), np.sin(a) * (.6 + 2.2 * r[:, 3]) - .8 + .06 * np.sin(x * 5 + r[:, 5] * 9), .8 + 2.8 * r[:, 4] - .35 * x + .05 * np.sin(x * 6 + r[:, 6] * 9)], 1)
        put(f(ag), (f(ag + .01) - f(ag)) / .01, .008 + .008 * r[:, 7] ** 2, heat(.3 + .7 * ag / L) * (2.6 * (1 - S(.5, 1, ag / L)) * (1 - float(S(27.5, 28.3, t)) * .8))[:, None])
    return np.concatenate(out) if out else np.zeros((0, 10))


# ---- lightning -------------------------------------------------------------------------------------------------------------------------------------------
def fractal(a, b, amp, rng, lev=7, flat=False):
    P = np.array([a, b], float)
    for i in range(lev):
        m = (P[1:] + P[:-1]) / 2
        L = np.linalg.norm(P[1:] - P[:-1], axis=1, keepdims=True)
        j = np.clip(rng.normal(0, 1, m.shape), -1.7, 1.7) * amp * (.75, .85, 1.05, 1.05, .9, .8, .7)[min(i, 6)] * L
        d = (P[1:] - P[:-1]) / np.maximum(L, 1e-6)
        j -= d * (j * d).sum(1, keepdims=True)                   # sideways only: a path never doubles back into loops
        if flat:
            j[:, 2] = np.abs(j[:, 2]) * .12
        m += j
        Q = np.empty((len(P) + len(m), 3))
        Q[0::2], Q[1::2] = P, m
        P = Q
    return P


def bolts(t):
    """segments ax ay az bx by bz width brightness"""
    segs = []

    def add(P, w, br, taper=True):
        n = len(P) - 1
        k = np.linspace(1, .25, n) if taper else np.ones(n)
        u = np.arange(n) / 9.
        v = .72 + .28 * np.sin(u * 2.1 + w * 900 + P[0, 0] * 40) * np.sin(u * .83 + P[0, 1] * 30)      # the channel is not equally hot everywhere
        segs.append(np.column_stack([P[:-1], P[1:], w * k * v, br * k * (.55 + .45 * v)]))

    for i, (t0, a) in enumerate(T.STRIKES):
        k = (t - t0) * T.FPS + 1e-4
        if not 0 <= k < len(T.DECAY):
            continue
        lv = a * T.DECAY[int(k)]
        main = np.random.default_rng(900 + i)                    # the end points stay, the path writhes
        jit = np.random.default_rng(5000 + i * 31 + int(k) // 2)
        if t0 < 5:
            n = 2 + int(3 * a)
            for j in range(n):
                an, r1, z1 = main.uniform(0, 6.28), main.uniform(.5, 2.8), main.uniform(1.4, 4.6)
                s = pol(np.array(.06 + .25 * main.random()), np.array(an + main.normal(0, .8)), np.array(0.))
                e = pol(np.array(r1), np.array(an), np.array(z1))
                P = fractal(s, e, .16, jit)
                add(P, .011 * (.6 + .6 * a), lv * 1.2)
                for b in range(main.integers(3, 7)):
                    q = main.integers(8, len(P) - 10)
                    d = (P[q + 6] - P[q]) + main.normal(0, .16, 3)
                    d = d / np.linalg.norm(d) * main.uniform(.35, 1.1)
                    B = fractal(P[q], P[q] + d, .17, jit, 5)
                    add(B, .0055, lv * .6)
            for j in range(3 + int(5 * a)):                      # along the floor, out of the centre
                an = main.uniform(0, 6.28)
                L = main.uniform(1.2, 2.2 + 2.6 * a)
                P = fractal((.1 * math.cos(an), .1 * math.sin(an), .012), (L * math.cos(an + main.normal(0, .25)), L * math.sin(an), .012), .14, jit, 6, True)
                add(P, .009 * (.6 + .5 * a), lv * .9)
                for b in range(3):
                    q = main.integers(6, len(P) - 8)
                    d = (P[q + 5] - P[q]) * [1, 1, 0] + np.append(main.normal(0, .12, 2), 0)
                    d = d / max(np.linalg.norm(d), 1e-6) * main.uniform(.3, .9)
                    add(fractal(P[q], P[q] + d, .17, jit, 5, True), .005, lv * .5)
        else:
            for j in range(2 + int(2 * a)):                      # in the whirlwind, behind and beside the dragon
                an = main.uniform(.15 * math.pi, .85 * math.pi) if j else main.uniform(0, 6.28)
                r1 = main.uniform(1.9, 3.4)
                s, e = pol(np.array(r1), np.array(an), np.array(main.uniform(5.2, 7.5))), pol(np.array(r1 * .8), np.array(an + main.normal(0, .5)), np.array(.02))
                P = fractal(s, e, .14, jit, 7)
                add(P, .014, lv * 1.1, False)
                for b in range(5):
                    q = main.integers(8, len(P) - 14)
                    d = (P[q + 8] - P[q]) + main.normal(0, .3, 3)
                    d = d / np.linalg.norm(d) * main.uniform(.5, 1.5)
                    add(fractal(P[q], P[q] + d, .17, jit, 5), .0065, lv * .55)
    if T.T_ENTRY - .1 < t < 21.0 or T.T_CHARGE < t < T.T_BOOM:   # small arcs on the paddle's edge
        jit = np.random.default_rng(7000 + int(t * T.FPS) // 2)
        lv = .8 if t < 24 else float(T.lin(T.T_CHARGE, T.T_BOOM, t))
        for j in range(5):
            a = jit.uniform(0, 6.28)
            s = T.FACE + np.array([.27 * math.cos(a), -.02, .06 + .36 * math.sin(a)])
            e = s + np.array([math.cos(a + jit.normal(0, .6)), -.4 * jit.random(), math.sin(a + jit.normal(0, .6))]) * jit.uniform(.15, .55)
            add(fractal(s, e, .20, jit, 5), .0045, lv * .55)
    return np.concatenate(segs) if segs else np.zeros((0, 8))
