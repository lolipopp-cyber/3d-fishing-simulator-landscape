"""Fishing_Environment.fbx, authored in world space: Unity (x, y, z) = Blender (-x, z, -y). Water is z = 0."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

reset()
rs = np.random.RandomState(7)
U = lambda a, b: float(rs.uniform(a, b))
PLANK = mat("DockWood", (.45, .36, .27), .85)
PILE = mat("DockPile", (.32, .25, .19), .9)
ROCK = mat("Rock", (.33, .32, .30), .7)
SAND = mat("Sand", (.76, .66, .47), .95)
GRASS = mat("Grass", (.24, .36, .13), .95)
BARK = mat("Bark", (.40, .31, .22), .9)
PALM = mat("PalmLeaf", (.16, .34, .09), .55)
PINE = mat("PineLeaf", (.07, .20, .09), .8)
ROPE = mat("Rope", (.66, .55, .36), .9)
STEEL = mat("Steel", (.62, .64, .66), .28, .9)
IRON = mat("IronDark", (.09, .09, .10), .5, .7)
WHITE = mat("LighthouseWhite", (.88, .87, .83), .6)
RED = mat("PaintRed", (.62, .06, .05), .4)
GLOW = mat("LanternGlow", (1, .72, .35), .3)
GLASS = mat("LighthouseGlow", (1, .9, .65), .2)
CANVAS = mat("CanvasBlue", (.10, .24, .42), .85)
HILL = mat("Hills", (.20, .30, .20), 1)


def world(x, y, z):          # Unity -> Blender
    return Vector((-x, -z, y))


# ------------------------------------------------------------------ dock (Unity x -3.6..-1.5, z -19..3)
D = []
z = -19.0
i = 0
while z < 3.0:
    w = U(.17, .21)
    over = U(-.05, .05)
    D.append(box(f"plank{i}", (2.15 + U(-.06, .10), w, .045), world(-2.55 + over, .78 + U(-.006, .006), z + w / 2), (U(-.012, .012), U(-.008, .008), U(-.012, .012)), PLANK, .007, 1, grain=0))
    for sx in (-.85, .85):       # nail heads
        D.append(lathe("nail", [(.007, 0), (.006, .003), (.001, .004)], IRON, 6, world(-2.55 + sx, .804, z + w / 2)))
    z += w + U(.008, .022)
    i += 1
for x in (-3.4, -2.55, -1.7):
    D.append(box(f"beam{x}", (.13, 22, .17), world(x, .665, -8), material=PILE, bevel=.012))
k = 0
for z in np.arange(-18, 3.1, 3.4):
    D.append(box(f"cross{k}", (2.3, .15, .16), world(-2.55, .51, z), material=PILE, bevel=.012, grain=0))
    for x in (-3.62, -1.48):
        h = 1.30 + U(0, .25) if (k % 2 == 0) else .72
        prof = [(.125, -4.2), (.13, -1), (.135, -.25), (.128, .0), (.118, .25), (.112, h - .05), (.095, h), (.02, h + .012)]
        p = lathe("pile", prof, PILE, 14, world(x, 0, z), wobble=.12, seed=k + x)
        D.append(move(p, (0, 0, 0)))
        if h > 1:
            for q in range(4):     # rope lashing
                D.append(tube("lash", [world(x + .128 * math.cos(a), h - .22 + q * .024 + .004 * math.sin(a), z + .128 * math.sin(a)) for a in np.linspace(0, 6.2832, 18)], .0125, ROPE, 6))
    a, b = world(-3.5, -.1, z), world(-1.6, .48, z)
    D.append(tube("brace", [a, b], .045, PILE, 8))
    k += 1
# sagging handrail rope on the far side
tops = [(-3.62, z) for z in np.arange(-18, 3.1, 6.8)]
for (x0, z0), (x1, z1) in zip(tops, tops[1:]):
    D.append(tube("railrope", [world(x0, 1.18 - .34 * math.sin(math.pi * t), z0 + (z1 - z0) * t) for t in np.linspace(0, 1, 14)], .017, ROPE, 7))
# mooring lines to the boat, cleats, ladder
M = []
M.append(tube("moor", [world(-1.5, .84, 1.9), world(-1.15, .62, 1.95), world(-.75, .78, 1.85)], .013, ROPE, 7, 8))
M.append(tube("moor", [world(-1.5, .84, -1.6), world(-1.2, .60, -1.6), world(-.84, .67, -1.55)], .013, ROPE, 7, 8))
for z in (1.9, -1.6):
    D.append(tube("cleat", [world(-1.72, .87, z - .10), world(-1.72, .86, z), world(-1.72, .87, z + .10)], [.008, .014, .008], IRON, 8, 4))
    D.append(tube("cleatbase", [world(-1.72, .80, z), world(-1.72, .86, z)], .017, IRON, 8))
for dz in (-.2, .2):
    D.append(tube("ladder", [world(-1.40, 1.15, -5 + dz), world(-1.40, -1.2, -5 + dz)], .022, STEEL, 8))
for y in np.arange(-1.0, .9, .3):
    D.append(tube("rung", [world(-1.40, y, -5.2), world(-1.40, y, -4.8)], .016, STEEL, 8))
join(D, "Dock")
join(M, "Mooring")

# lantern posts
for n, z in enumerate((1.2, -5.6, -12.4)):
    x = -3.55
    L = [tube("post", [world(x, .7, z), world(x, 2.6, z), world(x + .06, 2.86, z), world(x + .28, 2.93, z), world(x + .40, 2.86, z)], [.052, .042, .034, .026, .018], PILE, 10, 5),
         tube("chain", [world(x + .40, 2.87, z), world(x + .40, 2.70, z)], .006, IRON, 6),
         lathe("cap", [(.115, 2.60), (.120, 2.605), (.055, 2.67), (.018, 2.70), (.010, 2.715)], IRON, 16, world(x + .40, 0, z)),
         lathe("base", [(.088, 2.350), (.095, 2.355), (.095, 2.375), (.075, 2.385)], IRON, 16, world(x + .40, 0, z))]
    for q in range(4):
        a = q * math.pi / 2 + .785
        L.append(tube("bar", [world(x + .40 + .080 * math.cos(a), 2.37, z + .080 * math.sin(a)), world(x + .40 + .092 * math.cos(a), 2.61, z + .092 * math.sin(a))], .0055, IRON, 6))
    L.append(lathe("flame", [(.040, 2.385), (.062, 2.42), (.066, 2.50), (.050, 2.57), (.02, 2.60)], GLOW, 16, world(x + .40, 0, z)))
    join(L, f"Lantern{n}")

# ------------------------------------------------------------------ bucket and folding chair
B = [lathe("bucket", [(.115, 0), (.120, .004), (.150, .265), (.158, .270), (.158, .282), (.148, .282), (.143, .262), (.112, .016), (.002, .014)], STEEL, 28),
     lathe("water", [(.137, .215), (.002, .216)], mat("BucketWater", (.12, .25, .28), .08), 28)]
for zz in (.09, .19):
    r = .120 + (.150 - .120) * zz / .265 + .002
    B.append(tube("hoop", [(r * math.cos(a), r * math.sin(a), zz) for a in np.linspace(0, 6.2832, 28)], .004, STEEL, 6))
B.append(tube("bail", [(-.155, 0, .262), (-.150, .06, .20), (-.09, .150, .155), (0, .178, .140), (.09, .150, .155), (.150, .06, .20), (.155, 0, .262)], .0045, STEEL, 6, 5))
move(join(B, "Bucket"), world(-2.05, .803, .55))
C = []
for sx in (-1, 1):
    x = sx * .25
    C += [tube("legA", [(x, -.24, 0), (x, .20, .46), (x, .27, .60)], .0125, STEEL, 8, 4), tube("legB", [(x * .94, .24, 0), (x * .94, -.22, .46)], .0125, STEEL, 8, 4),
          tube("back", [(x, .16, .42), (x, .26, .66), (x, .31, .92)], .0125, STEEL, 8, 4), tube("armrest", [(x * 1.06, -.22, .64), (x * 1.06, .24, .66)], .020, PLANK, 10, 3, True, (1.3, .6)),
          tube("armpost", [(x, -.20, .45), (x * 1.06, -.20, .64)], .010, STEEL, 8)]
for y in (-.24, .24):
    C.append(tube("bar", [(-.25, y, .02), (.25, y, .02)], .011, STEEL, 8))
def cloth(nm, a, b, sag):
    rings = []
    for t in np.linspace(0, 1, 9):
        p = Vector(a).lerp(Vector(b), t)
        s_ = -sag * math.sin(math.pi * t)
        d = (Vector(b) - Vector(a)).normalized()
        nrm = Vector((1, 0, 0)).cross(d)
        nrm = nrm if nrm.z > 0 or abs(nrm.z) < .3 else -nrm
        top = [p + Vector((x, 0, 0)) + nrm * (s_ - .012 * math.cos(x * 5)) for x in np.linspace(-.245, .245, 9)]
        rings.append(top + [q - nrm * .005 for q in reversed(top)])
    return loft(nm, rings, CANVAS)
C += [cloth("seat", (0, -.22, .465), (0, .19, .455), .035), cloth("backrest", (0, .215, .56), (0, .305, .90), .02)]
move(join(C, "Folding_Chair"), world(-2.75, .803, -.75), (0, 0, .25))
# creel basket and a spare rod leaning on the post
E = [lathe("creel", [(.15, 0), (.17, .02), (.185, .12), (.17, .21), (.15, .225)], ROPE, 24), lathe("creellid", [(.155, .226), (.16, .235), (.10, .255), (.01, .26)], ROPE, 24)]
for q in range(9):
    E.append(tube("weave", [((.168 + .017 * math.sin(math.pi * q / 9)) * math.cos(a) * (1 + .012 * math.cos(a * 12 + q * math.pi)), (.168 + .017 * math.sin(math.pi * q / 9)) * math.sin(a) * (1 + .012 * math.cos(a * 12 + q * math.pi)), .02 + q * .023) for a in np.linspace(0, 6.2832, 49)], .0085, ROPE, 5))
move(join(E, "Creel"), world(-3.15, .803, .35))
join([tube("spare", [world(-3.30, .82, 1.35), world(-3.50, 2.9, 1.15)], [.010, .002], IRON, 8, 4), tube("sparegrip", [world(-3.30, .82, 1.35), world(-3.33, 1.12, 1.32)], .015, mat("Cork", (.70, .52, .33), .85), 10)], "Spare_Rod")


# ------------------------------------------------------------------ terrain
PORT = True
inside = lambda x, z, m=1.5: -22 - m < x < 18 + m and -48 - m < z < -18.5 + m


def height(x, z):
    """Unity coordinates. Shoreline curves around z = -15, islet carries the lighthouse."""
    nz = noise.fractal(Vector((x * .03, z * .03, 1.3)), 1, 2, 4)
    s = -14.5 + 4.0 * math.sin(x * .045) + 3.0 * nz - .0022 * x * x * .8 - z
    if s > 0:
        h = 1.9 * (1 - math.exp(-s * .085)) + max(0, s - 14) * .11 + nz * min(1, s * .05) * 1.5
    else:
        h = -5.5 * (1 - math.exp(s * .07)) - min(14, max(0, -s - 38) * .16)
    if PORT:
        out = math.hypot(max(0, -22 - x, x - 18), max(0, -46 - z, z + 20))
        k = max(0, 1 - out / 6)
        h += (.74 - h) * k * k * (3 - 2 * k)
    d = math.hypot((x - 34), (z - 92) * 1.15)
    isl = 4.6 * math.exp(-(d / 13.5) ** 2) - .9 + noise.fractal(Vector((x * .11, z * .11, 7)), 1, 2, 4) * 1.0
    return max(h, isl) if d < 30 else h


def terrain(nm, x0, x1, z0, z1, nx, nz_, grass=True):
    verts, faces, uvs, mats = [], [], [], []
    for a in range(nx + 1):
        for b in range(nz_ + 1):
            x, z = x0 + (x1 - x0) * a / nx, z0 + (z1 - z0) * b / nz_
            verts.append(world(x, height(x, z), z))
    for a in range(nx):
        for b in range(nz_):
            q = [(a, b), (a, b + 1), (a + 1, b + 1), (a + 1, b)]
            idx = [i * (nz_ + 1) + j for i, j in q]
            faces.append(idx)
            uvs.append([(verts[i].x * .25, verts[i].y * .25) for i in idx])
            c = sum((verts[i] for i in idx), Vector()) / 4
            mats.append(1 if grass and c.z > 1.75 + .9 * noise.noise(Vector((c.x * .35, c.y * .35, 0))) else 0)
    o = obj_from(nm, verts, faces, SAND, True, uvs)
    o.data.materials.append(GRASS if nm != "Islet" else GRASS)
    o.data.polygons.foreach_set("material_index", mats)
    fix_normals(o)
    if sum(p.normal.z for p in o.data.polygons) < 0:
        o.data.flip_normals()
    return o


terrain("Beach", -150, 150, -85, 84, 190, 106)
terrain("Islet", 6, 62, 64, 120, 60, 60)


# ------------------------------------------------------------------ rocks
def rock(nm, r, seed, sq=.68):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=4 if r > .8 else 3, radius=1)
    me = bpy.data.meshes.new(nm)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nm, me)
    bpy.context.collection.objects.link(o)
    me.materials.append(ROCK)
    R = np.random.RandomState(seed)
    # slice with random planes for angular facets, then roughen
    planes = [(Vector(R.normal(size=3)).normalized(), R.uniform(.55, .85)) for _ in range(9)]
    for v in me.vertices:
        for n_, d in planes:
            e = v.co.dot(n_) - d
            if e > 0:
                v.co -= n_ * e * .92
    displace(o, .16, 1.6, seed)
    displace(o, .035, 7, seed)
    bake(o, Matrix.Diagonal((r * R.uniform(.85, 1.25), r * R.uniform(.85, 1.25), r * sq * R.uniform(.8, 1.15), 1)))
    box_uv(o, 2, .5)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    return o


RK = []
for i in range(46):
    side = -1 if i % 2 else 1
    x = side * U(7, 42)
    z = -14.5 + 4.0 * math.sin(x * .045) - .0018 * x * x + U(-3, 7)
    r = U(.35, 1.7)
    if inside(x, z):
        continue
    o = rock(f"r{i}", r, 100 + i)
    RK.append(move(o, world(x, height(x, z) + r * .12, z), (0, 0, U(0, 6.28))))
for i, (x, z, r) in enumerate(((9.5, 6, 1.5), (11.5, 7.5, 1.0), (10.6, 4.4, .7), (-13, 13, 1.9), (-15.2, 11.8, 1.1), (-11.4, 14.6, .8), (22, 24, 2.4), (24.5, 22.5, 1.4))):
    RK.append(move(rock(f"sea{i}", r, 300 + i, 1.0), world(x, -r * .30, z), (0, 0, U(0, 6.28))))
join(RK, "Rocks")
RI = []
for i in range(34):
    a = U(0, 6.283)
    d = U(8.5, 17)
    x, z = 34 + d * math.cos(a), 92 + d * math.sin(a) / 1.15
    r = U(.7, 2.6)
    RI.append(move(rock(f"i{i}", r, 500 + i, .85), world(x, max(height(x, z), -.8) + r * .1, z), (0, 0, U(0, 6.28))))
join(RI, "Islet_Rocks")

# ------------------------------------------------------------------ lighthouse
cx, cz = 34, 92
gy = height(cx, cz) - .3
c = world(cx, gy, cz)
LH = [lathe("plinth", [(3.3, 0), (3.3, .9), (3.05, 1.05), (2.6, 1.1)], ROCK, 40, c)]
prev = 1.1
for i in range(5):
    r0, r1 = 2.45 - i * .24, 2.45 - (i + 1) * .24
    LH.append(lathe("band", [(r0, prev), (r1, prev + 2.5)], RED if i % 2 else WHITE, 40, c, cap=False))
    prev += 2.5
T = prev
LH.append(lathe("gallery", [(1.25, T - .35), (1.45, T - .15), (1.95, T), (1.98, T + .12), (1.2, T + .14)], WHITE, 40, c))
for k in range(20):
    a = k * math.pi / 10
    LH.append(tube("rail", [c + Vector((1.88 * math.cos(a), 1.88 * math.sin(a), T + .1)), c + Vector((1.88 * math.cos(a), 1.88 * math.sin(a), T + 1.05))], .025, IRON, 6))
for h in (.55, 1.05):
    LH.append(tube("railring", [c + Vector((1.88 * math.cos(a), 1.88 * math.sin(a), T + h)) for a in np.linspace(0, 6.2832, 41)], .028, IRON, 6))
for k in range(8):
    a = k * math.pi / 4
    LH.append(tube("mullion", [c + Vector((.98 * math.cos(a), .98 * math.sin(a), T + .1)), c + Vector((.98 * math.cos(a), .98 * math.sin(a), T + 1.75))], .04, IRON, 6))
LH.append(lathe("roof", [(1.25, T + 1.70), (1.28, T + 1.78), (.95, T + 2.15), (.45, T + 2.55), (.12, T + 2.72), (.12, T + 2.95), (.22, T + 3.05), (.12, T + 3.2), (.015, T + 3.3), (.012, T + 4.2)], RED, 32, c))
for k, h in enumerate((3.6, 6.2, 8.8, 11.2)):          # windows toward the player
    a = 1.57 + (.25 if k % 2 else -.2)
    r = 2.45 - (h - 1.1) / 2.5 * .24
    p = c + Vector((r * math.cos(a), r * math.sin(a), h))
    LH += [box(f"win{k}", (.55, .16, .95), p, (0, 0, a - math.pi / 2), WHITE, .04), box(f"pane{k}", (.38, .20, .74), p, (0, 0, a - math.pi / 2), IRON, .03)]
p = c + Vector((0, 2.42, 1.95))
LH += [box("doorframe", (1.25, .30, 2.0), p, (0, 0, 0), WHITE, .05), box("door", (.95, .40, 1.75), p - Vector((0, 0, .08)), (0, 0, 0), RED, .03)]
# keeper's cottage
hc = world(cx - 6.2, gy + .3, cz + .5)
LH += [box("cottage", (4.2, 3.2, 2.5), hc + Vector((0, 0, 1.2)), material=WHITE, bevel=.05), box("cdoor", (.9, .12, 1.75), hc + Vector((.6, 1.62, .95)), material=RED, bevel=.02), box("cwin", (.8, .12, .8), hc + Vector((-1.0, 1.62, 1.4)), material=IRON, bevel=.02)]
roof = [[hc + Vector((x, sy, sz)) for sy, sz in ((-1.95, 2.25), (0, 3.95), (1.95, 2.25), (1.85, 2.12), (0, 3.75), (-1.85, 2.12))] for x in (-2.4, 2.4)]
LH += [loft("croof", roof, RED, True, False), loft("gable", [[hc + Vector((x, sy, sz)) for sy, sz in ((-1.6, 2.4), (0, 3.78), (1.6, 2.4))] for x in (-2.08, 2.08)], WHITE, True, False), box("chimney", (.5, .5, 1.3), hc + Vector((1.2, -.5, 3.7)), material=ROCK, bevel=.03)]
join(LH, "Lighthouse")
join([lathe("lamp", [(.90, T + .14), (.92, T + .2), (.92, T + 1.68), (.90, T + 1.70)], GLASS, 24, c)], "Lighthouse_Lamp")


# ------------------------------------------------------------------ trees
def palm(nm, x, z, h, lean, az):
    base = world(x, height(x, z) - .25, z)
    d = Vector((math.cos(az), math.sin(az), 0))
    pts, rad = [], []
    for i in range(26):
        t = i / 25
        pts.append(base + d * lean * t ** 1.8 + Vector((0, 0, h * t)))
        rad.append((.21 - .10 * t + .13 * math.exp(-t * 14)) * (1 + (.055 if i % 2 else 0)))
    P = [tube("trunk", pts, rad, BARK, 12)]
    top = pts[-1]
    for k in range(5):
        a = k * 1.2566 + az
        P.append(ball("coconut", .125, top + Vector((.17 * math.cos(a), .17 * math.sin(a), -.16)), BARK, (1, 1, 1.12), 10))
    V, FC, UV = [], [], []
    for k in range(17):
        a = k * 2.399 + az
        el = 1.05 - 1.25 * (k / 16)
        ln = h * .24 + 1.25 + U(-.2, .2)
        fd = Vector((math.cos(a), math.sin(a), 0))
        sidev = Vector((-fd.y, fd.x, 0))
        spine = []
        ang, p = el, top.copy()
        for s in range(19):
            spine.append(p.copy())
            p += (fd * math.cos(ang) + Vector((0, 0, math.sin(ang)))) * ln / 18
            ang -= .105 + .02 * (s / 18)
        P.append(tube("rib", spine, [.026 * (1 - s / 19.5) for s in range(19)], PALM, 5))
        for s in range(2, 19):
            for q in (0, .5):
                if s + q > 18:
                    continue
                pp = spine[s].lerp(spine[min(s + 1, 18)], q)
                t = (s + q) / 18
                tan = (spine[s] - spine[s - 1]).normalized()
                up = sidev.cross(tan)
                up = up if up.z > 0 else -up
                ll = ln * .27 * math.sin(math.pi * min(1, t * .86 + .14)) ** .6 + .06
                for sg in (1, -1):
                    out = (sidev * sg * .86 + tan * .48).normalized()
                    w = tan * .034
                    m_ = pp + out * ll * .55 + Vector((0, 0, -.05 * ll)) + up * .02
                    e = pp + out * ll + Vector((0, 0, -.42 * ll))
                    b0 = len(V)
                    V += [pp - w * .6, pp + w * .6, m_ + w, m_ - w, e]
                    FC += [(b0, b0 + 1, b0 + 2, b0 + 3), (b0 + 3, b0 + 2, b0 + 4)]
                    UV += [[(0, 0), (.1, 0), (.1, .5), (0, .5)], [(0, .5), (.1, .5), (.05, 1)]]
    P.append(obj_from("leaves", V, FC, PALM, True, UV))
    return join(P, nm)


def pine(nm, x, z, h):
    base = world(x, height(x, z) - .2, z)
    P = [tube("trunk", [base, base + Vector((.05, 0, h * .5)), base + Vector((0, .04, h))], [.17 * h / 6, .10 * h / 6, .015], BARK, 9, 5)]
    V, FC, UV = [], [], []
    layers = 15
    for l in range(layers):
        t = l / (layers - 1)
        zc = h * (.16 + .82 * t)
        r = h * .27 * (1 - t) ** .85 + .10
        cnt = int(11 - 5 * t)
        for k in range(cnt):
            a = k * 6.2832 / cnt + l * 1.1 + U(-.15, .15)
            d = Vector((math.cos(a), math.sin(a), 0))
            s = Vector((-d.y, d.x, 0))
            rr = r * U(.82, 1.1)
            # drooping bough made from paired needle sprays
            for j in range(7):
                f0 = j / 7
                p0 = base + d * rr * f0 + Vector((0, 0, zc - rr * .30 * f0 ** 1.4))
                p1 = base + d * rr * min(1, f0 + .30) + Vector((0, 0, zc - rr * .30 * min(1, f0 + .30) ** 1.4))
                w = rr * .36 * (1 - f0 * .72)
                for sg in (1, -1):
                    b0 = len(V)
                    V += [p0, p1, p1.lerp(p0, .25) + s * sg * w + Vector((0, 0, -.16 * w)), p0.lerp(p1, .2) + s * sg * w * .55 + Vector((0, 0, -.05 * w))]
                    FC.append((b0, b0 + 1, b0 + 2, b0 + 3))
                    UV.append([(0, 0), (.5, 1), (1, .8), (.8, .1)])
    P.append(obj_from("needles", V, FC, PINE, True, UV))
    return join(P, nm)


for i, (x, z, h, ln) in enumerate(((21.5, -18.5, 7.2, 2.2), (25.8, -20.5, 8.6, 1.7), (-25.5, -18.8, 7.8, -2.4), (-29, -21, 6.6, 1.2), (31, -21, 7.5, 2.0), (-35, -23.5, 8.2, -1.8), (39, -24, 7.0, 1.0))):
    palm(f"Palm{i}", x, z, h, abs(ln), math.pi / 2 * -1 + (.5 if ln > 0 else 2.6))
for i in range(20):
    x = (-1 if i % 2 else 1) * U(8, 62)
    z = -31 - U(0, 24) - abs(x) * .12
    if inside(x, z, 3):
        z -= 24
    pine(f"Pine{i}", x, z, U(6, 11))
for i, (x, z) in enumerate(((41, 97), (43.5, 92.5), (28, 99))):
    pine(f"Islet_Pine{i}", x, z, 4.6 + i)

# beach grass tufts
V, FC, UV = [], [], []
for i in range(420):
    x, z = U(-45, 45), U(-36, -16)
    h = height(x, z)
    if h < 1.0 or inside(x, z):
        continue
    for k in range(9):
        a = U(0, 6.28)
        p = world(x + U(-.14, .14), h - .03, z + U(-.14, .14))
        d = Vector((math.cos(a), math.sin(a), 0))
        l = U(.28, .62)
        s = Vector((-d.y, d.x, 0)) * .012
        b0 = len(V)
        V += [p - s, p + s, p + s * .8 + d * l * .18 + Vector((0, 0, l * .6)), p - s * .8 + d * l * .18 + Vector((0, 0, l * .6)), p + d * l * .55 + Vector((0, 0, l * .95))]
        FC += [(b0, b0 + 1, b0 + 2, b0 + 3), (b0 + 3, b0 + 2, b0 + 4)]
        UV += [[(0, 0), (.1, 0), (.1, .5), (0, .5)], [(0, .5), (.1, .5), (.05, 1)]]
obj_from("Beach_Grass", V, FC, mat("GrassBlade", (.36, .44, .17), .8), True, UV)

# distant ridges on the horizon
for n, (rad_, hh, a0, a1, sd) in enumerate(((330, 42, .30, 1.10, 3), (380, 62, 2.05, 2.95, 9), (300, 38, 3.4, 6.0, 15))):
    V, FC, UV = [], [], []
    m_ = 90
    for i in range(m_ + 1):
        a = a0 + (a1 - a0) * i / m_
        env = math.sin(math.pi * i / m_) ** .6
        for j in range(7):
            f = j / 6
            e = hh * env * f * (.55 + .8 * abs(noise.fractal(Vector((a * 7, f * .7, sd)), 1, 2, 5)))
            r = rad_ + 55 * f
            V.append(world(r * math.cos(a), e - 2, r * math.sin(a)))
    for i in range(m_):
        for j in range(6):
            q = [i * 7 + j, (i + 1) * 7 + j, (i + 1) * 7 + j + 1, i * 7 + j + 1]
            FC.append(q)
            UV.append([(V[k].x * .02, V[k].z * .02) for k in q])
    o = obj_from(f"Hills{n}", V, FC, HILL, True, UV)
    if sum(p.normal.dot(p.center) for p in o.data.polygons) > 0:
        o.data.flip_normals()

export("Fishing_Environment.fbx")
if "--preview" in sys.argv:
    w = bpy.data.meshes.new("w")
    w.from_pydata([(-500, -500, 0), (500, -500, 0), (500, 500, 0), (-500, 500, 0)], [], [(0, 1, 2, 3)])
    w.materials.append(mat("wat", (.05, .22, .28), .15))
    bpy.context.collection.objects.link(bpy.data.objects.new("w", w))
    preview("env_sea", world(1.5, 3.2, -7.5), world(1.5, 1.7, 10), (760, 430), 26, 8)
    sc = bpy.context.scene
    for nm, a, b in (("env_shore", (7, 4, 12), (-1.5, 1.4, -10)), ("env_dock", (-.2, 2.3, 3.6), (-2.7, .9, -.8))):
        co = sc.camera
        co.location = world(*a)
        co.rotation_euler = (world(*b) - world(*a)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(PREVIEW, nm + ".png")
        bpy.ops.render.render(write_still=True)
