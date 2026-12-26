"""Fisher_Boat.fbx: clinker boat with outboard and cooler box."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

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

export("Fisher_Boat.fbx")
if "--preview" in sys.argv:
    preview("boat", (-3.6, -4.2, 2.7), (0, -.1, .45), (620, 470), 42, 10)
