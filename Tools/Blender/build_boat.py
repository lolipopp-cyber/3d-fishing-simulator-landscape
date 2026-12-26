"""Fisher_Boat.fbx: clinker boat, outboard, cooler box, and the rigged fisherman."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from mathutils import Quaternion

reset()
WOOD = mat("WoodHull", (.42, .24, .12), .55)
PAINT = mat("PaintTeal", (.05, .30, .33), .45)
CREAM = mat("PaintCream", (.86, .80, .66), .5)
FLOOR = mat("WoodDeck", (.55, .38, .22), .7)
STEEL = mat("Steel", (.62, .64, .66), .28, .9)
BLACK = mat("PlasticBlack", (.03, .03, .035), .4)
RED = mat("PaintRed", (.62, .06, .05), .4)
WHITE = mat("PlasticWhite", (.88, .90, .92), .4)
ROPE = mat("Rope", (.66, .55, .36), .9)


# ------------------------------------------------------------------ hull
def half_beam(t):      # t: 0 bow .. 1 stern
    return .86 * (math.sin(min(1, t * 1.25 + .02) * math.pi / 2) ** .72) * (1 - .16 * max(0, t - .55) ** 1.5 / .3)


def sheer(t):
    return .62 + .34 * (1 - t) ** 2.4 + .03 * t


def keel(t):
    return -.22 + .50 * max(0, 1 - t * 6.5) ** 2


def hull_point(t, f, out=0.0):
    """f: 0 keel .. 1 gunwale."""
    b, zs, zk = half_beam(t), sheer(t), keel(t)
    x = b * math.sin(f * math.pi / 2) ** .62
    z = zk + (zs - zk) * f ** 1.55
    y = -2.5 + 4.6 * t - .22 * (1 - t) ** 3 * f
    return Vector((x + out, y, z))


parts = []
ST, STRAKES = 34, 7
for side in (1, -1):
    for s in range(STRAKES):
        f0, f1 = s / STRAKES, (s + 1) / STRAKES + .012
        verts, faces, uvs = [], [], []
        for i in range(ST + 1):
            t = i / ST
            lap = .022 * min(1, t * 8 + .15)
            quad = [hull_point(t, f0, lap), hull_point(t, f1, .004), hull_point(t, f1, -.018), hull_point(t, f0, -.004)]
            verts += [Vector((q.x * side, q.y, q.z)) for q in quad]
        for i in range(ST):
            for k in range(4):
                j = (k + 1) % 4
                faces.append((i * 4 + k, i * 4 + j, i * 4 + 4 + j, i * 4 + 4 + k))
                y0, y1 = i / ST * 4.6, (i + 1) / ST * 4.6
                u = [0, .13, .16, .29, .32][k:k + 2]
                uvs.append([(u[0] + s * .31, y0), (u[1] + s * .31, y0), (u[1] + s * .31, y1), (u[0] + s * .31, y1)])
        for i in (0, ST):
            faces.append(tuple(i * 4 + k for k in range(4)))
            uvs.append([(0, 0), (.1, 0), (.1, .02), (0, .02)])
        m = CREAM if s == STRAKES - 1 else (PAINT if s < STRAKES - 2 else WOOD)
        parts.append(fix_normals(obj_from("strake", verts, faces, m, False, uvs)))
    gun = [hull_point(i / 24, 1, 0) for i in range(25)]
    parts.append(tube("gunwale", [(p.x * side, p.y, p.z + .012) for p in gun], .034, WOOD, 8, 2, True, (1.25, .8)))
    parts.append(tube("rub", [(p.x * side + side * .02, p.y, p.z - .10) for p in gun], .016, WOOD, 8, 2))
    for i in range(3, 23, 2):       # steam-bent ribs
        t = i / 24
        pts = [hull_point(t, f, -.030) for f in np.linspace(.10, .98, 9)]
        parts.append(tube("rib", [(p.x * side, p.y, p.z) for p in pts], .017, WOOD, 6, 1, True, (1.4, .8)))
# stem, keel, transom
parts.append(tube("stem", [(0, -2.76, 1.04), (0, -2.66, .75), (0, -2.52, .35), (0, -2.22, .02), (0, -1.7, -.19), (0, 0, -.25), (0, 2.1, -.24)], [.032, .034, .036, .036, .034, .032, .032], WOOD, 8, 6))
n = 13
tr = [hull_point(1, f) for f in np.linspace(0, 1, n)]
outline = [Vector((p.x, 0, p.z)) for p in tr] + [Vector((p.x * .6, 0, sheer(1) + .05)) for p in tr[-1:]] + [Vector((-p.x * .6, 0, sheer(1) + .05)) for p in tr[-1:]] + [Vector((-p.x, 0, p.z)) for p in reversed(tr[1:])]
rings = [[p + Vector((0, y, 0)) for p in outline] for y in (2.055, 2.115)]
tm = loft("transom", rings, WOOD, True, False)
box_uv(tm, 0)
parts.append(tm)
# floor boards and thwarts
for i in range(9):
    x = -.52 + i * .13
    y0 = -1.30 + abs(x) * 1.9
    parts.append(box(f"floor{i}", (.118, 2.0 - y0, .022), (x, (y0 + 2.0) / 2, .125), material=FLOOR, bevel=.004))
for y, w in ((-1.45, .98), (1.25, 1.62)):
    for k in range(3):
        parts.append(box(f"thwart{y}{k}", (w - (.05 if y < 0 else 0) * (2 - k), .115, .032), (0, y + (k - 1) * .122, .43), material=FLOOR, bevel=.007, grain=0))
    for sx in (-1, 1):
        parts.append(tube("knee", [(sx * w * .47, y, .42), (sx * w * .40, y, .34), (sx * w * .37, y, .16)], .02, WOOD, 6, 4))
# oars resting on the thwarts
for sx in (-1, 1):
    parts.append(tube("oar", [(sx * .40, -.85, .50), (sx * .62, 1.90, .49)], [.020, .024], CREAM, 10, 4))
    parts.append(tube("blade", [(sx * .404, -.80, .50), (sx * .383, -1.05, .505), (sx * .362, -1.32, .53)], [.022, .070, .060], CREAM, 10, 4, True, (1, .16)))
    parts.append(tube("rowlock", [(sx * .84, .35, .67), (sx * .84, .35, .74), (sx * .84, .29, .78), (sx * .84, .28, .84)], .010, STEEL, 8, 4))
    parts.append(tube("rowlock", [(sx * .84, .35, .74), (sx * .84, .41, .78), (sx * .84, .42, .84)], .010, STEEL, 8, 4))
# coiled rope at the bow
coil = [(.13 * (1 - k * .0012) * math.cos(k * .42), -1.98 + .13 * (1 - k * .0012) * math.sin(k * .42), .16 + k * .0009) for k in range(95)]
parts.append(tube("coil", coil, .012, ROPE, 6))

# ------------------------------------------------------------------ outboard
ob = []
cowl = []
for z, w, d, y in ((0, .10, .15, 0), (.03, .125, .185, 0), (.14, .13, .20, .005), (.25, .115, .185, .01), (.31, .085, .145, .015), (.335, .04, .07, .02)):
    cowl.append([(w * math.copysign(abs(math.cos(a)) ** .7, math.cos(a)), y + d * math.copysign(abs(math.sin(a)) ** .7, math.sin(a)), z) for a in np.linspace(0, 2 * math.pi, 24, endpoint=False)])
ob.append(move(loft("cowl", cowl, BLACK), (0, 2.30, .74)))
ob.append(move(loft("band", [[(x * 1.012, y * 1.012, z) for x, y, z in cowl[1]], [(x * 1.012, y * 1.012, .07) for x, y, z in cowl[2]]], RED), (0, 2.30, .74)))
ob.append(tube("leg", [(0, 2.30, .76), (0, 2.32, .30), (0, 2.34, -.10), (0, 2.36, -.42)], [.075, .055, .045, .035], BLACK, 14, 4, True, (.7, 1.5)))
ob.append(tube("gearcase", [(0, 2.20, -.38), (0, 2.27, -.38), (0, 2.42, -.38), (0, 2.52, -.38)], [.012, .045, .045, .022], BLACK, 14, 4))
ob.append(box("cavplate", (.20, .34, .012), (0, 2.40, -.22), material=BLACK, bevel=.005))
for k in range(3):
    a = k * 2.0944
    c, s_ = math.cos(a), math.sin(a)
    ob.append(tube("blade", [(c * .02, 2.50, -.38 + s_ * .02), (c * .08 - s_ * .02, 2.515, -.38 + s_ * .08 + c * .02), (c * .14, 2.53, -.38 + s_ * .14)], [.018, .042, .016], STEEL, 10, 4, True, (.18, 1)))
ob.append(box("bracket", (.18, .10, .26), (0, 2.13, .62), material=STEEL, bevel=.012))
ob.append(tube("tiller", [(0, 2.16, .82), (.05, 1.95, .86), (.10, 1.62, .88)], [.020, .017, .017], BLACK, 10, 4))
ob.append(tube("grip", [(.098, 1.64, .88), (.117, 1.50, .885)], .025, BLACK, 12))
ob.append(tube("cord", [(0, 2.09, .92), (0, 2.05, .93)], .018, RED, 8))
parts += ob

# ------------------------------------------------------------------ cooler box
cb = [box("cooler", (.56, .34, .28), (-.02, 1.72, .28), material=RED, bevel=.03, seg=3),
      box("lid", (.585, .365, .065), (-.02, 1.72, .455), material=WHITE, bevel=.022, seg=3),
      box("latch", (.07, .018, .075), (-.02, 1.535, .40), material=STEEL, bevel=.004)]
for sx in (-1, 1):
    cb.append(tube("handle", [(-.02 + sx * .285, 1.60, .36), (-.02 + sx * .325, 1.62, .37), (-.02 + sx * .325, 1.82, .37), (-.02 + sx * .285, 1.84, .36)], .011, WHITE, 8, 4))
parts += cb
# open tackle box
parts += [box("tackle", (.30, .20, .13), (.33, -.95, .205), material=PAINT, bevel=.012), box("tray", (.27, .17, .02), (.33, -.95, .275), material=STEEL, bevel=.003),
          box("tacklelid", (.30, .20, .03), (.33, -.80, .36), (1.15, 0, 0), PAINT, .010)]
for k in range(5):
    parts.append(tube("lurebit", [(.23 + k * .05, -1.0, .29), (.235 + k * .05, -.92, .292)], [.010, .006], [RED, CREAM, STEEL, ROPE, RED][k], 8))
join(parts, "Boat")

# ================================================================== fisherman
SKIN = mat("Skin", (.62, .38, .25), .55)
SHIRT = mat("ClothShirt", (.62, .16, .10), .85)
VEST = mat("ClothVest", (.30, .30, .17), .85)
PANTS = mat("ClothPants", (.12, .15, .22), .85)
BOOT = mat("RubberBoot", (.10, .13, .08), .35)
HAT = mat("ClothHat", (.66, .58, .40), .9)
HAIR = mat("Hair", (.09, .06, .045), .8)
EYEW = mat("EyeWhite", (.92, .92, .90), .2)
EYEB = mat("EyeDark", (.03, .02, .015), .1)

J = dict(hip=(0, 0, .95), spine=(0, .005, 1.08), chest=(0, .005, 1.26), neck=(0, .012, 1.485), head=(0, 0, 1.56), top=(0, 0, 1.80),
         sh=(-.195, .01, 1.425), el=(-.335, .025, 1.175), wr=(-.455, -.02, .95), hd=(-.52, -.045, .835),
         th=(-.10, 0, .92), kn=(-.115, -.022, .50), an=(-.125, .02, .09), toe=(-.135, -.17, .03))
fl = lambda p: (-p[0], p[1], p[2])
bones = [("Hips", J["hip"], J["spine"], None), ("Spine", J["spine"], J["chest"], "Hips"), ("Chest", J["chest"], J["neck"], "Spine"), ("Neck", J["neck"], J["head"], "Chest"), ("Head", J["head"], J["top"], "Neck")]
for sd, f in (("R", lambda p: p), ("L", fl)):
    bones += [(f"UpperArm_{sd}", f(J["sh"]), f(J["el"]), "Chest"), (f"Forearm_{sd}", f(J["el"]), f(J["wr"]), f"UpperArm_{sd}"), (f"Hand_{sd}", f(J["wr"]), f(J["hd"]), f"Forearm_{sd}"),
              (f"Thigh_{sd}", f(J["th"]), f(J["kn"]), "Hips"), (f"Shin_{sd}", f(J["kn"]), f(J["an"]), f"Thigh_{sd}"), (f"Foot_{sd}", f(J["an"]), f(J["toe"]), f"Shin_{sd}")]
hd = Vector(J["wr"]).lerp(Vector(J["hd"]), .72)
bones += [("Rod_Grip", hd, hd + Vector((0, -.15, 0)), "Hand_R"), ("Rod_Aim", hd + Vector((0, -.15, 0)), hd + Vector((0, -.30, 0)), "Rod_Grip")]
arm = armature("Fisher_Rig", bones)


def ering(z, w, d, y=0, sq=1.0, n=26):
    return [(w * math.copysign(abs(math.cos(a)) ** sq, math.cos(a)), y + d * math.copysign(abs(math.sin(a)) ** sq, math.sin(a)), z) for a in np.linspace(0, 2 * math.pi, n, endpoint=False)]


F = []
def add(o, bs, p=5):
    skin(o, arm, bs, p)
    F.append(o)
    return o
def rig(o, b):
    F.append(rigid(o, b))
    return o

TORSO = ["Hips", "Spine", "Chest"]
wr = lambda z: .004 * math.sin(z * 95)
shirt = [ering(z, w + wr(z), d + wr(z * 1.3), y, .9) for z, w, d, y in ((.93, .160, .115, .005), (1.0, .158, .116, .0), (1.08, .152, .114, -.004), (1.16, .156, .116, -.004), (1.26, .172, .120, 0), (1.35, .186, .118, .004), (1.42, .180, .105, .008), (1.465, .120, .082, .010), (1.49, .070, .064, .010))]
add(loft("shirt", shirt, SHIRT), TORSO)
vest = [ering(z, w, d, y, .9) for z, w, d, y in ((.965, .175, .132, .0), (.98, .178, .134, .0), (1.08, .170, .130, -.004), (1.18, .174, .132, -.004), (1.28, .188, .135, 0), (1.36, .192, .131, .004), (1.42, .172, .118, .008), (1.455, .118, .094, .010))]
add(loft("vest", vest, VEST, False), TORSO)
for sx in (-1, 1):
    for z, h in ((1.045, .11), (1.265, .085)):
        yy = -.128 if z < 1.1 else -.130
        add(box("pocket", (.105, .030, h), (sx * .085, yy, z), (0, 0, sx * .22), VEST, .010), TORSO)
        add(box("flap", (.112, .036, .030), (sx * .085, yy - .001, z + h / 2 - .006), (0, 0, sx * .22), VEST, .007), TORSO)
add(tube("zip", [(0, -.137, .97), (0, -.138, 1.10), (0, -.139, 1.28), (0, -.118, 1.42)], .0055, STEEL, 6, 4), TORSO)
rig(tube("collar", [(.062 * math.cos(a), .012 + .062 * math.sin(a), 1.492 + .010 * math.sin(a)) for a in np.linspace(0, 6.283, 20)], .017, SHIRT, 8), "Chest")
# trousers seat and belt
add(loft("seat", [ering(z, w, d, 0, .92) for z, w, d in ((.80, .10, .095), (.85, .165, .118), (.91, .170, .122), (.975, .162, .120))], PANTS), ["Hips"])
rig(loft("belt", [ering(z, w, d) for z, w, d in ((.955, .166, .123), (.96, .172, .129), (.985, .172, .129), (.99, .166, .123))], BLACK, False), "Hips")
for f, sd in ((lambda p: p, "R"), (fl, "L")):
    th, kn, an, toe, sh, el, wt, hdv = (Vector(f(J[k])) for k in ("th", "kn", "an", "toe", "sh", "el", "wr", "hd"))
    sx = -1 if sd == "R" else 1
    add(tube("leg", [th + Vector((sx * -.01, 0, -.03)), th.lerp(kn, .35), th.lerp(kn, .75), kn, kn.lerp(an, .3), kn.lerp(an, .6)], [.092, .087, .070, .063, .064, .060], PANTS, 18, 4), [f"Thigh_{sd}", f"Shin_{sd}"], 6)
    # rubber boots
    add(tube("boot", [kn.lerp(an, .30), kn.lerp(an, .34), kn.lerp(an, .7), an + Vector((0, 0, .04)), an + Vector((0, 0, -.02))], [.076, .074, .062, .055, .056], BOOT, 18, 4), [f"Shin_{sd}"])
    rig(tube("foot", [an + Vector((0, .055, -.045)), an + Vector((0, .02, -.035)), an + Vector((sx * .005, -.07, -.045)), an + Vector((sx * .010, -.16, -.055)), an + Vector((sx * .010, -.205, -.060))], [.030, .054, .052, .047, .020], BOOT, 16, 5, True, (1.0, .82)), f"Foot_{sd}")
    rig(box("sole", (.100, .285, .022), (an.x + sx * .006, -.055, .011), material=BLACK, bevel=.010), f"Foot_{sd}")
    # sleeves rolled to the elbow, forearm, hand
    add(tube("sleeve", [sh + Vector((sx * -.055, 0, .005)), sh + Vector((sx * .01, 0, -.012)), sh.lerp(el, .35), sh.lerp(el, .7), el, el.lerp(wt, .12)], [.058, .068, .058, .053, .051, .053], SHIRT, 18, 4), ["Chest", f"UpperArm_{sd}", f"Forearm_{sd}"], 6)
    add(tube("cuff", [el.lerp(wt, .09), el.lerp(wt, .19)], [.057, .055], SHIRT, 18), [f"Forearm_{sd}"])
    add(tube("forearm", [el, el.lerp(wt, .3), el.lerp(wt, .7), wt, wt.lerp(hdv, .1)], [.040, .043, .033, .026, .027], SKIN, 16, 4), [f"Forearm_{sd}", f"Hand_{sd}"], 6)
    d = (hdv - wt).normalized()
    side = d.cross(Vector((0, 1, 0))).normalized()      # palm normal direction
    side = side if side.x * sx < 0 else -side           # palms face the body
    fwd = d.cross(side).normalized()
    fwd = fwd if fwd.y < 0 else -fwd
    rig(tube("palm", [wt, wt + d * .035, wt + d * .075, wt + d * .092], [.024, .036, .041, .034], SKIN, 14, 4, True, (.55, 1.05) if abs((d.cross(Vector((0, 0, 1)))).normalized().dot(side)) > .7 else (1.05, .55)), f"Hand_{sd}")
    for k in range(4):
        base = wt + d * .086 + fwd * (.028 - k * .019)
        ln = [.90, 1.0, .94, .78][k]
        pts = [base, base + d * .028 * ln + side * .004, base + d * .040 * ln + side * .024, base + d * .022 * ln + side * .041, base + d * .004 + side * .036]
        rig(tube("finger", pts, [.0105, .0105, .0098, .009, .007], SKIN, 8, 4), f"Hand_{sd}")
    tb = wt + d * .035 + fwd * .030
    rig(tube("thumb", [tb, tb + d * .024 + fwd * .012 + side * .012, tb + d * .045 + side * .030, tb + d * .050 + side * .046 - fwd * .012], [.013, .0125, .011, .008], SKIN, 8, 4), f"Hand_{sd}")
    if sd == "L":
        rig(tube("watch", [el.lerp(wt, .86), el.lerp(wt, .94)], .031, BLACK, 16), "Forearm_L")

# head: rings with a shaped face
rows = ((1.545, .046, .046, .000), (1.558, .052, .062, -.012), (1.575, .062, .078, -.010), (1.60, .070, .088, -.004), (1.63, .075, .092, 0), (1.66, .078, .094, .002), (1.69, .079, .095, .004), (1.72, .077, .093, .006), (1.75, .068, .083, .008), (1.775, .046, .058, .010), (1.787, .012, .016, .010))
hr = []
for z, w, d, y in rows:
    ring = []
    for a in np.linspace(0, 2 * math.pi, 32, endpoint=False):
        x, yy = w * math.cos(a), d * math.sin(a)
        front = max(0, -math.sin(a))
        sock = math.exp(-((z - 1.672) / .013) ** 2) * math.exp(-((abs(x) - .031) / .014) ** 2) * front
        cheek = math.exp(-((z - 1.635) / .018) ** 2) * math.exp(-((abs(x) - .040) / .018) ** 2) * front
        chin = math.exp(-((z - 1.567) / .012) ** 2) * math.exp(-(x / .022) ** 2) * front
        ring.append((x, y + yy + .010 * sock - .005 * cheek - .008 * chin, z))
    hr.append(ring)
rig(loft("head", hr, SKIN), "Head")
add(tube("neck", [(0, .015, 1.44), (0, .012, 1.50), (0, .006, 1.57)], [.055, .050, .049], SKIN, 18, 4), ["Chest", "Neck", "Head"])
rig(tube("nose", [(0, -.088, 1.680), (0, -.103, 1.655), (0, -.112, 1.638), (0, -.096, 1.628)], [.008, .0115, .0155, .010], SKIN, 12, 5), "Head")
for sx in (-1, 1):
    rig(ball("nostril", .009, (sx * .012, -.098, 1.634), SKIN), "Head")
    rig(ball("eye", .0135, (sx * .031, -.0755, 1.672), EYEW), "Head")
    rig(ball("iris", .0072, (sx * .031, -.0862, 1.672), EYEB, (1, .5, 1)), "Head")
    rig(tube("lid", [(sx * .014, -.084, 1.676), (sx * .031, -.0905, 1.684), (sx * .048, -.079, 1.676)], [.003, .0048, .003], SKIN, 8, 5), "Head")
    rig(tube("brow", [(sx * .012, -.0935, 1.695), (sx * .030, -.094, 1.703), (sx * .052, -.078, 1.695)], [.004, .0065, .003], HAIR, 8, 5), "Head")
    rig(tube("ear", [(sx * .076, .004, 1.690), (sx * .089, .014, 1.688), (sx * .090, .016, 1.660), (sx * .078, .004, 1.640)], [.007, .011, .010, .006], SKIN, 10, 5), "Head")
    rig(tube("moustache", [(0, -.104, 1.624), (sx * .018, -.101, 1.621), (sx * .036, -.084, 1.606)], [.008, .0085, .003], HAIR, 8, 5), "Head")
rig(tube("lips", [(-.022, -.086, 1.607), (0, -.0965, 1.606), (.022, -.086, 1.607)], [.002, .0055, .002], mat("Lips", (.45, .20, .16), .5), 8, 6), "Head")
# short beard hugging the jaw
beard = []
for k in range(17):
    a = math.pi * (1.0 + k / 16)
    beard.append((.071 * math.cos(a), -.004 + .083 * math.sin(a), 1.590 - .022 * abs(math.sin(a))))
rig(tube("beard", beard, [.004] + [.0145] * 15 + [.004], HAIR, 10), "Head")
rig(loft("hairback", [ering(z, w, d, y, 1, 24) for z, w, d, y in ((1.625, .066, .070, .024), (1.65, .079, .088, .014), (1.70, .084, .094, .012), (1.735, .083, .092, .012))], HAIR), "Head")
hat = lathe("hat", [(.150, 1.688), (.153, 1.691), (.128, 1.707), (.094, 1.722), (.090, 1.735), (.087, 1.775), (.078, 1.800), (.050, 1.813), (.004, 1.815)], HAT, 32)
for v in hat.data.vertices:
    v.co.y = v.co.y * 1.08 + .006
    r = math.hypot(v.co.x, v.co.y)
    if r > .10:
        v.co.z += .010 * math.cos(2 * math.atan2(v.co.y, v.co.x)) * -1
rig(hat, "Head")
rig(tube("hatband", [(.0925 * math.cos(a), .006 + .0995 * math.sin(a), 1.736) for a in np.linspace(0, 6.2832, 28)], .0065, PANTS, 8), "Head")
mesh = join(F, "Fisher")
bind(mesh, arm)
arm.location = (0, .15, .137)


# ------------------------------------------------------------------ posing
rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
upd = bpy.context.view_layer.update


def orient(name, q, loc=None):
    pb = arm.pose.bones[name]
    upd()
    head = Vector(loc) if loc is not None else pb.head.copy()
    pb.matrix = Matrix.Translation(head) @ (q @ rest[name].to_quaternion()).to_matrix().to_4x4()


def aim(name, d):
    r = (rest[name].to_3x3() @ Vector((0, 1, 0))).normalized()
    orient(name, r.rotation_difference(Vector(d).normalized()))


def ik(a, b, target, pole):
    upd()
    root = arm.pose.bones[a].head.copy()
    l1, l2 = arm.data.bones[a].length, arm.data.bones[b].length
    v = Vector(target) - root
    d = max(.05, min(v.length, (l1 + l2) * .995))
    v.normalize()
    ca = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d)
    p = Vector(pole)
    p = (p - v * p.dot(v)).normalized()
    elbow = root + v * l1 * ca + p * l1 * math.sqrt(max(0, 1 - ca * ca))
    aim(a, elbow - root)
    aim(b, root + v * d - elbow)
    return v


def pose(hip=(0, 0, 0), pitch=0, yaw=0, head=0, r=(-.17, -.36, 1.12), l=(.10, -.37, 1.08), rod=(0, -.87, .5), lhand=None):
    ex = Vector((1, 0, 0))
    ez = Vector((0, 0, 1))
    orient("Hips", Quaternion(ez, yaw * .3) @ Quaternion(ex, pitch * .2), Vector(J["hip"]) + Vector(hip))
    orient("Spine", Quaternion(ez, yaw * .6) @ Quaternion(ex, pitch * .6))
    orient("Chest", Quaternion(ez, yaw) @ Quaternion(ex, pitch))
    orient("Neck", Quaternion(ez, yaw * .5) @ Quaternion(ex, (pitch + head) * .5))
    orient("Head", Quaternion(ex, head))
    for sd, sx, t in (("R", -1, r), ("L", 1, l)):
        v = ik(f"UpperArm_{sd}", f"Forearm_{sd}", t, (sx * .75, .35, -.8))
        fa = (arm.pose.bones[f"Forearm_{sd}"].tail - arm.pose.bones[f"Forearm_{sd}"].head).normalized()
        aim(f"Hand_{sd}", lhand if (sd == "L" and lhand) else fa * .75 + Vector((-sx * .25, -.1, -.05)))
        an = Vector(J["an"])
        ik(f"Thigh_{sd}", f"Shin_{sd}", (sx * abs(an.x) * 1.25, an.y + (.07 if sd == "L" else -.03) * 0, an.z), (sx * .15, -1, 0))
        orient(f"Foot_{sd}", Quaternion(ez, sx * -.12))
    aim("Rod_Grip", rod)
    aim("Rod_Aim", rod)
    upd()


def mix(a, b, f):
    f = f * f * (3 - 2 * f)
    out = {}
    for k in a:
        out[k] = tuple(x + (y - x) * f for x, y in zip(a[k], b[k])) if hasattr(a[k], "__len__") else a[k] + (b[k] - a[k]) * f
    return out


def clip(name, frames, fn):
    new_action(arm, name)
    for f in range(0, frames + 1, 2):
        pose(**fn(f))
        key_pose(arm, f)
    stash(arm)


BASE = dict(hip=(0, 0, -.015), pitch=0.0, yaw=0.0, head=0.0, r=(-.13, -.33, 1.10), l=(.055, -.42, 1.10), rod=(.02, -.90, .44))


def idle(f):
    p = 2 * math.pi * f / 72
    b = {k: v for k, v in BASE.items()}
    s = math.sin(p)
    b.update(hip=(.008 * s, 0, -.018 + .004 * math.cos(p)), pitch=.015 * math.sin(p * 2), yaw=.03 * s, head=.03 * math.sin(p + 1), r=(-.13, -.33, 1.10 + .006 * math.sin(p * 2)), l=(.055, -.42, 1.10 + .006 * math.sin(p * 2)), rod=(.02, -.90, .44 + .015 * s))
    return b


BACK = dict(hip=(0, .03, -.03), pitch=-.12, yaw=.25, head=-.05, r=(-.20, -.06, 1.60), l=(-.02, -.16, 1.52), rod=(-.05, .62, .78))
WHIP = dict(hip=(0, -.05, -.05), pitch=.20, yaw=-.12, head=.02, r=(-.12, -.44, 1.36), l=(.05, -.42, 1.26), rod=(.02, -.93, .36))
FOLLOW = dict(hip=(0, -.05, -.05), pitch=.16, yaw=-.08, head=.02, r=(-.12, -.46, 1.24), l=(.06, -.44, 1.16), rod=(.02, -.985, .17))


def cast(f):
    ks = [(0, BASE), (14, BACK), (18, BACK), (24, WHIP), (30, FOLLOW), (44, BASE)]
    for (a, x), (b, y) in zip(ks, ks[1:]):
        if f <= b:
            if (a, b) == (18, 24):       # rod passes overhead during the whip
                m_ = mix(x, y, (f - a) / (b - a))
                g = (f - a) / (b - a)
                an = 2.25 - g * (2.25 - .37)
                m_["rod"] = (0, -math.cos(an), math.sin(an))
                return m_
            return mix(x, y, (f - a) / (b - a))
    return BASE


def reel(f):
    p = 2 * math.pi * f / 24
    s = math.sin(p)
    q = 2 * p
    rod = Vector((.02, -.70, .70 + .05 * s)).normalized()
    g = Vector((-.12, -.30 - .012 * s, 1.12 + .016 * s))
    hand = g + rod * .06 + Vector((.135, 0, -.055)) + Vector((0, .045 * math.cos(q), .045 * math.sin(q)))
    return dict(hip=(.010 * s, .055, -.075), pitch=-.17 - .025 * s, yaw=.05 * s, head=.02, r=tuple(g), l=tuple(hand), rod=tuple(rod), lhand=(-.75, -.55, -.10))


def happy(f):
    p = 2 * math.pi * f / 48
    b = abs(math.sin(p * 2))
    return dict(hip=(.02 * math.sin(p), 0, -.07 + .06 * b), pitch=-.08, yaw=.12 * math.sin(p), head=-.16, r=(-.36, -.28, 1.18 + .03 * b), l=(.32 + .03 * math.sin(p * 2), -.14, 1.80 + .10 * b), rod=(-.18, -.28, .94), lhand=(0, -.05, 1))


clip("Idle", 72, idle)
clip("Cast_Rod", 44, cast)
clip("Reeling_Tension", 24, reel)
clip("Catch_Celebrate", 48, happy)
export("Fisher_Boat.fbx", True)
if "--preview" in sys.argv:
    ad = arm.animation_data
    for i, (tr, fr) in enumerate((("Reeling_Tension", 6), ("Cast_Rod", 16), ("Catch_Celebrate", 6))):
        for t in ad.nla_tracks:
            t.mute = t.name != tr
        bpy.context.scene.frame_set(fr)
        if i == 0:
            preview("boat", (-3.6, -4.2, 2.7), (0, -.1, .65), (620, 470), 42, 10)
        elif i == 1:
            preview("fisher_cast", (-1.8, -2.3, 1.9), (0, 0, 1.15), (400, 470), 42, 10)
        else:
            preview("fisher_happy", (.8, -2.6, 1.8), (0, 0, 1.2), (400, 470), 42, 10)
