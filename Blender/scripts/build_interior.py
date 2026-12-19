# Written with Claude: furnishes the Rob Night mansion. Procedural props are built here and exported as
# Mansion_Props.fbx (with light and valuable anchors); Poly Haven models are listed in ph_layout.json for Unity's
# DressRooms.cs to place (coordinates in Blender space: X east, Y north, Z up; "face" = direction the front looks, deg).
import json, math, os, random, sys
sys.path.insert(0, os.path.dirname(__file__))
import importlib, kit, props; importlib.reload(kit); importlib.reload(props)
import bpy
from mansion_data import *

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
EXPORT = os.path.join(ROOT, "Blender", "export", "Mansion_Props.fbx")
UNITY_FBX = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Mansion", "Mansion_Props.fbx")
UNITY_JSON = os.path.join(ROOT, "Assets", "_Project", "Data", "ph_layout.tsv")
CEIL = {0: H - SLAB, 1: 2 * H}

kit.reset_scene()
solid, soft, anchors, PH = [], [], [], []


def anchor(name, x, y, z):
    e = bpy.data.objects.new(name, None); e.location = (x, y, z); bpy.context.scene.collection.objects.link(e); anchors.append(e)


def light(kind, x, y, z):
    anchor(f"Light_{kind}_{sum(1 for a in anchors if a.name.startswith('Light_' + kind)):02d}", x, y, z)


def put(ob, x, y, z=0.0, face=-90.0, bucket=None):
    ob.location = (x, y, z); ob.rotation_euler = (ob.rotation_euler.x, ob.rotation_euler.y, math.radians(face + 90))
    (bucket if bucket is not None else solid).append(ob); return ob


def ph(mid, x, y, z=0.0, face=-90.0, mode="floor", s=1.0, col=True, on=None):
    """Poly Haven model. mode: floor (bottom at z), wallfloor (bottom at z, back on the wall at x,y), wall (centre at z,
    back on the wall), hang (top at z), on (bottom on top of item index `on`)."""
    PH.append({"id": mid, "x": x, "y": y, "z": z, "face": face, "mode": mode, "s": s, "col": col, "on": -1 if on is None else on})
    return len(PH) - 1


def ext(v): return v in (-20, 20, -10, 10)


def W(room, side, along):
    """Point on a room's inner wall face (wainscot included) and the direction facing into the room."""
    x0, y0, x1, y1, f = ROOMS[room]
    m = lambda v: 0.35 if ext(v) else 0.15
    return {"N": (along, y1 - m(y1), -90), "S": (along, y0 + m(y0), 90), "E": (x1 - m(x1), along, 180), "W": (x0 + m(x0), along, 0)}[side]


def against(room, side, along, depth, z=0.0):
    """Origin for a prop whose front plane is its origin and whose back (+Y) touches the wall."""
    x, y, face = W(room, side, along)
    a = math.radians(face)
    return x + math.cos(a) * depth, y + math.sin(a) * depth, z, face


def centred_against(room, side, along, depth, z=0.0):
    x, y, face = W(room, side, along); a = math.radians(face)
    return x + math.cos(a) * depth / 2, y + math.sin(a) * depth / 2, z, face


def valuable(i, builder):
    room, (x, y) = VALUABLES[i - 1]; f = ROOMS[room][4] * H
    ob, top = builder()
    face = math.degrees(math.atan2(*reversed(_into_room(room, x, y))))
    put(ob, x, y, f, face)
    anchor(f"Valuable_Top_{i:02d}", x, y, f + top)


def _into_room(room, x, y):
    x0, y0, x1, y1, _ = ROOMS[room]; cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    dx, dy = cx - x, cy - y
    return (math.copysign(1, dx), 0) if abs(dx) > abs(dy) else (0, math.copysign(1, dy))


def chandelier(room, mid="Chandelier_01", x=None, y=None):
    x0, y0, x1, y1, f = ROOMS[room]
    x = (x0 + x1) / 2 if x is None else x; y = (y0 + y1) / 2 if y is None else y
    ph(mid, x, y, f * H + CEIL[f] if f == 0 else CEIL[1], 0, "hang", 0.011 if mid == "Chandelier_01" else 1.0, col=False)  # Chandelier_01 is authored in cm
    light("Chandelier", x, y, (f * H + CEIL[f] if f == 0 else CEIL[1]) - 0.9)


def frame(mid, room, side, along, z, s=1.0):
    x, y, face = W(room, side, along); ph(mid, x, y, z, face, "wall", s, col=False)


def sconce(room, side, along, z):
    x, y, face = W(room, side, along); put(props.sconce(), x, y, z, face, soft)
    a = math.radians(face); light("Sconce", x + math.cos(a) * 0.25, y + math.sin(a) * 0.25, z + 0.2)


def fireplace(room, side, along):
    f = ROOMS[room][4] * H
    x, y, z, face = against(room, side, along, 0.55, f)
    put(props.fireplace(), x, y, z, face)
    a = math.radians(face); bx, by, _ = W(room, side, along)
    light("Fire", x + math.cos(a) * 0.25, y + math.sin(a) * 0.25, f + 0.45)
    ph("ornate_mirror_01", bx, by, f + 2.25, face, "wall", col=False)
    ph("mantel_clock_01", bx + math.cos(a) * 0.3, by + math.sin(a) * 0.3, f + 1.5, face, "floor", col=False)
    for k in (-0.7, 0.7):
        ph("brass_candleholders", bx + math.cos(a) * 0.3 - math.sin(a) * k, by + math.sin(a) * 0.3 + math.cos(a) * k, f + 1.5, face, "floor", 0.8, col=False)


def bookshelf(room, side, a0, a1, h=2.7, seed=1):
    w = abs(a1 - a0); x, y, z, face = against(room, side, (a0 + a1) / 2, 0.42, ROOMS[room][4] * H)
    put(props.bookshelf(w, h, seed=seed), x, y, z, face)


def rug(x, y, w, d, floor, rot=0.0):
    put(props.rug(w, d), x, y, floor * H + 0.002, rot - 90, soft)


def toward(x, y, tx, ty): return math.degrees(math.atan2(ty - y, tx - x))


G, U = 0, H
# ============================================================ GROUND FLOOR
# --- Hall
ph("vintage_grandfather_clock_01", *W("Hall", "W", -8.6)[:2], G, 0, "wallfloor")
c = ph("ClassicConsole_01", *W("Hall", "E", -8.6)[:2], G, 180, "wallfloor")
ph("brass_vase_01", 0, 0, 0, 180, "on", col=False, on=c)
frame("ornate_mirror_01", "Hall", "E", -8.6, 1.95)
for sx in (-1, 1):
    ob, top = props.pedestal(); put(ob, sx * 4.35, -9.4, G, 90)
    ph("marble_bust_01", sx * 4.35, -9.4, top, 90 if sx < 0 else 90, "floor", col=False)
    ph("potted_plant_02", sx * 3.6, -3.75, G, 90)
    ph("sofa_03", sx * 2.75, 5.3, G, -90, "floor")
    for yy in (-7.2, -0.6):
        sconce("Hall", "W" if sx < 0 else "E", yy, 2.95)
for yy, mid in ((-6.6, "fancy_picture_frame_02"), (-1.2, "fancy_picture_frame_01")):
    frame(mid, "Hall", "W", yy, U + 1.9, 2.2)
    frame(mid, "Hall", "E", yy, U + 1.9, 2.2)
for x in (-3.6, 3.6):
    frame("hanging_picture_frame_03", "Gallery", "N", x, U + 1.75, 1.4)
for x in (-1.6, 1.6):
    sconce("Gallery", "N", x, U + 2.2)
put(props.keypad(), 1.45, -11.66, 1.45, 90, soft)
for x, face in ((-5.75, 45), (5.75, 135)):
    put(props.security_camera(), x, -9.72, 6.6, face, soft); anchor(f"Cam_Hall_{'W' if x < 0 else 'E'}", x, -9.72, 6.6)

# --- Parlor
rug(-9, -6.6, 3.6, 3.0, G)
ph("Sofa_01", -9, -8.45, G, 90)
ph("CoffeeTable_01", -9, -6.7, G, 90)
ph("GreenChair_01", -10.7, -5.5, G, toward(-10.7, -5.5, -9, -6.7))
ph("GreenChair_01", -7.3, -5.5, G, toward(-7.3, -5.5, -9, -6.7))
ph("vintage_cabinet_01", *W("Parlor", "W", -1.7)[:2], G, 0, "wallfloor")
ph("potted_plant_01", -6.7, -0.75, G, -90)
frame("hanging_picture_frame_02", "Parlor", "E", -8.0, 1.85, 1.2)
frame("fancy_picture_frame_01", "Parlor", "N", -11.0, 1.9, 1.3)
chandelier("Parlor", "Chandelier_01")

# --- Salon (+ turret bay)
fireplace("Salon", "W", -5)
rug(-17.4, -5, 3.6, 3.4, G)
ph("Sofa_01", -15.6, -5, G, 180)
ph("CoffeeTable_01", -17.3, -5, G, 0)
ph("ArmChair_01", -18.2, -7.4, G, 70)
ph("ArmChair_01", -18.2, -2.6, G, -70)
put(props.piano(), -16, -9.4, G, 90)
ph("vintage_grandfather_clock_01", *W("Salon", "E", -8.6)[:2], G, 180, "wallfloor")
t = ph("side_table_tall_01", -19.3, -0.7, G, 0)
ph("vintage_oil_lamp", 0, 0, 0, 0, "on", col=False, on=t); light("Lamp", -19.3, -0.7, 1.4)
frame("fancy_picture_frame_02", "Salon", "N", -18.6, 1.95, 1.4)
frame("hanging_picture_frame_01", "Salon", "E", -2.4, 1.9, 1.3)
chandelier("Salon", "Chandelier_02", -16.5, -5)
valuable(1, props.display_case)

# --- Library
bookshelf("Library", "S", -19.65, -16.75, seed=2); bookshelf("Library", "S", -15.25, -12.35, seed=3)
bookshelf("Library", "E", 0.65, 4.25, seed=4); bookshelf("Library", "E", 5.75, 9.65, seed=5)
for side, along in (("W", 8.0), ("W", 4.5), ("W", 1.5), ("N", -14.0), ("N", -18.0)):
    bookshelf("Library", side, along - 0.7, along + 0.7, h=0.8, seed=int(along * 10) % 97)
rug(-16, 4.6, 4.2, 3.2, G)
put(props.table(1.9, 0.95, 0.78, "M_WoodDark", "M_Leather", "Desk"), -16, 5.0, G, -90)
ph("book_encyclopedia_set_01", -16.5, 5.05, 0.78, -90, col=False)
ph("brass_candleholders", -15.4, 5.05, 0.78, -90, col=False)
light("Lamp", -15.4, 5.0, 1.3)
ph("GreenChair_01", -16, 5.95, G, -90)
ph("ArmChair_01", -17.3, 2.9, G, 60); ph("ArmChair_01", -14.7, 2.9, G, 120)
chandelier("Library", "Chandelier_03")
valuable(2, props.display_case)

# --- Billiard
put(props.billiard_table(), -9, 4.6, G, -90)
light("Lamp", -9, 3.8, 2.7); light("Lamp", -9, 5.4, 2.7)
ph("vintage_cabinet_01", *W("Billiard", "W", 8.0)[:2], G, 0, "wallfloor")
rt = ph("round_wooden_table_01", -7.5, 1.6, G, 0)
ph("brass_goblets", 0, 0, 0, 0, "on", col=False, on=rt)
ph("dining_chair_02", -7.5, 2.45, G, -90); ph("dining_chair_02", -7.5, 0.75, G, 90)
frame("hanging_picture_frame_01", "Billiard", "E", 3.0, 1.9, 1.2)
frame("hanging_picture_frame_02", "Billiard", "W", 2.2, 1.9, 1.1)
valuable(4, props.pedestal)

# --- Dining (+ east projection)
rug(16, -6, 3.0, 6.2, G, 90)
put(props.table(5.0, 1.25, 0.76, "M_WoodDark", "M_Velvet", "DiningTable"), 16, -6, G, 0)
for y in (-7.95, -6.65, -5.35, -4.05):
    ph("dining_chair_02", 15.05, y, G, 0); ph("dining_chair_02", 16.95, y, G, 180)
for y in (-7.2, -4.8):
    ph("brass_candleholders", 16, y, 0.76, 0, col=False); light("Lamp", 16, y, 1.3)
ph("ClassicConsole_01", *W("Dining", "W", -8.3)[:2], G, 0, "wallfloor")
ph("vintage_cabinet_01", *W("Dining", "W", -1.8)[:2], G, 0, "wallfloor")
frame("fancy_picture_frame_01", "Dining", "W", -8.3, 1.95, 1.3)
frame("hanging_picture_frame_03", "Dining", "N", 13.6, 1.85, 1.2)
fireplace("Dining", "E", -5)
ph("potted_plant_01", 12.7, -0.75, G, -90)
chandelier("Dining", "Chandelier_02", 16, -6)
valuable(3, props.display_case)

# --- Lounge
rug(9, -7.0, 3.6, 2.8, G)
ph("sofa_03", 9, -8.5, G, 90)
ph("gothic_coffee_table", 9, -6.9, G, 90)
ph("ArmChair_01", 7.3, -5.6, G, toward(7.3, -5.6, 9, -6.9)); ph("ArmChair_01", 10.7, -5.6, G, toward(10.7, -5.6, 9, -6.9))
ct = ph("round_wooden_table_01", 7.3, -2.0, G, 0)
ph("chess_set", 0, 0, 0, 0, "on", col=False, on=ct)
ph("dining_chair_02", 7.3, -2.85, G, 90); ph("dining_chair_02", 7.3, -1.15, G, -90)
ph("potted_plant_02", 11.3, -0.75, G, -90)
frame("hanging_picture_frame_02", "Lounge", "W", -8.2, 1.85, 1.2)
frame("hanging_picture_frame_03", "Lounge", "E", -8.2, 1.85, 1.2)
chandelier("Lounge", "Chandelier_03")

# --- Security room
x, y, z, face = centred_against("Security", "W", 3.0, 0.8, G); put(props.monitor_desk(), x, y, z, face); light("Screen", x + 0.6, y, 1.3)
ph("GreenChair_01", 7.7, 3.0, G, 180)
for yy in (8.6, 7.8):
    x, y, z, face = centred_against("Security", "E", yy, 1.0, G); put(props.server_rack(), x, y, z, face)
ph("GothicCabinet_01", *W("Security", "S", 7.0)[:2], G, 90, "wallfloor")
light("Lamp", 9, 5, 3.4)

# --- Kitchen
x, y, z, face = against("Kitchen", "W", 0, 0.62, G); put(props.kitchen_run(4.0), x, 0.3, G, face)
x, y, z, face = against("Kitchen", "W", 0, 0.62, G); put(props.kitchen_run(1.65), x, 8.0, G, face)
x, y, z, face = against("Kitchen", "W", 7.2, 0.62, G); put(props.range_stove(), x, 7.2, G, face)
x, y, z, face = against("Kitchen", "E", 0, 0.62, G); put(props.kitchen_run(9.35, uppers=False, sink_at=1.65), x, 9.65, G, face)
put(props.boxes("Island", [("M_PlasterCream", -1.2, -0.5, 0.1, 1.2, 0.5, 0.88), ("M_WoodDark", -1.15, -0.45, 0, 1.15, 0.45, 0.1),
                           ("M_Marble", -1.3, -0.6, 0.88, 1.3, 0.6, 0.93)]), 16, 5.0, G, 0)
ph("ceramic_vase_02", 16.4, 5.0, 0.93, 0, col=False); ph("antique_ceramic_vase_01", 15.5, 5.1, 0.93, 0, col=False)
ph("Lantern_01", 16, 5.0, CEIL[0], 0, "hang", col=False); light("Lamp", 16, 5.0, 2.8)
light("Lamp", 13.5, 2.5, 2.8)

# --- Service corridor
ph("painted_wooden_bench", *W("Service", "S", -3.4)[:2], G, 90, "wallfloor")
ph("vintage_cabinet_01", *W("Service", "S", 3.4)[:2], G, 90, "wallfloor")
ph("potted_plant_01", -5.3, 9.3, G, -90); ph("potted_plant_02", 5.3, 9.3, G, -90)
put(props.keypad(), 1.15, 9.66, 1.45, -90, soft)
put(props.security_camera(), 0, 9.66, 3.35, -90, soft); anchor("Cam_Service", 0, 9.66, 3.35)
light("Lamp", 0, 8, 3.3)

# ============================================================ UPPER FLOOR
# --- Gallery
for sx in (-1, 1):
    ph("ArmChair_01", sx * 2.5, 5.3, U, -90)
    st = ph("side_table_tall_01", sx * 3.45, 5.45, U, -90)
    ph("brass_vase_02", 0, 0, 0, 0, "on", col=False, on=st)

# --- Corridor
for x in (-12.5, -3.6, 3.6, 12.5):
    cc = ph("ClassicConsole_01", *W("Corridor", "S", x)[:2], U, 90, "wallfloor")
    ph("ceramic_vase_02" if x < 0 else "brass_vase_01", 0, 0, 0, 0, "on", col=False, on=cc)
    frame("hanging_picture_frame_01" if abs(x) > 5 else "fancy_picture_frame_01", "Corridor", "S", x, U + 1.9, 1.2)
for x in (-13.7, -4.8, 4.8, 13.7):
    sconce("Corridor", "S", x, U + 2.2)
ph("potted_plant_01", -19.3, 6.6, U, 0); ph("potted_plant_02", 19.3, 6.6, U, 180)
for x, face in ((-19.63, 0), (19.63, 180)):
    put(props.security_camera(), x, 8.0, U + 3.2, face, soft); anchor(f"Cam_Corridor_{'W' if x < 0 else 'E'}", x, 8.0, U + 3.2)

# --- Master bedroom (+ turret bay)
ph("GothicBed_01", *W("MasterBedroom", "E", -7.8)[:2], U, 180, "wallfloor")
for yy in (-9.3, -6.25):
    n = ph("ClassicNightstand_01", *W("MasterBedroom", "E", yy)[:2], U, 180, "wallfloor")
    ph("vintage_oil_lamp", 0, 0, 0, 0, "on", col=False, on=n)
light("Lamp", -12.6, -9.3, U + 1.2); light("Lamp", -12.6, -6.25, U + 1.2)
rug(-14.3, -7.8, 3.2, 3.6, 1)
frame("fancy_picture_frame_02", "MasterBedroom", "E", -7.8, U + 2.3, 1.2)
fireplace("MasterBedroom", "W", -5)
ph("ArmChair_01", -17.2, -5.0, U, 180)
ph("Rockingchair_01", -16, -11.0, U, 90)
ph("GothicCabinet_01", *W("MasterBedroom", "N", -18.0)[:2], U, -90, "wallfloor")
cm = ph("GothicCommode_01", *W("MasterBedroom", "N", -13.6)[:2], U, -90, "wallfloor")
ph("standing_picture_frame_01", 0, 0, 0, -90, "on", col=False, on=cm)
chandelier("MasterBedroom", "Chandelier_01", -15.5, -5)
valuable(5, props.display_case)

# --- Dressing room
for yy in (-8.6, -6.95):
    ph("GothicCabinet_01", *W("Dressing", "E", yy)[:2], U, 180, "wallfloor")
vc = ph("ClassicConsole_01", *W("Dressing", "E", -2.8)[:2], U, 180, "wallfloor")
frame("ornate_mirror_01", "Dressing", "E", -2.8, U + 1.65)
ph("throw_pillows_01", 0, 0, 0, 180, "on", col=False, on=vc)
ph("Ottoman_01", -9.2, -5.0, U, 0)
ph("vintage_suitcase", -11.2, -9.1, U, 45)
rug(-9.2, -5.0, 2.6, 2.6, 1)
chandelier("Dressing", "Chandelier_02")

# --- Guest rooms
for room, sx, mid in (("GuestWest", -1, "Chandelier_03"), ("GuestEast", 1, "Chandelier_01")):
    ph("GothicBed_01", *W(room, "N", sx * 18.6)[:2], U, -90, "wallfloor")
    n = ph("ClassicNightstand_01", *W(room, "N", sx * 17.05)[:2], U, -90, "wallfloor")
    ph("vintage_oil_lamp", 0, 0, 0, 0, "on", col=False, on=n); light("Lamp", sx * 17.05, 5.4, U + 1.2)
    ph("GothicCommode_01", *W(room, "W" if sx > 0 else "E", 1.2)[:2], U, 0 if sx > 0 else 180, "wallfloor")
    ph("ArmChair_01", sx * 13.3, 5.0, U, toward(sx * 13.3, 5.0, sx * 16, 3))
    rug(sx * 18.2, 3.2, 3.0, 2.4, 1)
    frame("hanging_picture_frame_02", room, "N", sx * 18.6, U + 2.2, 1.1)
    chandelier(room, mid)

# --- Trophy room
frame("bull_head", "Trophy", "W", 1.3, U + 2.2); frame("horse_head", "Trophy", "W", 4.8, U + 2.2); frame("lion_head", "Trophy", "E", 1.5, U + 2.2)
ph("vintage_cabinet_01", *W("Trophy", "N", -11.0)[:2], U, -90, "wallfloor")
ph("treasure_chest", -7.0, 0.75, U, 90)
ob, top = props.pedestal(); put(ob, -11.2, 0.8, U, 0); ph("horse_statue_01", -11.2, 0.8, U + top, 0, col=False)
rug(-9, 3, 3.0, 3.6, 1)
chandelier("Trophy", "Chandelier_02")
valuable(8, props.display_case)

# --- Art room
for yy, mid in ((-8.0, "fancy_picture_frame_01"), (-5.0, "fancy_picture_frame_02"), (-2.0, "fancy_picture_frame_01")):
    frame(mid, "ArtRoom", "W", yy, U + 1.8, 1.6)
frame("hanging_picture_frame_03", "ArtRoom", "E", -8.0, U + 1.8, 1.4); frame("hanging_picture_frame_01", "ArtRoom", "E", -2.0, U + 1.8, 1.4)
for x, mid in ((7.4, "marble_bust_01"), (10.6, "horse_statue_01")):
    ob, top = props.pedestal(); put(ob, x, -8.8, U, 90); ph(mid, x, -8.8, U + top, 90, col=False)
ph("painted_wooden_bench", 9, -2.6, U, -90)
chandelier("ArtRoom", "Chandelier_03", 9, -6.5)
valuable(7, props.display_case)

# --- Office (+ east projection)
put(props.table(2.0, 1.0, 0.78, "M_WoodDark", "M_Leather", "Desk"), 16, -6.6, U, 90)
ph("book_encyclopedia_set_01", 15.5, -6.6, U + 0.78, 90, col=False); ph("vintage_oil_lamp", 16.6, -6.6, U + 0.78, 90, col=False)
light("Lamp", 16.6, -6.6, U + 1.3)
ph("GreenChair_01", 16, -7.55, U, 90)
ph("ArmChair_01", 15.2, -4.9, U, -100); ph("ArmChair_01", 16.8, -4.9, U, -80)
bookshelf("Office", "W", -9.6, -6.0, seed=11); bookshelf("Office", "W", -4.0, -0.4, seed=12)
fireplace("Office", "E", -5)
rug(16, -6.2, 3.4, 3.0, 1)
frame("fancy_picture_frame_02", "Office", "N", 13.6, U + 1.9, 1.2)
chandelier("Office", "Chandelier_01", 16, -6)
valuable(6, props.safe)

# --- Study
put(props.table(1.6, 0.85, 0.78, "M_WoodDark", "M_Leather", "Desk"), 9.6, 2.2, U, -90)
ph("GreenChair_01", 9.6, 3.05, U, -90)
bookshelf("Study", "W", 0.2, 2.8, seed=21)
ph("ArmChair_01", 11.0, 5.1, U, -135)
ph("vintage_oil_lamp", 10.1, 2.2, U + 0.78, -90, col=False); light("Lamp", 10.1, 2.2, U + 1.3)
rug(9.4, 2.6, 3.0, 2.4, 1)
chandelier("Study", "Chandelier_02")

# ============================================================ EXTERIOR SECURITY
for x in (-4.4, 4.4):
    put(props.security_camera(), x, -12.03, 3.2, -90 + (20 if x > 0 else -20), soft); anchor(f"Cam_Front_{'W' if x < 0 else 'E'}", x, -12.03, 3.2)
for x in (-3.3, 3.3):
    put(props.security_camera(), x, 10.03, 3.0, 90 + (-20 if x > 0 else 20), soft); anchor(f"Cam_Back_{'W' if x < 0 else 'E'}", x, 10.03, 3.0)
put(props.keypad(), 1.15, 10.03, 1.45, 90, soft)

# ============================================================ CURTAINS (from the shell's window list)
for wd in json.load(open(os.path.join(ROOT, "Blender", "export", "windows.json"))):
    room = wd["room"]; z0 = wd["z0"]; top = z0 + wd["sill"] + wd["h"] + 0.12
    short = room in ("Kitchen", "Security", "Service") or room in VOIDS
    bottom = z0 + wd["sill"] - 0.25 if short else z0 + 0.02
    mat = "M_TrimWhite" if room in ("Kitchen", "Security", "Service") else "M_Velvet"
    face = math.degrees(math.atan2(wd["ny"], wd["nx"]))
    c = props.curtain_pair(wd["w"], top, bottom, mat)
    c.location = (wd["x"], wd["y"], 0); c.rotation_euler = (0, 0, math.radians(face + 90)); soft.append(c)

# ============================================================ export
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in solid + soft)
print("PROPS solid", len(solid), "soft", len(soft), "ph", len(PH), "anchors", len(anchors), "tris", tris)
assert all(f"Valuable_Top_{i:02d}" in bpy.data.objects for i in range(1, len(VALUABLES) + 1)), "every valuable slot has a display"
S = kit.join(solid, "Props_Solid"); F = kit.join(soft, "Props_Soft")
root = bpy.data.objects.new("Mansion_Props", None); bpy.context.scene.collection.objects.link(root)
for o in [S, F] + anchors: o.parent = root
kit.export_fbx([root], EXPORT)
import shutil; shutil.copyfile(EXPORT, UNITY_FBX)
os.makedirs(os.path.dirname(UNITY_JSON), exist_ok=True)
open(UNITY_JSON, "w").write("".join(f"{i['id']}\t{i['x']:.4f}\t{i['y']:.4f}\t{i['z']:.4f}\t{i['face']:.2f}\t{i['mode']}\t{i['s']:.3f}\t{int(i['col'])}\t{i['on']}\n" for i in PH))
print("EXPORTED", EXPORT)
