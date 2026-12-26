"""Rigged people. Run with `-- fisher`, `-- vendor`, or `-- keeper`. Feet at the origin, facing Unity +Z."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *
from mathutils import Quaternion

STYLE = next((a for a in sys.argv if a in ("fisher", "vendor", "keeper")), "fisher")
reset()
STEEL = mat("Steel", (.62, .64, .66), .28, .9)
BLACK = mat("PlasticBlack", (.03, .03, .035), .4)
SX = {"fisher": "", "vendor": "_Vendor", "keeper": "_Keeper"}[STYLE]
SKIN = mat("Skin", (.62, .38, .25), .55)
SHIRT = mat("ClothShirt" + SX, {"fisher": (.62, .16, .10), "vendor": (.75, .72, .62), "keeper": (.13, .34, .40)}[STYLE], .85)
VEST = mat("ClothVest" + SX, {"fisher": (.30, .30, .17), "vendor": (.08, .20, .34), "keeper": (.36, .20, .10)}[STYLE], .85)
PANTS = mat("ClothPants", (.12, .15, .22), .85)
BOOT = mat("RubberBoot", (.10, .13, .08), .35)
HAT = mat("ClothHat" + ("_Keeper" if STYLE == "keeper" else ""), (.66, .58, .40) if STYLE != "keeper" else (.55, .12, .08), .9)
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
if STYLE != "vendor":
    rig(tube("beard", beard, [.004] + [.0145] * 15 + [.004], HAIR, 10), "Head")
rig(loft("hairback", [ering(z, w, d, y, 1, 24) for z, w, d, y in ((1.625, .066, .070, .024), (1.65, .079, .088, .014), (1.70, .084, .094, .012), (1.735, .083, .092, .012))], HAIR), "Head")
HATS = {"fisher": [(.150, 1.688), (.153, 1.691), (.128, 1.707), (.094, 1.722), (.090, 1.735), (.087, 1.775), (.078, 1.800), (.050, 1.813), (.004, 1.815)],
        "vendor": [(.215, 1.690), (.217, 1.694), (.150, 1.752), (.085, 1.812), (.030, 1.858), (.004, 1.866)],
        "keeper": [(.088, 1.705), (.0905, 1.715), (.090, 1.750), (.082, 1.785), (.056, 1.808), (.004, 1.818)]}
hat = lathe("hat", HATS[STYLE], HAT, 32)
if STYLE == "keeper":        # cap visor
    rig(loft("visor", [[(x, y + .006, z) for x, y, z in ((-.080 * w, -.075 - d, 1.716 - d * .22), (0, -.098 - d, 1.722 - d * .22), (.080 * w, -.075 - d, 1.716 - d * .22), (.080 * w, -.075 - d, 1.710 - d * .22), (0, -.098 - d, 1.716 - d * .22), (-.080 * w, -.075 - d, 1.710 - d * .22))] for d, w in ((0, 1), (.035, .92), (.062, .62), (.072, .30))], HAT), "Head")
for v in hat.data.vertices:
    v.co.y = v.co.y * 1.08 + .006
    r = math.hypot(v.co.x, v.co.y)
    if r > .10:
        v.co.z += .010 * math.cos(2 * math.atan2(v.co.y, v.co.x)) * -1
rig(hat, "Head")
rig(tube("hatband", [(.0925 * math.cos(a), .006 + .0995 * math.sin(a), 1.736) for a in np.linspace(0, 6.2832, 28)], .0065, PANTS, 8), "Head")
if STYLE == "vendor":          # rubber apron
    AP = mat("Apron", (.75, .78, .78), .4)
    rows_ = [(.60, .175, -.175), (.75, .178, -.170), (.90, .176, -.160), (1.00, .172, -.153), (1.15, .150, -.152), (1.30, .115, -.156)]
    ap = [[(w * math.sin(a), y - .012 + .10 * (1 - math.cos(a)), z) for a in np.linspace(-1.15, 1.15, 11)] + [(w * math.sin(a), y - .004 + .10 * (1 - math.cos(a)), z) for a in np.linspace(1.15, -1.15, 11)] for z, w, y in rows_]
    add(loft("apron", ap, AP), ["Hips", "Spine", "Chest"], 5)
mesh = join(F, "Fisher")
bind(mesh, arm)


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


def pose(hip=(0, 0, 0), pitch=0, yaw=0, head=0, r=(-.17, -.36, 1.12), l=(.10, -.37, 1.08), rod=(0, -.87, .5), lhand=None, rhand=None, rf=(0, 0, 0), lf=(0, 0, 0), knee=(0, -1, 0)):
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
        hv = lhand if sd == "L" else rhand
        aim(f"Hand_{sd}", hv if hv else fa * .75 + Vector((-sx * .25, -.1, -.05)))
        an = Vector(J["an"])
        ft = rf if sd == "R" else lf
        ik(f"Thigh_{sd}", f"Shin_{sd}", (sx * abs(an.x) * 1.25, an.y + ft[0], an.z + ft[1]), (sx * .15 + knee[0], knee[1], knee[2]))
        orient(f"Foot_{sd}", Quaternion(ez, sx * -.12) @ Quaternion(ex, ft[2]))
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


RELAX = dict(hip=(0, 0, -.018), r=(-.33, -.05, .90), l=(.33, -.05, .90), rhand=(.05, -.25, -1), lhand=(-.05, -.25, -1), rod=(0, -.9, .4))


def stand(f):
    p = 2 * math.pi * f / 72
    s = math.sin(p)
    b = dict(RELAX)
    b.update(hip=(.012 * s, 0, -.018 + .003 * math.cos(2 * p)), pitch=.012 * math.sin(2 * p), yaw=.04 * s, head=.03 * math.sin(p + 1), r=(-.33 + .006 * s, -.05, .90 + .005 * math.sin(2 * p)), l=(.33 + .006 * s, -.05, .90 + .005 * math.sin(2 * p)))
    return b


STRIDE = .40


def foot(u):
    """u 0..1. The first half is on the ground, moving back at constant speed."""
    u %= 1
    if u < .5:
        g = u * 2
        return (-STRIDE + 2 * STRIDE * g, .05 * max(0, g - .75) * 4, -.22 * max(0, 1 - g * 5) + .55 * max(0, g - .7) / .3)
    g = (u - .5) * 2
    e = g * g * (3 - 2 * g)
    return (STRIDE - 2 * STRIDE * e, .05 * (1 - g) + .13 * math.sin(math.pi * g), .55 * (1 - g) - .22 * g)


def walk(f):
    u = f / 24
    p = 2 * math.pi * u
    sw = math.cos(p)          # right foot is in front at u = 0
    return dict(hip=(.018 * math.sin(p), 0, -.062 + .020 * math.cos(2 * p + math.pi)), pitch=.075, yaw=-.13 * sw, head=.02, r=(-.31, -.03 + .20 * sw, .945 + .03 * abs(sw)), l=(.31, -.03 - .20 * sw, .945 + .03 * abs(sw)),
                rhand=(.08, -.35, -1), lhand=(-.08, -.35, -1), rod=(0, -.9, .4), rf=foot(u), lf=foot(u + .5))


def talk(f):
    p = 2 * math.pi * f / 60
    s = math.sin(p)
    b = dict(RELAX)
    b.update(hip=(.010 * s, 0, -.018), yaw=.07 * s, head=.06 * math.sin(2 * p), r=(-.24 + .06 * s, -.34, 1.14 + .05 * math.sin(2 * p)), rhand=(.25, -.75, .35 * s), l=(.24, -.30, 1.04 + .03 * math.cos(p)), lhand=(-.35, -.8, .1))
    return b


def wheel(f):
    s = math.sin(2 * math.pi * f / 48)
    return dict(hip=(.008 * s, .02, -.05 + .008 * s), pitch=.10, yaw=.02 * s, head=-.02, r=(-.165, -.385, .985 + .012 * s), l=(.165, -.385, .985 - .012 * s), rhand=(.3, -.9, -.25), lhand=(-.3, -.9, -.25), rod=(0, -.9, .4))


def tiller(f):
    s = math.sin(2 * math.pi * f / 48)
    return dict(hip=(0, .04, -.545 + .006 * s), pitch=.10, yaw=.16 + .015 * s, head=-.06, r=(-.15, -.30, .51), l=(.255, .175, .775 + .008 * s), rhand=(.1, -.9, -.3), lhand=(-.1, .85, .1), rod=(0, -.9, .4), rf=(-.44, 0, 0), lf=(-.40, 0, 0), knee=(0, -.55, 1))


clip("Stand", 72, stand)
clip("Walk", 24, walk)
if STYLE == "fisher":
    clip("Idle", 72, idle)
    clip("Cast_Rod", 44, cast)
    clip("Reeling_Tension", 24, reel)
    clip("Catch_Celebrate", 48, happy)
    clip("Drive_Wheel", 48, wheel)
    clip("Drive_Tiller", 48, tiller)
else:
    clip("Talk", 60, talk)
export({"fisher": "Fisher.fbx", "vendor": "NPC_Vendor.fbx", "keeper": "NPC_Keeper.fbx"}[STYLE], True)
if "--preview" in sys.argv:
    ad = arm.animation_data
    first = True
    for tr, fr in ((("Walk", 0), ("Walk", 7), ("Drive_Tiller", 6), ("Drive_Wheel", 6)) if STYLE == "fisher" else (("Talk", 12),)):
        for t in ad.nla_tracks:
            t.mute = t.name != tr
        bpy.context.scene.frame_set(fr)
        nm = f"{STYLE}_{tr}{fr}"
        if first:
            preview(nm, (-2.4, -2.6, 1.6), (0, 0, .95), (300, 400), 42, 8)
            first = False
        else:
            bpy.context.scene.render.filepath = os.path.join(PREVIEW, nm + ".png")
            bpy.ops.render.render(write_still=True)
