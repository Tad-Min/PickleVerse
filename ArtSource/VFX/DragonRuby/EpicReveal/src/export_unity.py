"""The part of the timeline the game needs (last shot, moments of the story): dragonruby_epic.json for SkinRevealBuilder.

    python export_unity.py <file.json>

Stage metres of the real paddle, x right, y up, z away from the camera (Blender y), origin on the floor below the paddle.
"""
import json, math, sys
import numpy as np
import timeline as T

R = lambda a, n=5: [round(float(x), n) for x in np.ravel(a)]
M = lambda p: np.array([p[0], p[2], p[1]]) / T.PS
end = T.FRAMES / T.FPS
tc = np.arange(T.T_ROOM, end + 1e-6, 1 / 30)
cam = [T.camera(min(t, end - 1e-3)) for t in tc]
ty = np.arange(T.T_ROOM, end + .01, .05)
z = T.paddle(end - .01)[0] / T.PS
d = dict(skinId='paddle.dragonruby', length=round(end, 3), roar=T.T_ROAR, entry=T.T_ENTRY, manifest=T.T_IN, floorBreaks=T.T_BREAK, paddleRises=T.T_PADDLE,
         blast=T.T_BOOM, room=T.T_ROOM, fadeFrom=28.2, fadeTo=28.6, handBack=.9, lens=float(cam[-1][2]), paddleCentre=round(z + .206, 4), faceCentre=.285,
         yaw=dict(name='yaw', t=R(ty, 3), v=R([T.paddle(min(t, end))[1] for t in ty])),
         cameraT=R(tc, 4), cameraV=R([np.concatenate([M(c[0]), M(c[1])]) for c in cam]))
json.dump(d, open(sys.argv[1], 'w'), separators=(',', ':'))
print(d['length'], 'camera', len(tc), 'end', d['cameraV'][-6:], 'yaw', d['yaw']['v'][0], d['yaw']['v'][-1], 'centre', d['paddleCentre'], 'lens', d['lens'])
