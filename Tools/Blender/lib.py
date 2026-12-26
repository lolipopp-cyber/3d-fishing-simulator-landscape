"""Shared modelling helpers for the fishing simulator assets.

Convention: models face Blender -Y, which becomes Unity +Z after FBX export.
"""
import bpy, bmesh, math, os
import numpy as np
from mathutils import Vector, Matrix, noise

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
MODELS = os.path.join(ROOT, "Assets", "Models")
TEXTURES = os.path.join(ROOT, "Assets", "Textures")
PREVIEW = os.path.join(ROOT, "Tools", "Preview")


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.render.fps = 24


def mat(name, color=(0.8, 0.8, 0.8), rough=0.6, metal=0.0, image=None):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if image:
        t = m.node_tree.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(image)
        m.node_tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
    return m


def obj_from(name, verts, faces, material=None, smooth=True, uvs=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    if uvs is not None:
        layer = me.uv_layers.new(name="UVMap")
        for poly in me.polygons:
            for li, corner in zip(poly.loop_indices, uvs[poly.index]):
                layer.data[li].uv = corner
    me.update()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    if material:
        me.materials.append(material)
    if smooth:
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    return o


def fix_normals(o):
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(o.data)
    bm.free()
    return o


def loft(name, rings, material=None, cap=True, smooth=True):
    """Skin a list of equally sized closed rings. UV: u around, v along (metres)."""
    n = len(rings[0])
    verts = [Vector(p) for r in rings for p in r]
    faces, uvs = [], []
    dist = [0.0]
    for a, b in zip(rings, rings[1:]):
        ca = sum((Vector(p) for p in a), Vector()) / n
        cb = sum((Vector(p) for p in b), Vector()) / n
        dist.append(dist[-1] + max((cb - ca).length, 1e-4))
    girth = max(sum((Vector(r[i]) - Vector(r[(i + 1) % n])).length for i in range(n)) for r in rings)
    for k in range(len(rings) - 1):
        for i in range(n):
            j = (i + 1) % n
            faces.append((k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i))
            u0, u1 = i / n * girth, (i + 1) / n * girth
            uvs.append([(u0, dist[k]), (u1, dist[k]), (u1, dist[k + 1]), (u0, dist[k + 1])])
    if cap:
        for k in (0, len(rings) - 1):
            f = tuple(k * n + i for i in range(n))
            faces.append(f)
            uvs.append([(0.5 + 0.1 * math.cos(6.2832 * i / n), 0.5 + 0.1 * math.sin(6.2832 * i / n)) for i in range(n)])
    return fix_normals(obj_from(name, verts, faces, material, smooth, uvs))


def catmull(points, sub=6):
    pts = [Vector(p) for p in points]
    if len(pts) < 3:
        return pts
    ext = [pts[0] * 2 - pts[1]] + pts + [pts[-1] * 2 - pts[-2]]
    out = []
    for i in range(1, len(ext) - 2):
        p0, p1, p2, p3 = ext[i - 1:i + 3]
        for s in range(sub):
            t = s / sub
            out.append(0.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
    out.append(pts[-1])
    return out


def tube(name, points, radii, material=None, seg=10, sub=1, cap=True, flat=(1, 1)):
    """Tapered tube along a path. radii: number or list matching points."""
    if not hasattr(radii, "__len__"):
        radii = [radii] * len(points)
    if sub > 1:
        path = catmull(points, sub)
        radii = list(np.interp(np.linspace(0, 1, len(path)), np.linspace(0, 1, len(radii)), radii))
    else:
        path = [Vector(p) for p in points]
    rings = []
    normal = None
    for i, p in enumerate(path):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        if normal is None:
            ref = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
            normal = d.cross(ref).normalized()
        else:
            normal = (normal - d * normal.dot(d)).normalized()
        bi = d.cross(normal)
        rings.append([p + (normal * math.cos(a) * flat[0] + bi * math.sin(a) * flat[1]) * radii[i]
                      for a in (2 * math.pi * k / seg for k in range(seg))])
    return loft(name, rings, material, cap)


def lathe(name, profile, material=None, seg=24, center=(0, 0, 0), cap=True, wobble=0.0, seed=0):
    """Revolve (radius, z) pairs about Z."""
    c = Vector(center)
    rings = []
    for r, z in profile:
        ring = []
        for k in range(seg):
            a = 2 * math.pi * k / seg
            rr = r * (1 + wobble * noise.noise(Vector((math.cos(a) * 1.5 + seed, math.sin(a) * 1.5, z * 1.2))))
            ring.append(c + Vector((rr * math.cos(a), rr * math.sin(a), z)))
        rings.append(ring)
    return loft(name, rings, material, cap)


def box(name, size, loc=(0, 0, 0), rot=(0, 0, 0), material=None, bevel=0.01, seg=2, grain=1, uv=1.0):
    """Bevelled board/box with metre-scaled UVs whose V runs along the grain axis."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(bevel, min(size) * 0.45), segments=seg, affect="EDGES", profile=0.6)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    if material:
        me.materials.append(material)
    box_uv(o, grain, uv, offset=(hash(name) % 97) / 97.0)
    bake(o, Matrix.Translation(Vector(loc)) @ Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X"))
    return o


def box_uv(o, grain=1, scale=1.0, offset=0.0):
    me = o.data
    layer = me.uv_layers.get("UVMap") or me.uv_layers.new(name="UVMap")
    for p in me.polygons:
        ax = max(range(3), key=lambda i: abs(p.normal[i]))
        rest = [i for i in range(3) if i != ax]
        if grain in rest:
            v, u = grain, [i for i in rest if i != grain][0]
        else:
            u, v = rest
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            layer.data[li].uv = (co[u] * scale + offset, co[v] * scale + offset * 3.1)


def bake(o, matrix):
    o.data.transform(matrix)
    if matrix.determinant() < 0:
        o.data.flip_normals()
    o.data.update()
    return o


def move(o, loc=(0, 0, 0), rot=(0, 0, 0), scale=1.0):
    s = Matrix.Diagonal((*((scale,) * 3 if not hasattr(scale, "__len__") else scale), 1))
    return bake(o, Matrix.Translation(Vector(loc)) @ Matrix.Rotation(rot[2], 4, "Z") @ Matrix.Rotation(rot[1], 4, "Y") @ Matrix.Rotation(rot[0], 4, "X") @ s)


def ball(name, r, loc=(0, 0, 0), material=None, scale=(1, 1, 1), seg=16):
    prof = [(max(r * math.sin(math.pi * i / 10), 0.0005), -r * math.cos(math.pi * i / 10)) for i in range(11)]
    o = lathe(name, prof, material, seg)
    return move(o, loc, scale=scale)


def mirror_x(o, name=None):
    c = o.copy()
    c.data = o.data.copy()
    c.name = name or o.name + "_L"
    bpy.context.collection.objects.link(c)
    bake(c, Matrix.Scale(-1, 4, (1, 0, 0)))
    for g in c.vertex_groups:
        if g.name.endswith("_R"):
            g.name = g.name[:-2] + "_L"
    return c


def join(objs, name):
    objs = [o for o in objs if o]
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    objs[0].name = name
    objs[0].data.name = name
    return objs[0]


def displace(o, strength, freq, seed=0.0):
    me = o.data
    normals = [v.normal.copy() for v in me.vertices]
    for v, n in zip(me.vertices, normals):
        v.co += n * strength * noise.fractal(v.co * freq + Vector((seed, seed * 1.7, seed * 0.3)), 1.0, 2.0, 4)
    me.update()
    return o


# ---------------------------------------------------------------- rigging

def armature(name, bones):
    """bones: list of (name, head, tail, parent, connected)"""
    data = bpy.data.armatures.new(name)
    arm = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    for bn, head, tail, parent, *_ in bones:
        e = data.edit_bones.new(bn)
        e.head, e.tail = head, tail
        if parent:
            e.parent = data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in arm.pose.bones:
        pb.rotation_mode = "QUATERNION"
    return arm


def seg_dist(p, a, b):
    ab = b - a
    t = max(0, min(1, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (p - (a + ab * t)).length


def skin(o, arm, bones, power=6):
    """Inverse-distance weights limited to the listed bones (max four influences)."""
    segs = {b: (arm.data.bones[b].head_local, arm.data.bones[b].tail_local) for b in bones}
    groups = {b: (o.vertex_groups.get(b) or o.vertex_groups.new(name=b)) for b in bones}
    for v in o.data.vertices:
        w = {b: 1 / (seg_dist(v.co, *s) + 0.004) ** power for b, s in segs.items()}
        top = sorted(w.items(), key=lambda kv: -kv[1])[:4]
        tot = sum(x for _, x in top)
        for b, x in top:
            if x / tot > 0.01:
                groups[b].add([v.index], x / tot, "REPLACE")


def rigid(o, bone):
    g = o.vertex_groups.get(bone) or o.vertex_groups.new(name=bone)
    g.add(list(range(len(o.data.vertices))), 1.0, "REPLACE")
    return o


def bind(o, arm):
    o.parent = arm
    md = o.modifiers.new("Armature", "ARMATURE")
    md.object = arm


def new_action(arm, name):
    arm.animation_data_create()
    act = bpy.data.actions.new(name)
    arm.animation_data.action = act
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    return act


def key_pose(arm, frame):
    for pb in arm.pose.bones:
        pb.keyframe_insert("rotation_quaternion", frame=frame)
        pb.keyframe_insert("location", frame=frame)


def stash(arm):
    """Push the current action into its own NLA track so it is exported as a clip."""
    ad = arm.animation_data
    act = ad.action
    slot = getattr(ad, "action_slot", None)
    ad.action = None
    tr = ad.nla_tracks.new()
    tr.name = act.name
    st = tr.strips.new(act.name, int(act.frame_range[0]), act)
    st.name = act.name
    if slot is not None and hasattr(st, "action_slot") and st.action_slot is None:
        st.action_slot = act.slots[0]
    for pb in arm.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)


def export(path, anim=False):
    full = os.path.join(MODELS, path)
    os.makedirs(os.path.dirname(full), exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(
        filepath=full, use_selection=True, object_types={"MESH", "ARMATURE", "EMPTY"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="FACE",
        use_mesh_modifiers=not anim, add_leaf_bones=False, axis_forward="-Z", axis_up="Y",
        bake_anim=anim, bake_anim_use_nla_strips=anim, bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, path_mode="STRIP")
    tris = sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == "MESH" for p in o.data.polygons)
    print(f"EXPORTED {path}: {tris} tris, clips={[t.name for o in bpy.data.objects if o.animation_data for t in o.animation_data.nla_tracks]}")


def preview(name, cam, target, res=(720, 420), lens=45, samples=12, ground=None):
    """Small CPU render used to check the model by eye."""
    os.makedirs(PREVIEW, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.view_settings.view_transform = "Standard"
    w = bpy.data.worlds.new("W")
    sc.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.7, 0.85, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.7
    l = bpy.data.lights.new("Sun", "SUN")
    l.energy = 3.0
    l.angle = 0.05
    lo = bpy.data.objects.new("Sun", l)
    lo.rotation_euler = (0.8, 0.25, 0.6)
    bpy.context.collection.objects.link(lo)
    c = bpy.data.cameras.new("Cam")
    c.lens = lens
    c.clip_end = 1000
    co = bpy.data.objects.new("Cam", c)
    co.location = cam
    co.rotation_euler = (Vector(target) - Vector(cam)).to_track_quat("-Z", "Y").to_euler()
    bpy.context.collection.objects.link(co)
    sc.camera = co
    sc.render.filepath = os.path.join(PREVIEW, name + ".png")
    bpy.ops.render.render(write_still=True)
