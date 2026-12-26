"""Builds the eight rigged and animated fish. Usage: blender -b -P build_fish.py -- <Species> [...]"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

FT = os.path.join(TEXTURES, "Fish")
W, H = 1024, 512
BODY_V = 0.78     # texture rows below this belong to the body, above to the fins
SPINE = 7


# profile rows: t (0 nose .. 1 tail root), top, bottom, half width -- fractions of body length
SPECIES = {
    "Nila": dict(length=0.42, back=(.24, .27, .25), side=(.56, .58, .52), belly=(.86, .85, .78), fin=(.36, .36, .36),
        prof=[(0, .012, .012, .010), (.06, .065, .05, .035), (.16, .14, .10, .062), (.32, .205, .155, .078), (.5, .205, .16, .072), (.7, .14, .11, .048), (.88, .066, .06, .024), (1, .058, .055, .012)],
        pattern="bars", scales=34, tail="fan", tail_size=.23, dorsal=[(.27, .0, .80, .13)], spiny=True, anal=(.62, .82, .11), pect=.20, pelvic=.16, eye=.021),
    "Mas": dict(length=0.60, back=(.38, .24, .07), side=(.80, .53, .15), belly=(.94, .80, .48), fin=(.72, .34, .12),
        prof=[(0, .018, .022, .014), (.06, .06, .05, .042), (.16, .115, .085, .072), (.33, .165, .125, .092), (.52, .155, .12, .086), (.72, .10, .08, .054), (.88, .058, .05, .026), (1, .055, .05, .013)],
        pattern="carp", scales=26, tail="fork", tail_size=.25, dorsal=[(.34, .0, .72, .095)], spiny=False, anal=(.70, .80, .10), pect=.16, pelvic=.13, eye=.017, barbel=True),
    "KakapMerah": dict(length=0.65, back=(.58, .08, .07), side=(.86, .24, .18), belly=(.96, .72, .66), fin=(.76, .14, .10),
        prof=[(0, .018, .02, .014), (.07, .065, .055, .040), (.17, .145, .09, .068), (.30, .18, .125, .082), (.5, .165, .12, .074), (.72, .10, .08, .046), (.89, .05, .045, .022), (1, .05, .045, .012)],
        pattern="plain", scales=40, tail="fork", tail_size=.24, dorsal=[(.27, .0, .80, .10)], spiny=True, anal=(.64, .80, .10), pect=.22, pelvic=.15, eye=.024),
    "Kerapu": dict(length=0.75, back=(.27, .17, .10), side=(.48, .34, .21), belly=(.74, .62, .46), fin=(.30, .20, .12),
        prof=[(0, .022, .036, .024), (.07, .065, .07, .060), (.18, .12, .105, .090), (.34, .155, .135, .102), (.53, .145, .125, .090), (.73, .10, .085, .056), (.89, .062, .056, .030), (1, .06, .055, .015)],
        pattern="blotch", scales=60, tail="round", tail_size=.19, dorsal=[(.28, .0, .84, .10)], spiny=True, anal=(.66, .82, .10), pect=.17, pelvic=.13, eye=.018),
    "Barakuda": dict(length=1.15, back=(.20, .27, .30), side=(.68, .74, .76), belly=(.93, .95, .95), fin=(.24, .26, .27),
        prof=[(0, .008, .014, .007), (.08, .025, .025, .018), (.2, .046, .042, .031), (.4, .063, .058, .041), (.6, .061, .056, .038), (.8, .044, .04, .024), (.92, .028, .026, .013), (1, .028, .026, .007)],
        pattern="spots", scales=80, tail="fork", tail_size=.15, dorsal=[(.42, .0, .52, .055), (.72, .0, .82, .06)], spiny=False, anal=(.72, .82, .055), pect=.075, pelvic=.055, eye=.0105, teeth=True),
    "TunaSiripBiru": dict(length=1.8, back=(.035, .08, .20), side=(.42, .52, .62), belly=(.90, .92, .93), fin=(.10, .13, .20),
        prof=[(0, .008, .010, .007), (.07, .046, .044, .036), (.18, .093, .088, .070), (.34, .128, .125, .096), (.5, .122, .122, .092), (.7, .075, .078, .056), (.87, .026, .027, .022), (1, .014, .014, .014)],
        pattern="tuna", scales=110, tail="lunate", tail_size=.19, dorsal=[(.30, .0, .49, .085), (.53, .0, .60, .13)], spiny=False, anal=(.60, .67, .13), pect=.15, pelvic=.055, eye=.012, finlets=True),
    "HiuMartil": dict(length=3.0, back=(.26, .29, .30), side=(.46, .49, .49), belly=(.90, .91, .90), fin=(.31, .34, .35),
        prof=[(0, .010, .012, .02), (.05, .030, .026, .045), (.15, .058, .05, .056), (.32, .092, .078, .074), (.5, .082, .07, .064), (.7, .048, .042, .036), (.88, .025, .022, .017), (1, .020, .018, .010)],
        pattern="shark", scales=0, tail="shark", tail_size=.24, dorsal=[(.30, .0, .43, .175), (.76, .0, .81, .04)], spiny=False, anal=(.75, .81, .05), pect=.17, pelvic=.055, eye=.0, hammer=True),
    "IkanPari": dict(length=1.1, back=(.35, .27, .19), side=(.42, .33, .24), belly=(.90, .87, .80), fin=(.35, .27, .19), pattern="ray", scales=0, ray=True),
}


def vnoise(h, w, cells, seed):
    """Smooth tiling-free value noise."""
    r = np.random.RandomState(seed)
    gh, gw = cells
    g = r.rand(gh + 2, gw + 2)
    y, x = np.linspace(0, gh, h, endpoint=False), np.linspace(0, gw, w, endpoint=False)
    yi, xi = y.astype(int), x.astype(int)
    fy, fx = (y - yi)[:, None], (x - xi)[None, :]
    fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
    a, b = g[np.ix_(yi, xi)], g[np.ix_(yi, xi + 1)]
    c, d = g[np.ix_(yi + 1, xi)], g[np.ix_(yi + 1, xi + 1)]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(h, w, cells, seed, octaves=4):
    out, amp, tot = 0, 1, 0
    for o in range(octaves):
        out = out + amp * vnoise(h, w, (cells[0] * 2 ** o, cells[1] * 2 ** o), seed + o)
        tot += amp
        amp *= .5
    return out / tot


def save(path, rgb, colorspace="sRGB"):
    h, w = rgb.shape[:2]
    img = bpy.data.images.new(os.path.basename(path), w, h)
    img.colorspace_settings.name = colorspace
    px = np.ones((h, w, 4), np.float32)
    px[..., :3] = np.clip(rgb, 0, 1)
    img.pixels.foreach_set(px.ravel())   # row 0 is v = 0
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()


def make_texture(name, s):
    """Body: u nose->tail, v belly(0)->back(BODY_V). Fins: rays above BODY_V."""
    os.makedirs(FT, exist_ok=True)
    nb = int(H * BODY_V)
    u = np.linspace(0, 1, W)[None, :].repeat(nb, 0)
    v = np.linspace(0, 1, nb)[:, None].repeat(W, 1)
    back, side, belly = (np.array(s[k]) for k in ("back", "side", "belly"))
    n = fbm(nb, W, (4, 8), 11)
    vv = np.clip(v + (n - .5) * .10, 0, 1)
    sm = lambda a, b, x: np.clip((x - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((x - a) / (b - a), 0, 1))
    lo, hi = {"tuna": (.62, .74), "shark": (.25, .40), "ray": (.42, .5)}.get(s["pattern"], (.60, .92))
    c = belly + (side - belly) * sm(.08, .42, vv)[..., None]
    c = c + (back - c) * sm(lo, hi, vv)[..., None]
    p = s["pattern"]
    dark = np.zeros((nb, W))
    if p == "bars":
        dark = .38 * sm(.25, .85, np.sin(u * 52 + n * 2.0)) * sm(.2, .5, v) * (u > .2)
    elif p == "blotch":
        dark = .62 * sm(.52, .60, fbm(nb, W, (7, 16), 5)) * sm(.05, .3, v) + .3 * (vnoise(nb, W, (40, 90), 3) > .8)
    elif p == "spots":
        dark = .55 * sm(.60, .70, vnoise(nb, W, (9, 26), 8)) * (v < .5) * (v > .1) + .25 * sm(.6, .95, np.sin(u * 95)) * (v > .62)
    elif p == "ray":
        dark = .45 * sm(.62, .72, vnoise(nb, W, (26, 30), 9)) * (v > .5)
        c = c * (1 - .25 * (fbm(nb, W, (12, 14), 4) - .5)[..., None])
    c = c * (1 - dark[..., None])
    height = fbm(nb, W, (30, 60), 21) * .15
    if s["scales"]:
        # overlapping arcs, offset every other column
        cols = s["scales"]
        rows = max(8, int(cols * .36))
        x = u * cols
        col = np.floor(x)
        y = v * rows + .5 * (col % 2)
        fx, fy = x - col, (y - np.floor(y)) - .5
        arc = np.clip(fx + (1 - np.sqrt(np.clip(1 - (fy * 2) ** 2, 0, 1))) * .55, 0, 1.4)
        shade = np.clip(arc, 0, 1)
        mask = sm(.21, .27, u)
        amt = .30 if cols < 50 else .18
        c = c * (1 + mask[..., None] * amt * (.5 - shade)[..., None])
        if p == "carp":
            c = c * (1 - .4 * (mask * sm(.82, .98, shade))[..., None])
        height += mask * (1 - shade) * .6
    if p not in ("shark", "ray"):
        # gill cover edge, mouth line and lateral line
        gx = .225 - .055 * ((v - .45) / .45) ** 2
        gill = np.exp(-((u - gx) / .0045) ** 2) * (v > .08) * (v < .86)
        c = c * (1 - .65 * gill[..., None])
        height -= gill * .8
        plate = sm(.0, .02, gx - u) * (u > .1)
        height += plate * .15
        lat = np.exp(-((v - (.60 + .07 * np.sin(u * 3))) / .006) ** 2) * (u > .24)
        c = c * (1 - .25 * lat[..., None])
        mouth = np.exp(-((v - (.40 - u * .9)) / .016) ** 2) * (u < .085)
        c = c * (1 - .8 * mouth[..., None])
    if p == "shark":
        for i in range(5):
            g = np.exp(-((u - (.175 + i * .018)) / .0026) ** 2) * (v > .36) * (v < .66)
            c = c * (1 - .75 * g[..., None])
            height -= g * .8
    # fins: rays run along v, membranes fade towards the edge
    nf = H - nb
    fu = np.linspace(0, 1, W)[None, :].repeat(nf, 0)
    fv = np.linspace(0, 1, nf)[:, None].repeat(W, 1)
    ray = (.5 + .5 * np.cos(fu * 2 * np.pi * 60)) ** 3
    fin = np.array(s["fin"])[None, None, :] * (1.08 - .30 * fv + .22 * (.4 - ray) * (0 if p == "shark" else 1))[..., None]
    if p == "tuna":
        yellow = (fu > .9)[..., None]
        fin = np.where(yellow, np.array((.92, .74, .12)), fin)
    rgb = np.concatenate([c, fin], 0)
    height = np.concatenate([height, ray * (.0 if p == "shark" else .35)], 0)
    save(os.path.join(FT, name + "_Albedo.png"), rgb)
    gy, gx = np.gradient(height)
    k = 2.2
    nrm = np.stack([-gx * k, -gy * k, np.ones_like(gx)], -1)
    nrm /= np.linalg.norm(nrm, axis=-1, keepdims=True)
    save(os.path.join(FT, name + "_Normal.png"), nrm * .5 + .5, "Non-Color")


def prof_at(s, t):
    P = np.array(s["prof"])
    # smooth interpolation through the profile rows
    i = int(np.clip(np.searchsorted(P[:, 0], t) - 1, 0, len(P) - 2))
    f = (t - P[i, 0]) / (P[i + 1, 0] - P[i, 0])
    m = lambda j: (P[min(j + 1, len(P) - 1), 1:] - P[max(j - 1, 0), 1:]) / (P[min(j + 1, len(P) - 1), 0] - P[max(j - 1, 0), 0])
    h = P[i + 1, 0] - P[i, 0]
    a, b = P[i, 1:], P[i + 1, 1:]
    return np.maximum((2 * f ** 3 - 3 * f ** 2 + 1) * a + (f ** 3 - 2 * f ** 2 + f) * h * m(i) + (-2 * f ** 3 + 3 * f ** 2) * b + (f ** 3 - f ** 2) * h * m(i + 1), .003)


def body(name, s, m):
    L, seg, st = s["length"], 28, 46
    ts = [(i / st) ** 1.25 for i in range(st + 1)]
    verts, faces, uvs = [], [], []
    for t in ts:
        top, bot, w = prof_at(s, t) * L
        gill = 1 + .05 * math.exp(-((t - .205) / .02) ** 2) if s["pattern"] not in ("shark",) else 1
        for k in range(seg):
            a = 2 * math.pi * k / seg
            cz, sx = math.cos(a), math.sin(a)
            # slightly squared flanks, keeled back
            x = w * gill * math.copysign(abs(sx) ** .88, sx)
            verts.append((x, t * L, (top if cz > 0 else bot) * cz))
    vv = lambda k: BODY_V * (.004 + .992 * (.5 + .5 * math.cos(2 * math.pi * k / seg)))
    for i in range(st):
        for k in range(seg):
            j = (k + 1) % seg
            faces.append((i * seg + k, i * seg + j, (i + 1) * seg + j, (i + 1) * seg + k))
            uvs.append([(ts[i], vv(k)), (ts[i], vv(j)), (ts[i + 1], vv(j)), (ts[i + 1], vv(k))])
    for i in (0, st):
        faces.append(tuple(i * seg + k for k in range(seg)))
        uvs.append([(ts[i], vv(k)) for k in range(seg)])
    return fix_normals(obj_from(name, verts, faces, m, True, uvs))


def fin(name, base, tip, m, thick=.004, rows=5, u=(0, 1), bulge=None, yellow=False):
    """Sheet with real thickness between a base polyline and a tip polyline."""
    n = len(base)
    base, tip = [Vector(p) for p in base], [Vector(p) for p in tip]
    nrm = (base[-1] - base[0]).cross(tip[n // 2] - base[n // 2]).normalized()
    if yellow:
        u = (.92, .99)
    verts, faces, uvs = [], [], []
    for side in (1, -1):
        for r in range(rows + 1):
            f = r / rows
            for i in range(n):
                p = base[i].lerp(tip[i], f)
                th = thick * (1 - .85 * f) * (.35 + .65 * math.sin(math.pi * (i + .5) / n))
                if bulge:
                    p = p + bulge * math.sin(f * math.pi * .5) ** 2
                verts.append(p + nrm * th * side)
    N = (rows + 1) * n
    uv = lambda r, i: (u[0] + (u[1] - u[0]) * i / (n - 1), BODY_V + .02 + (.97 - BODY_V) * r / rows)
    for s_ in range(2):
        for r in range(rows):
            for i in range(n - 1):
                q = [(r, i), (r, i + 1), (r + 1, i + 1), (r + 1, i)]
                faces.append(tuple(s_ * N + a * n + b for a, b in q))
                uvs.append([uv(*c) for c in q])
    rim = [(r, 0) for r in range(rows + 1)] + [(rows, i) for i in range(1, n)] + [(r, n - 1) for r in range(rows - 1, -1, -1)]
    for a, b in zip(rim, rim[1:]):
        faces.append((a[0] * n + a[1], b[0] * n + b[1], N + b[0] * n + b[1], N + a[0] * n + a[1]))
        uvs.append([uv(*a), uv(*b), uv(*b), uv(*a)])
    return fix_normals(obj_from(name, verts, faces, m, True, uvs))


def eye(x, y, z, r, tilt=0):
    sgn = 1 if x > 0 else -1
    a = ball("eye", r, (0, 0, 0), mat("FishEye", (.86, .76, .42), .12), (.55, 1, 1))
    b = ball("pupil", r * .62, (sgn * r * .30, 0, 0), mat("FishPupil", (.01, .01, .012), .05), (.55, 1, 1))
    o = join([a, b], "eye")
    return move(o, (x, y, z))


def tail(s, m):
    L, k, T = s["length"], s["tail"], s["tail_size"] * s["length"]
    top, bot, _ = prof_at(s, 1.0) * L
    n = 15
    base, tip = [], []
    for i in range(n):
        f = i / (n - 1) * 2 - 1          # -1 lower .. 1 upper
        base.append((0, L * .985, (top if f > 0 else bot) * f * .95))
        a = abs(f)
        if k == "fan":
            y, z = T * (1 - .10 * a ** 4), f * T * .66
        elif k == "round":
            y, z = T * math.cos(f * .85), T * .82 * math.sin(f * 1.1)
        elif k == "fork":
            y, z = T * (.48 + .52 * a ** 1.4), f * T * .72
        elif k == "lunate":
            y, z = T * (.20 + .62 * a ** 1.7), f * T * 1.05
        else:  # shark: long upper lobe
            y, z = (T * (.22 + .85 * a ** 1.3), f * T * 1.0) if f > 0 else (T * (.22 + .28 * a ** 1.4), f * T * .52)
        tip.append((0, L * .985 + y, z))
    return fin("tail", base, tip, m, L * .008, 7)


def dorsal(s, m, spec, under=False):
    a, _, b, h = spec if len(spec) == 4 else (spec[0], 0, spec[1], spec[2])
    L, n = s["length"], 17
    sg = -1 if under else 1
    base, tip = [], []
    short = (b - a) < .2
    for i in range(n):
        f = i / (n - 1)
        t = a + (b - a) * f
        top, bot, _ = prof_at(s, t) * L
        z = (bot if under else top) * .93 * sg
        if short:       # swept triangular fin
            hh = h * L * max(0.03, (1 - f) ** .8) * (min(1, f * 6 + .55))
            y = t * L + (b - a) * L * (.35 + .75 * (1 - f))
        else:
            hh = h * L * (math.sin(math.pi * min(1, f * 1.0 + .10)) ** .45) * (1 - .25 * f)
            if s.get("spiny") and f < .62:
                hh *= .80 + .20 * (i % 2)       # spines stand proud of the membrane
            y = t * L + .05 * L
        base.append((0, t * L, z))
        tip.append((0, y, z + hh * sg))
    return fin("dorsal", base, tip, m, L * .007, 6)


def paired(s, m, t, size, zf, splay, sweep=.75, n=9, kind=.42):
    """Pectoral / pelvic fin on +X, caller mirrors it."""
    L = s["length"]
    top, bot, w = prof_at(s, t) * L
    z = -bot * zf
    x = w * math.sqrt(max(0, 1 - zf ** 2)) * .92
    S = size * L
    base, tip = [], []
    out = Vector((math.cos(splay), 0, -math.sin(splay)))
    for i in range(n):
        f = i / (n - 1)
        base.append(Vector((x, t * L + S * kind * (f - .3) * .8, z)))
        r = S * (1 - .55 * f ** 1.3) * (.9 + .1 * math.sin(f * 3.1))
        tip.append(Vector((x, t * L + S * (.15 + kind * f), z)) + out * r * .85 + Vector((0, sweep * r, 0)))
    return fin("pect", base, tip, m, L * .006, 5)


def hammer(s, m):
    """Wide wing-shaped cephalofoil with eyes at the tips."""
    L = s["length"]
    rings, n = [], 14
    span = .145 * L
    st = 20
    verts, faces, uvs = [], [], []
    for i in range(st + 1):
        f = i / st * 2 - 1
        a = abs(f)
        half = L * (.037 - .010 * a) * (1 if a < .97 else .72)
        th = L * (.020 - .010 * a) * (1 if a < .97 else .7)
        yc = L * (.030 + .020 * a ** 2 - .006 * math.cos(f * 9) * (1 - a))
        for k in range(n):
            an = 2 * math.pi * k / n
            verts.append((f * span, yc + half * math.cos(an), th * math.sin(an)))
    for i in range(st):
        for k in range(n):
            j = (k + 1) % n
            faces.append((i * n + k, i * n + j, (i + 1) * n + j, (i + 1) * n + k))
            q = [BODY_V * (.5 + .46 * math.sin(2 * math.pi * c / n)) for c in (k, j)]
            uvs.append([(.05, q[0]), (.05, q[1]), (.08, q[1]), (.08, q[0])])
    for i in (0, st):
        faces.append(tuple(i * n + k for k in range(n)))
        uvs.append([(.06, BODY_V * .6)] * n)
    head = fix_normals(obj_from("hammer", verts, faces, m, True, uvs))
    eyes = [eye(sx * span * .99, L * .045, 0, L * .009) for sx in (1, -1)]
    mouth = tube("mouth", [(-.030 * L, .115 * L, -.036 * L), (0, .092 * L, -.036 * L), (.030 * L, .115 * L, -.036 * L)], L * .004, mat("FishMouth", (.18, .04, .04), .5), 8, 6)
    return [head, mouth] + eyes


def swim(arm, name, frames, amp, waves=1.0, roll=0.0, lift=0.0, flap=.25, jaw=0.0, cycles=1, noise_amt=0.0):
    new_action(arm, name)
    from mathutils import Quaternion
    r = np.random.RandomState(4)
    ph = r.rand(8) * 6.28
    for fr in range(0, frames + 1, 2):
        p = 2 * math.pi * fr / frames
        for i in range(SPINE):
            pb = arm.pose.bones[f"Spine{i}"]
            f = i / (SPINE - 1)
            a = amp * (.12 + .88 * f ** 1.3) * math.sin(p * cycles - f * 2 * math.pi * waves * .6)
            a += noise_amt * f * math.sin(p * 3 + ph[i])
            b = lift * math.sin(p + ph[i] * .2) * f
            pb.rotation_quaternion = Quaternion((0, 0, 1), a) @ Quaternion((1, 0, 0), b) @ Quaternion((0, 1, 0), roll * math.sin(p) * (1 if i == 0 else 0))
        for sd, sg in (("R", 1), ("L", -1)):
            pb = arm.pose.bones.get("Pect_" + sd)
            if pb:
                pb.rotation_quaternion = Quaternion((0, 0, 1), sg * flap * math.sin(p * cycles + .6))
        if "Jaw" in arm.pose.bones:
            arm.pose.bones["Jaw"].rotation_quaternion = Quaternion((1, 0, 0), -jaw * (.5 + .5 * math.sin(p * 2)))
        key_pose(arm, fr)
    stash(arm)


def build_fish(name, s):
    make_texture(name, s)
    m = mat("Fish_" + name, (.6, .6, .6), .32, 0.0, os.path.join(FT, name + "_Albedo.png"))
    L = s["length"]
    bones = [("Root", (0, L * .45, 0), (0, L * .45, L * .1), None)]
    ys = np.linspace(.12, 1.02, SPINE + 1) * L
    bones += [(f"Spine{i}", (0, ys[i], 0), (0, ys[i + 1], 0), "Root" if i == 0 else f"Spine{i-1}") for i in range(SPINE)]
    bones.append(("Head", (0, L * .12, 0), (0, 0, 0), "Spine0"))
    pt = .27 if name != "HiuMartil" else .25
    top, bot, w = prof_at(s, pt) * L
    for sd, sg in (("R", 1), ("L", -1)):
        bones.append((f"Pect_{sd}", (sg * w * .85, pt * L, -bot * .4), (sg * (w + s["pect"] * L * .6), (pt + s["pect"] * .6) * L, -bot * .6), "Spine0"))
    arm = armature(name + "_Rig", bones)
    spine = [f"Spine{i}" for i in range(SPINE)]

    core = [body("body", s, m), tail(s, m)]
    core += [dorsal(s, m, d) for d in s["dorsal"]] + [dorsal(s, m, s["anal"], True)]
    pel = paired(s, m, .40 if name != "HiuMartil" else .60, s["pelvic"], .85, .9)
    core += [pel, mirror_x(pel)]
    if s.get("finlets"):
        for i in range(7):
            t = .665 + i * .042
            top, bot, _ = prof_at(s, t) * L
            for sg, h in ((1, top), (-1, bot)):
                if sg < 0 and i == 0:
                    continue
                bs = [(0, (t + j * .006) * L, sg * h * .92) for j in range(4)]
                tp = [(0, (t + .018 + j * .007) * L, sg * (h * .92 + .020 * L * (1 - j * .28))) for j in range(4)]
                core.append(fin("finlet", bs, tp, m, L * .003, 2, yellow=True))
        for sg in (1, -1):      # caudal keels
            core.append(fin("keel", [(sg * .010 * L, (.90 + j * .012) * L, 0) for j in range(9)], [(sg * (.010 + .016 * math.sin(math.pi * j / 8)) * L, (.90 + j * .012) * L, 0) for j in range(9)], m, L * .003, 2))
    for o in core:
        skin(o, arm, spine, 4)
    heads = []
    if s.get("hammer"):
        heads += hammer(s, m)
    else:
        t = .095
        top, bot, w = prof_at(s, t) * L
        z = top * .36
        for sg in (1, -1):
            heads.append(eye(sg * w * .90, t * L, z, s["eye"] * L))
        # lips give the mouth real depth
        t0, b0, w0 = prof_at(s, .03) * L
        lip = [(sg * w0 * .95, .045 * L, -b0 * .35) if sg else (0, -.004 * L, -b0 * .10) for sg in (-1, 0, 1)]
        heads.append(tube("lip", lip, [L * .003, L * .0065, L * .003], mat("FishMouth", (.18, .04, .04), .5), 8, 6))
    if s.get("barbel"):
        for sg in (1, -1):
            for q, ln in ((.030, .055), (.045, .035)):
                heads.append(tube("barbel", [(sg * .020 * L, q * L, -.022 * L), (sg * .035 * L, (q + .015) * L, -.045 * L), (sg * .042 * L, (q + .03) * L, (-.045 - ln * .6) * L)], [L * .0035, L * .0025, L * .001], m, 6, 5))
    if s.get("teeth"):
        tm = mat("FishTeeth", (.95, .93, .86), .25)
        for sg in (1, -1):
            for i in range(6):
                y = (.006 + i * .010) * L
                tp, bt, wd = prof_at(s, max(.004, y / L)) * L
                heads.append(lathe("tooth", [(.0022 * L, 0), (.0004 * L, .0085 * L)], tm, 5, (sg * wd * .86, y, -bt * .35)))
    for o in heads:
        skin(o, arm, ["Head"])
    pec = paired(s, m, pt, s["pect"], .45, .55 if name != "HiuMartil" else .28, .85)
    pel_l = mirror_x(pec)
    rigid(pec, "Pect_R")
    rigid(pel_l, "Pect_L")
    mesh = join(core + heads + [pec, pel_l], name)
    move(mesh, (0, 0, 0))
    bind(mesh, arm)
    big = name in ("TunaSiripBiru", "HiuMartil", "Barakuda")
    swim(arm, "Swim", 32 if big else 24, .13 if big else .17, flap=.12 if big else .35)
    swim(arm, "Struggle_Hooked", 24, .34, roll=.5, lift=.10, flap=.7, cycles=2, noise_amt=.10)
    export(f"Fishes/{name}.fbx", True)
    preview("fish_" + name, (L * 1.55, -L * .18, L * .5), (0, L * .58, 0), (560, 330), 50)


def build_ray(name, s):
    from mathutils import Quaternion
    make_texture(name, s)
    m = mat("Fish_" + name, (.5, .4, .3), .45, 0, os.path.join(FT, name + "_Albedo.png"))
    L = s["length"]
    half, nx, ny = .62 * L, 28, 24
    verts, faces, uvs = [], [], []
    # diamond disc: leading and trailing edges as functions of |x|
    lead = lambda a: L * (.02 + .40 * a ** 1.35)
    trail = lambda a: L * (.80 - .34 * a ** .75 - .02 * a)
    for side in (1, -1):
        for i in range(nx + 1):
            f = i / nx * 2 - 1
            a = abs(f)
            y0, y1 = lead(a), trail(a)
            for j in range(ny + 1):
                g = j / ny
                th = L * .075 * (1 - a) ** 1.15 * math.sin(math.pi * min(1, .04 + .96 * g)) ** .75 + L * .004 * math.sin(math.pi * g)
                th += L * .025 * math.exp(-(a / .14) ** 2 - ((g - .28) / .16) ** 2)
                verts.append((f * half, y0 + (y1 - y0) * g, th * (1 if side > 0 else -.45)))
    N = (nx + 1) * (ny + 1)
    ix = lambda sd, i, j: sd * N + i * (ny + 1) + j
    uvf = lambda sd, i, j: (j / ny * .9 + .05, BODY_V * ((.54 + .44 * i / nx) if sd == 0 else (.03 + .36 * i / nx)))
    for sd in range(2):
        for i in range(nx):
            for j in range(ny):
                q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                faces.append(tuple(ix(sd, *c) for c in q))
                uvs.append([uvf(sd, *c) for c in q])
    disc = obj_from("disc", verts, faces, m, True, uvs)
    bm = bmesh.new()
    bm.from_mesh(disc.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=L * .0012)
    bnd = [e for e in bm.edges if e.is_boundary]
    if bnd:
        bmesh.ops.bridge_loops(bm, edges=bnd) if False else bmesh.ops.holes_fill(bm, edges=bnd, sides=0)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(disc.data)
    bm.free()
    parts = [disc]
    tl = tube("whip", [(0, .74 * L, .004 * L), (0, 1.0 * L, .006 * L), (0, 1.4 * L, 0), (0, 1.95 * L, 0)], [.020 * L, .012 * L, .006 * L, .0015 * L], m, 10, 8)
    me = tl.data.uv_layers[0].data
    for d in me:
        d.uv = (.1 + d.uv[1] / (2 * L) * .8, BODY_V * .75)
    barb = lathe("barb", [(.004 * L, 0), (.003 * L, .06 * L), (.0005 * L, .12 * L)], mat("FishTeeth", (.9, .87, .78), .3), 6)
    move(barb, (0, 1.05 * L, .010 * L), (-1.25, 0, 0))
    pelv = fin("pelv", [(.02 * L + .012 * i * L, .74 * L, 0) for i in range(7)], [(.03 * L + .02 * i * L, (.90 - .008 * i * i * .5) * L, -.004 * L) for i in range(7)], m, L * .005, 3)
    eyes = []
    for sg in (1, -1):
        eyes.append(ball("brow", .024 * L, (sg * .065 * L, .20 * L, .075 * L), m, (1, 1.3, .9)))
        for d in eyes[-1].data.uv_layers[0].data:
            d.uv = (.3, BODY_V * .8)
        eyes.append(eye(sg * .080 * L, .192 * L, .082 * L, .014 * L))
    gills = []
    for sg in (1, -1):
        for i in range(5):
            gills.append(tube("gill", [(sg * (.055 - i * .003) * L, (.30 + i * .028) * L, -.036 * L), (sg * (.095 - i * .003) * L, (.305 + i * .028) * L, -.031 * L)], .0035 * L, mat("FishMouth", (.25, .08, .07), .5), 6))
    gills.append(tube("mouth", [(-.045 * L, .17 * L, -.036 * L), (0, .155 * L, -.037 * L), (.045 * L, .17 * L, -.036 * L)], .005 * L, mat("FishMouth"), 6, 5))
    bones = [("Root", (0, .4 * L, 0), (0, .4 * L, .1 * L), None), ("Body", (0, .15 * L, 0), (0, .72 * L, 0), "Root")]
    for sd, sg in (("R", 1), ("L", -1)):
        px = "Body"
        for i in range(4):
            x0, x1 = (.10 + .13 * i) * L, (.10 + .13 * (i + 1)) * L
            bones.append((f"Wing{i}_{sd}", (sg * x0, .42 * L, 0), (sg * x1, .43 * L, 0), px))
            px = f"Wing{i}_{sd}"
    px = "Body"
    for i in range(6):
        bones.append((f"Tail{i}", (0, (.74 + .2 * i) * L, 0), (0, (.94 + .2 * i) * L, 0), px))
        px = f"Tail{i}"
    arm = armature(name + "_Rig", bones)
    # wing weights depend only on span so the disc bends as a sheet
    for bn in [b.name for b in arm.data.bones if b.name.startswith(("Wing", "Body"))]:
        disc.vertex_groups.new(name=bn)
    for v in disc.data.vertices:
        sd = "R" if v.co.x >= 0 else "L"
        q = max(0, (abs(v.co.x) / L - .035) / .13)
        i = int(q)
        f = q - i
        nm = lambda k: "Body" if k <= 0 else f"Wing{min(k - 1, 3)}_{sd}"
        disc.vertex_groups[nm(i)].add([v.index], 1 - f, "ADD")
        disc.vertex_groups[nm(i + 1)].add([v.index], f, "ADD")
    skin(tl, arm, ["Body"] + [f"Tail{i}" for i in range(6)], 4)
    pl = mirror_x(pelv)
    for o in [pelv, pl] + eyes + gills:
        rigid(o, "Body")
    rigid(barb, "Tail1")
    mesh = join(parts + [tl, barb, pelv, pl] + eyes + gills, name)
    bind(mesh, arm)
    for clip, fr, amp, tw in (("Swim", 40, .24, .10), ("Struggle_Hooked", 24, .46, .30)):
        new_action(arm, clip)
        for t in range(0, fr + 1, 2):
            p = 2 * math.pi * t / fr
            for sd, sg in (("R", 1), ("L", -1)):
                for i in range(4):
                    rest = arm.data.bones[f"Wing{i}_{sd}"].matrix_local.to_quaternion()
                    q = Quaternion((0, 1, 0), -sg * amp * math.sin(p - i * .55 + (0 if clip == "Swim" else sg * .6)))
                    arm.pose.bones[f"Wing{i}_{sd}"].rotation_quaternion = rest.inverted() @ q @ rest
            for i in range(6):
                rest = arm.data.bones[f"Tail{i}"].matrix_local.to_quaternion()
                arm.pose.bones[f"Tail{i}"].rotation_quaternion = rest.inverted() @ Quaternion((0, 0, 1), tw * math.sin(p - i * .7)) @ rest
            if clip != "Swim":
                arm.pose.bones["Body"].rotation_quaternion = Quaternion((0, 1, 0), .35 * math.sin(p))
            key_pose(arm, t)
        stash(arm)
    export(f"Fishes/{name}.fbx", True)
    preview("fish_" + name, (L * 1.25, -L * 1.0, L * 1.15), (0, L * .62, 0), (560, 330), 42)


def icon(name, s):
    """Transparent catalogue icon rendered straight from the finished model."""
    L = s["length"]
    sc = bpy.context.scene
    sc.render.film_transparent = True
    sc.render.image_settings.color_mode = "RGBA"
    sc.render.resolution_x, sc.render.resolution_y = 384, 224
    ray = s.get("ray")
    span = L * (1.35 if not ray else 1.9)
    c = sc.camera
    c.data.type = "ORTHO"
    c.data.ortho_scale = span
    mid = Vector((0, L * (.61 if not ray else .85), 0))
    c.location = mid + (Vector((3, -.35, .35)) if not ray else Vector((2.0, -1.6, 2.6))) * L
    c.rotation_euler = (mid - c.location).to_track_quat("-Z", "Y").to_euler()
    out = os.path.join(ROOT, "Assets", "Resources", "Icons", name + ".png")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    sc.render.filepath = out
    bpy.ops.render.render(write_still=True)


for sp in sys.argv[sys.argv.index("--") + 1:]:
    reset()
    (build_ray if SPECIES[sp].get("ray") else build_fish)(sp, SPECIES[sp])
    icon(sp, SPECIES[sp])
