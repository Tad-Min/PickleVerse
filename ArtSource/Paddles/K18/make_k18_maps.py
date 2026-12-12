"""K18 paddle - maps from the reference painting (system Python: numpy, scipy, opencv).

    python make_k18_maps.py <work_dir> [debug]

Everything graphic on the face is redrawn sharp: the circuit lines are vectors traced from the painting, "K18" and the paint strokes
are cut out of it at four times the size, the toad is segmented into parts (head, brows, eyes, arm, book, shoes...) so that every part
can be inflated into a real low relief. The black around them is procedural carbon with faint "ghost" circuits.

    face_color.png    albedo
    face_height.npy   relief in millimetres over the face plane (toad raised up to 2.2, letters .9, circuit grooves -.45)
    face_micro.npy    fine height (carbon weave, brush grain), normal map only, never in the mesh
    face_mask.png     R metallic, G ambient occlusion, B glow, A smoothness
    face_reveal.png   R element id / 8 (1 circuits, 2 toad, 3 K18, 4 rim), G order inside the element 0..1 (the reveal sweeps over it)
    grip_*.png/.npy   the cord wrap (unrolled), the FPT badge, the swatches - same four maps
                      grip ids: 5 wrap (order = height along the grip), 6 F, 7 P, 8 T
    outline.json      outline per reference row and the layout read by build_k18.py
"""
import json, math, os, sys
import cv2
import numpy as np
from scipy import ndimage as ndi

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.abspath(sys.argv[1])
DEBUG = 'debug' in sys.argv
os.makedirs(OUT, exist_ok=True)
SIZE, SS = 2048, 2                              # final sheet, supersampling while drawing
TOP, BOT = 12, 1524                             # crown and bottom of the paddle in the painting (px)
MMP = .4118 / (BOT - TOP) * 1e3                 # millimetres per reference pixel
HEAD_TOP, HEAD_BOT, HALF = 8, 1016, 388
SCALE = SIZE / (HEAD_BOT - HEAD_TOP)            # sheet pixels per reference pixel
W = int(round(2 * HALF * SCALE))
COLLAR, WRAP, POMMEL = (1004, 1064), (1064, 1432), (1432, BOT)
ORANGE, GREEN, BLUE = (np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]) for h in ('FF7518', '43D62C', '168BFF'))
rng = np.random.default_rng(18)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def gblur(a, s):
    return cv2.GaussianBlur(a.astype(np.float32), (0, 0), s, borderType=cv2.BORDER_REFLECT) if s > 0 else a.astype(np.float32)


def save(name, a):
    a = np.clip(np.asarray(a, np.float32), 0, 1)
    a = (a * 255 + .5).astype(np.uint8)
    if a.ndim == 3:
        a = a[..., [2, 1, 0] + ([3] if a.shape[2] == 4 else [])]
    cv2.imwrite(os.path.join(OUT, name), a)


src = cv2.imread(os.path.join(HERE, 'reference.png'))[..., ::-1].astype(np.float32) / 255
H_REF, W_REF = src.shape[:2]

# ---- outline -----------------------------------------------------------------------------------------------------------------
# the paddle has a black outline all round, against a coloured halo; measured by hand on the painting: (row, left, right)
PTS = [(12, 350, 655), (14, 300, 700), (18, 272, 735), (26, 248, 766), (40, 218, 797), (60, 191, 827), (85, 168, 851), (115, 149, 871),
       (150, 135, 885), (190, 127, 893), (240, 124, 895), (400, 123, 895), (600, 123, 895), (700, 124, 894), (745, 128, 890), (785, 137, 881),
       (820, 152, 866), (850, 172, 846), (880, 200, 818), (905, 232, 786), (930, 278, 740), (950, 317, 701), (970, 353, 665), (985, 377, 640),
       (1000, 398, 620), (1004, 403, 615), (1012, 411, 607)]
pts = np.array(PTS, float)
rows = np.arange(TOP - 2, BOT + 1).astype(float)
from scipy.interpolate import PchipInterpolator
hwp = PchipInterpolator(pts[:, 0], (pts[:, 2] - pts[:, 1]) / 2)
half = hwp(np.clip(rows, TOP, 1012))
CX = 510.0
# grip outline: collar lips, the wrap with its slight waist, the pommel
GRIP = np.array([(1012, 100), (1064, 92), (1066, 84), (1110, 80), (1180, 78), (1300, 79), (1390, 82), (1432, 88), (1470, 94), (1500, 90), (1516, 78), (BOT, 66)], float)
grip_hw = PchipInterpolator(GRIP[:, 0], GRIP[:, 1])
half = np.where(rows > 1012, grip_hw(np.clip(rows, 1012, BOT)), half)


def hw(y):
    return np.interp(y, rows, half)


# ---- canvas (supersampled head sheet, reference pixel coordinates centred on the paddle axis) --------------------------------
SN, SW = SIZE * SS, W * SS
k = SCALE * SS
gy = ((np.arange(SN) + .5) / k + HEAD_TOP).astype(np.float32)
gx = ((np.arange(SW) + .5) / k - HALF + CX).astype(np.float32)           # reference x
GX, GY = np.meshgrid(gx, gy)


def to_px(p):
    """reference px -> canvas px"""
    p = np.asarray(p, float)
    return np.stack([(p[..., 0] - CX + HALF) * k - .5, (p[..., 1] - HEAD_TOP) * k - .5], -1)


def warp(img, interp=cv2.INTER_CUBIC, scale=1.0):
    """an image in reference pixels (times scale) resampled on the canvas"""
    return cv2.remap(img, (GX + .0) * scale - .5 * (1 - 0) + .5 - .5, GY * scale - .5, interp, borderMode=cv2.BORDER_REPLICATE)


def poly_mask(poly):
    m = np.zeros((SN, SW), np.uint8)
    cv2.fillPoly(m, [np.round(to_px(poly) * 16).astype(np.int32)], 255, cv2.LINE_AA, 4)
    return m.astype(np.float32) / 255


def fbm(shape, cell, octaves=4, seed=0):
    r = np.random.default_rng(seed)
    out, amp, tot = np.zeros(shape, np.float32), 1., 0.
    for o in range(octaves):
        c = max(cell / 2 ** o, 1.5)
        n = r.random((int(shape[0] / c) + 3, int(shape[1] / c) + 3)).astype(np.float32)
        out += amp * cv2.resize(n, (shape[1], shape[0]), interpolation=cv2.INTER_CUBIC)
        tot += amp
        amp *= .5
    return out / tot


# ---- face / rim geometry --------------------------------------------------------------------------------------------------------
inside = (np.abs(GX - CX) < np.interp(GY, rows, half)) & (GY >= TOP)
pad = np.pad(inside.astype(np.uint8), 4)
pad[-4:] = pad[-5]                                                       # the neck runs on into the grip: no rim across it
dist = cv2.distanceTransform(pad, cv2.DIST_L2, 5)[4:-4, 4:-4] / k         # ref px to the outline
GUARD, TUBE, FACE = 5.0, 17.0, 23.0                                    # black guard, neon tube, inner bevel (px from the edge)

# ---- painting enlarged: coherence-enhancing shock filter keeps the ink lines crisp -------------------------------------------------
UP = 4


def shock(img, sigma=3.0, str_sigma=7.0, blend=.5, iters=4):
    """Weickert's coherence-enhancing shock filter (img float RGB)"""
    img = (np.clip(img, 0, 1) * 255).astype(np.uint8)
    for _ in range(iters):
        g = cv2.cvtColor(img, cv2.COLOR_RGB2GRAY)
        e = cv2.cornerEigenValsAndVecs(g, int(str_sigma) | 1, 3).reshape(g.shape + (3, 2))
        x, y = e[:, :, 1, 0], e[:, :, 1, 1]
        gf = cv2.GaussianBlur(g, (0, 0), 1.2).astype(np.float32)
        gxx, gxy, gyy = cv2.Sobel(gf, cv2.CV_32F, 2, 0, ksize=int(sigma * 2) | 1), cv2.Sobel(gf, cv2.CV_32F, 1, 1, ksize=int(sigma * 2) | 1), cv2.Sobel(gf, cv2.CV_32F, 0, 2, ksize=int(sigma * 2) | 1)
        gvv = x * x * gxx + 2 * x * y * gxy + y * y * gyy
        ero, dil = cv2.erode(img, None), cv2.dilate(img, None)
        s = np.where((gvv < 0)[..., None], dil, ero)
        img = np.uint8(img * (1 - blend) + s * blend)
    return img.astype(np.float32) / 255


X0, Y0, X1, Y1 = 150, 200, 900, 965                                     # the painted part of the face
crop = src[Y0:Y1, X0:X1]
big = np.clip(cv2.resize(crop, None, fx=UP, fy=UP, interpolation=cv2.INTER_LANCZOS4), 0, 1)
big = cv2.bilateralFilter(big.astype(np.float32), 9, .07, 5)               # the painting's compression grain
big = shock(big)
big = cv2.bilateralFilter(big, 7, .05, 4)
big = np.clip(big * 1.35 - gblur(big, 3.0) * .35, 0, 1)
bx, by = (GX - X0) * UP - .5, (GY - Y0) * UP - .5


def from_big(a, interp=cv2.INTER_CUBIC):
    return cv2.remap(a.astype(np.float32), bx, by, interp, borderMode=cv2.BORDER_CONSTANT, borderValue=0)


paint = np.clip(from_big(big), 0, 1)

# ---- the FPT mark, drawn once: blue F, the taller orange P, green T; slanted tiles with round corners -------------------------------------
B_W, B_H = 832, 480
S4 = 4


def big_poly(poly, rad=0):
    m = np.zeros((B_H * S4, B_W * S4), np.uint8)
    cv2.fillPoly(m, [np.round(np.array(poly) * S4).astype(np.int32)], 255)
    m = m.astype(np.float32) / 255
    if rad:                                                           # round the corners: blur and cut at one half
        for _ in range(2):
            m = (gblur(m, rad * S4) > .5).astype(np.float32)
    return cv2.resize(m, (B_W, B_H), interpolation=cv2.INTER_AREA)


def rows_of(cx, cy, w_, h_, sl):
    return [(cx - w_ / 2 + sl, cy - h_ / 2), (cx + w_ / 2 + sl, cy - h_ / 2), (cx + w_ / 2 - sl, cy + h_ / 2), (cx - w_ / 2 - sl, cy + h_ / 2)]


# tiles as painted: blue F, the taller orange P in the middle, green T; slanted, the corners round
TILES = [('F', BLUE * .95, (243, 243, 178, 262, 34), 6), ('T', np.array([.07, .62, .20]), (583, 243, 178, 262, 34), 8), ('P', np.array([1.0, .40, .06]), (410, 243, 186, 372, 40), 7)]                # the orange tile lies over the other two
LET = {  # letter outlines in a unit box (x right, y down), italic shear added below
    'F': [[(0, 0), (.86, 0), (.86, .21), (.27, .21), (.27, .41), (.76, .41), (.76, .61), (.27, .61), (.27, 1), (0, 1)]],
    'P': [[(0, 0), (.50, 0)] + [(.55 + .37 * math.sin(a), .33 - .33 * math.cos(a)) for a in np.linspace(0, math.pi, 25)] + [(.27, .66), (.27, 1), (0, 1)],
          [(.27, .20), (.50, .20)] + [(.53 + .12 * math.sin(a), .33 - .13 * math.cos(a)) for a in np.linspace(0, math.pi, 13)] + [(.27, .46)]],
    'T': [[(0, 0), (.95, 0), (.95, .21), (.61, .21), (.61, 1), (.34, 1), (.34, .21), (0, .21)]]}


def letter_mask(nm, cx_, cy_):
    lw, lh = {'F': (108, 128), 'P': (112, 140), 'T': (116, 128)}[nm]
    outl = []
    for pts_ in LET[nm]:
        q = np.array(pts_, float)
        outl.append(np.stack([cx_ - lw / 2 + q[:, 0] * lw + (.5 - q[:, 1]) * 40, cy_ - lh / 2 + q[:, 1] * lh], 1))
    lm_ = np.zeros((B_H * S4, B_W * S4), np.uint8)
    cv2.fillPoly(lm_, [np.round(q * S4).astype(np.int32) for q in outl], 255)           # even-odd: the hole of the P
    return cv2.resize(gblur(lm_.astype(np.float32) / 255, 3), (B_W, B_H), interpolation=cv2.INTER_AREA)


def logo_rgba():
    out = np.zeros((B_H, B_W, 4), np.float32)
    for nm, c, (cx_, cy_, w_, h_, sl), _ in TILES:
        m, l = big_poly(rows_of(cx_, cy_, w_, h_, sl), 11), letter_mask(nm, cx_, cy_)
        out[..., :3] = out[..., :3] * (1 - m[..., None]) + c * m[..., None]
        out[..., :3] = out[..., :3] * (1 - l[..., None]) + .97 * l[..., None]
        out[..., 3] = np.maximum(out[..., 3], m)
    return out


# the little mark on the toad's shirt is smudged in the painting: painted over, and the clean mark set in its place
logo_ = logo_rgba()
cxl, cyl, wl, rot_ = 434.6, 561.0, 60.0, math.radians(3)
du, dv = GX - cxl, GY - cyl
lu, lv = (du * math.cos(rot_) + dv * math.sin(rot_)) / wl * 588 + 412, (-du * math.sin(rot_) + dv * math.cos(rot_)) / wl * 588 + 243
old_ = [(402.5, 580), (405, 568), (409, 554), (413, 547.5), (429, 547), (432, 541), (437, 539.5), (450, 539.5), (451, 547.5), (465, 549.5), (466, 553), (462, 571), (456, 578), (441, 578), (437, 583), (428, 583.5), (424, 581)]
mess = smooth(.2, .8, gblur(cv2.dilate(poly_mask(old_), np.ones((3, 3)), iterations=int(1.2 * k)), .8 * k))
ring_ = (cv2.dilate((mess > .5).astype(np.uint8), np.ones((3, 3)), iterations=int(3 * k)) > 0) & (mess < .05) & (paint[..., 0] > .75) & (paint[..., 2] < .25)
clean = np.median(paint[ring_], axis=0).astype(np.float32)[None, None]                     # the shirt's own orange, just round it
paint = (paint * (1 - mess[..., None]) + clean * mess[..., None]).astype(np.float32)
del clean
lg = cv2.remap(logo_, lu.astype(np.float32), lv.astype(np.float32), cv2.INTER_AREA, borderValue=0)
paint = (paint * (1 - lg[..., 3:]) + lg[..., :3] * lg[..., 3:]).astype(np.float32)
del lg, lu, lv, mess

# ---- the toad: parts traced on a 2.4x crop at (160, 200), snapped to the painted outlines by a watershed -----------------------------
P = lambda s: np.array([[float(v) for v in q.split(',')] for q in s.split()], float) / 2.4 + (160, 200)
# name: (polygon, base height mm, dome mm, dome radius px)
PARTS = {
    'pack': (P('8,870 25,800 45,720 80,650 150,600 230,580 300,590 370,620 350,660 240,690 180,760 130,860 118,920 140,980 200,1003 330,1000 240,1060 190,1110 195,1135 120,1110 60,1040 38,960 20,950 8,900'), .25, .75, 26),
    'shorts': (P('225,1090 300,1095 420,1115 545,1155 560,1185 760,1240 790,1275 795,1300 780,1340 690,1345 560,1370 530,1340 500,1275 470,1320 440,1360 370,1350 300,1310 160,1275 160,1235 205,1200'), .35, .55, 22),
    'legL': (P('180,1290 210,1275 300,1310 380,1330 365,1370 330,1400 280,1355 220,1365 180,1400 150,1400 160,1345'), .25, .45, 14),
    'legR': (P('600,1375 690,1345 780,1330 770,1365 720,1378 690,1420 625,1442 600,1400'), .25, .45, 14),
    'shirt': (P('370,640 400,630 520,675 620,690 700,690 740,740 780,800 860,850 876,890 760,890 545,1150 420,1110 260,1080 330,1000 390,990 470,985 530,870 500,800 430,790 360,830 340,860'), .55, .70, 34),
    'strap': (P('705,700 745,722 790,800 802,880 765,885 745,810 715,740'), .80, .30, 7),
    'sleeveR': (P('790,762 830,800 878,880 862,902 805,885 800,820'), .65, .35, 10),
    'sleeveL': (P('155,780 170,740 215,680 260,640 330,660 355,700 350,790 340,850 290,830 220,775 165,795'), .80, .55, 20),
    'tailA': (P('58,72 110,92 170,85 230,72 285,90 318,130 330,165 318,190 300,200 240,178 180,190 120,180 85,140 62,100'), .35, .55, 14),
    'tailB': (P('28,262 95,262 150,255 205,220 250,218 300,225 305,250 260,262 225,285 190,335 150,348 110,340 85,305 60,275'), .35, .55, 14),
    'knot': (P('310,180 345,165 368,178 360,215 335,250 310,250 296,225'), .80, .50, 10),
    'head': (P('312,285 270,350 230,390 210,430 212,470 240,520 280,560 340,592 420,630 520,670 620,690 720,686 820,667 890,637 925,590 927,530 915,470 900,420 905,385 915,345 905,318 868,300 780,290 640,262 560,222 470,212 400,250'), .70, 1.00, 46),
    'hair': (P('368,170 400,110 460,80 520,55 600,42 680,58 740,95 790,150 812,188 740,162 640,142 520,142 420,162'), .65, .55, 18),
    'band': (P('340,192 430,158 560,140 700,152 800,187 860,228 868,295 830,303 760,290 640,268 560,222 480,210 410,238 370,262 312,283'), .95, .45, 16),
    'eyeL': (P('415,355 430,310 470,280 540,285 600,325 622,370 610,415 570,448 520,450 460,425 425,390'), .95, .45, 24),
    'eyeR': (P('772,445 800,400 880,378 897,400 888,460 860,503 810,506 780,480'), .95, .45, 18),
    'browL': (P('398,262 420,228 480,210 540,217 600,258 650,310 680,350 668,384 630,384 590,345 520,285 455,268 415,290'), 1.35, .55, 12),
    'browR': (P('752,400 762,355 800,328 860,307 905,320 916,345 903,382 860,362 815,385 790,408 762,420'), 1.35, .55, 12),
    'mouth': (P('500,545 520,515 570,512 650,535 752,568 742,590 720,595 640,575 560,578 515,572'), 1.05, .20, 10),
    'book': (P('552,1155 740,895 760,885 880,900 940,935 972,995 890,1125 760,1240 560,1185'), 1.15, .25, 10),
    'handR': (P('752,1222 790,1160 840,1155 865,1120 895,1120 900,1160 880,1215 840,1262 790,1270 755,1255'), 1.35, .55, 13),
    'pen': (P('358,655 378,652 430,720 465,785 430,785 395,740 362,690'), 1.10, .35, 6),
    'pen2': (P('405,985 440,975 425,1010 405,1035 385,1030 395,1000'), 1.05, .35, 6),
    'arm': (P('160,800 210,780 290,830 335,870 345,920 330,985 220,1000 150,970 122,920 132,860'), .95, .70, 22),
    'fist': (P('330,925 345,860 400,805 450,790 510,810 530,850 520,880 498,902 505,930 480,950 478,970 440,982 380,985 340,965'), 1.30, .70, 18),
    'shoeL': (P('78,1510 105,1420 130,1370 180,1400 220,1360 265,1348 325,1370 345,1400 340,1460 390,1490 415,1530 415,1590 340,1600 200,1590 140,1580 80,1530'), .60, .75, 18),
    'shoeR': (P('565,1550 590,1430 625,1442 690,1420 720,1370 770,1365 805,1390 830,1450 920,1480 950,1520 960,1560 930,1592 650,1590 570,1575'), .60, .75, 18),
}
NAMES = list(PARTS)
TS = 3                                                                 # segmentation resolution: 3 x reference
tx0, ty0, tx1, ty1 = 155, 205, 600, 885
tile = np.clip(cv2.resize(src[ty0:ty1, tx0:tx1], None, fx=TS, fy=TS, interpolation=cv2.INTER_CUBIC), 0, 1)
tile8 = (cv2.bilateralFilter(tile.astype(np.float32), 7, .10, 4) * 255).astype(np.uint8)
th, tw = tile8.shape[:2]


def tpoly(p):
    m = np.zeros((th, tw), np.uint8)
    cv2.fillPoly(m, [np.round((p - (tx0, ty0)) * TS).astype(np.int32)], 1)
    return m


label0 = np.zeros((th, tw), np.int32)                                  # painter's order: later parts lie on top
for i, n in enumerate(NAMES):
    label0[tpoly(PARTS[n][0]) > 0] = i + 1
markers = np.zeros((th, tw), np.int32)
markers[cv2.dilate((label0 > 0).astype(np.uint8), np.ones((3, 3)), iterations=6) == 0] = 99
for i in range(len(NAMES)):
    m = (label0 == i + 1).astype(np.uint8)
    e = int(np.clip(.28 * cv2.distanceTransform(m, cv2.DIST_L2, 3).max(), 2, 7))
    markers[cv2.erode(m, np.ones((3, 3)), iterations=e) > 0] = i + 1
lab = cv2.watershed(tile8[..., ::-1].copy(), markers.copy())
lab[lab == 99] = 0
for _ in range(3):                                                    # the watershed lines themselves
    hole = lab < 0
    lab = np.where(hole, ndi.maximum_filter(lab, 3), lab)
lab[lab < 0] = 0
soft_ = np.stack([gblur((lab == i).astype(np.float32), 1.1 * TS) for i in range(len(NAMES) + 1)])   # smooth, snug borders
lab = np.argmax(soft_, 0)
del soft_


def seg_canvas(m, soft=1.0):
    """a mask on the segmentation tile -> canvas, edges softened (ref px)"""
    m = gblur(m.astype(np.float32), soft * TS)
    return cv2.remap(m, (GX - tx0) * TS - .5, (GY - ty0) * TS - .5, cv2.INTER_CUBIC, borderValue=0)


sil = (lab > 0).astype(np.uint8)
sil = cv2.morphologyEx(sil, cv2.MORPH_CLOSE, np.ones((5, 5)))
sil = ndi.binary_opening(sil, iterations=2).astype(np.uint8)
toad = smooth(.35, .65, seg_canvas(cv2.dilate(sil, np.ones((3, 3)), iterations=3), .7))

# relief of the toad: each part a cushion on its own level, soft steps between them
th_mm = np.zeros((th, tw), np.float32)
for i, n in enumerate(NAMES):
    m = (lab == i + 1).astype(np.uint8)
    _, base, dome, rad = PARTS[n]
    d = cv2.distanceTransform(m, cv2.DIST_L2, 5) / TS
    t = np.clip(d / rad, 0, 1)
    cushion = np.sqrt(np.clip(1 - (1 - t) ** 2, 0, 1))
    th_mm = np.where(m > 0, base + dome * gblur(cushion, 1.2 * TS), th_mm)
th_mm = gblur(th_mm, .55 * TS)
relief_t = np.maximum(cv2.remap(th_mm, (GX - tx0) * TS - .5, (GY - ty0) * TS - .5, cv2.INTER_CUBIC, borderValue=0), 0)
L = paint @ np.array([.30, .59, .11], np.float32)
ink = np.clip(cv2.morphologyEx(gblur(L, 1.0), cv2.MORPH_BLACKHAT, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (25, 25))) * 2.2, 0, 1)
relief_t = relief_t * toad + toad * (-.26 * gblur(ink, 1.0) + .55 * (gblur(L, 2.5) - gblur(L, 14)) + .10 * (L - gblur(L, 3)))

# ---- letters and strokes cut from the painting ------------------------------------------------------------------------------------
sat = paint.max(-1) - paint.min(-1)
red = (paint[..., 0] - paint[..., 2]) > .35


def region(x0, y0, x1, y1, soft=3):
    return smooth(x0 - soft, x0 + soft, GX) * smooth(x1 + soft, x1 - soft, GX) * smooth(y0 - soft, y0 + soft, GY) * smooth(y1 + soft, y1 - soft, GY)


crisp = lambda a: smooth(.38, .62, gblur(a, 1.2))
K18 = crisp(smooth(.40, .62, L) * (sat < .42)) * region(584, 366, 866, 658)
star = crisp(smooth(.40, .62, L) * (sat < .42)) * region(765, 322, 822, 378)
under = crisp(smooth(.32, .46, paint[..., 0]) * red) * poly_mask([(566, 702), (600, 660), (700, 596), (866, 548), (866, 566), (760, 640), (700, 668), (600, 700)])
floor_o = crisp(smooth(.35, .55, paint[..., 0]) * red) * poly_mask([(225, 868), (420, 872), (460, 880), (400, 905), (330, 925), (250, 905)]) * (1 - toad)
floor_b = crisp(smooth(.35, .55, paint[..., 2]) * (paint[..., 2] - paint[..., 0] > .3)) * poly_mask([(352, 936), (395, 905), (470, 884), (600, 872), (600, 885), (500, 905), (440, 925), (390, 958), (372, 948)]) * (1 - toad)
K18 *= inside
letters = np.maximum.reduce([K18, star, under])
strokes = np.maximum(floor_o, floor_b)

# writing order of K18: distance along the pen strokes, letter after letter
Q = lambda s: np.array([[float(v) for v in q.split(',')] for q in s.split()], float) / 3 + (560, 310)
PEN = [(Q('262,430 180,720 95,1030'), .00, .15), (Q('540,325 400,470 235,680'), .15, .28), (Q('235,660 330,760 440,860'), .28, .38),
       (Q('475,520 530,460 640,310'), .40, .46), (Q('640,310 570,560 490,820'), .46, .60),
       (Q('900,195 800,250 715,320 690,400 715,470 790,520 840,580 835,650 780,710 700,725 645,690 640,610 690,530 760,480 810,420 850,310'), .62, .86),
       (Q('35,1170 240,1010 480,880 890,735'), .86, .97), (Q('378,1050 560,960 775,865'), .90, 1.0), (Q('697,50 697,200'), .97, 1.0)]


def arc_order(strokes_, near):
    """order of the closest pen stroke point, on the canvas"""
    best, val = np.full((SN, SW), 1e9, np.float32), np.zeros((SN, SW), np.float32)
    for pts_, a, b in strokes_:
        seg = np.linalg.norm(np.diff(pts_, axis=0), axis=1)
        s = np.concatenate([[0], np.cumsum(seg)]) / seg.sum()
        lo, hi = to_px(pts_.min(0) - near), to_px(pts_.max(0) + near)
        x0, y0, x1, y1 = max(int(lo[0]), 0), max(int(lo[1]), 0), min(int(hi[0]) + 1, SW), min(int(hi[1]) + 1, SN)
        if x1 <= x0 or y1 <= y0:
            continue
        X, Y = GX[y0:y1, x0:x1], GY[y0:y1, x0:x1]
        for i in range(len(seg)):
            p, q = pts_[i], pts_[i + 1]
            d = q - p
            t = np.clip(((X - p[0]) * d[0] + (Y - p[1]) * d[1]) / (d @ d), 0, 1)
            dd = np.hypot(X - p[0] - t * d[0], Y - p[1] - t * d[1])
            o = a + (b - a) * (s[i] + (s[i + 1] - s[i]) * t)
            sub = dd < best[y0:y1, x0:x1]
            best[y0:y1, x0:x1][sub] = dd[sub]
            val[y0:y1, x0:x1][sub] = o[sub]
    return best, val


_, k_order = arc_order(PEN, 60)

# ---- circuit lines (vectors) --------------------------------------------------------------------------------------------------------
R = lambda s: np.array([[float(v) for v in q.split(',')] for q in s.split()], float)
LINES = [  # colour, points (from the source to the end), fade at the end
    ('o', R('166,153 229,153 299,79.5'), 0), ('o', R('143,247 189,196.5 228,196.5 319,100 371.5,100 403.5,66.5 403.5,30'), 0),
    ('o', R('466,30 425,73 425,79 412,92 412,102 395.5,118.5'), 0), ('o', R('380,125.5 322,125.5'), 1),
    ('g', R('780,69 719,131 719,142.5 696.5,165'), 0), ('g', R('814,98 752,164 752,240 672.5,320 672.5,345 568,450'), 1),
    ('g', R('827,111 781.5,156.5 781.5,247 680,351'), 1), ('g', R('834.5,218.5 834.5,243 700,381'), 1),
    ('b', R('875,599 735,739 735,816 630,923.5 494,923.5'), 1), ('b', R('678,851 678,874'), 0), ('b', R('749,725 755,719'), 0),
    ('b', R('875,632 762.5,736 762.5,832.5 660,934'), 0), ('b', R('873,718.5 822.5,718.5 764,775'), 0),
    ('b', R('872,742.5 837.5,742.5 792,788 792,866'), 0), ('b', R('635,951.5 581,951.5 530,1003'), 0), ('b', R('607.5,973 567,973'), 0),
    ('g', R('596.5,797 560,833'), 1), ('g', R('611.5,790.5 684,790.5'), 0), ('g', R('695.5,785 717,763'), 1), ('g', R('510,912.5 430,980'), 1)]
VIAS = [('o', 305, 73.5, 5.5), ('o', 389, 124.8, 8.5), ('g', 690.5, 171, 8.5), ('g', 834.5, 211, 7), ('b', 744, 720, 7), ('b', 678, 843.5, 7),
        ('g', 603, 790.5, 9), ('g', 691, 789.5, 7)]
RGB = {'o': ORANGE, 'g': GREEN, 'b': BLUE}
line = np.zeros((SN, SW), np.float32)
line_col = np.zeros((SN, SW, 3), np.float32)
line_ord = np.zeros((SN, SW), np.float32)
line_d = np.full((SN, SW), 99., np.float32)
WID = 1.75                                                             # half width, ref px
for c, pts_, fade in LINES:
    y_mid = pts_[:, 1].min()
    o0 = .78 * np.clip((y_mid - 30) / 900, 0, 1)
    best, val = arc_order([(pts_, 0, 1)], 8)
    w = WID * (1 - fade * .55 * smooth(.45, 1, val))
    m = smooth(w + .45, w - .45, best) * (1 - fade * smooth(.72, 1.0, val) * .92)
    line_col = np.where((best < line_d)[..., None], RGB[c] * (.5 if pts_[0, 1] == 912.5 else 1), line_col)
    line_ord = np.where(best < line_d, o0 + .22 * val, line_ord)
    line_d = np.minimum(line_d, best + (1 - (best < 8)) * 90)
    line = np.maximum(line, m)
via_in = np.zeros_like(line)
for c, x, y, r in VIAS:
    d = np.hypot(GX - x, GY - y)
    ring = smooth(1.9, 1.1, np.abs(d - (r - 1.3)))
    near = d < r + 3
    line = np.where(d < r - 2.2, 0, line)
    line = np.maximum(line, ring)
    line_col = np.where(near[..., None], RGB[c], line_col)
    line_ord = np.where(near, .78 * np.clip((y - 30) / 900, 0, 1) + .22, line_ord)
    line_d = np.minimum(line_d, np.abs(d - (r - 1.3)))
    via_in = np.maximum(via_in, smooth(r - 2.6, r - 3.4, d))
face = smooth(FACE - .6, FACE + .6, dist)
cover = np.clip(toad + letters, 0, 1)
line *= face * (1 - cover) * inside
via_in *= face * (1 - cover)

# ghost circuits: black on black, only the light catches them
ghost = np.zeros((SN, SW), np.uint8)
grng = np.random.default_rng(5)
DIRS = [(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)]
for _ in range(120):
    p = np.array([grng.uniform(150, 870), grng.uniform(40, 980)])
    d0 = grng.choice([1, 3, 5, 7])
    poly = [p.copy()]
    for s in range(grng.integers(2, 5)):
        dv = np.array(DIRS[(d0 + (s % 2) * grng.choice([-1, 1])) % 8], float)
        p = p + dv * grng.uniform(14, 60)
        poly.append(p.copy())
    cv2.polylines(ghost, [np.round(to_px(poly) * 16).astype(np.int32)], False, 255, int(1.5 * k), cv2.LINE_AA, 4)
    for q in (poly[0], poly[-1]):
        c = tuple(int(v) for v in np.round(to_px(q) * 16))
        cv2.circle(ghost, c, int(3.4 * k * 16), 255, int(1.1 * k), cv2.LINE_AA, 4)
ghost = ghost.astype(np.float32) / 255 * face * (1 - smooth(0, .2, gblur(cover, 4 * k))) * smooth(2, 5, line_d)

# the faint big shapes painted behind the toad (traced on the 2x crop of the top)
V = lambda t: np.array([[float(v) for v in q.split(',')] for q in t.split()], float) / 2 + (120, 0)
shape = np.maximum.reduce([poly_mask(V('912,127 1042,127 1062,108 785,387 668,390 612,445 530,445 650,297 742,297')),
                           poly_mask(V('790,580 835,480 888,368 1085,262 1190,228 1255,250 1280,275 1240,310 1225,395 1200,455 1130,525 1000,587 925,705 880,770 858,690 '
                                       '900,600 945,522 1098,452 1140,395 1132,365 1082,360 962,425 880,505 800,578')),
                           .55 * poly_mask(V('285,445 405,330 480,262 590,262 520,330 395,450'))])
shape *= smooth(.12, 0, gblur(cover, 5 * k)) * face * smooth(3.0, 5.5, line_d)
shape = gblur(shape, .4 * k)

# ---- carbon: 2x2 twill, about .9 mm a tow -------------------------------------------------------------------------------------------
tow = .95 / MMP                                                        # ref px
u, v = GX / tow, GY / tow
iu, iv = np.floor(u).astype(int), np.floor(v).astype(int)
warp_up = ((iu + iv) % 4) < 2
fu, fv = u - np.floor(u), v - np.floor(v)
cu = np.where(warp_up, np.sin(np.pi * fu), np.sin(np.pi * fv)).astype(np.float32)
fibre = np.where(warp_up, np.sin(u * 2 * np.pi * 5), np.sin(v * 2 * np.pi * 5)).astype(np.float32)
grain = fbm((SN, SW), 160, 5, 3)
speck = fbm((SN, SW), 5, 2, 9)

# ---- compose: colour -------------------------------------------------------------------------------------------------------------------
carbon = np.array([.0105, .0115, .0138], np.float32) * (1 + .55 * (grain - .5))[..., None]
carbon = carbon * np.where(warp_up, 1.30, .82)[..., None] * (.8 + .25 * cu[..., None])
col = carbon.copy()
col = col * (1 - ghost[..., None] * .5) + np.array([.030, .034, .041]) * ghost[..., None] * .5
col = col * (1 - shape[..., None]) + np.array([.024, .027, .031]) * shape[..., None]
# colours are authored in sRGB below, the carbon above in linear: convert it
lin2srgb = lambda a: np.where(a <= .0031308, a * 12.92, 1.055 * np.power(np.maximum(a, 1e-6), 1 / 2.4) - .055)
col = lin2srgb(col).astype(np.float32)
tc = paint.copy()
hue_l = tc @ np.array([.30, .59, .11], np.float32)
tc = np.clip(hue_l[..., None] + (tc - hue_l[..., None]) * 1.10, 0, 1)        # the relief shades it again, so keep it vivid
halo = smooth(0, .6, gblur(toad, 5 * k)) * (1 - toad)                     # a soft shadow on the carbon round the toad
col *= (1 - .45 * halo * face)[..., None]
col = col * (1 - toad[..., None]) + tc * toad[..., None]
stroke_col = np.where((floor_o > floor_b)[..., None], ORANGE, BLUE)
col = col * (1 - strokes[..., None]) + stroke_col * (.82 + .3 * (speck - .5))[..., None] * strokes[..., None]
cream = np.array([.98, .955, .91], np.float32)
k_col = np.where((under > np.maximum(K18, star))[..., None], ORANGE * 1.0, cream * (.88 + .25 * (grain - .5))[..., None])
col = col * (1 - letters[..., None]) + k_col * letters[..., None]
col = col * (1 - line[..., None]) + line_col * line[..., None]

# rim: colours sampled along the painted neon tube
in_rim = inside & (dist < FACE + 1)
left_c = smooth(315, 455, GY)[..., None]
left_c = ORANGE * (1 - left_c) + BLUE * left_c
r1, r2 = smooth(560, 690, GY)[..., None], smooth(815, 880, GY)[..., None]
right_c = (GREEN * (1 - r1) + BLUE * r1) * (1 - r2) + GREEN * r2
side = smooth(CX - 60, CX + 60, GX)[..., None]
rim_col = (left_c * (1 - side) + right_c * side).astype(np.float32)
top_dark = smooth(400, 520, GX) * smooth(690, 600, GX) * smooth(60, 40, GY)       # the painted tube goes grey at the crown
tube = smooth(GUARD - .5, GUARD + .5, dist) * smooth(TUBE + .5, TUBE - .5, dist) * inside
rim_col = rim_col * (1 - top_dark[..., None] * .7) + np.array([.30, .32, .34]) * top_dark[..., None] * .7
guard_c = np.array([.07, .075, .085], np.float32)
rim_zone = inside * (1 - face)
col = np.where(rim_zone[..., None] > 0, col * (1 - rim_zone[..., None]) + guard_c * rim_zone[..., None], col)
col = col * (1 - tube[..., None]) + rim_col * tube[..., None]

# ---- relief in millimetres ---------------------------------------------------------------------------------------------------------------
bev = lambda m, s: gblur(m, s * k)
groove = bev(line, .55)
h = np.zeros((SN, SW), np.float32)
h += -.42 * groove - .30 * bev(via_in, .5) + .34 * bev((np.abs(line_d) < 3.6).astype(np.float32) * face * (1 - cover), .7) * 0
lip = np.clip(bev(smooth(4.6, 3.4, line_d) * face * (1 - cover), .6) - bev(smooth(2.6, 1.8, line_d) * face * (1 - cover), .5), 0, 1)
h += .16 * lip                                                                # a raised lip on both sides of every groove
h += -.10 * bev(ghost, .4) + .12 * bev(shape, .8)
ld = cv2.distanceTransform((letters > .5).astype(np.uint8), cv2.DIST_L2, 5) / k
h += bev(letters, .5) * .62 + .30 * np.sqrt(np.clip(ld / 5, 0, 1)) * letters + .16 * bev((speck - .5) * letters, .3)
h += .30 * bev(strokes, .6)
h += relief_t
h *= face
# ---- maps --------------------------------------------------------------------------------------------------------------------------------
micro = (.030 * cu + .006 * fibre) * face * (1 - np.clip(cover + strokes + line + shape * .75, 0, 1))   # mm
micro += .02 * (speck - .5) * letters + .010 * (speck - .5) * shape
ao = np.ones_like(h)
for r_, g_ in ((2, .16), (6, .13), (16, .10)):
    ao *= np.clip(1 - g_ * np.clip(gblur(h, r_ * k) - h, 0, 3) * 3, .25, 1)
metal = .18 + .45 * shape - .12 * cover + .55 * letters * (sat < .4) * 0
metal = np.where(toad > .5, .04, metal)
metal = metal * (1 - line) + .2 * line
metal = np.where(rim_zone > .5, .55, metal) * (1 - tube) + .30 * tube
gloss = .48 + .10 * cu + .16 * shape + .22 * ghost - .06 * (grain - .5)
gloss = gloss * (1 - toad) + toad * (.52 + .22 * smooth(.5, .9, L) + .18 * ((lab_eye := seg_canvas(np.isin(lab, [NAMES.index('eyeL') + 1, NAMES.index('eyeR') + 1]), .5)))
                                     - .12 * ink)
gloss = gloss * (1 - letters) + (.44 + .2 * (speck - .5)) * letters
gloss = gloss * (1 - line) + .8 * line
gloss = np.where(rim_zone > .5, .62, gloss) * (1 - tube) + .86 * tube
glow = np.clip(line * 1.0 + tube * .42 * (1 - top_dark) + letters * (.10 + .12 * (under > .5)) + strokes * .12 + star * .4, 0, 1)
ident = np.zeros((SN, SW), np.float32)
order = np.zeros((SN, SW), np.float32)
ring_o = np.clip((GY - TOP) / 1000, 0, 1)
ident = np.where(inside & (dist < FACE), 4, ident)
order = np.where(ident == 4, ring_o, order)
tmask = (toad > .4) | (strokes > .4)
ident = np.where(tmask, 2, ident)
n_ = fbm((SN, SW), 60, 4, 77)
t_order = np.clip(.80 * np.clip((GY - 218) / (960 - 218), 0, 1) + .36 * (n_ - .5) + .10, 0, 1)
order = np.where(ident == 2, t_order, order)
near_line = (line_d < 5.5) & (face > .5) & (cover < .4)
ident = np.where(near_line, 1, ident)
order = np.where(near_line, np.clip(line_ord, 0, 1), order)
lm = cv2.dilate((letters > .3).astype(np.uint8), np.ones((3, 3)), iterations=5) > 0
ident = np.where(lm & (toad < .4), 3, ident)
order = np.where(lm & (toad < .4), k_order, order)


def down(a):
    return cv2.resize(a.astype(np.float32), (W, SIZE), interpolation=cv2.INTER_AREA)


def sheet(a, fill):
    out = np.empty((SIZE, SIZE) + a.shape[2:], np.float32)
    out[...] = fill
    out[:, :W] = a
    return out


edge = inside[..., None]
col = np.where(edge, col, guard_c)
base = sheet(down(col), guard_c)
hgt = sheet(down(h), 0)
mic = sheet(down(micro), 0)
msk = sheet(down(np.dstack([metal, ao, glow, gloss])), (.55, 1, 0, .62))
idn = cv2.resize(ident[..., :].astype(np.float32), (W, SIZE), interpolation=cv2.INTER_NEAREST)
orn = cv2.resize(order.astype(np.float32), (W, SIZE), interpolation=cv2.INTER_NEAREST)
orn = np.where(idn > 0, orn, 0)
rev = sheet(np.dstack([idn / 8, orn, np.zeros_like(idn)]), 0)
# swatch column: the black side of the frame
SW0 = W + 8
msk[:, SW0:] = (.35, 1, 0, .50)
base[:, SW0:] = (.075, .08, .09)
save('face_color.png', base)
save('face_mask.png', msk)
cv2.imwrite(os.path.join(OUT, 'face_reveal.png'), (np.clip(rev[..., ::-1], 0, 1) * 65535 + .5).astype(np.uint16))   # 16 bit: the sweep must not show steps
np.save(os.path.join(OUT, 'face_height.npy'), hgt)
np.save(os.path.join(OUT, 'face_micro.npy'), mic)
if DEBUG:
    save('dbg_height.png', np.clip((hgt + .6) / 3.2, 0, 1))
    v = np.zeros(lab.shape + (3,), np.float32)
    cols = np.random.default_rng(2).random((len(NAMES) + 1, 3))
    cols[0] = 0
    save('dbg_parts.png', .5 * cols[lab] + .5 * tile8 / 255.)
    save('dbg_glow.png', msk[..., 2])
    save('dbg_rev.png', np.dstack([rev[..., 0] * 1.6, rev[..., 1], rev[..., 1] * 0]))
print('face', SIZE, 'head width', W, 'mm/px', round(MMP, 4), 'relief mm', float(hgt.min()), float(hgt.max()), flush=True)

# =============================================================================================================================
# grip sheet: A the unrolled cord wrap (left half, full height), B the badge (top right), C rubber/cap swatches (bottom right)
# =============================================================================================================================
G = 2048
A_W, A_H = 1200, 2048                                                    # unrolled: 1200 px round, 2048 px long
wrap_len = (WRAP[1] - WRAP[0]) * MMP
LEAD, STARTS = 32.0, 2                                                 # the three colours repeat every 32 mm; two starts, so the bands climb at 27 degrees
CORDS = 3                                                              # cords in each colour band
r_mid = np.mean(grip_hw(np.arange(*WRAP))) * MMP
OVAL = .84
circ = 2 * math.pi * r_mid * (1 + OVAL) / 2
aa = (np.arange(A_W) + .5) / A_W                                         # a = .5 at the front
tt = 1 - (np.arange(A_H) + .5) / A_H                                     # 1 at the top
AA, TT = np.meshgrid(aa, tt)
Z = TT * wrap_len
w = Z / LEAD - AA * STARTS + .10                                                  # constant along a cord, rising to the right
band = (w % 1.0) * 3
bi = np.floor(band).astype(int)                                         # 0, 1, 2 going up: green, orange, blue
bf = band - bi
cf = (bf * CORDS) % 1.0                                                 # across one cord
ci = np.floor(bf * CORDS)
along = AA * circ * math.cos(.47) + Z * math.sin(.47)                              # mm along the cord
PAL = np.array([GREEN * .95, ORANGE, BLUE])
wob = fbm((A_H, A_W), 130, 3, 41)
twist = (along / 5.2 + cf * 1.9 + (bi * 3 + ci) * .37 + 1.3 * wob) % 1.0               # the strands twisted in a cord
strand = np.abs(np.sin(np.pi * twist)) ** .6
cord = np.sqrt(np.clip(1 - (2 * cf - 1) ** 2, 0, 1))
gap = smooth(.0, .10, np.minimum(bf, 1 - bf))                            # the dark groove between two colours
cut = smooth(.0, .14, np.minimum(cf, 1 - cf))
gn = fbm((A_H, A_W), 90, 4, 21)
fib = fbm((A_H, A_W), 7, 2, 22)
gcol = PAL[bi] * (.48 + .62 * cord[..., None]) * (.80 + .26 * strand[..., None]) * (.88 + .24 * gn[..., None])
gcol = gcol * (.10 + .90 * (gap * (.35 + .65 * cut))[..., None])
gcol = np.clip(gcol + .10 * (strand * cord)[..., None] * gap[..., None], 0, 1)
gh = 1.05 * cord * (.45 + .55 * gap) + .22 * strand * cord - .55 * (1 - gap) + .05 * fib        # mm
# the thin black lashing wound the other way
lash = np.zeros_like(w)
wl = (Z / (LEAD * 1.5) + AA) % 1.0
ld_ = np.abs(wl - .5) * LEAD * 1.5 * .55
lash = np.zeros_like(w)                                                # (the crossing lashing of the painting read as scratches: left out)
gcol = gcol * (1 - .92 * lash[..., None]) + np.array([.02, .02, .022]) * .92 * lash[..., None]
gh = gh * (1 - lash) + (1.15 + .12 * np.sin(along * 4)) * lash
gbase = np.zeros((G, G, 3), np.float32) + (.06, .063, .07)
gheight = np.zeros((G, G), np.float32)
gmask = np.zeros((G, G, 4), np.float32)
gmask[...] = (.05, 1, 0, .42)
grev = np.zeros((G, G, 3), np.float32)
gbase[:, :A_W] = gcol
gheight[:, :A_W] = gh
gao = np.clip(.25 + .75 * gap * (.45 + .55 * cord), 0, 1)
gmask[:, :A_W] = np.dstack([np.full_like(gh, .02), gao, .10 * gap * cord * (1 - lash), .40 + .22 * strand * cord - .1 * lash])
grev[:, :A_W, 0] = 5 / 8
grev[:, :A_W, 1] = np.clip(1 - TT + .0, 0, 1)

# B: badge, 40 x 23 mm of black with the three FPT tiles: canvas 832 x 480 px
B_X, B_Y = 1208, 0
BMM = 41.6 / B_W                                                        # mm per px
bb = np.zeros((B_H, B_W, 3), np.float32) + (.055, .058, .065)
bh = np.zeros((B_H, B_W), np.float32)
bg = np.zeros((B_H, B_W), np.float32)
bt = np.zeros((B_H, B_W), np.float32)
bid = np.zeros((B_H, B_W), np.float32)
for nm, c, (cx_, cy_, w_, h_, sl), idv in TILES:
    m = big_poly(rows_of(cx_, cy_, w_, h_, sl), 11)
    bb = bb * (1 - m[..., None]) + c * m[..., None]
    d = cv2.distanceTransform((m > .5).astype(np.uint8), cv2.DIST_L2, 5)
    bh = np.maximum(bh, m * .75 * np.sqrt(np.clip(d / 14, 0, 1)))
    bt = np.maximum(bt, gblur(m, 2.5) * .75)
    lw, lh = 108, 128
    if nm == 'P':
        lw, lh = 112, 140
    if nm == 'T':
        lw = 116
    outl = []
    for pts_ in LET[nm]:
        q = np.array(pts_, float)
        q = np.stack([cx_ - lw / 2 + q[:, 0] * lw + (.5 - q[:, 1]) * 40, cy_ - lh / 2 + q[:, 1] * lh], 1)
        outl.append(q)
    lm_ = np.zeros((B_H * S4, B_W * S4), np.uint8)
    cv2.fillPoly(lm_, [np.round(q * S4).astype(np.int32) for q in outl], 255)           # even-odd: the hole of the P
    lm_ = cv2.resize(gblur(lm_.astype(np.float32) / 255, 3), (B_W, B_H), interpolation=cv2.INTER_AREA)
    bb = bb * (1 - lm_[..., None]) + np.array([.97, .97, .97]) * lm_[..., None]
    bh = bh + .50 * gblur(lm_, 1.6)
    bg = np.maximum(bg, m * .30 + lm_ * .35)
    bid = np.where(m > .3, idv, bid)
for idv in (6, 7, 8):                                                     # a little margin round every tile
    grow = cv2.dilate((bid == idv).astype(np.uint8), np.ones((3, 3)), iterations=6) > 0
    bid = np.where(grow & (bid == 0), idv, bid)
bh = gblur(bh, 1.2)
bx_, by_ = np.meshgrid(np.arange(B_W) - B_W / 2, np.arange(B_H) - B_H / 2)
bb *= (1 - .12 * smooth(.6, 1.1, np.hypot(bx_ / (B_W / 2), by_ / (B_H / 2))))[..., None]
sl_ = (slice(B_Y, B_Y + B_H), slice(B_X, B_X + B_W))
gbase[sl_] = bb
gheight[sl_] = bh
gmask[sl_] = np.dstack([.10 + .0 * bh, np.clip(1 - .8 * np.clip(gblur(bh, 12) - bh, 0, 1), 0, 1), np.clip(bg, 0, 1), .45 + .31 * (cv2.erode((bid > 0).astype(np.uint8), np.ones((3, 3)), iterations=6) > 0)])
grev[sl_] = np.dstack([bid / 8, np.where(bid > 0, np.clip(.5 + bx_ / 180 * 0, 0, 1), 0), bid * 0])

# C: rubber (collar), green cord (pommel sides), gloss black (cap)
C0 = 520
nrub = fbm((300, 832), 6, 3, 31)
gbase[C0:C0 + 300, B_X:B_X + 832] = np.array([.060, .063, .070]) * (.8 + .4 * nrub[..., None])
gheight[C0:C0 + 300, B_X:B_X + 832] = .06 * nrub
gmask[C0:C0 + 300, B_X:B_X + 832] = (.08, 1, 0, .46)
# green cords: u across the cords (6 of them), v along
CG0, CGH = 860, 640
cy, cx2 = np.meshgrid(np.arange(CGH) / CGH, np.arange(832) / 832, indexing='ij')
cf2 = (cx2 * 6) % 1.0
cord2 = np.sqrt(np.clip(1 - (2 * cf2 - 1) ** 2, 0, 1))
tw2 = np.abs(np.sin(np.pi * ((cy * 9 + cf2 * .8) % 1.0))) ** .6
gm = PAL[0] * (.40 + .62 * cord2[..., None]) * (.75 + .3 * tw2[..., None]) * (.12 + .88 * smooth(0, .16, np.minimum(cf2, 1 - cf2)))[..., None]
gbase[CG0:CG0 + CGH, B_X:B_X + 832] = gm
gheight[CG0:CG0 + CGH, B_X:B_X + 832] = .8 * cord2 + .2 * tw2 * cord2
gmask[CG0:CG0 + CGH, B_X:B_X + 832] = np.dstack([np.full_like(cord2, .02), .35 + .65 * cord2, .10 * cord2, .40 + .22 * tw2 * cord2])
grev[CG0:CG0 + CGH, B_X:B_X + 832] = (5 / 8, .98, 0)
gbase[1540:, B_X:] = (.05, .052, .058)
gmask[1540:, B_X:] = (.30, 1, 0, .66)
gtiles = np.zeros((G, G), np.float32)
gtiles[sl_] = gblur(bt, 2)
np.save(os.path.join(OUT, 'grip_tiles.npy'), gtiles)
save('grip_color.png', gbase)
save('grip_mask.png', gmask)
save('grip_reveal.png', grev)
np.save(os.path.join(OUT, 'grip_height.npy'), gheight)
uvr = lambda x, y, w_, h_: (x / G, 1 - (y + h_) / G, (x + w_) / G, 1 - y / G)
json.dump({'mm_per_px': MMP, 'top': TOP, 'bottom': BOT, 'head_top': HEAD_TOP, 'half': HALF, 'scale': SCALE, 'size': SIZE, 'cx': CX,
           'rows': rows.tolist(), 'hw': [float(x) for x in np.maximum(half, 1)], 'collar': COLLAR, 'wrap': WRAP, 'pommel': POMMEL,
           'lead': LEAD, 'starts': STARTS, 'phase': .10, 'cords': CORDS, 'guard': GUARD, 'tube': TUBE, 'face': FACE, 'side_uv': [(SW0 + SIZE) / 2 / SIZE, .5],
           'uv': {'wrap': uvr(0, 0, A_W, A_H), 'badge': uvr(B_X, B_Y, B_W, B_H), 'rubber': uvr(B_X + 8, C0 + 8, 816, 284), 'green': uvr(B_X, CG0, 832, CGH), 'cap': uvr(B_X + 40, 1600, 700, 380)},
           'badge_mm': [B_W * BMM, B_H * BMM]}, open(os.path.join(OUT, 'outline.json'), 'w'))
print('grip ok, wrap', round(wrap_len, 1), 'mm, circumference', round(circ, 1), 'mm')
