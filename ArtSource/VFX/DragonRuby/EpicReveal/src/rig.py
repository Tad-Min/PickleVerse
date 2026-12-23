"""The dragon in Blender: static rig-space meshes posed by geometry nodes from the tables of sim_hair.py (motion blur comes for free)."""
import os
import bpy
import numpy as np
import bl
import timeline as T


class GN(bl.N):
    """geometry node shorthand"""

    def __init__(self, name):
        self.tree = bpy.data.node_groups.new(name, 'GeometryNodeTree')
        self.tree.interface.new_socket('Geometry', in_out='INPUT', socket_type='NodeSocketGeometry')
        self.tree.interface.new_socket('Geometry', in_out='OUTPUT', socket_type='NodeSocketGeometry')
        super().__init__(self.tree)
        self.inp, self.out = self.new('NodeGroupInput'), self.new('NodeGroupOutput')

    def named(self, name, typ='FLOAT'):
        nd = self.new('GeometryNodeInputNamedAttribute', data_type=typ)
        nd.inputs[0].default_value = name
        return nd.outputs[0]

    def table(self, obj):
        nd = self.new('GeometryNodeObjectInfo', transform_space='ORIGINAL')
        nd.inputs[0].default_value = obj
        return nd.outputs['Geometry']

    def sample(self, geo, field, index, typ='FLOAT_VECTOR'):
        nd = self.new('GeometryNodeSampleIndex', data_type=typ, domain='POINT')
        nd.clamp = True
        self.put(nd.inputs[0], geo)
        self.put(nd.inputs[1], field)
        self.put(nd.inputs[2], index)
        return nd.outputs[0]

    def vscale(self, v, s):
        nd = self.new('ShaderNodeVectorMath', operation='SCALE')
        self.put(nd.inputs[0], v)
        self.put(nd.inputs['Scale'], s)
        return nd.outputs[0]

    def vadd(self, *v):
        r = v[0]
        for x in v[1:]:
            r = self.vmath('ADD', r, x)
        return r

    def vlerp(self, a, b, u):
        nd = self.new('ShaderNodeMix', data_type='VECTOR')
        self.put(nd.inputs[0], u)
        self.put(nd.inputs[4], a)
        self.put(nd.inputs[5], b)
        return nd.outputs[1]


def table_object(name, P, attrs):
    me = bpy.data.meshes.new(name)
    me.vertices.add(len(P))
    me.vertices.foreach_set('co', np.asarray(P, np.float32).ravel())
    for k, a in attrs.items():
        a = np.asarray(a, np.float32)
        me.attributes.new(k, 'FLOAT_VECTOR' if a.ndim == 2 else 'FLOAT', 'POINT').data.foreach_set('vector' if a.ndim == 2 else 'value', a.ravel())
    o = bl.link(bpy.data.objects.new(name, me))
    o.hide_render = True
    return o


JAW = np.radians(33.)


class Dragon:
    def __init__(self, dragon_npz, seg_npz, fine_eye=False, hair=1.0, simplify=False):
        D = np.load(dragon_npz, allow_pickle=True)
        S = np.load(seg_npz)
        self.f0 = int(S['f0'])
        sp = S['spine']                                           # frames, samples, (P, T, D), 3
        self.nf, self.ns = sp.shape[:2]
        q = sp.reshape(-1, 3, 3)
        ch = S['ch']
        rep = lambda a: np.repeat(a, self.ns)
        self.spine = table_object('SpineTable', q[:, 0], dict(tT=q[:, 1], tD=q[:, 2], jaw=rep(ch[:, 0]), arc=rep(ch[:, 1] - 0) - np.tile(np.linspace(0, T.BODY, self.ns), self.nf), entry=rep(ch[:, 2])))
        g = S['guides']
        self.ng, self.kp = g.shape[1:3]
        self.guides = table_object('GuideTable', g.reshape(-1, 3), {})
        self.mats = {k: f() for k, f in bl.MATS.items()}
        self.objects = {}
        group = self.skin_group()
        for n in D['parts']:
            n = str(n)
            p = {k.split('.')[1]: D[k] for k in D.files if k.startswith(n + '.')}
            F = p['F']
            at = {k: p[k] for k in ('s', 'R', 'M', 'J', 'K', 'X', 'E')}
            at['C'], at['off'], at['rest'] = p['C'], p['off'], p['rest']
            for k in ('lid1', 'lid2', 'leg', 'PC', 'PS'):
                if k in p:
                    at[k] = p[k]
            o = bl.mesh('Dragon ' + n, p['off'], F, at, self.mats[str(p['mat'])])
            md = o.modifiers.new('Pose', 'NODES')
            md.node_group = group
            self.objects[n] = o
        self.whiskers(D)
        self.hair(D, hair)

    # -- pose ------------------------------------------------------------------------------------------------------------------------------
    def frame(self, g, s):
        """P, T, D, B of the spine at arc s, interpolated along the body and over time (sub-frames for the motion blur)"""
        geo = g.table(self.spine)
        f = g.sub(g.new('GeometryNodeInputSceneTime').outputs['Frame'], float(self.f0))
        f = g.math('MINIMUM', g.math('MAXIMUM', f, 0.), self.nf - 1.001)
        fi = g.math('FLOOR', f)
        fu = g.sub(f, fi)
        x = g.math('MINIMUM', g.mul(s, (self.ns - 1) / T.BODY), self.ns - 1.001)
        x0 = g.math('MAXIMUM', x, 0.)
        xi = g.math('FLOOR', x0)
        xu = g.sub(x0, xi)
        base = g.add(g.mul(fi, float(self.ns)), xi)
        res = []
        pos = g.new('GeometryNodeInputPosition').outputs[0]
        for fld in (pos, g.named('tT', 'FLOAT_VECTOR'), g.named('tD', 'FLOAT_VECTOR')):
            a = g.vlerp(g.sample(geo, fld, base), g.sample(geo, fld, g.add(base, 1.)), xu)
            b2 = g.add(base, float(self.ns))
            b = g.vlerp(g.sample(geo, fld, b2), g.sample(geo, fld, g.add(b2, 1.)), xu)
            res.append(g.vlerp(a, b, fu))
        P, Tn, Dn = res
        Tn, Dn = g.vmath('NORMALIZE', Tn), g.vmath('NORMALIZE', Dn)
        # before the neck joint the spine runs straight on
        P = g.vadd(P, g.vscale(Tn, g.mul(g.math('MINIMUM', s, 0.), -1.)))
        scal = []
        for nm in ('jaw', 'arc', 'entry'):
            fld = g.named(nm)
            v0, v1 = g.sample(geo, fld, base, 'FLOAT'), g.sample(geo, fld, g.add(base, float(self.ns)), 'FLOAT')
            scal.append(g.mixf(fu, v0, v1))
        return P, Tn, Dn, g.vmath('CROSS_PRODUCT', Dn, Tn), scal

    def squeeze(self, g, arc_front, entry):
        """the body narrows as it is drawn into the paddle; arc_front = arc of the point on the path"""
        d = g.sub(entry, arc_front)
        return g.smooth(d, 0., 1.5, .42, 1.)

    def cut(self, g, pos, togo):
        return g.vlerp(pos, tuple(float(v) for v in T.FACE + np.array([0, .03, 0])), g.math('LESS_THAN', togo, 0.))

    def skin_group(self):
        g = GN('DragonPose')
        s, off = g.named('s'), g.named('off', 'FLOAT_VECTOR')
        P, Tn, Dn, B, (jaw, arc, entry) = self.frame(g, s)
        # blink (scene property of this group: a value node keyed per frame)
        bk = g.new('ShaderNodeValue')
        bk.name = 'Blink'
        off = g.vadd(off, g.vscale(g.named('lid1', 'FLOAT_VECTOR'), bk.outputs[0]), g.vscale(g.named('lid2', 'FLOAT_VECTOR'), g.mul(bk.outputs[0], bk.outputs[0])))
        # jaw: about its hinge, round the lateral axis
        rot = g.new('ShaderNodeVectorRotate', rotation_type='Y_AXIS')
        g.put(rot.inputs['Vector'], off)
        rot.inputs['Center'].default_value = (.15 * T.HS, 0, -.05 * T.HS)
        g.put(rot.inputs['Angle'], g.mul(g.mul(jaw, float(JAW)), g.named('J')))
        off = rot.outputs[0]
        # legs paddle slowly in the air
        t = g.new('GeometryNodeInputSceneTime').outputs['Seconds']
        lg = g.named('leg')
        on = g.math('MINIMUM', lg, 1.)
        r2 = g.new('ShaderNodeVectorRotate', rotation_type='Y_AXIS')
        g.put(r2.inputs['Vector'], off)
        r2.inputs['Center'].default_value = (0, 0, 0)
        g.put(r2.inputs['Angle'], g.mul(on, g.add(.38, g.mul(.24, g.math('SINE', g.add(g.mul(t, 2.6), g.mul(lg, 1.9)))))))
        off = r2.outputs[0]
        # fins flutter with K
        k = g.named('K')
        ph = g.add(g.mul(s, 5.), g.mul(t, -11.))
        ox, oy, oz = g.sep(off)
        oy = g.add(oy, g.mul(g.mul(k, .020), g.math('SINE', ph)))
        ox = g.add(ox, g.mul(g.mul(k, .008), g.math('SINE', g.add(g.mul(ph, 1.7), g.mul(oy, 14.)))))
        arcp = g.add(arc, ox)
        q = self.squeeze(g, arcp, entry)
        ox, oy, oz = g.mul(ox, g.mixf(.5, 1., q)), g.mul(oy, q), g.mul(oz, q)
        pos = g.vadd(P, g.vscale(Tn, ox), g.vscale(B, oy), g.vscale(Dn, oz))
        pos = self.cut(g, pos, g.sub(entry, arcp))
        sp = g.new('GeometryNodeSetPosition')
        g.l.new(g.inp.outputs[0], sp.inputs[0])
        g.put(sp.inputs['Position'], pos)
        # how far the point still is from the paddle's face: the material cuts and burns there
        st = g.new('GeometryNodeStoreNamedAttribute', data_type='FLOAT', domain='POINT')
        st.inputs['Name'].default_value = 'togo'
        g.l.new(sp.outputs[0], st.inputs[0])
        g.put(st.inputs['Value'], g.sub(entry, arcp))
        g.l.new(st.outputs[0], g.out.inputs[0])
        self.blink = bk
        return g.tree

    def guide_pos(self, g, gi, u):
        geo = g.table(self.guides)
        f = g.sub(g.new('GeometryNodeInputSceneTime').outputs['Frame'], float(self.f0))
        f = g.math('MINIMUM', g.math('MAXIMUM', f, 0.), self.nf - 1.001)
        fi = g.math('FLOOR', f)
        fu = g.sub(f, fi)
        x = g.math('MINIMUM', g.mul(u, float(self.kp - 1)), self.kp - 1.001)
        xi = g.math('FLOOR', x)
        xu = g.sub(x, xi)
        per = float(self.ng * self.kp)
        base = g.add(g.add(g.mul(fi, per), g.mul(gi, float(self.kp))), xi)
        pos = g.new('GeometryNodeInputPosition').outputs[0]
        a = g.vlerp(g.sample(geo, pos, base), g.sample(geo, pos, g.add(base, 1.)), xu)
        b2 = g.add(base, per)
        b = g.vlerp(g.sample(geo, pos, b2), g.sample(geo, pos, g.add(b2, 1.)), xu)
        return g.vlerp(a, b, fu)

    def hair(self, D, share):
        gi, o0, cl, ln, hue, rad, rnd = (D['hair_' + k] for k in ('g', 'o', 'clump', 'len', 'hue', 'rad', 'rnd'))
        kind, gs, glen = D['G.kind'], D['G.s'], D['G.len']
        if share < 1:
            keep = np.random.default_rng(1).random(len(gi)) < share
            gi, o0, cl, ln, hue, rad, rnd = (a[keep] for a in (gi, o0, cl, ln, hue, rad, rnd))
        n, k = len(gi), 14
        hc = bpy.data.hair_curves.new('DragonHair')
        hc.add_curves([k] * n)
        u = np.tile(np.linspace(0, 1, k), n)
        i = np.repeat(np.arange(n), k)
        r0 = {0: .00075, 1: .0007, 2: .00065, 3: .0007, 4: .00065, 5: .0008, 7: .0006}
        base = np.vectorize(r0.get)(kind[gi].astype(int))
        r = (base * rad)[i] * (1 - u ** 2.2) + .00008
        pt = lambda name, typ, a, f: hc.attributes.new(name, typ, 'POINT').data.foreach_set(f, np.asarray(a, np.float32).ravel())
        hc.attributes['position'].data.foreach_set('vector', np.zeros(n * k * 3, np.float32))
        pt('radius', 'FLOAT', r / max(share, .2) ** .5, 'value')
        pt('gi', 'FLOAT', gi[i], 'value')
        pt('hu', 'FLOAT', u * ln[i], 'value')
        pt('hs', 'FLOAT', gs[gi][i], 'value')
        # the strands spread at the root, gather toward the guide and split again at the tip
        w = (1 - u) ** 1.1 * (1 - cl[i]) + cl[i] + .55 * u ** 3 * rnd[i, 0]
        pt('ho', 'FLOAT_VECTOR', o0[i] * w[:, None], 'vector')
        pt('hr', 'FLOAT_VECTOR', rnd[i], 'vector')
        # red at the root, bright in the middle, orange to gold at the tips; the beard is gold
        kk = kind[gi][i]
        gold = np.where(kk == 2, .72, np.where(kk == 7, .35, np.where(kk == 1, .22, .02))) + .24 * (hue[i] > .86) + .08 * (hue[i] - .5)
        A = lambda *c: np.array(c)
        c = np.outer(1 - T.sstep(0, .30, u), A(.060, .002, .003)) + np.outer(T.sstep(0, .30, u), A(.46, .012, .010))
        tip = np.clip(T.sstep(.58, 1.08, u) * .72 + gold, 0, 1)[:, None]
        hot = np.where(tip < .5, A(.46, .012, .010) + (A(.86, .16, .018) - A(.46, .012, .010)) * tip * 2, A(.86, .16, .018) + (A(.95, .52, .10) - A(.86, .16, .018)) * (tip * 2 - 1))
        c = c * (1 - np.clip(tip * 1.6, 0, 1)) + hot * np.clip(tip * 1.6, 0, 1)
        c *= (.35 + .65 * T.sstep(0, .22, u))[:, None] * (.75 + .5 * hue[i])[:, None]
        q = np.ones((n * k, 4), np.float32)
        q[:, :3] = c
        hc.attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', q.ravel())
        o = bl.link(bpy.data.objects.new('DragonHair', hc))
        g = GN('HairPose')
        P, Tn, Dn, B, (_, arc, entry) = self.frame(g, g.named('hs'))
        gp = self.guide_pos(g, g.named('gi'), g.named('hu'))
        x, y, z = g.sep(g.named('ho', 'FLOAT_VECTOR'))
        rx, ry, rz = g.sep(g.named('hr', 'FLOAT_VECTOR'))
        t = g.new('GeometryNodeInputSceneTime').outputs['Seconds']
        hu = g.named('hu')
        # each strand trembles on its own
        amp = g.mul(g.math('POWER', hu, 1.5), .012)
        wob = lambda a, w: g.mul(amp, g.math('SINE', g.add(g.add(g.mul(t, w), g.mul(a, 6.28)), g.mul(hu, -7.))))
        x, y, z = g.add(x, wob(rx, 9.)), g.add(y, wob(ry, 11.)), g.add(z, wob(rz, 8.))
        pos = g.vadd(gp, g.vscale(Tn, x), g.vscale(B, y), g.vscale(Dn, z))
        yy = g.sep(pos)[1]                                       # hair flies free: it is cut by the plane of the face
        near = g.math('LESS_THAN', g.sub(entry, arc), .9)
        pos = self.cut(g, pos, g.add(g.mul(g.sub(1., near), 9.), g.sub(float(T.FACE[1]), yy)))
        sp = g.new('GeometryNodeSetPosition')
        g.l.new(g.inp.outputs[0], sp.inputs[0])
        g.put(sp.inputs['Position'], pos)
        st = g.new('GeometryNodeStoreNamedAttribute', data_type='FLOAT', domain='POINT')
        st.inputs['Name'].default_value = 'togo'
        g.l.new(sp.outputs[0], st.inputs[0])
        g.put(st.inputs['Value'], g.sub(entry, arc))
        g.l.new(st.outputs[0], g.out.inputs[0])
        o.modifiers.new('Pose', 'NODES').node_group = g.tree
        m, mg, p, out = bl.material('Dragon Mane')
        c = mg.attr('Col', 'Color')
        mg.put(p.inputs['Base Color'], c)
        p.inputs['Roughness'].default_value = .52
        p.inputs['Specular IOR Level'].default_value = .26
        p.inputs['Specular IOR Level'].default_value = .38
        p.inputs['Sheen Weight'].default_value = .0
        tr = mg.new('ShaderNodeBsdfTranslucent')
        mg.put(tr.inputs[0], c)
        mx = mg.new('ShaderNodeMixShader')
        mx.inputs[0].default_value = .30
        mg.l.new(p.outputs[0], mx.inputs[1])
        mg.l.new(tr.outputs[0], mx.inputs[2])
        mg.l.new(mx.outputs[0], out.inputs[0])
        hc.materials.append(m)
        self.objects['hair'] = o
        print('hair', n, 'strands')

    def whiskers(self, D):
        """tapered golden tubes along their guides"""
        idx = np.flatnonzero(D['G.kind'] == 6)
        V, F, at = [], [], {k: [] for k in ('gi', 'hu', 'wa', 'wr', 'C')}
        m, n = 60, 10
        for j, gi in enumerate(idx):
            L = D['G.len'][gi]
            u = np.repeat(np.linspace(0, 1, m), n)
            a = np.tile(np.linspace(0, 2 * np.pi, n, endpoint=False), m)
            r = (.0085 if L > 1 else .0062 if L > .5 else .0036) * (1 - u ** 1.4 * .93) * (1 + .10 * np.sin(u * L * 190))
            i, k = np.meshgrid(np.arange(m - 1), np.arange(n), indexing='ij')
            f = np.stack([i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k], -1).reshape(-1, 4) + j * m * n
            F.append(f)
            V.append(np.zeros((m * n, 3)))
            at['gi'].append(np.full(m * n, gi)), at['hu'].append(u), at['wa'].append(a), at['wr'].append(r)
            e = T.sstep(0, .12, u)[:, None]
            at['C'].append(np.array([.45, .03, .012]) * (1 - e) + np.array([.80, .42, .075]) * e)
        at = {k: np.concatenate(v) for k, v in at.items()}
        at['R'], at['M'], at['X'] = np.full(len(at['gi']), .3), np.full(len(at['gi']), .45), np.ones(len(at['gi']))
        at['rest'] = np.stack([at['hu'] * 3, np.cos(at['wa']) * .02, np.sin(at['wa']) * .02 + at['gi']], 1)
        o = bl.mesh('Dragon whiskers', np.concatenate(V), np.concatenate(F), at, self.mats['horn'])
        g = GN('WhiskerPose')
        gi, u, a, r = g.named('gi'), g.named('hu'), g.named('wa'), g.named('wr')
        p0 = self.guide_pos(g, gi, u)
        p1 = self.guide_pos(g, gi, g.math('MINIMUM', g.add(u, .012), 1.))
        p2 = self.guide_pos(g, gi, g.math('MAXIMUM', g.sub(u, .012), 0.))
        tn = g.vmath('NORMALIZE', g.vmath('SUBTRACT', p1, p2))
        e1 = g.vmath('NORMALIZE', g.vmath('CROSS_PRODUCT', tn, (.13, .27, .95)))
        e2 = g.vmath('CROSS_PRODUCT', tn, e1)
        pos = g.vadd(p0, g.vscale(e1, g.mul(r, g.math('COSINE', a))), g.vscale(e2, g.mul(r, g.math('SINE', a))))
        P, Tn, Dn, B, (_, arc, entry) = self.frame(g, 0.)
        near = g.math('LESS_THAN', g.sub(entry, arc), .9)
        pos = self.cut(g, pos, g.add(g.mul(g.sub(1., near), 9.), g.sub(float(T.FACE[1]), g.sep(pos)[1])))
        sp = g.new('GeometryNodeSetPosition')
        g.l.new(g.inp.outputs[0], sp.inputs[0])
        g.put(sp.inputs['Position'], pos)
        st = g.new('GeometryNodeStoreNamedAttribute', data_type='FLOAT', domain='POINT')
        st.inputs['Name'].default_value = 'togo'
        g.l.new(sp.outputs[0], st.inputs[0])
        g.put(st.inputs['Value'], g.sub(entry, arc))
        g.l.new(st.outputs[0], g.out.inputs[0])
        o.modifiers.new('Pose', 'NODES').node_group = g.tree
        self.objects['whiskers'] = o
