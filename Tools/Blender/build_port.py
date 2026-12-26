"""Port_Buildings.fbx: fish market, tackle shop, fuel pump, and quay. Authored in world space like the environment."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

reset()
rs = np.random.RandomState(21)
U = lambda a, b: float(rs.uniform(a, b))
PAVE = mat("Concrete", (.55, .54, .51), .9)
WOOD = mat("DockWood", (.45, .36, .27), .85)
POST = mat("DockPile", (.32, .25, .19), .9)
WALL = mat("WallBlue", (.20, .42, .50), .8)
WALL2 = mat("WallCream", (.80, .72, .56), .8)
TRIM = mat("LighthouseWhite", (.88, .87, .83), .6)
ROOF = mat("RoofMetal", (.34, .38, .40), .45, .6)
ROOF2 = mat("RoofRed", (.50, .13, .08), .6)
TILE = mat("TileWhite", (.86, .90, .90), .25)
STEEL = mat("Steel", (.62, .64, .66), .28, .9)
IRON = mat("IronDark", (.09, .09, .10), .5, .7)
ICE = mat("Ice", (.80, .92, .98), .15)
FOAM = mat("PlasticWhite", (.88, .90, .92), .5)
BLUE = mat("PlasticBlue", (.05, .22, .50), .45)
RED = mat("PaintRed", (.62, .06, .05), .4)
BOARD = mat("Chalkboard", (.035, .055, .05), .9)
GLASS = mat("ShopGlass", (.30, .42, .46), .08)
GLOW = mat("LanternGlow", (1, .72, .35), .3)
ROPE = mat("Rope", (.66, .55, .36), .9)
CANVAS = mat("CanvasBlue", (.10, .24, .42), .85)
BRASS = mat("Brass", (.80, .56, .20), .3, .9)
CARBON = mat("RodCarbon", (.03, .035, .05), .3)
GY = .80                                   # paving height
W = lambda x, y, z: Vector((-x, -z, y))    # Unity -> Blender
S = lambda sx, sy, sz: (sx, sz, sy)        # Unity size -> Blender size


def bx(size, loc, m, bevel=.012, ry=0, grain=0, rx=0):
    return box("b", S(*size), W(*loc), (rx, 0, ry), m, bevel, 1, grain)


def col(name, size, loc):
    o = bx(size, loc, IRON, 0)
    o.name = "COL_" + name


def text(s, size, loc, m, face=0, extrude=.012):
    """Raised lettering. face: rotation about the vertical axis, 0 reads from +Z (the sea)."""
    c = bpy.data.curves.new("t", "FONT")
    c.body = s
    c.font = bpy.data.fonts.load(os.path.join(ROOT, "Assets", "Resources", "Fonts", "Poppins-SemiBold.ttf"), check_existing=True)
    c.size = size
    c.extrude = extrude
    c.align_x = "CENTER"
    c.align_y = "CENTER"
    c.resolution_u = 3
    o = bpy.data.objects.new("t", c)
    bpy.context.collection.objects.link(o)
    me = bpy.data.meshes.new_from_object(o)
    bpy.data.objects.remove(o)
    n = bpy.data.objects.new("text", me)
    bpy.context.collection.objects.link(n)
    me.materials.clear()
    me.materials.append(m)
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    return bake(n, Matrix.Translation(W(*loc)) @ Matrix.Rotation(face, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X"))


def gable(cx, cz, wx, dz, eave, rise, m, over=.6, along="x"):
    """Corrugated roof. Ridge runs along x or z."""
    out = []
    L = (wx if along == "x" else dz) + over * 2
    H = (dz if along == "x" else wx) / 2 + over
    n = int(L / .11)
    for sg in (1, -1):
        rings = []
        for i in range(n + 1):
            a = -L / 2 + L * i / n
            w = .018 * math.sin(i * math.pi / 2 * 1.0)
            pts = []
            for f in (0, 1):
                h = sg * (H * f)
                y = eave + rise * (1 - f * (1 + over / (H - over)) * (H - over) / H * 1.0) + w
                pts.append((a, y, h))
            (a0, y0, h0), (a1, y1, h1) = pts
            q = [(a0, y0 + .03, h0), (a1, y1 + .03, h1), (a1, y1, h1), (a0, y0, h0)]
            rings.append([W(cx + p[0], p[1], cz + p[2]) if along == "x" else W(cx + p[2], p[1], cz + p[0]) for p in q])
        o = loft("roof", rings, m, True, True)
        box_uv(o, 1 if along == "x" else 0, .5)
        out.append(o)
    cap = [(-L / 2, eave + rise + .05), (L / 2, eave + rise + .05)]
    out.append(tube("ridge", [W(cx + a, y, cz) if along == "x" else W(cx, y, cz + a) for a, y in cap], .07, m, 8))
    return out


def crate(x, y, z, m=WOOD, s=(.62, .34, .42), ry=0):
    o = []
    for k in range(3):
        for sg in (-1, 1):
            o.append(box("sl", (s[0], .018, s[1] / 3.6), (0, sg * s[2] / 2, (k + .5) * s[1] / 3), material=m, bevel=.004, seg=1, grain=0))
            o.append(box("sl", (.018, s[2], s[1] / 3.6), (sg * s[0] / 2, 0, (k + .5) * s[1] / 3), material=m, bevel=.004, seg=1, grain=1))
    o.append(box("fl", (s[0], s[2], .02), (0, 0, .015), material=m, bevel=0, grain=0))
    for a in (-1, 1):
        for b in (-1, 1):
            o.append(box("cn", (.035, .035, s[1]), (a * (s[0] / 2 - .02), b * (s[2] / 2 - .02), s[1] / 2), material=m, bevel=.003, seg=1, grain=2))
    return [move(q, W(x, y, z), (0, 0, ry)) for q in o]


def icebox(x, y, z, ry=0, m=FOAM, lid=BLUE, open_=False):
    o = [box("ib", (.86, .50, .42), (0, 0, .23), material=m, bevel=.04, seg=2)]
    if open_:
        o.append(iceheap(0, 0, .43, .74, .40, .05, None))
        o.append(box("lid", (.88, .52, .06), (0, .36, .28), (1.35, 0, 0), lid, .02))
    else:
        o.append(box("lid", (.88, .52, .07), (0, 0, .47), material=lid, bevel=.02))
    return [move(q, W(x, y, z), (0, 0, ry)) for q in o]


def iceheap(x, z, y, w, d, h, xf=W):
    """Crushed ice mound in a w by d tray."""
    nx, ny = int(w / .045), int(d / .045)
    V, F, UV = [], [], []
    for i in range(nx + 1):
        for j in range(ny + 1):
            u, v = i / nx, j / ny
            e = (math.sin(math.pi * u) * math.sin(math.pi * v)) ** .35 if 0 < u < 1 and 0 < v < 1 else 0
            p = (x + (u - .5) * w, y + e * h + U(-.012, .014) * (e > 0), z + (v - .5) * d)
            V.append(W(*p) if xf else Vector((p[0], p[2], p[1])))
    for i in range(nx):
        for j in range(ny):
            q = [i * (ny + 1) + j, i * (ny + 1) + j + 1, (i + 1) * (ny + 1) + j + 1, (i + 1) * (ny + 1) + j]
            F.append(q)
            UV.append([(V[k].x, V[k].y) for k in q])
    o = obj_from("ice", V, F, ICE, False, UV)
    if sum(p.normal.z for p in o.data.polygons) < 0:
        o.data.flip_normals()
    return o


# ------------------------------------------------------------------ quay
G = []
for i in range(9):
    for j in range(6):
        x, z = -20 + 4 * i + 2, -43.6 + 4.1 * j + 2.05
        G.append(bx((3.97, .30, 4.07), (x, GY - .15 + U(-.006, .006), z), PAVE, .02))
for x in np.arange(-19, 16, 2.4):
    if abs(x + 2.4) > 1.4:
        G.append(bx((2.36, .20, .24), (x, GY + .09, -19.15), POST, .02))
for x in (-9, 3.4, 9):
    G.append(lathe("boll", [(.19, 0), (.19, .04), (.12, .08), (.11, .30), (.19, .36), (.19, .42), (.05, .46), (.002, .46)], IRON, 18, W(x, GY, -20)))
join(G, "Port_Ground")
col("Ground", (36, 2, 24.8), (-2, GY - 1, -31.4))

# ------------------------------------------------------------------ fish market (x -19..-7, z -40..-26), open toward +x
M = []
mx, mz, wx, dz = -13, -33, 12, 13
for x in (-18.8, -13, -7.2):
    for z in (-39.3, -35.1, -30.9, -26.7):
        M.append(bx((.24, 3.3, .24), (x, GY + 1.65, z), TRIM, .02, grain=2))
        M.append(bx((.36, .30, .36), (x, GY + .15, z), WALL, .02))
        col("Post", (.3, 3, .3), (x, GY + 1.5, z))
for z in (-39.3, -35.1, -30.9, -26.7):
    M.append(bx((12.2, .22, .16), (mx, GY + 3.3, z), POST, .012, grain=0))
    M.append(bx((.12, 2.0, .12), (mx, GY + 4.3, z), POST, .012, grain=2))
    for sg in (-1, 1):
        M.append(tube("rafter", [W(mx + sg * 6.3, GY + 3.35, z), W(mx, GY + 5.35, z)], .07, POST, 6))
for x in (-18.8, -7.2):
    M.append(bx((.16, .22, 13.4), (x, GY + 3.42, mz), POST, .012, grain=1))
M += gable(mx, mz, wx, dz + .4, GY + 3.42, 2.0, ROOF, .8, "z")
# half walls at the back and side, tiled inside
M.append(bx((.16, 1.5, 13), (-18.95, GY + .75, mz), WALL, .015))
M.append(bx((12, 1.5, .16), (mx, GY + .75, -39.5), WALL, .015))
M.append(bx((.20, .10, 13), (-18.95, GY + 1.54, mz), TRIM, .015))
M.append(bx((12, .10, .20), (mx, GY + 1.54, -39.5), TRIM, .015))
col("WallA", (.3, 3, 13), (-18.95, GY + 1.5, mz))
col("WallB", (12, 3, .3), (mx, GY + 1.5, -39.5))
# gable boards and sign facing the plaza
sign = bx((.10, .95, 7.4), (-6.62, GY + 3.02, mz), WALL, .03)
M.append(sign)
M.append(bx((.06, 1.07, 7.52), (-6.68, GY + 3.02, mz), TRIM, .02))
M.append(text("PASAR IKAN", .52, (-6.55, GY + 3.14, mz), TRIM, math.pi / 2 * -1))
M.append(text("TEMPAT PELELANGAN IKAN", .20, (-6.55, GY + 2.76, mz), TRIM, math.pi / 2 * -1))
# tiled display tables with ice
for z in (-37.2, -34.8):
    for x in (-15.6, -11.2):
        M += [bx((3.4, .10, 1.25), (x, GY + .86, z), TILE, .015), bx((3.2, .78, 1.05), (x, GY + .42, z), TILE, .015)]
        for sz in (-.6, .6):
            M.append(bx((3.4, .10, .05), (x, GY + .95, z + sz), TILE, .01))
        for sx in (-1.68, 1.68):
            M.append(bx((.05, .10, 1.25), (x + sx, GY + .95, z), TILE, .01))
        M.append(iceheap(x, z, GY + .91, 3.3, 1.14, .075))
        col("Table", (3.4, 1, 1.3), (x, GY + .5, z))
# weighing counter by the plaza, vendor stands behind it (toward -x)
M += [bx((1.0, .08, 3.0), (-9.1, GY + .90, -30.4), TILE, .015), bx((.86, .86, 2.86), (-9.1, GY + .43, -30.4), WALL, .015), bx((1.04, .05, 3.04), (-9.1, GY + .945, -30.4), STEEL, .01)]
col("Counter", (1.0, 1, 3.0), (-9.1, GY + .5, -30.4))
sc = [bx((.52, .10, .46), (-9.05, GY + 1.03, -30.0), IRON, .02), bx((.62, .025, .56), (-9.05, GY + 1.12, -30.0), STEEL, .008)]
sc += [tube("pole", [W(-9.42, GY + 1.0, -30.0), W(-9.42, GY + 1.62, -30.0)], .022, STEEL, 10), bx((.05, .20, .34), (-9.40, GY + 1.70, -30.0), IRON, .02), bx((.012, .13, .27), (-9.37, GY + 1.70, -30.0), GLOW, .004)]
M += sc
# hanging spring scale over the tables
M += [tube("chain", [W(-13.4, GY + 3.2, -36), W(-13.4, GY + 2.5, -36)], .010, IRON, 6), move(lathe("dial", [(.002, -.03), (.17, -.03), (.18, 0), (.17, .03), (.002, .03)], TRIM, 24), W(-13.4, GY + 2.32, -36), (math.pi / 2, 0, 0)),
      tube("hook", [W(-13.4, GY + 2.15, -36), W(-13.4, GY + 1.98, -36), W(-13.34, GY + 1.93, -36), W(-13.30, GY + 1.99, -36)], .009, STEEL, 6, 3)]
# price board
M += [bx((.07, 1.75, 2.9), (-7.25, GY + 1.60, -35.6), BOARD, .01), bx((.10, .09, 3.06), (-7.25, GY + 2.50, -35.6), POST, .01), bx((.10, .09, 3.06), (-7.25, GY + .70, -35.6), POST, .01)]
for sz in (-1.49, 1.49):
    M += [bx((.10, 1.9, .09), (-7.25, GY + 1.60, -35.6 + sz), POST, .01, grain=2), bx((.08, .75, .08), (-7.25, GY + .35, -35.6 + sz), POST, .01, grain=2)]
col("Board", (.3, 2, 3.1), (-7.25, GY + 1, -35.6))
M += icebox(-10.4, GY, -27.6) + icebox(-11.5, GY, -27.5, .1, FOAM, RED) + icebox(-12.8, GY, -27.7, -.1, BLUE, FOAM, True) + icebox(-10.95, GY + .52, -27.55, .05)
M += crate(-17.6, GY, -28.2) + crate(-17.5, GY + .35, -28.25, ry=.1) + crate(-16.8, GY, -28.1, BLUE, ry=-.1)
col("Boxes", (3.6, 1, .9), (-11.6, GY + .5, -27.6))
col("Crates", (1.6, 1, .6), (-17.2, GY + .5, -28.2))
for x, z in ((-13, -31), (-13, -36)):
    M += [tube("cord", [W(x, GY + 5.0, z), W(x, GY + 2.95, z)], .008, IRON, 5), lathe("shade", [(.26, 2.72), (.24, 2.76), (.08, 2.95), (.03, 3.0)], WALL, 20, W(x, GY, z), cap=False), ball("bulb", .07, W(x, GY + 2.76, z), GLOW, seg=12)]
join(M, "Fish_Market")

# ------------------------------------------------------------------ tackle shop (x 4..14, z -39..-31), front faces +z
T = []
tx, tz, tw, td, th = 9, -35.5, 9.5, 7, 3.2
for i in range(int(th / .20)):             # clapboards
    y = GY + .10 + i * .20
    for sg in (-1, 1):
        T.append(bx((.05, .215, td), (tx + sg * tw / 2, y, tz), WALL2, .006, grain=1))
    T.append(bx((tw, .215, .05), (tx, y, tz - td / 2), WALL2, .006))
    if y > GY + 2.5:
        T.append(bx((tw, .215, .05), (tx, y, tz + td / 2), WALL2, .006))
    else:
        T.append(bx((1.1, .215, .05), (tx - tw / 2 + .55, y, tz + td / 2), WALL2, .006))
        T.append(bx((1.1, .215, .05), (tx + tw / 2 - .55, y, tz + td / 2), WALL2, .006))
for sx in (-1, 1):
    for sz in (-1, 1):
        T.append(bx((.16, th, .16), (tx + sx * tw / 2, GY + th / 2, tz + sz * td / 2), TRIM, .015, grain=2))
for sg in (-1, 1):                         # gable ends
    T.append(loft("gab", [[W(tx + sg * tw / 2 + e, GY + th, tz - td / 2), W(tx + sg * tw / 2 + e, GY + th + 1.75, tz), W(tx + sg * tw / 2 + e, GY + th, tz + td / 2)] for e in (-.03, .03)], WALL2, True, False))
T += gable(tx, tz, tw, td, GY + th, 1.95, ROOF2, .55, "x")
T.append(bx((tw - .1, .06, td - .1), (tx, GY + .03, tz), WOOD, .005))
# open front: counter in the middle, display windows on both sides
f = tz + td / 2
T += [bx((3.0, .07, .80), (tx, GY + 1.02, f - .1), WOOD, .015), bx((2.8, 1.0, .10), (tx, GY + .5, f + .12), WALL, .015)]
for k in range(9):
    T.append(bx((.02, .92, .115), (tx - 1.25 + k * .3125, GY + .5, f + .125), TRIM, .004, grain=2))
for sg in (-1, 1):
    wxc = tx + sg * 2.58
    T += [bx((2.0, .9, .10), (wxc, GY + .45, f), WALL, .012), bx((1.86, 1.45, .02), (wxc, GY + 1.65, f), GLASS, .003), bx((2.1, .09, .20), (wxc, GY + .92, f + .03), TRIM, .012), bx((2.1, .10, .14), (wxc, GY + 2.42, f), TRIM, .012)]
    for e in (-1, 0, 1):
        T.append(bx((.08 if e else .05, 1.5, .12), (wxc + e * .98, GY + 1.66, f), TRIM, .008, grain=2))
# scalloped awning
aw = []
n = 32
for i in range(n + 1):
    x = tx - 4.6 + 9.2 * i / n
    q = [(GY + 2.95, f + .05), (GY + 2.72, f + .75), (GY + 2.42, f + 1.45), (GY + 2.18 - .06 * abs(math.sin(i * math.pi / 4)), f + 1.47)]
    aw.append([W(x, y, z) for y, z in q] + [W(x, y - .012, z - .008) for y, z in reversed(q)])
for i in range(0, n, 4):
    T.append(loft("awn", aw[i:i + 5], CANVAS if (i // 4) % 2 else FOAM, True, True))
for sg in (-1, 1):
    T.append(tube("awarm", [W(tx + sg * 4.55, GY + 2.2, f + .05), W(tx + sg * 4.55, GY + 2.42, f + 1.42)], .018, IRON, 6))
T += [bx((6.6, .85, .10), (tx, GY + 3.62, f + .42), WALL, .03), bx((6.72, .97, .06), (tx, GY + 3.62, f + .38), TRIM, .02), text("TOKO ALAT PANCING", .44, (tx, GY + 3.62, f + .49), TRIM, 0)]
for sg in (-1, 1):
    T.append(tube("stay", [W(tx + sg * 2.8, GY + 3.3, f + .4), W(tx + sg * 2.8, GY + 3.2, f)], .03, IRON, 6))
# rods on the back wall, shelves, reels, and lures
for k in range(13):
    x = tx - 3.7 + k * .62
    T.append(tube("rod", [W(x, GY + .55, tz - td / 2 + .16), W(x + .05, GY + 2.95, tz - td / 2 + .12)], [.013, .003], [CARBON, RED, CANVAS, BRASS][k % 4], 6, 2))
    T.append(tube("cork", [W(x, GY + .55, tz - td / 2 + .16), W(x + .008, GY + .95, tz - td / 2 + .155)], .018, mat("Cork", (.70, .52, .33), .85), 8))
    T.append(tube("reel", [W(x - .04, GY + .88, tz - td / 2 + .22), W(x + .06, GY + .88, tz - td / 2 + .22)], .035, STEEL, 10))
T.append(bx((8.4, .06, .10), (tx, GY + 1.5, tz - td / 2 + .1), POST, .01))
for sg in (-1, 1):
    for y in (.6, 1.15, 1.7):
        T.append(bx((.36, .035, 4.6), (tx + sg * 4.45, GY + y, tz - .4), WOOD, .006, grain=1))
        for k in range(8):
            h = U(.12, .26)
            T.append(bx((.2, h, U(.2, .36)), (tx + sg * 4.45, GY + y + .02 + h / 2, tz - 2.4 + k * .56), [BLUE, RED, FOAM, WOOD, WALL][int(U(0, 4.99))], .012))
for k in range(9):
    T.append(tube("lure", [W(tx + 1.0 + k * .045, GY + 1.09, f - .22), W(tx + 1.0 + k * .045, GY + 1.09, f - .12)], [.012, .006], [RED, BRASS, STEEL, BLUE][k % 4], 8))
T += [bx((.30, .26, .26), (tx - .95, GY + 1.18, f - .15), RED, .03), bx((.24, .10, .05), (tx - .95, GY + 1.36, f - .05), IRON, .01)]
# bait tank with live shrimp, barrels, and nets outside
T += [bx((1.3, .55, .7), (tx + 3.4, GY + .55, f + .75), GLASS, .02), bx((1.36, .30, .76), (tx + 3.4, GY + .15, f + .75), IRON, .02), bx((1.36, .05, .76), (tx + 3.4, GY + .84, f + .75), STEEL, .01)]
for x, z in ((tx - 4.0, f + .8), (tx - 3.35, f + .65)):
    T.append(lathe("barrel", [(.22, 0), (.27, .2), (.29, .42), (.27, .64), (.22, .84), (.20, .82), (.002, .80)], POST, 20, W(x, GY, z)))
    for y in (.12, .72):
        T.append(lathe("hoop", [(.262, y - .02), (.268, y), (.262, y + .02)], IRON, 20, W(x, GY, z), cap=False))
join(T, "Tackle_Shop")
col("Shop", (tw, 4, td), (tx, GY + 2, tz))
col("Bait", (1.4, 1, .8), (tx + 3.4, GY + .5, f + .75))
col("Barrels", (1.3, 1, .7), (tx - 3.7, GY + .5, f + .75))

# ------------------------------------------------------------------ fuel station on the quay edge
P = [bx((1.2, .14, .9), (1.6, GY + .07, -21), PAVE, .02), bx((.62, 1.35, .44), (1.6, GY + .82, -21), RED, .04), bx((.66, .34, .48), (1.6, GY + 1.66, -21), TRIM, .04),
     bx((.46, .22, .02), (1.6, GY + 1.20, -20.77), BOARD, .005), text("BENSIN", .125, (1.6, GY + 1.66, -20.75), RED, 0, .006), bx((.10, .24, .12), (1.98, GY + 1.0, -21), IRON, .02)]
P.append(tube("hose", [W(1.94, GY + .55, -21), W(2.25, GY + .22, -20.9), W(2.34, GY + .55, -20.9), W(2.05, GY + 1.02, -20.95)], .018, IRON, 8, 8))
P.append(tube("nozzle", [W(2.04, GY + 1.02, -20.95), W(2.03, GY + 1.16, -20.88), W(2.03, GY + 1.20, -20.76)], [.028, .022, .012], STEEL, 8, 3))
for x in (3.1, 3.75):
    P.append(lathe("drum", [(.28, 0), (.29, .02), (.28, .29), (.295, .31), (.28, .33), (.28, .60), (.295, .62), (.28, .64), (.29, .88), (.27, .87), (.002, .87)], BLUE, 24, W(x, GY, -21.1)))
join(P, "Fuel_Station")
col("Pump", (1.2, 2, .9), (1.6, GY + 1, -21))
col("Drums", (1.3, 1, .65), (3.42, GY + .5, -21.1))

# ------------------------------------------------------------------ lamps, nets, small props
for n_, (x, z) in enumerate(((-5.3, -24.0), (3.0, -28.5), (-4.6, -39.5))):
    L = [lathe("foot", [(.16, 0), (.15, .10), (.06, .22), (.05, .3)], IRON, 14, W(x, GY, z)), tube("pole", [W(x, GY + .2, z), W(x, GY + 3.4, z)], [.05, .035], IRON, 10),
         tube("arm", [W(x, GY + 3.3, z), W(x, GY + 3.62, z), W(x + .30, GY + 3.70, z), W(x + .52, GY + 3.55, z)], .020, IRON, 8, 5),
         lathe("shade", [(.24, 3.38), (.21, 3.44), (.07, 3.55), (.02, 3.58)], IRON, 20, W(x + .52, GY, z), cap=False), ball("bulb", .085, W(x + .52, GY + 3.40, z), GLOW, seg=12)]
    join(L, f"PortLamp{n_}")
    col("Lamp", (.25, 3, .25), (x, GY + 1.5, z))
N = []
for k, (x, z) in enumerate(((-15.5, -21.8), (12.2, -22.4))):      # drying nets on racks
    for sx in (-1.5, 1.5):
        N.append(tube("np", [W(x + sx, GY, z), W(x + sx, GY + 1.9, z)], .05, POST, 8))
    N.append(tube("nb", [W(x - 1.8, GY + 1.85, z), W(x + 1.8, GY + 1.85, z)], .035, POST, 8))
    for i in range(25):
        u = i / 24
        X = x - 1.45 + 2.9 * u
        N.append(tube("s", [W(X, GY + 1.86, z + .04), W(X + .05 * math.sin(i), GY + 1.0, z + .10 + .04 * math.sin(i * 1.7)), W(X, GY + .32 + .12 * math.sin(u * 9 + k), z + .16)], .006, CANVAS, 4, 3))
    for j in range(11):
        N.append(tube("s", [W(x - 1.45 + 2.9 * u, GY + 1.75 - j * .13 - .05 * math.sin(u * 9 + k) * j / 10, z + .05 + .01 * j + .03 * math.sin(u * 24 * 1.7) * j / 10) for u in np.linspace(0, 1, 13)], .006, CANVAS, 4))
    for i in range(8):
        N.append(ball("float", .055, W(x - 1.4 + i * .4, GY + .34 + .12 * math.sin(i / 7 * 9 + k), z + .17), RED, (1.3, 1, 1), 10))
    col("Net", (3.4, 2, .3), (x, GY + 1, z + .05))
N += crate(-7.6, GY, -21.2, ry=.2) + crate(-7.5, GY + .35, -21.2, ry=.05) + crate(-6.8, GY, -21.0, BLUE, ry=-.3)
col("Crates2", (1.5, 1, .7), (-7.2, GY + .5, -21.1))
bench = lambda x, z: [bx((1.7, .05, .13), (x, GY + .46, z + e), WOOD, .01) for e in (-.15, 0, .15)] + [bx((1.7, .12, .04), (x, GY + y, z - .27), WOOD, .01) for y in (.68, .85)] + [bx((.06, .46, .40), (x + s, GY + .23, z), IRON, .01) for s in (-.7, .7)] + [bx((.06, .5, .04), (x + s, GY + .7, z - .25), IRON, .01) for s in (-.7, .7)]
N += bench(-1.0, -41.5)
col("Bench", (1.7, 1, .5), (-1, GY + .5, -41.5))
join(N, "Port_Props")

export("Port_Buildings.fbx")
if "--preview" in sys.argv:
    for o in bpy.data.objects:
        o.hide_render = o.name.startswith("COL_")
    w = bpy.data.meshes.new("w")
    w.from_pydata([(-60, 0, .7), (60, 0, .7), (60, 80, .7), (-60, 80, .7)], [], [(0, 1, 2, 3)])
    w.materials.append(mat("snd", (.7, .6, .42), .9))
    bpy.context.collection.objects.link(bpy.data.objects.new("w", w))
    preview("port", W(-1.5, 4.2, -13), W(-1.0, 2.0, -34), (760, 430), 24, 8)
    sc_ = bpy.context.scene
    for nm, a, b in (("port_market", (-2.2, 2.9, -27.5), (-11, 1.9, -33)), ("port_shop", (4.8, 2.6, -25.6), (9.5, 2.1, -34))):
        co = sc_.camera
        co.location = W(*a)
        co.rotation_euler = (W(*b) - W(*a)).to_track_quat("-Z", "Y").to_euler()
        sc_.render.filepath = os.path.join(PREVIEW, nm + ".png")
        bpy.ops.render.render(write_still=True)
