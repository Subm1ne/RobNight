# Written with Claude: the mansion's grounds and the street of a rich neighbourhood at night.
# Exports Mansion_Garden.fbx (ground, paths, hedges, fences, walls, fountain, trees, street, neighbour houses, anchors)
# and ph_garden.tsv (Poly Haven shrubs, lamps, benches, statue) for AssembleProps.Garden in Unity.
import math, os, random, sys
sys.path.insert(0, os.path.dirname(__file__))
import importlib, kit, props; importlib.reload(kit); importlib.reload(props)
import bpy, bmesh
from mansion_data import *

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
EXPORT = os.path.join(ROOT, "Blender", "export", "Mansion_Garden.fbx")
UNITY_FBX = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Mansion", "Mansion_Garden.fbx")
UNITY_TSV = os.path.join(ROOT, "Assets", "_Project", "Data", "ph_garden.tsv")
GZ = GROUND_Z
PX0, PX1, PY0, PY1 = -34.0, 34.0, -32.0, 40.0      # the mansion's plot (front fence at PY0, back wall at PY1)
rng = random.Random(7)

kit.reset_scene()
solid, soft, anchors, PH = [], [], [], []


def anchor(name, x, y, z):
    e = bpy.data.objects.new(name, None); e.location = (x, y, z); bpy.context.scene.collection.objects.link(e); anchors.append(e)


def light(kind, x, y, z):
    anchor(f"Light_{kind}_{sum(1 for a in anchors if a.name.startswith('Light_' + kind)):02d}", x, y, z)


def ph(mid, x, y, z=GZ, face=-90.0, mode="floor", s=1.0, col=True):
    PH.append((mid, x, y, z, face, mode, s, int(col), -1))


class Boxes:
    def __init__(self): self.bm, self.mats = bmesh.new(), []
    def add(self, m, *c):
        if m not in self.mats: self.mats.append(m)
        kit.add_box(self.bm, self.mats.index(m), *c)
    def obj(self, name):
        o = kit.new_obj(name, self.bm, self.mats); kit.world_uv(o); return o


def disc(cx, cy, r, z0, z1, mat, name, seg=32):
    return kit.poly_slab([(cx + r * math.cos(2 * math.pi * i / seg), cy + r * math.sin(2 * math.pi * i / seg)) for i in range(seg)], z0, z1, name, mat)


# ---------------------------------------------------------------- ground and paths
G = Boxes()
G.add("M_Grass", -90, -100, GZ - 0.3, 90, 70, GZ - 0.02)                    # lawns everywhere (plot + neighbours)
G.add("M_Gravel", -23.5, -15.5, GZ - 0.02, 23.5, 13.0, GZ + 0.005)          # gravel apron round the house
G.add("M_PathBrick", -1.3, PY0 - 0.2, GZ - 0.02, 1.3, -15.2, GZ + 0.02)     # front walk
G.add("M_PathBrick", -1.2, 12.5, GZ - 0.02, 1.2, 22.0, GZ + 0.02)          # back walk
G.add("M_PathBrick", -26, -24.2, GZ - 0.02, 26, -22.8, GZ + 0.02)          # front cross walk
G.add("M_Gravel", 18, PY0 - 0.2, GZ - 0.019, 23, -15.5, GZ + 0.004)         # driveway
for x in (-26, 26):
    G.add("M_PathBrick", x - 0.7, -24.2, GZ - 0.02, x + 0.7, 12.5, GZ + 0.02)  # side walks to the back
G.add("M_PathBrick", -26.7, 12.5, GZ - 0.02, 26.7, 13.9, GZ + 0.02)
# street: sidewalk, kerb, road, far sidewalk
G.add("M_StoneGrey", -90, -36.0, GZ - 0.02, 90, PY0 - 0.2, GZ + 0.12)
G.add("M_Asphalt", -90, -46.0, GZ - 0.06, 90, -36.0, GZ - 0.02)
G.add("M_StoneGrey", -90, -50.0, GZ - 0.02, 90, -46.0, GZ + 0.12)
for x in range(-88, 90, 6):
    G.add("M_TrimWhite", x, -41.08, GZ - 0.02, x + 3, -40.92, GZ - 0.015)     # dashed centre line
solid.append(G.obj("Ground"))
solid.append(disc(0, -23.5, 4.4, GZ - 0.02, GZ + 0.025, "M_PathBrick", "FrontPlaza"))
solid.append(disc(0, 26.0, 4.0, GZ - 0.02, GZ + 0.025, "M_PathBrick", "BackPlaza"))

# ---------------------------------------------------------------- fountain (front plaza)
f = [kit.lathe([(0.0, 0), (2.6, 0), (2.6, 0.55), (2.35, 0.6), (2.3, 0.15), (0.0, 0.15)], 32, "Basin", "M_StoneGrey"),
     kit.lathe([(0.0, 0), (0.35, 0), (0.25, 0.3), (0.18, 1.2), (0.3, 1.35), (1.0, 1.45), (1.0, 1.6), (0.15, 1.6), (0.1, 2.3), (0.22, 2.45), (0.0, 2.6)],
               24, "Spire", "M_StoneGrey")]
for o in f: o.location = (0, -23.5, GZ)
solid += f
w = disc(0, -23.5, 2.32, GZ + 0.42, GZ + 0.45, "M_Water", "Water"); soft.append(w)
w2 = disc(0, -23.5, 0.95, GZ + 1.5, GZ + 1.52, "M_Water", "Water2"); soft.append(w2)
light("Fountain", 0, -23.5, GZ + 0.7)

# ---------------------------------------------------------------- hedges
HEDGES = []
_leafy = bpy.data.textures.new("HedgeNoise", "CLOUDS"); _leafy.noise_scale = 0.22; _leafy.noise_depth = 2
def hedge(x0, y0, x1, y1, h=0.9):
    """A clipped box hedge: rounded edges, a lumpy leafy surface, box-projected UVs."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts: v.co = ((v.co.x + 0.5) * (x1 - x0), (v.co.y + 0.5) * (y1 - y0), (v.co.z + 0.5) * h)
    o = kit.new_obj("Hedge", bm, ["M_Hedge"]); o.location = (x0, y0, GZ - 0.05)
    rm = o.modifiers.new("Remesh", "REMESH"); rm.mode = "VOXEL"; rm.voxel_size = 0.09
    sm = o.modifiers.new("Smooth", "SMOOTH"); sm.iterations = 6; sm.factor = 0.8
    d = o.modifiers.new("Leaves", "DISPLACE"); d.texture = _leafy; d.strength = 0.11; d.mid_level = 0.5; d.texture_coords = "GLOBAL"
    dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    o.modifiers.clear(); old = o.data; o.data = me; bpy.data.meshes.remove(old)
    if not me.materials: me.materials.append(bpy.data.materials.get("M_Hedge") or bpy.data.materials.new("M_Hedge"))
    b2 = bmesh.new(); b2.from_mesh(me); uv = b2.loops.layers.uv.verify()
    for f in b2.faces:
        n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            c = o.matrix_world @ l.vert.co
            l[uv].uv = ((c.y, c.z) if ax == 0 else (c.x, c.z) if ax == 1 else (c.x, c.y))
    b2.to_mesh(me); b2.free()
    for poly in me.polygons: poly.use_smooth = True
    HEDGES.append(o)
for sx in (-1, 1):
    a, b = sorted((sx * 1.6, sx * 2.3)); hedge(a, PY0 + 1.2, b, -28.5)
    a, b = sorted((sx * 1.6, sx * 2.3)); hedge(a, -18.6, b, -15.8)
    a, b = sorted((sx * 5.0, sx * 24.5)); hedge(a, PY0 + 1.0, b, PY0 + 1.7, 1.2)          # behind the front fence
    a, b = sorted((sx * 1.5, sx * 2.1)); hedge(a, 13.9, b, 21.0, 0.7)
    a, b = sorted((sx * 27.4, sx * 28.0)); hedge(a, -24.2, b, 12.5, 1.6)                  # side screens
for k in range(4):                                                                         # parterre beds left/right of the walk
    for sx in (-1, 1):
        cx = sx * (7 + k * 4.5)
        hedge(cx - 1.6, -28.5, cx + 1.6, -28.0, 0.55); hedge(cx - 1.6, -26.6, cx + 1.6, -26.1, 0.55)
        hedge(cx - 1.6, -28.5, cx - 1.1, -26.1, 0.55); hedge(cx + 1.1, -28.5, cx + 1.6, -26.1, 0.55)
solid.append(kit.join(HEDGES, "Hedges"))

# ---------------------------------------------------------------- front iron fence, piers and gates
F = Boxes(); P = Boxes()
def fence_run(x0, x1, y, along_x=True, h=1.9):
    L = abs(x1 - x0); n = int(L / 0.14)
    for i in range(n):
        t = x0 + (x1 - x0) * (i + 0.5) / n
        if along_x: F.add("M_IronBlack", t - 0.012, y - 0.012, GZ + 0.35, t + 0.012, y + 0.012, GZ + h - (0.0 if i % 2 else 0.12))
        else: F.add("M_IronBlack", y - 0.012, t - 0.012, GZ + 0.35, y + 0.012, t + 0.012, GZ + h - (0.0 if i % 2 else 0.12))
    for z in (GZ + 0.45, GZ + h - 0.25):
        a, b = sorted((x0, x1))
        if along_x: F.add("M_IronBlack", a, y - 0.02, z, b, y + 0.02, z + 0.04)
        else: F.add("M_IronBlack", y - 0.02, a, z, y + 0.02, b, z + 0.04)
def pier(x, y, h=2.3, cap=True):
    P.add("M_Brick", x - 0.35, y - 0.35, GZ, x + 0.35, y + 0.35, GZ + h)
    P.add("M_StoneGrey", x - 0.45, y - 0.45, GZ + h, x + 0.45, y + 0.45, GZ + h + 0.12)
    if cap: P.add("M_StoneGrey", x - 0.2, y - 0.2, GZ + h + 0.12, x + 0.2, y + 0.2, GZ + h + 0.4)
def low_wall(x0, x1, y): P.add("M_Brick", x0, y - 0.2, GZ, x1, y + 0.2, GZ + 0.35); P.add("M_StoneGrey", x0, y - 0.25, GZ + 0.35, x1, y + 0.25, GZ + 0.4)

xs = [-34, -29, -24, -19, -14, -9, -4, -1.9, 1.9, 4, 9, 14, 17.6, 23.4, 29, 34]
for i, x in enumerate(xs):
    pier(x, PY0, 2.8 if abs(x) in (1.9, 17.6, 23.4) else 2.3)
    if i + 1 < len(xs) and (x, xs[i + 1]) not in ((-1.9, 1.9), (17.6, 23.4)):
        low_wall(x + 0.35, xs[i + 1] - 0.35, PY0); fence_run(x + 0.35, xs[i + 1] - 0.35, PY0)
for x in (-1.9, 17.6):                       # gate posts lamps
    light("GateLamp", x, PY0, GZ + 3.4); light("GateLamp", x + (3.8 if x < 0 else 5.8), PY0, GZ + 3.4)
# walk gate: two leaves, one ajar
for sx, ang in ((-1, -18), (1, 0)):
    leaf = Boxes()
    n = 12
    for i in range(n):
        t = 0.05 + 1.45 * (i + 0.5) / n
        leaf.add("M_IronBlack", t - 0.013, -0.013, 0.1, t + 0.013, 0.013, 2.0 + 0.25 * math.sin(math.pi * t / 1.55))
    for z in (0.15, 1.0, 1.75): leaf.add("M_IronBlack", 0, -0.025, z, 1.55, 0.025, z + 0.05)
    lo = leaf.obj("GateLeaf"); lo.location = (sx * 1.55, PY0, GZ); lo.rotation_euler = (0, 0, math.radians(180 if sx > 0 else 0) + math.radians(ang)); solid.append(lo)
# drive gate closed
for sx in (-1, 1):
    leaf = Boxes()
    for i in range(18):
        t = 0.05 + 2.5 * (i + 0.5) / 18
        leaf.add("M_IronBlack", t - 0.014, -0.014, 0.1, t + 0.014, 0.014, 2.1 + 0.3 * math.sin(math.pi * t / 2.6))
    for z in (0.15, 1.1, 1.85): leaf.add("M_IronBlack", 0, -0.025, z, 2.6, 0.025, z + 0.05)
    lo = leaf.obj("DriveGate"); lo.location = (20.5 - sx * 2.55, PY0, GZ); lo.rotation_euler = (0, 0, 0 if sx > 0 else math.pi); solid.append(lo)
# side fences
for x in (PX0, PX1):
    ys = [PY0 + 5 * k for k in range(int((PY1 - PY0) / 5) + 1)]
    for a, b in zip(ys, ys[1:]):
        pier(x, b, 2.3, cap=False)
        fence_run(a + 0.35, b - 0.35, x, along_x=False)
        P.add("M_Brick", x - 0.2, a + 0.35, GZ, x + 0.2, b - 0.35, GZ + 0.35)
# back garden wall (the player climbs over it): brick with stone coping and buttress piers
P.add("M_Brick", PX0, PY1 - 0.25, GZ, PX1, PY1 + 0.25, GZ + 2.4)
P.add("M_StoneGrey", PX0, PY1 - 0.32, GZ + 2.4, PX1, PY1 + 0.32, GZ + 2.52)
for x in range(-30, 31, 6): P.add("M_Brick", x - 0.3, PY1 - 0.55, GZ, x + 0.3, PY1 - 0.25, GZ + 2.2)
solid += [F.obj("IronFence"), P.obj("Piers")]
anchor("Anchor_WallClimb", 0, PY1 - 0.6, GZ)

# ---------------------------------------------------------------- trees (procedural, read as dark night silhouettes)
def tree(x, y, h=None, kind="round"):
    h = h or rng.uniform(6.5, 9.5)
    trunk = kit.lathe([(0.0, 0), (0.32, 0), (0.22, 0.6), (0.17, h * 0.55), (0.0, h * 0.6)], 8, "Trunk", "M_WoodDark")
    parts = [trunk]
    if kind == "cone":
        for k in range(4):
            r, z0 = 2.2 - k * 0.5, 1.2 + k * h * 0.2
            c = kit.lathe([(0.0, 0), (r, 0.15), (r * 0.15, h * 0.35), (0.0, h * 0.36)], 9, "Fir", "M_Hedge"); c.location = (0, 0, z0); parts.append(c)
    else:
        for k in range(7):
            r = rng.uniform(1.4, 2.3)
            b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=1, radius=r)
            for v in b.verts: v.co *= rng.uniform(0.85, 1.1)
            o = kit.new_obj("Leaf", b, ["M_Hedge"])
            a = rng.uniform(0, 2 * math.pi); d = rng.uniform(0.3, 1.6) if k else 0
            o.location = (math.cos(a) * d, math.sin(a) * d, h * 0.62 + rng.uniform(-0.6, 1.4)); parts.append(o)
    t = kit.join(parts, "Tree"); t.location = (x, y, GZ); t.rotation_euler = (0, 0, rng.uniform(0, 6.28)); return t

trees = []
for x, y, k in [(-30, -28, "round"), (30, -28, "round"), (-30, -8, "cone"), (30, -6, "cone"), (-30, 6, "round"), (30, 8, "round"),
                (-29, 20, "round"), (29, 22, "round"), (-18, 34, "cone"), (-8, 36, "round"), (10, 35, "round"), (20, 34, "cone"),
                (-14, 22, "round"), (14, 24, "round"), (-24, 30, "round"), (26, 31, "round")]:
    trees.append((tree(x, y, kind=k), x, y, k))
for x in range(-80, 81, 16):                               # street trees on the far sidewalk
    if abs(x) > 2: trees.append((tree(x + 4, -48.6, rng.uniform(7, 9)), x + 4, -48.6, "round"))
# the procedural trees only keep the random sequence stable; Unity places real tree models from trees.tsv
TREES_TSV = os.path.join(ROOT, "Assets", "_Project", "Data", "trees.tsv")
open(TREES_TSV, "w").write("".join(f"{k}\t{x:.3f}\t{y:.3f}\t{GZ:.3f}\n" for _, x, y, k in trees))
for t, *_ in trees: bpy.data.objects.remove(t, do_unlink=True)

# ---------------------------------------------------------------- back garden: pergola and benches
PG = Boxes()
for x in (-2.6, 2.6):
    for y in (24.0, 28.0): PG.add("M_TrimWhite", x - 0.12, y - 0.12, GZ, x + 0.12, y + 0.12, GZ + 2.7)
for x in (-2.6, 2.6): PG.add("M_TrimWhite", x - 0.1, 23.5, GZ + 2.7, x + 0.1, 28.5, GZ + 2.9)
for k in range(9): y = 23.7 + k * 0.6; PG.add("M_TrimWhite", -3.2, y - 0.05, GZ + 2.9, 3.2, y + 0.05, GZ + 3.05)
solid.append(PG.obj("Pergola"))

# ---------------------------------------------------------------- neighbour houses (silhouettes, lit windows)
def house(cx, cy, w, d, floors, face_deg, seed):
    r = random.Random(seed); hh = floors * 3.4
    B = Boxes()
    B.add("M_Brick" if seed % 3 else "M_PlasterCream", -w / 2, -d / 2, 0, w / 2, d / 2, hh)
    B.add("M_TrimWhite", -w / 2 - 0.1, -d / 2 - 0.1, hh - 0.25, w / 2 + 0.1, d / 2 + 0.1, hh)
    B.add("M_StoneGrey", -w / 2 - 0.15, -d / 2 - 0.15, 0, w / 2 + 0.15, d / 2 + 0.15, 0.6)
    n = int(w / 2.6)
    for fl in range(floors):
        for i in range(n):
            x = -w / 2 + (i + 0.5) * w / n; z = 1.2 + fl * 3.4
            m = "M_WindowLitWarm" if r.random() < 0.35 else "M_GlassWindow"
            B.add(m, x - 0.55, -d / 2 - 0.03, z, x + 0.55, -d / 2 + 0.02, z + 1.7)
            B.add("M_TrimWhite", x - 0.7, -d / 2 - 0.08, z - 0.15, x + 0.7, -d / 2 + 0.02, z)
            B.add("M_TrimWhite", x - 0.7, -d / 2 - 0.06, z + 1.7, x + 0.7, -d / 2 + 0.02, z + 1.85)
    B.add("M_WoodDark", -0.7, -d / 2 - 0.05, 0.6, 0.7, -d / 2 + 0.02, 3.0)
    body = B.obj("NeighbourBody")
    roof = kit.hip_roof(-w / 2, -d / 2, w / 2, d / 2, hh, r.uniform(3.5, 5.0), 0.5, "NeighbourRoof")
    o = kit.join([body, roof], "Neighbour"); o.location = (cx, cy, GZ); o.rotation_euler = (0, 0, math.radians(face_deg + 90)); return o

for i, (x, y, w, d, fl, face) in enumerate([(-44, -66, 20, 14, 3, 90), (-14, -64, 16, 12, 2, 90), (14, -66, 22, 14, 3, 90), (46, -64, 18, 12, 2, 90),
                                            (-60, -6, 20, 16, 3, 0), (60, 2, 22, 16, 3, 180), (-62, 34, 18, 14, 2, 0), (62, 36, 18, 14, 2, 180),
                                            (-10, 64, 26, 16, 3, -90), (24, 62, 18, 14, 2, -90)]):
    solid.append(house(x, y, w, d, fl, face, i + 1))
# far boundary walls between the neighbours (hide the world edge)
WB = Boxes()
for x0, y0, x1, y1 in [(-90, -56, 90, -55.6), (-90, 54, 90, 54.4), (-48, -52, -47.6, 50), (47.6, -52, 48, 50)]:
    WB.add("M_Brick", x0, y0, GZ, x1, y1, GZ + 2.0); WB.add("M_StoneGrey", x0 - 0.05, y0 - 0.05, GZ + 2.0, x1 + 0.05, y1 + 0.05, GZ + 2.1)
solid.append(WB.obj("BoundaryWalls"))

# ---------------------------------------------------------------- Poly Haven dressing
for x in range(-30, 31, 10):                                         # street lamps, near side
    if x == 0: continue
    ph("street_lamp_01", x, -34.6, GZ + 0.12, 90); light("Street", x, -34.0, GZ + 4.4)
for x in range(-80, 81, 20):                                         # far side
    ph("street_lamp_01", x - 6, -47.3, GZ + 0.12, -90); light("Street", x - 6, -47.9, GZ + 4.4)
for y in (-20, -8):                                                  # garden lamps along the front walk
    for sx in (-1, 1): ph("street_lamp_02", sx * 1.8, y + (0 if y != -20 else -0.0), GZ, 0 if sx < 0 else 180); light("GardenLamp", sx * 1.8, y, GZ + 3.0)
for sx in (-1, 1):
    ph("street_lamp_02", sx * 1.8, 18.5, GZ, 0 if sx < 0 else 180); light("GardenLamp", sx * 1.8, 18.5, GZ + 3.0)
    ph("street_lamp_02", sx * 26, 0.0, GZ, 0 if sx < 0 else 180); light("GardenLamp", sx * 26, 0.0, GZ + 3.0)
# shrubs along the house and the hedges
for i, x in enumerate([-18, -14, -9.5, -6, 6, 9.5, 14, 18]):
    ph(f"shrub_0{1 + i % 4}", x, -14.4 if abs(x) < 13 else -11.4, GZ, 90)
for i, x in enumerate([-18, -12, -6, 6, 12, 18]):
    ph(f"shrub_0{1 + (i + 2) % 4}", x, 12.2, GZ, -90)
for y in (-6, 0, 6):
    ph("shrub_03", -21.6, y, GZ, 0); ph("shrub_02", 21.6, y, GZ, 180)
for k in range(4):
    for sx in (-1, 1): ph("shrub_04", sx * (7 + k * 4.5), -27.3, GZ, 90, s=0.8, col=False)
ph("gothic_statue", 0, 26.0, GZ, -90)
for a in (0, 180):
    x = 3.4 * math.cos(math.radians(a)); ph("painted_wooden_bench", x, 26.0, GZ, 180 if a == 0 else 0)
ph("outdoor_table_chair_set_01", -10.5, 17.5, GZ, -90)
ph("outdoor_table_chair_set_01", 10.5, 17.5, GZ, -90)
for x in (-4.8, 4.8): ph("planter_box_01", x, 13.2, GZ, -90)
for x, face in ((-6.2, -90), (6.2, -90)): ph("security_light", x, -12.05, 3.4, face, "wall", col=False)
for x in (-6.2, 6.2): ph("security_light", x, 10.05, 3.4, 90, "wall", col=False)
for x in (-20.2, 20.2): ph("security_light", x, 0.0, 3.4, 0 if x > 0 else 180, "wall", col=False)
for x, y in ((-6.2, -12.4), (6.2, -12.4)): light("Flood", x, y, 3.2)
for x, y in ((-6.2, 10.4), (6.2, 10.4)): light("Flood", x, y, 3.2)
for x in (-20.6, 20.6): light("Flood", x, 0.0, 3.2)

# patrol hints for guards outside
for i, (x, y) in enumerate([(0, -27), (-26, -24), (-26, 13), (-6, 27), (26, 13), (26, -24)]):
    anchor(f"Patrol_Garden_{i:02d}", x, y, GZ)

# ---------------------------------------------------------------- export
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in solid + soft)
print("GARDEN solid", len(solid), "soft", len(soft), "ph", len(PH), "anchors", len(anchors), "tris", tris)
S = kit.join(solid, "Garden_Solid"); Fx = kit.join(soft, "Garden_Soft")
root = bpy.data.objects.new("Mansion_Garden", None); bpy.context.scene.collection.objects.link(root)
for o in [S, Fx] + anchors: o.parent = root
kit.export_fbx([root], EXPORT)
import shutil; shutil.copyfile(EXPORT, UNITY_FBX)
open(UNITY_TSV, "w").write("".join(f"{m}\t{x:.4f}\t{y:.4f}\t{z:.4f}\t{f:.2f}\t{mo}\t{s:.3f}\t{c}\t{o}\n" for m, x, y, z, f, mo, s, c, o in PH))
print("EXPORTED", EXPORT)
