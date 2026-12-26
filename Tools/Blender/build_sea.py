"""Sea_Zones.fbx: coral reef, old shipwreck, and zone buoys. World space, water at y = 0."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

reset()
rs = np.random.RandomState(33)
U = lambda a, b: float(rs.uniform(a, b))
W = lambda x, y, z: Vector((-x, -z, y))
ROCK = mat("Rock", (.33, .32, .30), .7)
SAND = mat("Sand", (.76, .66, .47), .95)
RUST = mat("Rust", (.36, .17, .08), .85, .2)
HULLP = mat("WreckPaint", (.16, .22, .24), .8)
WOOD = mat("DockPile", (.32, .25, .19), .9)
IRON = mat("IronDark", (.09, .09, .10), .5, .7)
RED = mat("PaintRed", (.62, .06, .05), .4)
WHITE = mat("PlasticWhite", (.88, .90, .92), .5)
GLOW = mat("LanternGlow", (1, .72, .35), .3)
CORALS = [mat("CoralPink", (.75, .25, .30), .8), mat("CoralOrange", (.80, .38, .12), .8), mat("CoralPurple", (.36, .20, .50), .8), mat("CoralYellow", (.72, .60, .20), .8)]
REEF, WRECK = (-70, 60), (105, 60)


def bed(nm, cx, cz, r, base, peak, seed):
    f = lambda x, z: base + (peak - base) * math.exp(-(math.hypot(x - cx, z - cz) / (r * .62)) ** 4) + noise.fractal(Vector((x * .09, z * .09, seed)), 1, 2, 4) * 1.1
    n, V, F, UV = 44, [], [], []
    for i in range(n + 1):
        for j in range(n + 1):
            x, z = cx - r + 2 * r * i / n, cz - r + 2 * r * j / n
            V.append(W(x, f(x, z), z))
    for i in range(n):
        for j in range(n):
            q = [i * (n + 1) + j, i * (n + 1) + j + 1, (i + 1) * (n + 1) + j + 1, (i + 1) * (n + 1) + j]
            F.append(q)
            UV.append([(V[k].x * .25, V[k].y * .25) for k in q])
    o = obj_from(nm, V, F, SAND, True, UV)
    if sum(p.normal.z for p in o.data.polygons) < 0:
        o.data.flip_normals()
    return f


reef = bed("Reef_Bed", *REEF, 40, -13, -3.0, 4)
wreck = bed("Wreck_Bed", *WRECK, 40, -13, -4.6, 9)


def rock(r, seed, sq=.8):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1)
    me = bpy.data.meshes.new("rock")
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("rock", me)
    bpy.context.collection.objects.link(o)
    me.materials.append(ROCK)
    R = np.random.RandomState(seed)
    planes = [(Vector(R.normal(size=3)).normalized(), R.uniform(.55, .85)) for _ in range(9)]
    for v in me.vertices:
        for n_, d in planes:
            e = v.co.dot(n_) - d
            if e > 0:
                v.co -= n_ * e * .92
    displace(o, .17, 1.6, seed)
    bake(o, Matrix.Diagonal((r * R.uniform(.85, 1.25), r * R.uniform(.85, 1.25), r * sq, 1)))
    box_uv(o, 2, .5)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    return o


def branch(p, d, l, r, m, depth, out):
    q = p + d * l
    out.append(tube("br", [p, p.lerp(q, .5) + Vector((U(-.04, .04), U(-.04, .04), 0)), q], [r, r * .85, r * .6], m, 6))
    if depth:
        for _ in range(3 if depth > 1 else 2):
            e = (d + Vector((U(-.8, .8), U(-.8, .8), U(.1, .6)))).normalized()
            branch(q, e, l * .72, r * .62, m, depth - 1, out)


# rocks that break the surface ring the reef, so the skipper has to steer between them
R_ = []
for i in range(9):
    a = i * .698 + U(-.15, .15)
    d = U(17, 23)
    x, z = REEF[0] + d * math.cos(a), REEF[1] + d * math.sin(a)
    r = U(1.5, 2.8)
    R_.append(move(rock(r, 40 + i, 1.0), W(x, -r * .25, z), (0, 0, U(0, 6))))
for i in range(5):
    a = i * 1.2566
    R_.append(move(rock(U(1.0, 1.7), 60 + i, 1), W(REEF[0] + 5 * math.cos(a), -2.2, REEF[1] + 5 * math.sin(a))))
join(R_, "Reef_Rocks")
CO = []
for i in range(64):
    a, d = U(0, 6.28), 17 * math.sqrt(U(.01, 1))
    x, z = REEF[0] + d * math.cos(a), REEF[1] + d * math.sin(a)
    y = reef(x, z) - .05
    m = CORALS[i % 4]
    k = i % 3
    if k == 0:                                  # staghorn
        branch(W(x, y, z), Vector((U(-.2, .2), U(-.2, .2), 1)).normalized(), U(.35, .55), .055, m, 3, CO)
    elif k == 1:                                # brain coral
        o = ball("brain", U(.3, .7), (0, 0, 0), m, (1, 1, .75), 18)
        displace(o, .07, 6, i)
        CO.append(move(o, W(x, y + .1, z)))
    else:                                       # table coral
        rr = U(.45, .9)
        CO.append(lathe("table", [(.07, 0), (.06, .30), (rr * .6, .42), (rr, .48), (rr * .98, .52), (rr * .5, .49), (.002, .47)], m, 18, W(x, y, z), wobble=.35, seed=i))
join(CO, "Corals")

# ------------------------------------------------------------------ wreck: a listing steel trawler, 22 m long, built upright then tipped
P = []
ST = 30


def hp(t, f):
    b = 2.9 * (math.sin(min(1, t * 1.7 + .03) * math.pi / 2) ** .75) * (1 - .22 * max(0, t - .7) / .3)
    zs = 1.9 + 1.7 * (1 - t) ** 2.2 + .3 * t ** 3
    zk = -1.7 + 1.9 * max(0, 1 - t * 5) ** 2
    return Vector((b * math.sin(f * math.pi / 2) ** .55, -11 + 22 * t - 1.1 * (1 - t) ** 3 * f, zk + (zs - zk) * f ** 1.4))


for sg in (1, -1):
    for lo, hi, m in ((0, .55, RUST), (.55, .93, HULLP), (.93, 1, RUST)):
        V, F, UV = [], [], []
        K = 6
        for i in range(ST + 1):
            for k in range(K + 1):
                p = hp(i / ST, lo + (hi - lo) * k / K)
                p.x *= sg
                V.append(p + Vector((noise.noise(p * .9) * .10, 0, 0)))
        for i in range(ST):
            for k in range(K):
                # torn plating amidships
                c = V[i * (K + 1) + k]
                if noise.noise(Vector((c.y * .45, c.z * .8, sg * 3))) > .34:
                    continue
                q = [i * (K + 1) + k, i * (K + 1) + k + 1, (i + 1) * (K + 1) + k + 1, (i + 1) * (K + 1) + k]
                F.append(q)
                UV.append([(V[j].y * .3, V[j].z * .3) for j in q])
        o = obj_from("plate", V, F, m, False, UV)
        sm = o.modifiers.new("s", "SOLIDIFY")
        sm.thickness = .07
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier="s")
        P.append(o)
    for i in range(2, ST, 3):
        P.append(tube("rib", [Vector((q.x * sg * .97, q.y, q.z)) for q in (hp(i / ST, f) for f in np.linspace(.05, 1, 8))], .07, RUST, 6))
    P.append(tube("rail", [Vector((p.x * sg, p.y, p.z + .75)) for p in (hp(i / 20, 1) for i in range(0, 13))], .035, RUST, 6))
    for i in range(0, 13, 2):
        p = hp(i / 20, 1)
        P.append(tube("st", [Vector((p.x * sg, p.y, p.z)), Vector((p.x * sg, p.y, p.z + .75))], .03, RUST, 6))
for i in range(6, 27):                         # deck planks, some missing
    if i in (12, 13, 19):
        continue
    p = hp(i / ST, .96)
    P.append(box("deck", (p.x * 1.95, .66, .06), (0, p.y, p.z - .15), (0, U(-.02, .02), 0), WOOD, .01, 1, 0))
P += [box("cab", (3.0, 3.6, 2.3), (0, 4.2, 3.0), material=HULLP, bevel=.05), box("cabroof", (3.5, 4.2, .14), (0, 4.1, 4.2), (.02, .03, 0), RUST, .03)]
for x in (-1.0, 0, 1.0):
    P.append(box("win", (.72, .12, .7), (x, 2.38, 3.45), material=IRON, bevel=.03))
for y in (3.3, 4.4, 5.4):
    for sg in (-1, 1):
        P.append(box("win", (.12, .66, .66), (sg * 1.48, y, 3.4), material=IRON, bevel=.03))
P += [tube("funnel", [(0, 5.4, 4.2), (0, 5.5, 5.6)], [.42, .38], RUST, 18), tube("mast", [(0, -2.5, 1.6), (.1, -2.6, 5.4), (.35, -2.9, 8.8)], [.16, .13, .08], RUST, 10, 3), tube("boom", [(0, -2.4, 2.6), (1.5, 1.2, 5.0)], [.09, .06], RUST, 8)]
for a, b in (((.35, -2.9, 8.7), (0, -10.4, 3.5)), ((.35, -2.9, 8.7), (1.2, 2.6, 4.3)), ((.33, -2.9, 8.5), (-2.6, -1.4, 2.0))):
    mid = Vector(a).lerp(Vector(b), .5) - Vector((0, 0, .35))
    P.append(tube("wire", [a, mid, b], .018, IRON, 5, 6))
P += [lathe("winch", [(.5, -.6), (.5, -.5), (.25, -.45), (.25, .45), (.5, .5), (.5, .6)], RUST, 18, (0, 0, 0))]
move(P[-1], (0, -.6, 2.1), (0, math.pi / 2, 0))
hull = join(P, "Shipwreck")
move(hull, (0, 0, 0), (.13, .36, 0))          # stern down, listing
move(hull, W(WRECK[0], -.9, WRECK[1]), (0, 0, .7))
DB = []
for i in range(14):
    a, d = U(0, 6.28), U(7, 16)
    x, z = WRECK[0] + d * math.cos(a), WRECK[1] + d * math.sin(a)
    DB.append(move(rock(U(.4, 1.1), 90 + i), W(x, wreck(x, z), z)))
join(DB, "Wreck_Rocks")

# ------------------------------------------------------------------ zone buoys, pivots at the waterline
for i, (x, z, m) in enumerate(((13, 13, WHITE), (-40, 48, RED), (72, 48, RED), (0, 148, RED))):
    B = [lathe("b", [(.02, -.55), (.42, -.50), (.62, -.12), (.64, .10), (.50, .28), (.12, .34)], m, 24), lathe("band", [(.645, -.06), (.652, 0), (.645, .07)], WHITE if m == RED else RED, 24, cap=False)]
    for k in range(4):
        a = k * math.pi / 2
        B.append(tube("l", [(.34 * math.cos(a), .34 * math.sin(a), .28), (.12 * math.cos(a), .12 * math.sin(a), 1.55)], .025, IRON, 6))
    B += [lathe("r", [(.24, .85), (.25, .87), (.24, .89)], IRON, 18, cap=False), lathe("top", [(.16, 1.52), (.17, 1.58), (.05, 1.60)], IRON, 14), ball("lamp", .09, (0, 0, 1.70), GLOW, seg=12)]
    o = join(B, f"Buoy{i}")
    o.location = W(x, 0, z)

export("Sea_Zones.fbx")
if "--preview" in sys.argv:
    w = bpy.data.meshes.new("w")
    w.from_pydata([(-400, -400, 0), (400, -400, 0), (400, 400, 0), (-400, 400, 0)], [], [(0, 1, 2, 3)])
    wm = mat("wat", (.05, .22, .28), .1)
    wm.node_tree.nodes["Principled BSDF"].inputs["Alpha"].default_value = .45
    w.materials.append(wm)
    bpy.context.collection.objects.link(bpy.data.objects.new("w", w))
    preview("wreck", W(84, 4.5, 38), W(105, 1.5, 60), (640, 380), 34, 8)
    sc_ = bpy.context.scene
    co = sc_.camera
    co.location = W(-52, 9, 38)
    co.rotation_euler = (W(-70, -1.5, 60) - W(-52, 9, 38)).to_track_quat("-Z", "Y").to_euler()
    sc_.render.filepath = os.path.join(PREVIEW, "reef.png")
    bpy.ops.render.render(write_still=True)
