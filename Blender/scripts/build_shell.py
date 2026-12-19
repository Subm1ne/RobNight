# Written with Claude: assembles the Rob Night mansion shell from kit.py pieces, checks the layout,
# exports Mansion_Shell.fbx and renders night previews (exterior + grand hall).
# World: X east, Y north (back), Z up; front facade faces -Y. Origin = grand hall centre, ground floor.
import math, os, random, sys
sys.path.insert(0, os.path.dirname(__file__))
import importlib, kit; importlib.reload(kit)
import bpy
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
EXPORT = os.path.join(ROOT, "Blender", "export", "Mansion_Shell.fbx")
UNITY_DST = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Mansion", "Mansion_Shell.fbx")
PREV = os.path.join(ROOT, "Blender", "previews")
random.seed(7)

H = 3.6            # floor-to-floor
SLAB = 0.2         # floor slab thickness (upper floor slab spans z = H - SLAB .. H)
EXT_T = 0.3        # exterior wall thickness
INT_T = 0.2        # interior wall thickness
DOOR_W, DOOR_H = 1.2, 2.4

# ---------------------------------------------------------------- rooms (x0, y0, x1, y1, floor)
ROOMS = {
    "Hall":    (-5, -8, 5, 4, 0),
    "Dining":  (-13, -8, -5, 0, 0),
    "Library": (-13, 0, -5, 8, 0),
    "Salon":   (5, -8, 13, 0, 0),
    "Kitchen": (5, 0, 13, 8, 0),
    "Service": (-5, 4, 5, 8, 0),
    "Gallery": (-5, 1.6, 5, 4, 1),
    "Bedroom": (-13, -8, -5, 4, 1),
    "Office":  (5, -8, 13, 4, 1),
    "Corridor": (-13, 4, 13, 8, 1),
}
# doors between rooms: (roomA, roomB) -> used for the exit-count check
LINKS = [("Hall", "Dining"), ("Hall", "Salon"), ("Hall", "Service"), ("Dining", "Library"), ("Library", "Service"),
         ("Salon", "Kitchen"), ("Kitchen", "Service"), ("Hall", "Gallery"), ("Gallery", "Bedroom"), ("Gallery", "Office"),
         ("Gallery", "Corridor"), ("Corridor", "Bedroom"), ("Corridor", "Office")]
VALUABLES = [("Dining", (-9, -4, 0)), ("Library", (-11.5, 6.5, 0)), ("Salon", (11.5, -6.5, 0)),
             ("Bedroom", (-11.5, -6, H)), ("Office", (11.5, 2.5, H)), ("Gallery", (0, 3.6, H))]

built = {"ext": [], "int_g": [], "int_u": [], "trim": [], "windows": [], "doors": [], "floors_g": [], "floors_u": [],
         "ceil": [], "roof": [], "stairs": [], "gallery": [], "deco": []}


def seg(p0, p1, z0, h, thick, openings, face, back, centred=False, name="Wall"):
    """Wall from p0 to p1 (axis aligned). Interior (back face) is to the LEFT of travel direction.
    openings: (kind, offset_from_p0, sill, w, h)."""
    p0, p1 = Vector((p0[0], p0[1], 0)), Vector((p1[0], p1[1], 0))
    L = (p1 - p0).length
    ob = kit.wall(L, h, thick, openings, name, face, back)
    ang = math.atan2(p1.y - p0.y, p1.x - p0.x)
    ob.rotation_euler = (0, 0, ang)
    left = Vector((-math.sin(ang), math.cos(ang), 0))
    off = -left * (thick / 2) if centred else Vector((0, 0, 0))
    ob.location = Vector((p0.x, p0.y, z0)) + off
    return ob, ang, left


def put_windows(p0, ang, left, z0, thick, openings, lit_chance=0.45, kind_override=None):
    for kind, off, sill, w, h in openings:
        if kind != "window": continue
        d = Vector((math.cos(ang), math.sin(ang), 0))
        c = Vector((p0[0], p0[1], 0)) + d * (off + w / 2) + left * ((thick - 0.12) / 2)
        lit = random.random() < lit_chance
        wk = kind_override or ("arched" if h >= 2.4 else "sash")
        hh = h - (w / 2 if wk == "arched" else 0)
        wob = kit.window_frame(w, hh, wk, "Win", lit=lit)
        wob.location = (c.x, c.y, z0 + sill); wob.rotation_euler = (0, 0, ang)
        built["windows"].append(wob)


def ext_wall(p0, p1, floor, openings, lit=0.45):
    z0 = floor * H
    ob, ang, left = seg(p0, p1, z0, H, EXT_T, openings, "M_Brick", "M_Wallpaper", name="ExtWall")
    built["ext"].append(ob)
    put_windows(p0, ang, left, z0, EXT_T, openings, lit)
    return ob


def int_wall(p0, p1, floor, openings, face="M_Wallpaper", back="M_Wallpaper", height=H):
    z0 = floor * H
    ob, ang, left = seg(p0, p1, z0, height, INT_T, openings, face, back, centred=True, name="IntWall")
    built["int_g" if floor == 0 else "int_u"].append(ob)
    return ob


def W(off, sill=0.8, w=1.4, h=2.2):
    return ("window", off, sill, w, h)


def D(off, w=DOOR_W, h=DOOR_H):
    return ("door", off, 0.0, w, h)

# ---------------------------------------------------------------- build
kit.reset_scene()

# --- exterior footprint, counter-clockwise (interior on the left of travel)
# front: recessed sections at y=-8, centre projection y=-9.5 (x -3..3), side bays y=-9.2 (x ±7..±12)
FRONT = [  # (p0, p1, ground openings, upper openings)
    ((-13, -8), (-12, -8), [], []),
    ((-12, -8), (-12, -9.2), [], []),
    ((-12, -9.2), (-7, -9.2), [W(0.8), W(2.8)], [W(0.8), W(2.8)]),
    ((-7, -9.2), (-7, -8), [], []),
    ((-7, -8), (-3, -8), [W(1.3)], [W(1.2, 0.0, 1.6, 2.5)]),
    ((-3, -8), (-3, -9.5), [], []),
    ((-3, -9.5), (3, -9.5), [D(2.2, 1.6, 2.7)], [W(2.1, 0.7, 1.8, 2.7)]),
    ((3, -9.5), (3, -8), [], []),
    ((3, -8), (7, -8), [W(1.3)], [W(1.2, 0.0, 1.6, 2.5)]),
    ((7, -8), (7, -9.2), [], []),
    ((7, -9.2), (12, -9.2), [W(0.8), W(2.8)], [W(0.8), W(2.8)]),
    ((12, -9.2), (12, -8), [], []),
    ((12, -8), (13, -8), [], []),
]
SIDES_BACK = [
    ((13, -8), (13, 8), [W(2.0), W(5.2), W(10.0), W(13.2)], [W(2.0), W(5.2), W(10.0), W(13.2)]),
    ((13, 8), (-13, 8), [W(2.0), W(5.5), D(12.4), W(17.5), W(21.5)], [W(2.0), W(5.5), W(9.0), W(15.6), W(19.5), W(22.6)]),
    ((-13, 8), (-13, -8), [W(2.0), W(5.2), W(10.0), W(13.2)], [W(2.0), W(5.2), W(10.0), W(13.2)]),
]
for p0, p1, g, u in FRONT + SIDES_BACK:
    ext_wall(p0, p1, 0, g)
    ext_wall(p0, p1, 1, u)

# --- interior walls, ground
int_wall((-5, -8), (-5, 4), 0, [D(1.0)])                                 # hall | dining (door y -7..-5.8)
int_wall((-5, 4), (-5, 8), 0, [D(1.4)])                                  # service | library
int_wall((5, -8), (5, 4), 0, [D(1.0)])                                   # hall | salon
int_wall((5, 4), (5, 8), 0, [D(1.4)])                                    # service | kitchen
int_wall((-5, 4), (5, 4), 0, [D(4.4)])                                   # hall | service (door x -0.6..0.6)
int_wall((-13, 0), (-5, 0), 0, [D(3.4)])                                 # dining | library
int_wall((5, 0), (13, 0), 0, [D(3.4)])                                   # salon | kitchen
# --- interior walls, upper
int_wall((-5, -8), (-5, 4), 1, [D(10.0)])                                # bedroom | hall void + gallery door (y 2..3.2)
int_wall((5, -8), (5, 4), 1, [D(10.0)])                                  # office | hall void + gallery door
int_wall((-13, 4), (13, 4), 1, [D(3.4), D(12.4), D(21.4)])               # corridor | bedroom, gallery, office

# --- floors and ceilings
def floor_rect(x0, y0, x1, y1, z, mat, bucket, name="Floor"):
    built[bucket].append(kit.slab(x0, y0, z - SLAB, x1, y1, z, name, mat, "M_TrimWhite", "M_TrimWhite"))

FLOOR_MATS = {"Hall": "M_FloorParquet", "Dining": "M_FloorHerringbone", "Library": "M_FloorParquet", "Salon": "M_FloorHerringbone",
              "Kitchen": "M_Marble", "Service": "M_FloorParquet", "Gallery": "M_FloorParquet", "Bedroom": "M_Carpet",
              "Office": "M_FloorParquet", "Corridor": "M_FloorParquet"}
for r, (x0, y0, x1, y1, f) in ROOMS.items():
    if f == 0:
        floor_rect(x0, y0, x1, y1, 0.0, FLOOR_MATS[r], "floors_g")
floor_rect(-3, -9.5, 3, -8, 0.0, "M_Marble", "floors_g")             # entrance projection
floor_rect(-12, -9.2, -7, -8, 0.0, FLOOR_MATS["Dining"], "floors_g")
floor_rect(7, -9.2, 12, -8, 0.0, FLOOR_MATS["Salon"], "floors_g")
for r, (x0, y0, x1, y1, f) in ROOMS.items():
    if f == 1:
        floor_rect(x0, y0, x1, y1, H, FLOOR_MATS[r], "floors_u")
floor_rect(-12, -9.2, -7, -8, H, "M_Carpet", "floors_u")
floor_rect(7, -9.2, 12, -8, H, "M_FloorParquet", "floors_u")
floor_rect(-3, -9.5, 3, -8, H, "M_FloorParquet", "floors_u")  # landing over entrance (reached from hall? no: void)
# ceiling over upper floor + coffered hall ceiling
built["ceil"].append(kit.slab(-13, -9.5, 2 * H, 13, 8, 2 * H + 0.15, "Ceiling", "M_TrimWhite"))
for x in range(-4, 5, 2):
    built["ceil"].append(kit.box_obj(x - 0.12, -8, 2 * H - 0.3, x + 0.12, 1.6, 2 * H, "Beam", "M_WoodDark"))
for y in (-6, -3, 0):
    built["ceil"].append(kit.box_obj(-5, y - 0.12, 2 * H - 0.3, 5, y + 0.12, 2 * H, "Beam", "M_WoodDark"))

# --- grand double staircase (flights along the hall side walls, rising to the back gallery)
FL = 1.6
sl = kit.stair_flight(H, FL, name="Stairs_Hall_L"); sl.location = (-4.75, 1.6 - 20 * 0.28, 0)
sr = kit.stair_flight(H, FL, name="Stairs_Hall_R"); sr.location = (3.15, 1.6 - 20 * 0.28, 0)
built["stairs"] += [sl, sr]
slope = H / (20 * 0.28)
rl = kit.railing(20 * 0.28, name="Rail_StairL", slope=slope); rl.rotation_euler = (0, 0, math.radians(90))
rl.location = (-4.75 + FL, 1.6 - 20 * 0.28, 0.02)
rr = kit.railing(20 * 0.28, name="Rail_StairR", slope=slope); rr.rotation_euler = (0, 0, math.radians(90))
rr.location = (3.15, 1.6 - 20 * 0.28, 0.02)
rg = kit.railing(6.3, name="Rail_Gallery"); rg.location = (-3.15, 1.6, H)
built["gallery"] += [rl, rr, rg]
# gallery fascia: wooden beam under the gallery edge
built["gallery"].append(kit.box_obj(-5, 1.45, H - 0.55, 5, 1.75, H, "GalleryFascia", "M_WoodDark"))
for x in (-3.15, 3.15):
    built["gallery"].append(kit.column(H - 0.55, 0.14, "GalleryPillar", "M_WoodDark"))
    built["gallery"][-1].location = (x, 1.55, 0)

# --- wainscot panelling + chair rail (dark wood) on hall and library walls
def wainscot(x0, y0, x1, y1, z0, height, skip=()):
    """Thin wood boxes 3 cm proud of the walls of a room, skipping door spans (axis, a, b)."""
    t = 0.03; parts = []
    sides = [("y", y0 + INT_T / 2, x0, x1), ("y", y1 - INT_T / 2 - t, x0, x1), ("x", x0 + INT_T / 2, y0, y1), ("x", x1 - INT_T / 2 - t, y0, y1)]
    for ax, c, a0, a1 in sides:
        cuts = sorted([(a, b) for (sax, sc, a, b) in skip if sax == ax and abs(sc - c) < 0.4])
        cur = a0
        for a, b in cuts + [(a1, a1)]:
            if a - cur > 0.05:
                if ax == "y": parts.append(kit.box_obj(cur, c, z0, a, c + t, z0 + height, "Wainscot", "M_WoodDark"))
                else: parts.append(kit.box_obj(c, cur, z0, c + t, a, z0 + height, "Wainscot", "M_WoodDark"))
                # panel moulding rail on top
                if ax == "y": parts.append(kit.box_obj(cur, c - 0.02, z0 + height, a, c + t + 0.02, z0 + height + 0.06, "Rail", "M_WoodDark"))
                else: parts.append(kit.box_obj(c - 0.02, cur, z0 + height, c + t + 0.02, a, z0 + height + 0.06, "Rail", "M_WoodDark"))
            cur = max(cur, b)
    built["deco"] += parts

wainscot(-5, -8, 5, 4, 0, 2.4, skip=[("x", -5 + INT_T / 2, -7.0, -5.8), ("x", 5 - INT_T / 2 - 0.03, -7.0, -5.8),
                                      ("y", 4 - INT_T / 2 - 0.03, -0.6, 0.6), ("y", -8 + INT_T / 2, -1.0, 1.0)])
wainscot(-13, 0, -5, 8, 0, 1.1, skip=[("x", -5 - INT_T / 2 - 0.03, 5.4, 6.6), ("y", INT_T / 2, -9.6, -8.4)])
wainscot(-13, -8, -5, 0, 0, 1.1, skip=[("x", -5 - INT_T / 2 - 0.03, -7.0, -5.8), ("y", -INT_T / 2 - 0.03, -9.6, -8.4)])

# --- red carpet runner from the front door to the stairs
built["deco"].append(kit.box_obj(-1.0, -9.4, 0.0, 1.0, -2.0, 0.015, "Runner", "M_Carpet"))
built["deco"].append(kit.box_obj(-4.75, -3.8, 0.0, 4.75, -2.2, 0.015, "RunnerCross", "M_Carpet"))

# --- front door (closed, double) and entrance details
fd = kit.door(1.6, 2.7, True, "Door_Front"); fd.location = (0, -9.5 + 0.09, 0); built["doors"].append(fd)

# --- trims: belt course at first floor, cornice at the eaves
PERIM = [(-13, -8), (-12, -8), (-12, -9.2), (-7, -9.2), (-7, -8), (-3, -8), (-3, -9.5), (3, -9.5), (3, -8), (7, -8),
         (7, -9.2), (12, -9.2), (12, -8), (13, -8), (13, 8), (-13, 8)]
built["trim"].append(kit.trim_profile([(x, y, H - 0.1) for x, y in reversed(PERIM)], "belt", "Trim_Belt", closed=True))
built["trim"].append(kit.trim_profile([(x, y, 2 * H) for x, y in reversed(PERIM)], "cornice", "Trim_Cornice", closed=True))
built["trim"].append(kit.trim_profile([(x, y, 0.0) for x, y in reversed(PERIM)], "belt", "Trim_Plinth", "M_TrimWhite", closed=True))

# --- balconies with iron railings over porches (front recessed sections)
for sx in (-1, 1):
    x0, x1 = sorted((sx * 3, sx * 7))
    built["deco"].append(kit.slab(x0, -9.6, H - 0.25, x1, -8, H, "Balcony", "M_TrimWhite"))
    r = kit.railing(4.0, 1.0, 0.12, "Rail_Balcony", "M_IronBlack", newels=False); r.location = (x0, -9.5, H); built["deco"].append(r)
    for cx in (x0 + 0.35, x1 - 0.35):
        c = kit.column(H - 0.25, 0.14, "PorchColumn"); c.location = (cx, -9.3, 0); built["deco"].append(c)

# --- roof, gables, chimney
built["roof"].append(kit.hip_roof(-13, -8, 13, 8, 2 * H + 0.32, 4.2, 0.5, "Roof"))
for cx, fy, gw in ((0, -9.5, 6.4), (-9.5, -9.2, 5.4), (9.5, -9.2, 5.4)):
    g = kit.gable(gw, 2.6, 7.0, "Gable"); g.location = (cx, fy, 2 * H + 0.32); built["roof"].append(g)
    ow = kit.round_window(0.42, "Win_Round", lit=True); ow.location = (cx, fy + 0.02, 2 * H + 1.2); built["windows"].append(ow)
built["roof"].append(kit.box_obj(-11.8, 2.0, 0, -10.4, 3.4, 13.5, "Chimney", "M_Brick"))
built["roof"].append(kit.box_obj(-11.95, 1.85, 13.2, -10.25, 3.55, 13.5, "ChimneyCap", "M_TrimWhite"))
built["roof"].append(kit.box_obj(11.2, 2.0, 0, 12.4, 3.2, 13.0, "Chimney2", "M_Brick"))
built["roof"].append(kit.box_obj(11.05, 1.85, 12.7, 12.55, 3.35, 13.0, "Chimney2Cap", "M_TrimWhite"))

# --- chandelier (hall), simple brass + crystal for previews; Unity adds the light
ch_parts = [kit.lathe([(0.02, 0), (0.05, -0.4), (0.25, -0.9), (0.6, -1.1), (0.5, -1.25), (0.1, -1.5), (0.02, -1.7)], 16, "Chandelier", "M_Brass")]
for i in range(10):
    a = 2 * math.pi * i / 10
    b = kit.lathe([(0.0, 0), (0.05, 0.03), (0.04, 0.12), (0.0, 0.16)], 8, "Bulb", "M_LampBulb")
    b.location = (math.cos(a) * 0.75, math.sin(a) * 0.75, -1.15); ch_parts.append(b)
chain = kit.box_obj(-0.02, -0.02, 0, 0.02, 0.02, 1.2, "Chain", "M_Brass")
ch = kit.join(ch_parts + [chain], "Chandelier"); ch.location = (0, -3.5, 2 * H - 1.2)
built["deco"].append(ch)

# --- anchors
anchors = []
def anchor(name, loc):
    e = bpy.data.objects.new(name, None); e.empty_display_type = "ARROWS"; e.location = loc
    bpy.context.scene.collection.objects.link(e); anchors.append(e); return e

for r, (x0, y0, x1, y1, f) in ROOMS.items():
    anchor(f"Anchor_Room_{r}", ((x0 + x1) / 2, (y0 + y1) / 2 if r != "Gallery" else 2.8, f * H + 0.05))
for i, (room, loc) in enumerate(VALUABLES, 1):
    anchor(f"Valuable_Slot_{i:02d}", (loc[0], loc[1], loc[2] + 0.05))
anchor("Anchor_PlayerStart", (0, 20, 0.05))     # back garden (grounds built in Task 7)
anchor("Anchor_Exit", (0, 20, 0.05))
anchor("Anchor_BackDoor", (0, 8.6, 0.05))

# ---------------------------------------------------------------- checks
def inside(room, p):
    x0, y0, x1, y1, f = ROOMS[room]
    return x0 < p[0] < x1 and y0 < p[1] < y1 and abs(p[2] - f * H) < 0.5

for r in ROOMS:
    a = bpy.data.objects[f"Anchor_Room_{r}"]
    assert inside(r, a.location), f"anchor for {r} outside its room"
for i, (room, loc) in enumerate(VALUABLES, 1):
    assert inside(room, bpy.data.objects[f"Valuable_Slot_{i:02d}"].location), f"valuable {i} not in {room}"
assert {r for r, _ in VALUABLES if ROOMS[r][4] == 0} and {r for r, _ in VALUABLES if ROOMS[r][4] == 1}, "valuables on both floors"
exits = {r: 0 for r in ROOMS}
for a, b in LINKS: exits[a] += 1; exits[b] += 1
exits["Service"] += 1  # back door
for r, n in exits.items():
    need = 1 if r in ("Office", "Bedroom") else 2
    assert n >= need, f"{r} has {n} exits, needs {need}"
for s in (sl, sr):
    top = s.location.z + s["steps"] * s["step_rise"]
    assert abs(top - H) < 1e-3, "stairs must reach the upper floor"
    assert abs(s.location.y + s["steps"] * s["step_run"] - 1.6) < 1e-3, "stairs must land on the gallery edge"
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == "MESH")
assert tris < 400_000, f"too many triangles: {tris}"
print("SHELL CHECKS OK  tris=", tris)

# ---------------------------------------------------------------- group + export
def group(key, name):
    objs = built[key]
    return kit.join(objs, name) if objs else None

final = [group("ext", "Walls_Ext"), group("int_g", "Walls_Int_G"), group("int_u", "Walls_Int_U"), group("floors_g", "Floor_Ground"),
         group("floors_u", "Floor_Upper"), group("ceil", "Ceiling"), group("roof", "Roof"), group("trim", "Trim_Exterior"),
         group("windows", "Windows"), group("doors", "Doors"), group("gallery", "Gallery"), group("deco", "Interior_Trim")]
final = [o for o in final if o] + [sl, sr]
root = bpy.data.objects.new("Mansion_Shell", None); bpy.context.scene.collection.objects.link(root)
for o in final + anchors: o.parent = root
os.makedirs(os.path.dirname(EXPORT), exist_ok=True)
kit.export_fbx([root], EXPORT)
os.makedirs(os.path.dirname(UNITY_DST), exist_ok=True)
import shutil; shutil.copyfile(EXPORT, UNITY_DST)
print("EXPORTED", EXPORT)

# ---------------------------------------------------------------- previews (night)
ground = kit.slab(-40, -40, -0.05, 40, 40, 0.0, "PreviewGround", "M_Grass")
lamps = [((0, -3.5, 5.6), 1500, (1, 0.75, 0.45)), ((0, -12, 3.0), 400, (1, 0.8, 0.55)), ((-9, -4, 2.8), 400, (1, 0.75, 0.45)),
         ((9, -4, 2.8), 400, (1, 0.75, 0.45)), ((0, 2.8, 6.0), 500, (1, 0.75, 0.45)), ((-9, 6, 2.6), 300, (1, 0.75, 0.45))]
kit.render_preview(os.path.join(PREV, "shell_front.png"), (14, -34, 6.5), (0, -6, 6), night=True, lens=28, extra_lights=lamps)
kit.render_preview(os.path.join(PREV, "shell_hall.png"), (0, -8.8, 1.7), (0, 1.5, 3.4), night=True, lens=18)
print("PREVIEWS DONE")
