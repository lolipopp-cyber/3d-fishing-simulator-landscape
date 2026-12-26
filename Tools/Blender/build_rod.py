"""Fishing_Rod.fbx: rigged blank with guides, cork grip, spinning reel, bobber, and lure."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

reset()
BLANK = mat("RodCarbon", (.03, .035, .05), .25, .1)
CORK = mat("Cork", (.70, .52, .33), .85)
STEEL = mat("Steel", (.62, .64, .66), .28, .9)
GOLD = mat("Brass", (.80, .58, .22), .3, .9)
BLACK = mat("PlasticBlack", (.03, .03, .035), .4)
RED = mat("PaintRed", (.62, .06, .05), .4)
WHITE = mat("PlasticWhite", (.88, .90, .92), .4)
LINE = mat("LineSpool", (.35, .75, .55), .5)

N, Y0, Y1 = 9, -.26, -2.25
ys = np.linspace(Y0, Y1, N + 1)
bones = [("RodRoot", (0, .30, 0), (0, Y0, 0), None)] + [(f"Rod{i}", (0, ys[i], 0), (0, ys[i + 1], 0), "RodRoot" if i == 0 else f"Rod{i-1}") for i in range(N)]
arm = armature("Rod_Rig", bones)
rad = lambda y: .0068 - .0055 * min(1, max(0, (-y) / 2.25)) ** .8
P = []
pts = np.linspace(.0, Y1, 60)
blank = tube("blank", [(0, y, 0) for y in pts], [rad(y) for y in pts], BLANK, 10)
for g in ["RodRoot"] + [f"Rod{i}" for i in range(N)]:
    blank.vertex_groups.new(name=g)
for v in blank.data.vertices:           # smooth weights along the blank
    q = (v.co.y - Y0) / (Y1 - Y0) * N - .5
    i = math.floor(q)
    f = q - i
    nm = lambda k: "RodRoot" if k < 0 else f"Rod{min(k, N - 1)}"
    blank.vertex_groups[nm(i)].add([v.index], 1 - f, "ADD")
    blank.vertex_groups[nm(i + 1)].add([v.index], f, "ADD")
P.append(blank)


def on(o, y):
    i = int((y - Y0) / (Y1 - Y0) * N)
    P.append(rigid(o, "RodRoot" if y > Y0 else f"Rod{min(max(i, 0), N - 1)}"))


# grips: contoured cork, seat, and butt cap
on(move(lathe("rear", [(.008, 0), (.0135, .004), (.0145, .05), (.0125, .12), (.0135, .20), (.0155, .235), (.012, .24)], CORK, 20), (0, .30, 0), (math.pi / 2, 0, 0)), 0)
on(move(lathe("fore", [(.013, 0), (.0155, .006), (.0150, .05), (.0115, .11), (.0085, .125)], CORK, 20), (0, -.115, 0), (math.pi / 2, 0, 0)), 0)
on(move(lathe("seat", [(.0115, 0), (.0125, .003), (.0125, .17), (.0115, .175)], BLACK, 20), (0, .06, 0), (math.pi / 2, 0, 0)), 0)
for y in (.055, -.085, -.112):
    on(move(lathe("ring", [(.0125, 0), (.0150, .002), (.0150, .008), (.0125, .010)], GOLD, 20), (0, y, 0), (math.pi / 2, 0, 0)), 0)
on(move(lathe("butt", [(.004, 0), (.0150, .004), (.0165, .015), (.0150, .024), (.012, .026)], BLACK, 20), (0, .322, 0), (math.pi / 2, 0, 0)), 0)
# line guides shrink toward the tip
for k in range(8):
    y = -.52 - 1.70 * (k / 7) ** .85
    r = .017 * (1 - k / 7) ** 1.2 + .0042
    zc = -(rad(y) + r + .010 * (1 - k / 9))
    on(tube("guide", [(r * math.cos(a), y, zc + r * math.sin(a)) for a in np.linspace(0, 6.2832, 18)], .0013 + .0008 * (1 - k / 7), STEEL, 6), y)
    for sx in (-1, 1):
        on(tube("foot", [(sx * r * .8, y, zc + r * .6), (sx * .002, y + .012, -rad(y) * .9), (0, y + .028, -rad(y) * .9)], .0011, STEEL, 5, 3), y)
    on(tube("wrap", [(0, y + .008, 0), (0, y + .032, 0)], rad(y) + .0009, RED if k % 2 else GOLD, 10), y)
on(tube("tiptop", [(.0032 * math.cos(a), Y1 - .003, .0032 * math.sin(a)) for a in np.linspace(0, 6.2832, 14)], .0010, STEEL, 6), Y1 + .001)

# reel body, fixed to the root
RZ = -.082
on(tube("reelfoot", [(0, .045, -.0135), (0, -.02, -.0135), (0, -.085, -.0135)], [.004, .007, .004], BLACK, 10, 3, True, (1.2, .5)), 0)
on(tube("stem", [(0, -.02, -.014), (0, -.018, -.040), (0, -.005, -.066)], [.0075, .0062, .0095], BLACK, 10, 5, True, (.8, 1.3)), 0)
on(tube("gearbox", [(0, .045, RZ), (0, .034, RZ), (0, .0, RZ), (0, -.034, RZ)], [.010, .022, .027, .021], BLACK, 20, 4, True, (.72, 1.08)), 0)
on(tube("sideplate", [(.019, .003, RZ), (.0245, .003, RZ)], [.019, .015], GOLD, 20), 0)
body = join(P, "Rod")
bind(body, arm)

# rotor and spool: origin on the spin axis (rod direction)
R = [lathe("spool", [(.006, 0), (.0215, .001), (.0225, .003), (.0215, .005), (.0172, .006), (.0172, .024), (.0225, .025), (.0225, .028), (.010, .031), (.006, .036)], STEEL, 28),
     lathe("line", [(.0173, .0061), (.0204, .007), (.0204, .023), (.0173, .0239)], LINE, 28, cap=False),
     lathe("rotor", [(.008, -.022), (.0215, -.020), (.0245, -.010), (.0245, -.002), (.020, .000)], BLACK, 28)]
for sx in (-1, 1):
    R.append(tube("armr", [(sx * .0235, 0, -.012), (sx * .029, 0, .004), (sx * .029, 0, .026)], [.007, .006, .005], BLACK, 10, 4, True, (.6, 1)))
R.append(tube("bail", [(-.029, 0, .024), (-.026, .022, .030), (0, .036, .032), (.026, .022, .030), (.029, 0, .024)], .0014, STEEL, 6, 5))
rot = join(R, "Reel_Rotor")
bake(rot, Matrix.Rotation(math.pi / 2, 4, "X"))
rot.location = (0, -.052, RZ)
# handle: spins about X. Left hand sits at +X in Blender.
H = [tube("axle", [(0, 0, 0), (.030, 0, 0)], .0045, STEEL, 10),
     tube("crank", [(.028, 0, 0), (.034, 0, .018), (.036, 0, .048)], [.0055, .0045, .005], STEEL, 10, 5, True, (.6, 1)),
     tube("counter", [(.028, 0, 0), (.030, 0, -.016)], [.0055, .008], STEEL, 10, 3),
     tube("knob", [(.034, 0, .048), (.042, 0, .048), (.054, 0, .048), (.064, 0, .048)], [.005, .010, .0115, .007], CORK, 14, 4)]
hnd = join(H, "Reel_Handle")
hnd.location = (.024, .003, RZ)

# bobber: float line sits at z = 0
B = [lathe("lower", [(.002, -.062), (.004, -.056), (.0065, -.045), (.016, -.034), (.0245, -.016), (.0265, 0)], WHITE, 24, cap=True),
     lathe("band", [(.0266, -.003), (.0275, -.0015), (.0275, .0015), (.0266, .003)], BLACK, 24, cap=False),
     lathe("upper", [(.0265, 0), (.0245, .014), (.016, .029), (.0065, .040), (.0040, .048)], RED, 24),
     lathe("antenna", [(.0030, .045), (.0024, .120), (.0034, .122), (.0034, .132), (.001, .135)], RED, 10)]
bob = join(B, "Bobber")
bob.location = (.5, 0, 0)

# minnow lure with two treble hooks
prof = [(0, .001), (.05, .006), (.2, .0105), (.45, .0115), (.75, .007), (.95, .003), (1, .001)]
L = [tube("minnow", [(0, .09 * t, 0) for t, _ in prof], [r for _, r in prof], mat("LureBody", (.10, .45, .62), .2, .3), 18, 4, True, (.62, 1.0)),
     move(lathe("lip", [(.0005, 0), (.0075, .001), (.0065, .0022)], WHITE, 14), (0, -.004, -.006), (-.7, 0, 0))]
for sx in (-1, 1):
    L += [ball("e", .0032, (sx * .0052, .012, .002), WHITE), ball("p", .0019, (sx * .0072, .0115, .002), BLACK)]
for y in (.036, .088):
    z0 = -.011 if y < .05 else -.002
    L.append(tube("eyelet", [(0, y, z0), (0, y, z0 - .006)], .0009, STEEL, 6))
    for k in range(3):
        a = k * 2.094
        c, s = math.cos(a), math.sin(a)
        L.append(tube("hook", [(0, y, z0 - .005), (0, y, z0 - .018), (c * .004, y + s * .004, z0 - .023), (c * .009, y + s * .009, z0 - .019), (c * .010, y + s * .010, z0 - .012)], [.0009, .0009, .0009, .0008, .0002], STEEL, 5, 5))
lure = join(L, "Lure")
lure.location = (.8, 0, 0)
export("Fishing_Rod.fbx")
if "--preview" in sys.argv:
    preview("rod", (.42, -.42, .10), (0, -.02, -.03), (560, 360), 50, 12)
    bpy.context.scene.camera.location = (.62, -.42, .16)
    bpy.context.scene.camera.rotation_euler = (Vector((.64, .02, .01)) - Vector((.62, -.42, .16))).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.render.filepath = os.path.join(PREVIEW, "tackle.png")
    bpy.ops.render.render(write_still=True)
