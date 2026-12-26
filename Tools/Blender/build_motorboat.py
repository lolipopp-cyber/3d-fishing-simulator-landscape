"""Motor_Boat.fbx: 7 m fibreglass centre-console boat. Bow faces Unity +Z, waterline at y = 0."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

reset()
GEL = mat("GelWhite", (.86, .88, .89), .2)
NAVY = mat("GelNavy", (.03, .10, .20), .2)
DECK = mat("WoodDeck", (.55, .38, .22), .7)
STEEL = mat("Steel", (.62, .64, .66), .28, .9)
BLACK = mat("PlasticBlack", (.03, .03, .035), .4)
RED = mat("PaintRed", (.62, .06, .05), .4)
WHITE = mat("PlasticWhite", (.88, .90, .92), .4)
BLUE = mat("CanvasBlue", (.10, .24, .42), .85)
GLASS = mat("ShopGlass", (.30, .42, .46), .08)
SCREEN = mat("SonarScreen", (.02, .20, .26), .2)
P = []
ST = 36
DY = .38                                     # deck height


def hp(t, f):
    """t: 0 bow .. 1 stern (y -3.7 .. 3.3), f: 0 keel .. 1 gunwale. Hard chine at f = .45."""
    b = 1.28 * math.sin(min(1, t * 1.35 + .02) * math.pi / 2) ** .8
    zs = .98 + .38 * (1 - t) ** 2
    zk = -.42 + .85 * max(0, 1 - t * 4.2) ** 2
    zc = -.12 + .75 * max(0, 1 - t * 3.0) ** 1.6
    if f < .45:
        g = f / .45
        x, z = b * .86 * g, zk + (zc - zk) * g
    else:
        g = (f - .45) / .55
        x, z = b * (.86 + .14 * g ** .7), zc + (zs - zc) * g
    return Vector((x, -3.7 + 7.0 * t - .55 * (1 - t) ** 3 * f, z))


for sg in (1, -1):
    for fs, m in (((0, .15, .3, .45), GEL), ((.45, .55, .64), NAVY), ((.64, .76, .88, 1), GEL)):
        V, F, UV = [], [], []
        K = len(fs)
        for i in range(ST + 1):
            V += [Vector((p.x * sg, p.y, p.z)) for p in (hp(i / ST, f) for f in fs)]
        for i in range(ST):
            for k in range(K - 1):
                q = [i * K + k, i * K + k + 1, (i + 1) * K + k + 1, (i + 1) * K + k]
                F.append(q)
                UV.append([(V[j].y, V[j].z) for j in q])
        o = obj_from("hull", V, F, m, True, UV)
        c = sum((p.normal.x * p.center.x for p in o.data.polygons))
        if c < 0:
            o.data.flip_normals()
        P.append(o)
    # inner liner and coaming
    V, F, UV = [], [], []
    for i in range(ST + 1):
        p = hp(i / ST, 1)
        ins = max(p.x - .17, .01)
        for x, z in ((p.x, p.z), (p.x - .02, p.z + .05), (ins, p.z + .05), (ins, p.z), (max(ins - .03, .005), DY)):
            V.append(Vector((max(x, .004) * sg, p.y + (.10 if i == 0 else 0), z)))
    for i in range(ST):
        for k in range(4):
            q = [i * 5 + k, i * 5 + k + 1, (i + 1) * 5 + k + 1, (i + 1) * 5 + k]
            F.append(q)
            UV.append([(V[j].y, V[j].z) for j in q])
    o = obj_from("liner", V, F, GEL, False, UV)
    top = max(o.data.polygons, key=lambda p: abs(p.normal.z))
    if top.normal.z < 0:
        o.data.flip_normals()
    P.append(o)
    P.append(tube("rub", [Vector((q.x * sg + .012 * sg, q.y, q.z - .03)) for q in (hp(i / 24, 1) for i in range(25))], .028, BLACK, 8, 2))
    rail = [Vector((max(q.x - .09, .05) * sg, q.y + .12, q.z + .38)) for q in (hp(i / 24, 1) for i in range(1, 13))]
    P.append(tube("bowrail", rail + [Vector((rail[-1].x, rail[-1].y + .25, rail[-1].z - .33))], .016, STEEL, 8, 2))
    for i in range(2, 12, 3):
        P.append(tube("stan", [rail[i], rail[i] - Vector((0, 0, .34))], .013, STEEL, 8))
    for y in (1.2, 2.5):                      # rod holders with spare rods
        q = hp((y + 3.7) / 7, 1)
        P.append(tube("holder", [(sg * (q.x - .09), y, q.z - .12), (sg * (q.x - .09), y + .05, q.z + .16)], .028, STEEL, 10))
        P.append(tube("rod", [(sg * (q.x - .09), y, q.z + .02), (sg * (q.x - .03), y + .22, q.z + .9), (sg * (q.x + .08), y + .60, q.z + 1.9)], [.014, .009, .003], mat("RodCarbon", (.03, .035, .05), .3), 8, 4))
    P.append(tube("cleat", [(sg * 1.12, 1.9, 1.10), (sg * 1.12, 2.10, 1.10)], .014, STEEL, 8))
# transom, deck, bow platform
tr = [hp(1, f) for f in (0, .2, .45, .6, .8, 1)]
ol = [Vector((p.x, 0, p.z)) for p in tr] + [Vector((-p.x, 0, p.z)) for p in reversed(tr[1:])]
P.append(loft("transom", [[p + Vector((0, y, 0)) for p in ol] for y in (3.22, 3.31)], GEL, True, False))
V, F, UV = [], [], []
for i in range(ST + 1):
    p = hp(i / ST, 1)
    x = max(p.x - .20, .004)
    V += [Vector((-x, p.y + (.1 if i == 0 else 0), DY)), Vector((x, p.y + (.1 if i == 0 else 0), DY))]
for i in range(ST):
    q = [i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2]
    F.append(q)
    UV.append([(V[j].x, V[j].y) for j in q])
o = obj_from("deck", V, F, DECK, False, UV)
if o.data.polygons[9].normal.z < 0:
    o.data.flip_normals()
P.append(o)
for i in range(1, 15):                         # caulking lines
    y = -2.7 + i * .42
    hw = max(hp((y + 3.7) / 7, 1).x - .21, .05)
    P.append(box("seam", (hw * 2, .010, .006), (0, y, DY + .002), material=BLACK, bevel=0, grain=0))
# console with wheel, windshield, and fish finder
P += [box("console", (.82, .62, .92), (0, .10, DY + .46), material=GEL, bevel=.06, seg=3), box("dash", (.80, .34, .10), (0, .26, DY + .96), (.45, 0, 0), BLACK, .02), box("conseat", (.70, .34, .40), (0, -.38, DY + .20), material=GEL, bevel=.05), box("cush", (.68, .34, .08), (0, -.38, DY + .44), material=BLUE, bevel=.03)]
P += [loft("shield", [[Vector((x, -.18 + .10 * abs(x) ** 2 * 4 * 0 + (0.18 if abs(x) > .36 else 0), DY + .92)), Vector((x * .9, -.02 + (0.18 if abs(x) > .36 else 0), DY + 1.38)), Vector((x * .9, -.01 + (0.18 if abs(x) > .36 else 0), DY + 1.38)), Vector((x, -.17 + (0.18 if abs(x) > .36 else 0), DY + .92))] for x in (-.40, -.34, 0, .34, .40)], GLASS, True, False)]
P += [box("finder", (.30, .05, .20), (.20, .20, DY + 1.12), (.25, 0, 0), BLACK, .015), box("screen", (.26, .012, .16), (.20, .228, DY + 1.122), (.25, 0, 0), SCREEN, .003)]
wc = Vector((-.12, .50, DY + .86))
wheel = [tube("rim", [(.19 * math.cos(a), .19 * math.sin(a), 0) for a in np.linspace(0, 6.2832, 29)], .015, BLACK, 8)] + [tube("sp", [(0, 0, -.02), (.185 * math.cos(a), .185 * math.sin(a), 0)], .010, STEEL, 6) for a in (0, 2.094, 4.189)] + [lathe("hub", [(.04, -.03), (.045, 0), (.03, .015), (.002, .018)], STEEL, 14)]
P += [move(q, wc, (-1.15, 0, 0)) for q in wheel]
P.append(tube("col", [wc, wc + Vector((0, -.16, -.06))], .022, STEEL, 8))
P += [tube("lever", [(.32, .34, DY + .98), (.33, .38, DY + 1.12)], [.012, .010], STEEL, 8), ball("knob", .028, (.33, .385, DY + 1.14), RED, seg=12)]
# T-top
for sx in (-.46, .46):
    P += [tube("post", [(sx, -.22, DY + .3), (sx, -.10, DY + 1.2), (sx * 1.1, -.05, DY + 2.02)], .022, STEEL, 8, 3), tube("post", [(sx, .42, DY + .02), (sx, .50, DY + 1.2), (sx * 1.1, .85, DY + 2.02)], .022, STEEL, 8, 3)]
P += [box("ttop", (1.5, 1.7, .07), (0, .35, DY + 2.06), material=NAVY, bevel=.03, seg=2), tube("ant", [(.6, .9, DY + 2.1), (.62, 1.0, DY + 3.5)], [.010, .004], WHITE, 6), ball("nav", .045, (0, -.45, DY + 2.14), mat("LanternGlow", (1, .72, .35), .3), seg=10)]
# helm seat, ice box, twin outboards
P += [tube("sp", [(0, 1.35, DY), (0, 1.35, DY + .5)], .05, STEEL, 12), box("seat", (.62, .42, .10), (0, 1.35, DY + .55), material=BLUE, bevel=.04), box("back", (.62, .09, .42), (0, 1.58, DY + .82), (-.12, 0, 0), BLUE, .04)]
P += [box("ice", (1.15, .55, .46), (0, 2.35, DY + .24), material=WHITE, bevel=.05, seg=3), box("icelid", (1.19, .59, .09), (0, 2.35, DY + .50), material=NAVY, bevel=.03), box("latch", (.10, .02, .08), (0, 2.05, DY + .44), material=STEEL, bevel=.005)]
for sx in (-.38, .38):
    cowl = []
    for z, w, d, y in ((0, .13, .20, 0), (.04, .165, .25, 0), (.20, .17, .27, .005), (.38, .15, .25, .01), (.47, .11, .19, .015), (.50, .05, .09, .02)):
        cowl.append([(w * math.copysign(abs(math.cos(a)) ** .7, math.cos(a)), y + d * math.copysign(abs(math.sin(a)) ** .7, math.sin(a)), z) for a in np.linspace(0, 6.2832, 24, endpoint=False)])
    P += [move(loft("cowl", cowl, WHITE), (sx, 3.62, .92)), move(loft("band", [[(x * 1.012, y * 1.012, .08) for x, y, z in cowl[1]], [(x * 1.012, y * 1.012, .16) for x, y, z in cowl[2]]], NAVY), (sx, 3.62, .92)),
          tube("leg", [(sx, 3.62, .95), (sx, 3.64, .3), (sx, 3.66, -.25), (sx, 3.68, -.62)], [.10, .075, .055, .045], WHITE, 14, 4, True, (.7, 1.5)), tube("gc", [(sx, 3.48, -.58), (sx, 3.58, -.58), (sx, 3.78, -.58), (sx, 3.90, -.58)], [.015, .06, .06, .03], WHITE, 14, 4),
          box("br", (.24, .30, .30), (sx, 3.42, .80), material=BLACK, bevel=.02)]
    for k in range(3):
        a = k * 2.0944
        c, s_ = math.cos(a), math.sin(a)
        P.append(tube("blade", [(sx + c * .03, 3.88, -.58 + s_ * .03), (sx + c * .11 - s_ * .02, 3.90, -.58 + s_ * .11 + c * .02), (sx + c * .19, 3.92, -.58 + s_ * .19)], [.02, .055, .02], STEEL, 10, 4, True, (.18, 1)))
join(P, "Boat")
export("Motor_Boat.fbx")
if "--preview" in sys.argv:
    preview("motorboat", (-5.6, -6.2, 3.4), (0, .1, .7), (640, 420), 42, 10)
