"""The toad of the K18 reveal: light meshes from the sculpt, skinning weights and the pre-cut stone shell (Blender 5.1, script only).

    blender --background --factory-startup --python build_toad.py -- <toad.npz of sculpt_toad.py> <out.npz>

Output: 'toad_*' the living toad (one mesh, colours and bone weights per vertex, material index per face) and 'shell_*' the statue as
shards of a stone shell over it (outer face, inner face, broken sides), each vertex knowing its shard, the distance to the nearest crack and
its rest position and normal (so the stone texture sticks to the flying shards).
"""
import os, sys
import bpy
import numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree

A = sys.argv[sys.argv.index('--') + 1:]
D = np.load(A[0])
OUT = os.path.abspath(A[1])
TARGET = {'head': 13000, 'teeth': 900, 'eyes': 1600, 'band': 2600, 'tails': 1000, 'hair': 2600, 'arms': 6500, 'legs': 900, 'socks': 900, 'shoes': 3000,
          'soles': 1100, 'shorts': 3400, 'shirt': 6000, 'straps': 1100}
LOD = float(os.environ.get('K18_LOD', '1'))                              # .5 for the game
TARGET = {k: max(300, int(v * LOD)) for k, v in TARGET.items()}
SHARDS, THICK, LIFT = int(os.environ.get('K18_SHARDS', '84')), .045, .012
bpy.ops.wm.read_factory_settings(use_empty=True)
rng = np.random.default_rng(18)


def to_mesh(V, F):
    me = bpy.data.meshes.new('m')
    me.vertices.add(len(V))
    me.vertices.foreach_set('co', V.astype(np.float32).ravel())
    me.loops.add(F.size)
    me.loops.foreach_set('vertex_index', F.astype(np.int32).ravel())
    me.polygons.add(len(F))
    me.polygons.foreach_set('loop_start', np.arange(0, F.size, 3, dtype=np.int32))
    me.update(calc_edges=True)
    o = bpy.data.objects.new('m', me)
    bpy.context.collection.objects.link(o)
    return o


def decimate(V, F, target):
    o = to_mesh(V, F)
    bpy.context.view_layer.objects.active = o
    m = o.modifiers.new('d', 'DECIMATE')
    m.ratio = min(1, target / len(F))
    bpy.ops.object.modifier_apply(modifier='d')
    me = o.data
    me.calc_loop_triangles()
    v = np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get('co', v)
    f = np.empty(len(me.loop_triangles) * 3, np.int32)
    me.loop_triangles.foreach_get('vertices', f)
    bpy.data.objects.remove(o)
    return v.reshape(-1, 3), f.reshape(-1, 3)


def normals(V, F):
    n = np.zeros_like(V)
    fn = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])
    for i in range(3):
        np.add.at(n, F[:, i], fn)
    return n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-9)


TV, TF, TC, TG, TA, TW, TM, TUV = [], [], [], [], [], [], [], []
off = 0
for n in D['names']:
    n = str(n)
    V, F = decimate(D[n + '_V'], D[n + '_F'], TARGET[n])
    hv = D[n + '_V']
    kd = KDTree(len(hv))
    for i, p in enumerate(hv):
        kd.insert(p, i)
    kd.balance()
    ix = np.array([kd.find(p)[1] for p in V])
    TV.append(V); TF.append(F + off); TC.append(D[n + '_C'][ix]); TG.append(D[n + '_G'][ix]); TA.append(D[n + '_AO'][ix]); TW.append(D[n + '_W'][ix])
    TM.append(np.full(len(F), 1 if n == 'eyes' else 0)); TUV.append(np.zeros((len(V), 2)))
    off += len(V)
    print(n, len(F), flush=True)
body_v, body_f = np.vstack(TV), np.vstack(TF)
for k, n in enumerate(('decal_band', 'decal_logo')):
    V, F = D[n + '_V'], D[n + '_F']
    TV.append(V); TF.append(F + off); TC.append(np.ones((len(V), 3))); TG.append(np.full(len(V), .4)); TA.append(np.ones(len(V))); TW.append(D[n + '_W'])
    TM.append(np.full(len(F), 2 + k)); TUV.append(D[n + '_UV'])
    off += len(V)
V, F = np.vstack(TV).astype(np.float32), np.vstack(TF).astype(np.int32)
W = np.vstack(TW)
W = W / np.maximum(W.sum(1, keepdims=True), 1e-6)
out = dict(toad_V=V, toad_F=F, toad_N=normals(V, F), toad_C=np.vstack(TC).astype(np.float32), toad_G=np.concatenate(TG).astype(np.float32),
           toad_AO=np.concatenate(TA).astype(np.float32), toad_W=W.astype(np.float32), toad_M=np.concatenate(TM).astype(np.int32), toad_UV=np.vstack(TUV).astype(np.float32),
           bones=D['bones'])

# ---- the stone shell -------------------------------------------------------------------------------------------------------------
N = normals(body_v, body_f)
SV = body_v + N * LIFT
AO = np.concatenate(TA[:len(D['names'])])
seeds = [int(np.argmin(np.linalg.norm(SV - (0, -.5, .6), axis=1)))]
d = np.linalg.norm(SV - SV[seeds[0]], axis=1)
for _ in range(SHARDS - 1):                                              # spread over the figure, a little randomly
    seeds.append(int(np.argmax(d * rng.uniform(.6, 1.0, len(d)))))
    d = np.minimum(d, np.linalg.norm(SV - SV[seeds[-1]], axis=1))
P = SV[seeds]
wob = .05 * np.stack([np.sin(SV[:, 1] * 23 + SV[:, 2] * 17), np.sin(SV[:, 0] * 19 + SV[:, 2] * 27), np.sin(SV[:, 0] * 25 + SV[:, 1] * 21)], 1)
q = SV + wob
dist = np.stack([np.linalg.norm(q - p, axis=1) for p in P], 1)
srt = np.sort(dist, 1)
crack = (srt[:, 1] - srt[:, 0]).astype(np.float32)
fc = q[body_f].mean(1)
sid_f = np.argmin(np.stack([np.linalg.norm(fc - p, axis=1) for p in P], 1), 1)
xV, xF, xS, xR, xN, xK, xA, xT = [], [], [], [], [], [], [], []
off = 0
for s in range(SHARDS):
    f = body_f[sid_f == s]
    if not len(f):
        continue
    vi, inv = np.unique(f, return_inverse=True)
    f = inv.reshape(-1, 3)
    n = len(vi)
    ov, on = SV[vi], N[vi]
    iv = ov - on * THICK * rng.uniform(.7, 1.3)
    e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]])
    key = np.sort(e, 1)
    _, idx, cnt = np.unique(key, axis=0, return_index=True, return_counts=True)
    b = e[idx[cnt == 1]]
    m = len(b)
    # outer, inner, and a separate ring of vertices for the broken sides (hard edge)
    vs = np.vstack([ov, iv, ov[b[:, 0]], ov[b[:, 1]], iv[b[:, 0]], iv[b[:, 1]]])
    k = 2 * n
    i = np.arange(m)
    sides = np.vstack([np.stack([k + m + i, k + i, k + 2 * m + i], 1), np.stack([k + m + i, k + 2 * m + i, k + 3 * m + i], 1)])
    fs = np.vstack([f, f[:, ::-1] + n, sides])
    xV.append(vs); xF.append(fs + off); xS.append(np.full(len(vs), s)); xR.append(vs)
    xN.append(np.vstack([on, -on, on[b[:, 0]], on[b[:, 1]], on[b[:, 0]], on[b[:, 1]]]))
    ck = crack[vi]
    xK.append(np.concatenate([ck, ck * 0 + 9, np.zeros(4 * m)]))
    ao = AO[vi]
    xA.append(np.concatenate([ao, ao * .4, ao[b[:, 0]], ao[b[:, 1]], ao[b[:, 0]] * .4, ao[b[:, 1]] * .4]))
    xT.append(np.concatenate([np.zeros(n), np.ones(n), np.ones(4 * m)]))             # 1 = freshly broken inside
    off += len(vs)
out.update(shell_V=np.vstack(xV).astype(np.float32), shell_F=np.vstack(xF).astype(np.int32), shell_S=np.concatenate(xS).astype(np.int32), shell_N=np.vstack(xN).astype(np.float32),
           shell_K=np.concatenate(xK).astype(np.float32), shell_AO=np.concatenate(xA).astype(np.float32), shell_T=np.concatenate(xT).astype(np.float32), shards=SHARDS)
np.savez_compressed(OUT, **out)
print('TOAD', len(F), 'tris; SHELL', len(out['shell_F']), 'tris in', SHARDS, 'shards')
