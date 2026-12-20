# Written with Claude: modular Victorian architecture kit for Rob Night (headless Blender 5.x).
# Units: metres, Z up. UVs are world-scale (1 UV unit = 1 m) so Unity tiling = 1 / tile size.
# Material slot names match Unity materials (M_*) so the FBX importer can remap them by name.
import math
import bmesh
import bpy
from mathutils import Vector, Matrix

# ---------------------------------------------------------------- helpers

def mat(name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    preview = {
        "M_Brick": (0.45, 0.16, 0.12, 1), "M_TrimWhite": (0.85, 0.84, 0.8, 1), "M_RoofSlate": (0.08, 0.08, 0.09, 1),
        "M_WoodDark": (0.12, 0.06, 0.035, 1), "M_FloorParquet": (0.2, 0.11, 0.06, 1), "M_Wallpaper": (0.3, 0.06, 0.06, 1),
        "M_Carpet": (0.4, 0.06, 0.05, 1), "M_Marble": (0.75, 0.72, 0.66, 1), "M_IronBlack": (0.02, 0.02, 0.02, 1),
        "M_Brass": (0.7, 0.5, 0.2, 1), "M_GlassWindow": (0.3, 0.4, 0.5, 1), "M_WindowLitWarm": (1.0, 0.7, 0.35, 1), "M_WindowInterior": (0.03, 0.025, 0.02, 1),
        "M_PathBrick": (0.4, 0.2, 0.15, 1), "M_Grass": (0.1, 0.2, 0.06, 1), "M_Gravel": (0.4, 0.37, 0.33, 1),
        "M_Velvet": (0.35, 0.03, 0.04, 1), "M_PlasterSage": (0.45, 0.52, 0.4, 1), "M_PlasterCream": (0.8, 0.72, 0.58, 1),
        "M_PlasterBlue": (0.35, 0.42, 0.52, 1), "M_PlasterGreen": (0.12, 0.2, 0.14, 1), "M_StoneGrey": (0.45, 0.44, 0.42, 1), "M_FloorHerringbone": (0.3, 0.18, 0.1, 1), "M_LampBulb": (1, 0.85, 0.6, 1),
    }
    if name in preview:
        m.diffuse_color = preview[name]
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = preview[name]
            bsdf.inputs["Roughness"].default_value = 0.6
            if name in ("M_WindowLitWarm", "M_LampBulb"):
                bsdf.inputs["Emission Color"].default_value = preview[name]
                bsdf.inputs["Emission Strength"].default_value = 4.0
    return m


def new_obj(name, bm, materials, parent=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    for mn in materials:
        me.materials.append(mat(mn))
    if parent:
        ob.parent = parent
    world_uv(ob)
    return ob


def world_uv(ob):
    """Planar projection per face along its dominant axis, in metres."""
    me = ob.data
    bm = bmesh.new(); bm.from_mesh(me)
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            c = l.vert.co
            if ax == 0: l[uv].uv = (c.y * (1 if n.x > 0 else -1), c.z)
            elif ax == 1: l[uv].uv = (c.x * (-1 if n.y > 0 else 1), c.z)
            else: l[uv].uv = (c.x, c.y)
    bm.to_mesh(me); bm.free()


def add_box(bm, mn, x0, y0, z0, x1, y1, z1, slot=0):
    """Axis-aligned closed box from min to max corner, faces get material index `slot`."""
    if x1 < x0: x0, x1 = x1, x0
    if y1 < y0: y0, y1 = y1, y0
    if z1 < z0: z0, z1 = z1, z0
    if min(x1 - x0, y1 - y0, z1 - z0) <= 1e-5:
        return
    vs = [bm.verts.new(v) for v in [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0),
                                     (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]]
    for idx in [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
        f = bm.faces.new([vs[i] for i in idx]); f.material_index = slot


def join(objs, name):
    objs = [o for o in objs if o is not None]
    if not objs: return None
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    objs[0].name = name; objs[0].data.name = name
    return objs[0]


def place(ob, loc=(0, 0, 0), rot_z_deg=0.0):
    ob.location = Vector(loc); ob.rotation_euler = (0, 0, math.radians(rot_z_deg))
    return ob

# ---------------------------------------------------------------- walls

def wall(width, height=3.6, thick=0.25, openings=(), name="Wall", face_mat="M_Brick", back_mat=None):
    """Wall along +X from x=0..width, thickness along +Y (outside face at y=0), z=0..height.
    openings: (kind, x, sill, w, h) with x = left edge. Front face uses face_mat, back face back_mat."""
    back_mat = back_mat or face_mat
    bm = bmesh.new()
    ops = sorted(openings, key=lambda o: o[1])
    xs = [0.0]
    for _, x, sill, w, h in ops:
        assert x >= 0 and x + w <= width + 1e-6, "opening outside wall"
        assert sill + h <= height + 1e-6, "opening taller than wall"
    cur = 0.0
    for _, x, sill, w, h in ops:
        add_box(bm, 0, cur, 0, 0, x, thick, height)          # solid strip left of opening
        add_box(bm, 0, x, 0, 0, x + w, thick, sill)          # below (sill)
        add_box(bm, 0, x, 0, sill + h, x + w, thick, height) # above (header)
        cur = x + w
    add_box(bm, 0, cur, 0, 0, width, thick, height)
    bm.normal_update()
    for f in bm.faces:  # back face (y = thick) gets interior material
        if f.normal.y > 0.9: f.material_index = 1
    ob = new_obj(name, bm, [face_mat, back_mat])
    return ob

# ---------------------------------------------------------------- profiles & sweeps

PROFILES = {
    # (horizontal offset outward, height) points of a 2D section, drawn bottom to top
    "cornice": [(0, 0), (0.04, 0), (0.04, 0.05), (0.08, 0.08), (0.10, 0.14), (0.16, 0.18), (0.22, 0.22),
                (0.26, 0.26), (0.26, 0.32), (0.0, 0.32)],
    "belt": [(0, 0), (0.06, 0), (0.08, 0.03), (0.08, 0.15), (0.06, 0.18), (0, 0.18)],
    "baseboard": [(0, 0), (0.02, 0), (0.02, 0.16), (0.01, 0.19), (0.0, 0.2)],
    "chair_rail": [(0, 0), (0.015, 0.0), (0.03, 0.025), (0.03, 0.05), (0.015, 0.07), (0, 0.07)],
    "crown": [(0, 0), (0.0, 0.0), (0.03, 0.02), (0.06, 0.07), (0.1, 0.12), (0.14, 0.14), (0.0, 0.14)],
    "window_casing": [(0, 0), (0.03, 0), (0.05, 0.02), (0.05, 0.12), (0.03, 0.14), (0, 0.14)],
    "handrail": [(-0.035, 0), (0.035, 0), (0.045, 0.03), (0.035, 0.07), (0, 0.08), (-0.035, 0.07), (-0.045, 0.03)],
}


def trim_profile(path_pts, profile, name="Trim", material="M_TrimWhite", closed=False):
    """Sweep a named 2D profile along a polyline (list of 3D points). Profile x = outward (left of
    travel direction), profile y = up."""
    sec = PROFILES[profile]
    pts = [Vector(p) for p in path_pts]
    if closed: pts = pts + [pts[0]]
    bm = bmesh.new()
    rings = []
    n = len(pts)
    for i, p in enumerate(pts):
        d_prev = (p - pts[i - 1]).normalized() if i > 0 else None
        d_next = (pts[i + 1] - p).normalized() if i < n - 1 else None
        if closed and i == 0: d_prev = (pts[-1] - pts[-2]).normalized()
        if closed and i == n - 1: d_next = (pts[1] - pts[0]).normalized()
        d = (d_prev + d_next) if (d_prev and d_next) else (d_prev or d_next)
        d.z = 0; d.normalize()
        left = Vector((-d.y, d.x, 0))
        # mitre scale so the section keeps its thickness around corners
        scale = 1.0
        if d_prev and d_next:
            dp = Vector((d_prev.x, d_prev.y, 0)).normalized()
            c = max(0.3, Vector((-dp.y, dp.x, 0)).dot(left))
            scale = 1.0 / c
        rings.append([bm.verts.new(p + left * (sx * scale) + Vector((0, 0, sy))) for sx, sy in sec])
    m = len(sec)
    for a, b in zip(rings[:-1], rings[1:]):
        for k in range(m):
            bm.faces.new([a[k], a[(k + 1) % m], b[(k + 1) % m], b[k]])
    if not closed:
        bm.faces.new(list(reversed(rings[0]))); bm.faces.new(rings[-1])
    else:
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return new_obj(name, bm, [material])

# ---------------------------------------------------------------- turned pieces

def lathe(profile_rz, segments=12, name="Lathe", material="M_WoodDark"):
    """Spin a (radius, z) profile around Z. Caps both ends."""
    bm = bmesh.new()
    rings = []
    for i in range(segments):
        a = 2 * math.pi * i / segments
        rings.append([bm.verts.new((r * math.cos(a), r * math.sin(a), z)) for r, z in profile_rz])
    m = len(profile_rz)
    for i in range(segments):
        A, B = rings[i], rings[(i + 1) % segments]
        for k in range(m - 1):
            bm.faces.new([A[k], B[k], B[k + 1], A[k + 1]])
    bm.faces.new([r[0] for r in reversed(rings)]); bm.faces.new([r[-1] for r in rings])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return new_obj(name, bm, [material])


def baluster(height=0.85, name="Baluster", material="M_WoodDark"):
    h = height
    prof = [(0.0, 0), (0.035, 0), (0.035, 0.12 * h), (0.028, 0.14 * h), (0.022, 0.2 * h), (0.034, 0.36 * h),
            (0.038, 0.46 * h), (0.026, 0.62 * h), (0.018, 0.74 * h), (0.024, 0.8 * h), (0.03, 0.86 * h),
            (0.035, 0.9 * h), (0.035, h), (0.0, h)]
    return lathe(prof[1:-1], 10, name, material)


def newel(height=1.2, name="Newel", material="M_WoodDark"):
    bm = bmesh.new()
    add_box(bm, 0, -0.1, -0.1, 0, 0.1, 0.1, height * 0.85)
    add_box(bm, 0, -0.12, -0.12, height * 0.85, 0.12, 0.12, height * 0.9)
    post = new_obj(name, bm, [material])
    cap = lathe([(0.09, 0), (0.1, 0.03), (0.06, 0.08), (0.08, 0.12), (0.03, 0.18), (0.01, 0.2)], 12, name + "_Cap", material)
    cap.location.z = height * 0.9
    return join([post, cap], name)


def railing(length, height=0.95, spacing=0.14, name="Railing", material="M_WoodDark", slope=0.0, newels=True):
    """Balustrade along +X. slope = rise per metre (for stairs)."""
    parts = []
    count = max(1, int(length / spacing))
    for i in range(count):
        x = (i + 0.5) * length / count
        b = baluster(height - 0.1, name + "_B", material)
        b.location = (x, 0, x * slope + 0.05)
        parts.append(b)
    hr = trim_profile([(0, 0, height), (length, 0, height + length * slope)], "handrail", name + "_HR", material)
    br = trim_profile([(0, 0, 0.0), (length, 0, length * slope)], "handrail", name + "_BR", material)
    parts += [hr, br]
    if newels:
        n0 = newel(height + 0.25, name + "_N0", material); parts.append(n0)
        n1 = newel(height + 0.25, name + "_N1", material); n1.location = (length, 0, length * slope); parts.append(n1)
    return join(parts, name)

# ---------------------------------------------------------------- stairs

def stair_flight(rise_total, width, step_rise=0.18, step_run=0.28, name="Stairs", tread_mat="M_WoodDark",
                 runner_mat="M_Carpet"):
    """Straight flight climbing along +Y from y=0, x = 0..width. Child plane '<name>_RampCollider'."""
    steps = round(rise_total / step_rise)
    r = rise_total / steps
    bm = bmesh.new()
    for i in range(steps):
        y0, y1 = i * step_run, (i + 1) * step_run
        add_box(bm, 0, 0, y0, 0, width, y1 + 0.03, (i + 1) * r)          # step block (solid down to floor)
        add_box(bm, 0, -0.02, y1 - 0.01, (i + 1) * r - 0.04, width + 0.02, y1 + 0.04, (i + 1) * r)  # nosing
        add_box(bm, 1, width * 0.18, y0, (i + 1) * r, width * 0.82, y1 + 0.03, (i + 1) * r + 0.012)  # runner
    ob = new_obj(name, bm, [tread_mat, runner_mat])
    ob["steps"] = steps; ob["step_rise"] = r; ob["step_run"] = step_run
    # smooth ramp for player/NavMesh collision
    rb = bmesh.new()
    length = steps * step_run
    v = [rb.verts.new(p) for p in [(0, 0, 0), (width, 0, 0), (width, length, rise_total), (0, length, rise_total)]]
    rb.faces.new(v)
    ramp = new_obj(name + "_RampCollider", rb, ["M_WoodDark"], parent=ob)
    return ob

# ---------------------------------------------------------------- windows & doors

def window_frame(w, h, kind="sash", name="Window", lit=False, depth=0.12, backdrop=False):
    """Frame centred on x (−w/2..w/2), bottom at z=0, glass plane at y=depth/2. Lit windows get an
    emissive pane behind the glass (seen from outside at night); backdrop=True puts a dark room pane there instead,
    for windows with no room behind them (dormers)."""
    bm = bmesh.new()
    t = 0.07  # frame bar
    add_box(bm, 0, -w / 2, 0, 0, w / 2, depth, t)                 # sill bar
    add_box(bm, 0, -w / 2 - 0.05, -0.04, -0.05, w / 2 + 0.05, depth, 0.0)  # stone sill
    add_box(bm, 0, -w / 2, 0, h - t, w / 2, depth, h)             # head
    add_box(bm, 0, -w / 2, 0, 0, -w / 2 + t, depth, h)            # left
    add_box(bm, 0, w / 2 - t, 0, 0, w / 2, depth, h)              # right
    add_box(bm, 0, -w / 2, depth * 0.3, h / 2 - 0.03, w / 2, depth * 0.7, h / 2 + 0.03)  # meeting rail
    add_box(bm, 0, -0.02, depth * 0.35, 0, 0.02, depth * 0.65, h)                       # mullion
    for zz in (h * 0.25, h * 0.75):
        add_box(bm, 0, -w / 2, depth * 0.4, zz - 0.012, w / 2, depth * 0.6, zz + 0.012)  # glazing bars
    gy = depth / 2
    g = [bm.verts.new(p) for p in [(-w / 2 + t, gy, t), (w / 2 - t, gy, t), (w / 2 - t, gy, h - t), (-w / 2 + t, gy, h - t)]]
    f = bm.faces.new(g); f.material_index = 1
    mats = ["M_TrimWhite", "M_GlassWindow"]
    if lit:
        ly = depth + 0.02
        L = [bm.verts.new(p) for p in [(-w / 2 + t, ly, t), (w / 2 - t, ly, t), (w / 2 - t, ly, h - t), (-w / 2 + t, ly, h - t)]]
        fl = bm.faces.new(L); fl.material_index = 2
        mats.append("M_WindowLitWarm")
    elif backdrop:
        ly = depth + 0.02
        L = [bm.verts.new(p) for p in [(-w / 2 + t, ly, t), (w / 2 - t, ly, t), (w / 2 - t, ly, h - t), (-w / 2 + t, ly, h - t)]]
        fl = bm.faces.new(L); fl.material_index = 2
        mats.append("M_WindowInterior")
    ob = new_obj(name, bm, mats)
    if kind == "arched":
        arch = arch_ring(w / 2, depth, name + "_Arch"); arch.location.z = h
        ob = join([ob, arch], name)
    return ob


def arch_ring(r, depth, name, material="M_TrimWhite", segs=12, t=0.08):
    bm = bmesh.new()
    outer = [bm.verts.new((math.cos(math.pi * i / segs) * (r + t), 0, math.sin(math.pi * i / segs) * (r + t))) for i in range(segs + 1)]
    inner = [bm.verts.new((math.cos(math.pi * i / segs) * r, 0, math.sin(math.pi * i / segs) * r)) for i in range(segs + 1)]
    outer2 = [bm.verts.new((v.co.x, depth, v.co.z)) for v in outer]
    inner2 = [bm.verts.new((v.co.x, depth, v.co.z)) for v in inner]
    for i in range(segs):
        bm.faces.new([outer[i], outer[i + 1], inner[i + 1], inner[i]])
        bm.faces.new([outer2[i], inner2[i], inner2[i + 1], outer2[i + 1]])
        bm.faces.new([outer[i], outer2[i], outer2[i + 1], outer[i + 1]])
        bm.faces.new([inner[i], inner[i + 1], inner2[i + 1], inner2[i]])
    bm.faces.new([outer[0], inner[0], inner2[0], outer2[0]]); bm.faces.new([outer[-1], outer2[-1], inner2[-1], inner[-1]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return new_obj(name, bm, [material])


def round_window(r=0.45, name="RoundWindow", lit=False, depth=0.14):
    """Oculus window: ring frame, cross bars, glass disc, vertical plane XZ centred at origin."""
    bm = bmesh.new()
    segs = 20; t = 0.09
    outer = [bm.verts.new((math.cos(2 * math.pi * i / segs) * (r + t), 0, math.sin(2 * math.pi * i / segs) * (r + t))) for i in range(segs)]
    inner = [bm.verts.new((math.cos(2 * math.pi * i / segs) * r, 0, math.sin(2 * math.pi * i / segs) * r)) for i in range(segs)]
    outer2 = [bm.verts.new((v.co.x, depth, v.co.z)) for v in outer]
    inner2 = [bm.verts.new((v.co.x, depth, v.co.z)) for v in inner]
    for i in range(segs):
        j = (i + 1) % segs
        bm.faces.new([outer[i], outer[j], inner[j], inner[i]])
        bm.faces.new([outer2[i], inner2[i], inner2[j], outer2[j]])
        bm.faces.new([outer[i], outer2[i], outer2[j], outer[j]])
        bm.faces.new([inner[i], inner[j], inner2[j], inner2[i]])
    add_box(bm, 0, -r, depth * 0.35, -0.02, r, depth * 0.65, 0.02)
    add_box(bm, 0, -0.02, depth * 0.35, -r, 0.02, depth * 0.65, r)
    disc = [bm.verts.new((math.cos(2 * math.pi * i / segs) * r, depth / 2, math.sin(2 * math.pi * i / segs) * r)) for i in range(segs)]
    f = bm.faces.new(disc); f.material_index = 1
    mats = ["M_TrimWhite", "M_GlassWindow"]
    if lit:
        d2 = [bm.verts.new((math.cos(2 * math.pi * i / segs) * r, depth + 0.02, math.sin(2 * math.pi * i / segs) * r)) for i in range(segs)]
        f2 = bm.faces.new(list(reversed(d2))); f2.material_index = 2; mats.append("M_WindowLitWarm")
    bmesh.ops.recalc_face_normals(bm, faces=[x for x in bm.faces if x.material_index == 0])
    return new_obj(name, bm, mats)


def door(w=1.1, h=2.4, double=False, name="Door", material="M_WoodDark", depth=0.12):
    """Panelled door leaf/leaves centred on x, bottom z=0, frame (casing) included, front face y=0."""
    bm = bmesh.new()
    t = 0.1
    # casing
    add_box(bm, 1, -w / 2 - t, -0.03, 0, -w / 2, depth + 0.03, h + t)
    add_box(bm, 1, w / 2, -0.03, 0, w / 2 + t, depth + 0.03, h + t)
    add_box(bm, 1, -w / 2 - t - 0.04, -0.05, h, w / 2 + t + 0.04, depth + 0.05, h + t + 0.06)
    leaves = [(-w / 2, w / 2)] if not double else [(-w / 2, -0.005), (0.005, w / 2)]
    for x0, x1 in leaves:
        add_box(bm, 0, x0, depth * 0.3, 0, x1, depth * 0.7, h)        # leaf slab
        lw = x1 - x0
        for (pz0, pz1) in [(0.15, h * 0.42), (h * 0.5, h - 0.15)]:      # raised panels both sides
            add_box(bm, 0, x0 + 0.09, depth * 0.3 - 0.015, pz0, x1 - 0.09, depth * 0.3, pz1)
            add_box(bm, 0, x0 + 0.09, depth * 0.7, pz0, x1 - 0.09, depth * 0.7 + 0.015, pz1)
        hx = x1 - 0.08 if (x0 < 0 and double) or not double else x0 + 0.08
        add_box(bm, 2, hx - 0.015, depth * 0.3 - 0.05, h * 0.45, hx + 0.015, depth * 0.3, h * 0.48)  # handle
    ob = new_obj(name, bm, [material, "M_TrimWhite", "M_Brass"])
    return ob

# ---------------------------------------------------------------- misc solids

def poly_slab(pts, z0, z1, name, top_mat, side_mat=None, bottom_mat=None):
    """Prism over a 2D polygon (any winding) from z0 to z1."""
    bm = bmesh.new()
    b = [bm.verts.new((x, y, z0)) for x, y in pts]; t = [bm.verts.new((x, y, z1)) for x, y in pts]
    ft = bm.faces.new(t); fb = bm.faces.new(list(reversed(b)))
    sides = [bm.faces.new([b[i], b[(i + 1) % len(pts)], t[(i + 1) % len(pts)], t[i]]) for i in range(len(pts))]
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.material_index = 0 if f.normal.z > 0.9 else (2 if f.normal.z < -0.9 else 1)
    return new_obj(name, bm, [top_mat, side_mat or top_mat, bottom_mat or top_mat])


def cone_roof(cx, cy, z, radius, height, sides=8, overhang=0.4, rot=math.pi / 8, name="ConeRoof", material="M_RoofSlate"):
    """Polygonal pyramid roof with soffit and an iron finial."""
    bm = bmesh.new(); r = radius + overhang
    ring = [bm.verts.new((cx + r * math.cos(rot + 2 * math.pi * i / sides), cy + r * math.sin(rot + 2 * math.pi * i / sides), z)) for i in range(sides)]
    apex = bm.verts.new((cx, cy, z + height))
    for i in range(sides): bm.faces.new([ring[i], ring[(i + 1) % sides], apex])
    f = bm.faces.new(list(reversed(ring))); f.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    roof = new_obj(name, bm, [material, "M_TrimWhite"])
    fin = lathe([(0.0, 0), (0.09, 0.0), (0.06, 0.25), (0.12, 0.4), (0.03, 0.6), (0.02, 1.3), (0.0, 1.4)], 10, name + "_Finial", "M_IronBlack")
    fin.location = (cx, cy, z + height - 0.1)
    return join([roof, fin], name)

def slab(x0, y0, z0, x1, y1, z1, name, top_mat, side_mat=None, bottom_mat=None):
    bm = bmesh.new(); add_box(bm, 0, x0, y0, z0, x1, y1, z1); bm.normal_update()
    for f in bm.faces:
        if f.normal.z > 0.9: f.material_index = 0
        elif f.normal.z < -0.9: f.material_index = 2
        else: f.material_index = 1
    return new_obj(name, bm, [top_mat, side_mat or top_mat, bottom_mat or top_mat])


def box_obj(x0, y0, z0, x1, y1, z1, name, material):
    bm = bmesh.new(); add_box(bm, 0, x0, y0, z0, x1, y1, z1)
    return new_obj(name, bm, [material])


def column(height=3.0, r=0.16, name="Column", material="M_TrimWhite"):
    prof = [(r * 1.4, 0), (r * 1.4, 0.12), (r * 1.15, 0.18), (r, 0.25), (r * 0.92, height - 0.3), (r * 1.1, height - 0.2),
            (r * 1.35, height - 0.12), (r * 1.4, height)]
    return lathe(prof, 16, name, material)


def hip_roof(x0, y0, x1, y1, z, height, overhang=0.4, name="Roof", material="M_RoofSlate"):
    """Hip roof over a rectangle: ridge along the longer axis. Includes a soffit underside."""
    x0 -= overhang; y0 -= overhang; x1 += overhang; y1 += overhang
    bm = bmesh.new()
    w, d = x1 - x0, y1 - y0
    c = [bm.verts.new(p) for p in [(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)]]
    if w >= d:
        inset = d / 2
        r0 = bm.verts.new((x0 + inset, (y0 + y1) / 2, z + height)); r1 = bm.verts.new((x1 - inset, (y0 + y1) / 2, z + height))
        bm.faces.new([c[0], c[1], r1, r0]); bm.faces.new([c[1], c[2], r1]); bm.faces.new([c[2], c[3], r0, r1]); bm.faces.new([c[3], c[0], r0])
    else:
        inset = w / 2
        r0 = bm.verts.new(((x0 + x1) / 2, y0 + inset, z + height)); r1 = bm.verts.new(((x0 + x1) / 2, y1 - inset, z + height))
        bm.faces.new([c[0], c[1], r0]); bm.faces.new([c[1], c[2], r1, r0]); bm.faces.new([c[2], c[3], r1]); bm.faces.new([c[3], c[0], r0, r1])
    f = bm.faces.new(list(reversed(c))); f.material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return new_obj(name, bm, [material, "M_TrimWhite"])


def gable(width, height, depth, name="Gable", wall_mat="M_Brick", roof_mat="M_RoofSlate", overhang=0.35):
    """Front-facing gable: triangular brick face in XZ (x centred, base z=0, face at y=0) plus a
    small pitched roof running back `depth` metres, with white fascia boards on the rake."""
    bm = bmesh.new()
    a = [bm.verts.new(p) for p in [(-width / 2, 0, 0), (width / 2, 0, 0), (0, 0, height)]]
    b = [bm.verts.new(p) for p in [(-width / 2, depth, 0), (width / 2, depth, 0), (0, depth, height)]]
    bm.faces.new(a[::-1]); bm.faces.new(b)
    bm.faces.new([a[0], a[1], b[1], b[0]])
    # give the open prism thickness so the face renders from outside whatever way it was rotated
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.04)
    face = new_obj(name + "_Face", bm, [wall_mat])
    rb = bmesh.new()
    o = overhang; s = height / (width / 2)
    L = [rb.verts.new(p) for p in [(-width / 2 - o, -o, -o * s), (0, -o, height + 0.05), (0, depth, height + 0.05), (-width / 2 - o, depth, -o * s)]]
    R = [rb.verts.new(p) for p in [(0, -o, height + 0.05), (width / 2 + o, -o, -o * s), (width / 2 + o, depth, -o * s), (0, depth, height + 0.05)]]
    rb.faces.new(L); rb.faces.new(R)
    sol = bmesh.ops.solidify(rb, geom=rb.faces[:], thickness=0.12)
    roof = new_obj(name + "_Roof", rb, [roof_mat])
    fascia = trim_profile([(-width / 2 - o, -o - 0.02, -o * s - 0.25), (0, -o - 0.02, height - 0.2), (width / 2 + o, -o - 0.02, -o * s - 0.25)],
                          "belt", name + "_Fascia", "M_TrimWhite")
    fascia.rotation_euler = (0, 0, 0)
    return join([face, roof, fascia], name)


def export_fbx(objs, path):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
        for c in o.children_recursive: c.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, use_mesh_modifiers=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, object_types={"MESH", "EMPTY"})


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene
    s.unit_settings.system = "METRIC"
    return s


def render_preview(path, cam_loc, cam_target, night=True, res=(1600, 900), lens=24, extra_lights=()):
    s = bpy.context.scene
    engines = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    s.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in engines else "BLENDER_EEVEE_NEXT"
    s.render.resolution_x, s.render.resolution_y = res
    s.view_settings.view_transform = "AgX"
    cam = bpy.data.objects.get("PreviewCam")
    if not cam:
        cam = bpy.data.objects.new("PreviewCam", bpy.data.cameras.new("PreviewCam")); s.collection.objects.link(cam)
    cam.data.lens = lens
    cam.location = Vector(cam_loc)
    cam.rotation_euler = (Vector(cam_target) - Vector(cam_loc)).to_track_quat("-Z", "Y").to_euler()
    s.camera = cam
    w = s.world or bpy.data.worlds.new("W"); s.world = w; w.use_nodes = True
    bg = w.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = (0.012, 0.018, 0.04, 1) if night else (0.5, 0.6, 0.8, 1)
    bg.inputs[1].default_value = 1.0
    if not bpy.data.objects.get("PreviewMoon"):
        moon = bpy.data.objects.new("PreviewMoon", bpy.data.lights.new("PreviewMoon", "SUN")); s.collection.objects.link(moon)
        moon.rotation_euler = (math.radians(55), 0, math.radians(-35))
        moon.data.energy = 0.6 if night else 3.0; moon.data.color = (0.6, 0.7, 1.0) if night else (1, 1, 1)
    for i, (loc, energy, col) in enumerate(extra_lights):
        L = bpy.data.objects.new(f"PreviewLamp{i}", bpy.data.lights.new(f"PreviewLamp{i}", "POINT")); s.collection.objects.link(L)
        L.location = loc; L.data.energy = energy; L.data.color = col; L.data.shadow_soft_size = 0.3
    s.render.filepath = path
    bpy.ops.render.render(write_still=True)


def preview_objects():
    return {"PreviewCam", "PreviewMoon"} | {o.name for o in bpy.data.objects if o.name.startswith("PreviewLamp")}


def check_manifold(ob):
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bad = [e for e in bm.edges if not e.is_manifold]
    n = len(bad); bm.free()
    return n
