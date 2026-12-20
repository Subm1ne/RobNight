# Written with Claude: assembles the Rob Night mansion shell (v2: 40 x 25 m, 20 rooms on two floors, octagonal
# turret, front porch with balcony, back portico, dormers, chimneys, quoins, window hoods, interior trims) from
# kit.py pieces, checks the layout and exports Mansion_Shell.fbx.
# World: X east, Y north (back), Z up; front facade faces -Y. Origin = grand hall front centre, ground floor level.
import math, os, random, shutil, sys
sys.path.insert(0, os.path.dirname(__file__))
import importlib, kit; importlib.reload(kit)
import bmesh, bpy
from mathutils import Matrix, Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
EXPORT = os.path.join(ROOT, "Blender", "export", "Mansion_Shell.fbx")
UNITY_DST = os.path.join(ROOT, "Assets", "_Project", "Art", "Models", "Mansion", "Mansion_Shell.fbx")
random.seed(7)

from mansion_data import *   # rooms, heights, links, valuables
import json

# per-room look: wall paint, trim material, wainscot height (0 = none), wainscot material, floor
WOOD, WHITE = "M_WoodDark", "M_TrimWhite"
STYLE = {
    "Hall": ("M_Wallpaper", WOOD, 2.4, WOOD, "M_Marble"), "HallVoid": ("M_Wallpaper", WOOD, 0, WOOD, None),
    "Gallery": ("M_Wallpaper", WOOD, 1.0, WOOD, "M_FloorParquet"), "Service": ("M_PlasterCream", WOOD, 0, WOOD, "M_FloorParquet"),
    "Salon": ("M_PlasterSage", WHITE, 1.0, WHITE, "M_FloorHerringbone"), "Parlor": ("M_Wallpaper", WOOD, 1.0, WOOD, "M_FloorHerringbone"),
    "Library": (WOOD, WOOD, 0, WOOD, "M_FloorParquet"), "Billiard": ("M_PlasterGreen", WOOD, 1.2, WOOD, "M_FloorParquet"),
    "Dining": ("M_Wallpaper", WOOD, 1.1, WOOD, "M_FloorHerringbone"), "Lounge": ("M_PlasterCream", WHITE, 1.0, WHITE, "M_FloorHerringbone"),
    "Kitchen": (WHITE, WHITE, 0, WHITE, "M_Marble"), "Security": ("M_PlasterCream", WHITE, 0, WHITE, "M_FloorParquet"),
    "Corridor": ("M_Wallpaper", WOOD, 1.0, WOOD, "M_FloorParquet"), "MasterBedroom": ("M_PlasterBlue", WHITE, 1.0, WHITE, "M_Carpet"),
    "Dressing": ("M_PlasterCream", WHITE, 0, WHITE, "M_Carpet"), "GuestWest": ("M_PlasterSage", WHITE, 0, WHITE, "M_FloorParquet"),
    "Trophy": (WOOD, WOOD, 0, WOOD, "M_FloorParquet"), "Office": ("M_PlasterGreen", WOOD, 1.2, WOOD, "M_FloorParquet"),
    "ArtRoom": ("M_Wallpaper", WHITE, 1.0, WHITE, "M_FloorHerringbone"), "GuestEast": ("M_PlasterBlue", WHITE, 0, WHITE, "M_Carpet"),
    "Study": ("M_PlasterGreen", WOOD, 1.0, WOOD, "M_FloorParquet"),
}

built = {k: [] for k in ("ext", "int_g", "int_u", "floors_g", "floors_u", "ceil", "roof", "trim", "windows", "doors",
                         "stairs", "gallery", "hall", "porch", "foundation", "turret")}


class Boxes:
    """Many small axis-aligned boxes collected into one bmesh per material (fast, few objects)."""
    def __init__(self): self.bms = {}
    def add(self, mat, x0, y0, z0, x1, y1, z1):
        kit.add_box(self.bms.setdefault(mat, bmesh.new()), 0, x0, y0, z0, x1, y1, z1)
    def build(self, name):
        return kit.join([kit.new_obj(f"{name}_{m}", bm, [m]) for m, bm in self.bms.items()], name)

INT_TRIM, FACADE = Boxes(), Boxes()
WINDOWS = []


def room_at(x, y, floor):
    for r, (x0, y0, x1, y1, f) in ROOMS.items():
        if f == floor and x0 < x < x1 and y0 < y < y1: return r
    for r, rects in EXTENSIONS.items():
        if ROOMS[r][4] == floor and any(x0 < x < x1 and y0 < y < y1 for x0, y0, x1, y1 in rects): return r
    return None


def wbox(B, mat, p0, d, n, a0, a1, s0, s1, z0, z1):
    """Box in wall coordinates: a along the wall, s along its left normal. Axis-aligned walls only."""
    pts = [p0 + d * a + n * s for a in (a0, a1) for s in (s0, s1)]
    B.add(mat, min(p.x for p in pts), min(p.y for p in pts), z0, max(p.x for p in pts), max(p.y for p in pts), z1)


def runs(L, cuts):
    cur, out = 0.0, []
    for a, b in sorted(cuts) + [(L, L)]:
        if a - cur > 0.03: out.append((cur, a))
        cur = max(cur, b)
    return out


def dress_side(p0, d, n, L, z0, face, sig, openings, room, ceiling):
    """Interior trims on one face of a wall: baseboard, crown, wainscot panelling, door and window casings."""
    if room is None or room not in STYLE: return
    _, trim, hw, wmat, _ = STYLE[room]
    S = lambda depth: (face, face + sig * depth)
    def cuts(zlo, zhi): return [(o, o + w) for k, o, sill, w, h in openings if sill < zhi and sill + h > zlo]
    for a0, a1 in runs(L, cuts(0, 0.18)):
        wbox(INT_TRIM, trim, p0, d, n, a0, a1, *S(0.025), z0, z0 + 0.18)
    ct = ceiling
    for a0, a1 in runs(L, cuts(ct - 0.26, ct)):
        wbox(INT_TRIM, trim, p0, d, n, a0, a1, *S(0.11), z0 + ct - 0.15, z0 + ct)
        wbox(INT_TRIM, trim, p0, d, n, a0, a1, *S(0.055), z0 + ct - 0.26, z0 + ct - 0.15)
    if hw > 0:
        for a0, a1 in runs(L, cuts(0.18, hw + 0.06)):
            wbox(INT_TRIM, wmat, p0, d, n, a0, a1, *S(0.018), z0 + 0.18, z0 + hw)
            wbox(INT_TRIM, wmat, p0, d, n, a0, a1, *S(0.045), z0 + hw, z0 + hw + 0.06)
            k = max(1, round((a1 - a0) / 0.85))
            for i in range(k + 1):
                a = a0 + (a1 - a0) * i / k
                wbox(INT_TRIM, wmat, p0, d, n, max(a0, a - 0.035), min(a1, a + 0.035), *S(0.032), z0 + 0.18, z0 + hw)
        for kind, o, sill, w, h in openings:   # panel under low window sills
            if kind == "window" and 0.3 < sill < hw:
                wbox(INT_TRIM, wmat, p0, d, n, o, o + w, *S(0.018), z0 + 0.18, z0 + sill - 0.05)
    for kind, o, sill, w, h in openings:
        if kind == "door":
            wbox(INT_TRIM, trim, p0, d, n, o - 0.1, o, *S(0.03), z0, z0 + h + 0.1)
            wbox(INT_TRIM, trim, p0, d, n, o + w, o + w + 0.1, *S(0.03), z0, z0 + h + 0.1)
            wbox(INT_TRIM, trim, p0, d, n, o - 0.14, o + w + 0.14, *S(0.045), z0 + h + 0.1, z0 + h + 0.22)
        else:
            wbox(INT_TRIM, trim, p0, d, n, o - 0.08, o + w + 0.08, face - sig * 0.1, face + sig * 0.06, z0 + sill - 0.05, z0 + sill)
            wbox(INT_TRIM, trim, p0, d, n, o - 0.08, o, *S(0.025), z0 + sill, z0 + sill + h)
            wbox(INT_TRIM, trim, p0, d, n, o + w, o + w + 0.08, *S(0.025), z0 + sill, z0 + sill + h)
            wbox(INT_TRIM, trim, p0, d, n, o - 0.08, o + w + 0.08, *S(0.025), z0 + sill + h, z0 + sill + h + 0.08)


def dress_facade(p0, d, n, z0, openings):
    """Stone sills, white lintels and keystones on the outside face (s = 0, outside is -n)."""
    for kind, o, sill, w, h in openings:
        if kind != "window": continue
        wbox(FACADE, "M_StoneGrey", p0, d, n, o - 0.1, o + w + 0.1, -0.1, 0.06, z0 + sill - 0.1, z0 + sill)
        top = z0 + sill + h
        wbox(FACADE, WHITE, p0, d, n, o - 0.15, o + w + 0.15, -0.06, 0.0, top, top + 0.22)
        m = o + w / 2
        wbox(FACADE, WHITE, p0, d, n, m - 0.12, m + 0.12, -0.09, 0.0, top - 0.05, top + 0.3)


def axis_aligned(d): return abs(d.x) < 1e-6 or abs(d.y) < 1e-6


def wall_piece(p0, p1, z0, height, thick, openings, centred, kind):
    """One straight wall. Picks per-side materials from the rooms either side, adds windows and trims."""
    p0, p1 = Vector((p0[0], p0[1], 0)), Vector((p1[0], p1[1], 0))
    L = (p1 - p0).length; d = (p1 - p0) / L; n = Vector((-d.y, d.x, 0))
    floor = round(z0 / H)
    mid = p0 + d * (L / 2)
    left = room_at(*(mid + n * 0.5).xy, floor)
    right = None if kind == "ext" else room_at(*(mid - n * 0.5).xy, floor)
    lmat = STYLE[left][0] if left in STYLE else WHITE
    rmat = "M_Brick" if kind == "ext" else (STYLE[right][0] if right in STYLE else WHITE)
    ob = kit.wall(L, height, thick, openings, "Wall", rmat, lmat)
    ob.rotation_euler = (0, 0, math.atan2(d.y, d.x))
    ob.location = Vector((p0.x, p0.y, z0)) - (n * (thick / 2) if centred else Vector())
    lface, rface = (thick / 2, -thick / 2) if centred else (thick, 0.0)
    ceiling = (H - SLAB) if floor == 0 else H
    if axis_aligned(d):
        dress_side(p0, d, n, L, z0, lface, +1, openings, left, ceiling)
        if kind == "ext": dress_facade(p0, d, n, z0, openings)
        else: dress_side(p0, d, n, L, z0, rface, -1, openings, right, ceiling)
    for k, o, sill, w, h in openings:
        if k != "window": continue
        if kind == "ext" and left in STYLE and axis_aligned(d):
            f = p0 + d * (o + w / 2) + n * lface
            WINDOWS.append({"x": f.x, "y": f.y, "nx": n.x, "ny": n.y, "w": w, "h": h, "sill": sill, "z0": z0, "room": left})
        c = p0 + d * (o + w / 2) + n * ((lface + rface) / 2 - 0.06)
        arched = h >= 2.6
        wob = kit.window_frame(w, h - (w / 2 if arched else 0), "arched" if arched else "sash", "Win", lit=random.random() < 0.4)
        wob.location = (c.x, c.y, z0 + sill); wob.rotation_euler = ob.rotation_euler
        built["windows"].append(wob)
    return ob


def Wn(center, w=1.3, sill=0.85, h=2.3): return ("window", center - w / 2, sill, w, h)
def Dr(center, w=DOOR_W, h=DOOR_H): return ("door", center - w / 2, 0.0, w, h)


def auto_windows(L, floor):
    if L < 1.9: return []
    n = max(1, int((L + 0.6) / 3.0))
    w = 1.3 if L / n >= 2.2 else 1.0
    return [Wn(L / n * (i + 0.5), w, 0.85 if floor == 0 else 0.8) for i in range(n)]


# ---------------------------------------------------------------- footprint (counter-clockwise, interior on the left)
FOOT = [(-20, -10)] + BAY + [(-5, -10), (-5, -12), (5, -12), (5, -10), (13, -10), (13, -12), (19, -12), (19, -10), (20, -10), (20, 10), (-20, 10)]


def special_openings(a, b, floor):
    """Openings for pieces that are not plain auto windows (doors, chimney walls, the entrance)."""
    (ax, ay), (bx, by) = a, b
    L = math.dist(a, b)
    if ay == by == -12 and ax == -5 and bx == 5:            # entrance projection front
        return [Wn(1.8, 1.2, 0.9, 2.2), Dr(5.0, 1.8, 2.9), Wn(8.2, 1.2, 0.9, 2.2)] if floor == 0 else \
               [Wn(1.6, 1.0, 0.9, 2.1), Wn(5.0, 2.0, 0.35, 3.2), Wn(8.4, 1.0, 0.9, 2.1)]
    if ay == by == 10 and ax == 6 and bx == -6 and floor == 0:   # back wall of the service corridor: back door
        return [Wn(2.2, 1.2), Dr(6.0, 1.4, 2.6), Wn(9.8, 1.2)]
    if abs(ax) == abs(bx) == 20 and min(ay, by) == -10 and max(ay, by) == 0:   # side walls with a chimney at y -6..-4
        return [Wn(2.0), Wn(8.0)]
    return None


def split_points(p0, p1, floor):
    """Room boundaries crossing an axis-aligned exterior edge: a piece never spans two rooms."""
    horizontal = p0[1] == p1[1]
    vals = set()
    for x0, y0, x1, y1, f in ROOMS.values():
        if f == floor: vals |= {x0, x1} if horizontal else {y0, y1}
    i = 0 if horizontal else 1
    lo, hi = sorted((p0[i], p1[i]))
    cuts = sorted(v for v in vals if lo + 1e-6 < v < hi - 1e-6)
    if p0[i] > p1[i]: cuts.reverse()
    pts = [p0] + [((c, p0[1]) if horizontal else (p0[0], c)) for c in cuts] + [p1]
    return list(zip(pts, pts[1:]))


kit.reset_scene()
for floor in (0, 1):
    for p0, p1 in zip(FOOT, FOOT[1:] + FOOT[:1]):
        pieces = split_points(p0, p1, floor) if (p0[0] == p1[0] or p0[1] == p1[1]) else [(p0, p1)]
        for a, b in pieces:
            L = math.dist(a, b)
            ops = special_openings(a, b, floor)
            built["ext"].append(wall_piece(a, b, floor * H, H, EXT_T, auto_windows(L, floor) if ops is None else ops, False, "ext"))

# --- interior walls from shared room edges; doors where rooms are linked
def shared_edges():
    out, names = [], list(ROOMS)
    for i, a in enumerate(names):
        for b in names[i + 1:]:
            ax0, ay0, ax1, ay1, fa = ROOMS[a]; bx0, by0, bx1, by1, fb = ROOMS[b]
            if fa != fb: continue
            for x in ({ax1} & {bx0}) | ({ax0} & {bx1}):
                lo, hi = max(ay0, by0), min(ay1, by1)
                if hi - lo > 0.01: out.append((a, b, fa, (x, lo), (x, hi)))
            for y in ({ay1} & {by0}) | ({ay0} & {by1}):
                lo, hi = max(ax0, bx0), min(ax1, bx1)
                if hi - lo > 0.01: out.append((a, b, fa, (lo, y), (hi, y)))
    return out

doors_built = set()
for a, b, f, p0, p1 in shared_edges():
    if {a, b} == {"HallVoid", "Gallery"}: continue
    L = math.dist(p0, p1)
    ops = []
    if frozenset((a, b)) in LINKSET:
        ops = [Dr(L / 2)]; doors_built.add(frozenset((a, b)))
    built["int_g" if f == 0 else "int_u"].append(wall_piece(p0, p1, f * H, H, INT_T, ops, True, "int"))

# ---------------------------------------------------------------- floors, ceilings, foundation
def outset(pts, dist):
    out = []
    for i in range(len(pts)):
        p, a, b = Vector(pts[i]), Vector(pts[i - 1]), Vector(pts[(i + 1) % len(pts)])
        n1 = Vector(((p - a).y, -(p - a).x)).normalized(); n2 = Vector(((b - p).y, -(b - p).x)).normalized()
        m = (n1 + n2); m = m * (dist / (1 + n1.dot(n2)))
        out.append(tuple(p + m))
    return out

for r, (x0, y0, x1, y1, f) in ROOMS.items():
    if r in VOIDS: continue
    z = f * H
    built["floors_g" if f == 0 else "floors_u"].append(kit.slab(x0, y0, z - SLAB, x1, y1, z, "Floor", STYLE[r][4], WHITE, WHITE))
for f in (0, 1):
    bucket = "floors_g" if f == 0 else "floors_u"
    built[bucket].append(kit.poly_slab(BAY, f * H - SLAB, f * H, "FloorBay", STYLE["Salon" if f == 0 else "MasterBedroom"][4], WHITE, WHITE))
    built[bucket].append(kit.slab(13, -12, f * H - SLAB, 19, -10, f * H, "FloorProj", STYLE["Dining" if f == 0 else "Office"][4], WHITE, WHITE))
built["floors_g"].append(kit.slab(-5, -12, -SLAB, 5, -10, 0, "FloorEntrance", "M_Marble", WHITE, WHITE))
built["ceil"].append(kit.slab(-20, -10, 2 * H, 20, 10, 2 * H + 0.15, "Ceiling", WHITE))
built["ceil"].append(kit.slab(-5, -12, 2 * H, 5, -10, 2 * H + 0.15, "CeilingEntrance", WHITE))
built["ceil"].append(kit.slab(13, -12, 2 * H, 19, -10, 2 * H + 0.15, "CeilingProj", WHITE))
built["ceil"].append(kit.poly_slab([oct_v(k) for k in range(8)], 2 * H, 2 * H + 0.15, "CeilingTurret", WHITE))
built["foundation"].append(kit.poly_slab(outset(FOOT, 0.08), GROUND_Z - 0.15, -0.01, "Foundation", "M_StoneGrey"))

# coffered ceilings: hall (double height), library, dining, billiard
for x in (-4, -2, 0, 2, 4):
    built["hall"].append(kit.box_obj(x - 0.12, -12, 2 * H - 0.32, x + 0.12, GALLERY_Y, 2 * H, "Beam", WOOD))
for y in (-9, -6, -3, 0):
    built["hall"].append(kit.box_obj(-6, y - 0.12, 2 * H - 0.32, 6, y + 0.12, 2 * H, "Beam", WOOD))
for room, along_y in (("Library", (2.5, 5.0, 7.5)), ("Dining", (-7.5, -5.0, -2.5)), ("Billiard", (3.3, 6.6))):
    x0, _, x1, _, _ = ROOMS[room]
    for y in along_y:
        built["hall"].append(kit.box_obj(x0, y - 0.1, H - SLAB - 0.24, x1, y + 0.1, H - SLAB, "Beam", WOOD))

# ---------------------------------------------------------------- grand double staircase and gallery
FL = 1.8
run = NSTEP * STEP_T
sl = kit.stair_flight(H, FL, STEP_R, STEP_T, name="Stairs_Hall_L"); sl.location = (-5.9, GALLERY_Y - run, 0)
sr = kit.stair_flight(H, FL, STEP_R, STEP_T, name="Stairs_Hall_R"); sr.location = (5.9 - FL, GALLERY_Y - run, 0)
slope = H / run
for x in (-5.9 + FL, 5.9 - FL):
    rl = kit.railing(run, name="Rail_Stair", slope=slope); rl.rotation_euler = (0, 0, math.radians(90))
    rl.location = (x, GALLERY_Y - run, 0.02); built["gallery"].append(rl)
rg = kit.railing(2 * (5.9 - FL), name="Rail_Gallery"); rg.location = (-(5.9 - FL), GALLERY_Y, H); built["gallery"].append(rg)
built["gallery"].append(kit.box_obj(-6, GALLERY_Y - 0.15, H - 0.55, 6, GALLERY_Y + 0.15, H - SLAB, "GalleryFascia", WOOD))
for x in (-3.9, -1.6, 1.6, 3.9):
    c = kit.column(H - 0.55, 0.15, "GalleryPillar", WOOD); c.location = (x, GALLERY_Y + 0.15, 0); built["gallery"].append(c)
built["hall"].append(kit.box_obj(-1.0, -11.9, 0.0, 1.0, -4.0, 0.015, "Runner", "M_Carpet"))
built["hall"].append(kit.box_obj(-5.9, -4.0, 0.0, 5.9, GALLERY_Y - run, 0.015, "RunnerCross", "M_Carpet"))
built["hall"].append(kit.box_obj(-1.0, GALLERY_Y + 0.2, H, 1.0, 7.0, H + 0.012, "RunnerUpper", "M_Carpet"))  # gallery to corridor runner
built["hall"].append(kit.box_obj(-19.6, 7.0, H, 19.6, 9.0, H + 0.012, "RunnerCorridor", "M_Carpet"))

# chandelier
ch_parts = [kit.lathe([(0.03, 0), (0.06, -0.5), (0.35, -1.1), (0.85, -1.35), (0.7, -1.5), (0.15, -1.8), (0.03, -2.1)], 20, "Chandelier", "M_Brass")]
for ring, (rad, z) in enumerate(((1.05, -1.4), (0.6, -0.95))):
    for i in range(14 if ring == 0 else 8):
        a = 2 * math.pi * i / (14 if ring == 0 else 8)
        b = kit.lathe([(0.0, 0), (0.06, 0.04), (0.045, 0.15), (0.0, 0.2)], 8, "Bulb", "M_LampBulb")
        b.location = (math.cos(a) * rad, math.sin(a) * rad, z); ch_parts.append(b)
        cr = kit.lathe([(0.0, 0), (0.03, -0.06), (0.0, -0.16)], 6, "Crystal", "M_Crystal")
        cr.location = (math.cos(a) * rad, math.sin(a) * rad, z - 0.08); ch_parts.append(cr)
ch_parts.append(kit.box_obj(-0.025, -0.025, 0, 0.025, 0.025, 1.6, "Chain", "M_Brass"))
ch = kit.join(ch_parts, "Chandelier"); ch.location = (0, -4.5, 2 * H - 1.6)   # exported alone: no shadows in Unity

# ---------------------------------------------------------------- doors
fd = kit.door(1.8, 2.9, True, "Door_Front"); fd.location = (0, -12 + 0.09, 0); built["doors"].append(fd)
bd = kit.door(1.4, 2.6, False, "Door_Back"); bd.location = (0, 10 - 0.09, 0); bd.rotation_euler = (0, 0, math.pi); built["doors"].append(bd)

# ---------------------------------------------------------------- facade: belts, cornice, quoins, brackets
PATH = list(reversed(FOOT))   # trim profiles extrude to the left of travel = outward on a clockwise path
built["trim"].append(kit.trim_profile([(x, y, 0.0) for x, y in PATH], "belt", "Trim_Plinth", "M_StoneGrey", closed=True))
built["trim"].append(kit.trim_profile([(x, y, H - 0.12) for x, y in PATH], "belt", "Trim_Belt", closed=True))
built["trim"].append(kit.trim_profile([(x, y, 2 * H) for x, y in PATH], "cornice", "Trim_Cornice", closed=True))
for i, p in enumerate(FOOT):
    a, b = Vector(FOOT[i - 1]), Vector(FOOT[(i + 1) % len(FOOT)]); pv = Vector(p)
    din, dout = (pv - a).normalized(), (b - pv).normalized()
    if din.x * dout.y - din.y * dout.x <= 0 or not (axis_aligned(din.to_3d()) and axis_aligned(dout.to_3d())): continue
    o = din - dout   # outward diagonal of a convex corner
    ox, oy = (1 if o.x > 0 else -1), (1 if o.y > 0 else -1)
    for k in range(int(2 * H / 0.36)):
        la, lb = (0.62, 0.36) if k % 2 == 0 else (0.36, 0.62)
        z = 0.12 + k * 0.36
        for ax_len, ay_len in ((la, EXT_T - 0.03), (EXT_T - 0.03, lb)):   # one block on each face, inside the wall
            xs, ys = (pv.x - ox * ax_len, pv.x + ox * 0.025), (pv.y - oy * ay_len, pv.y + oy * 0.025)
            FACADE.add(WHITE, min(xs), min(ys), z, max(xs), max(ys), z + 0.32)
for p0, p1 in zip(FOOT, FOOT[1:] + FOOT[:1]):
    v0, v1 = Vector(p0).to_3d(), Vector(p1).to_3d()
    L = (v1 - v0).length; d = (v1 - v0) / L; n = Vector((-d.y, d.x, 0))
    if not axis_aligned(d) or L < 1.5: continue
    k = int(L / 1.25)
    for i in range(k):
        a = (i + 0.5) * L / k
        wbox(FACADE, WHITE, v0, d, n, a - 0.06, a + 0.06, -0.34, 0.0, 2 * H - 0.42, 2 * H - 0.02)

# chimneys on both side walls (fireplaces of the salon and the dining room), with pots
for sx in (-1, 1):
    xo, xi = sx * 21.2, sx * 20.0
    built["roof"].append(kit.box_obj(min(xo, xi), -6.0, GROUND_Z, max(xo, xi), -4.0, 2 * H - 0.6, "Chimney", "M_Brick"))
    xo2 = sx * 20.95
    built["roof"].append(kit.box_obj(min(xo2, xi), -5.75, 2 * H - 0.6, max(xo2, xi), -4.25, 2 * H + 4.6, "ChimneyStack", "M_Brick"))
    built["roof"].append(kit.box_obj(min(xo2, xi) - 0.12, -5.87, 2 * H + 4.6, max(xo2, xi) + 0.12, -4.13, 2 * H + 4.85, "ChimneyCap", "M_StoneGrey"))
    for py in (-5.35, -4.65):
        pot = kit.lathe([(0.16, 0), (0.13, 0.15), (0.11, 0.45), (0.14, 0.55), (0.1, 0.6)], 10, "ChimneyPot", "M_Brick")
        pot.location = ((xo2 + xi) / 2, py, 2 * H + 4.85); built["roof"].append(pot)

# ---------------------------------------------------------------- roofs: main hip, gables, dormers, turret
Z_EAVE, ROOF_H, OVH = 2 * H + 0.32, 6.0, 0.5
built["roof"].append(kit.hip_roof(-20, -10, 20, 10, Z_EAVE, ROOF_H, OVH, "Roof"))
for cx, fy, gw, gh, gd in ((0, -12, 10.4, 4.2, 9.5), (16, -12, 6.4, 3.4, 8.0)):
    g = kit.gable(gw, gh, gd, "Gable"); g.location = (cx, fy, Z_EAVE); built["roof"].append(g)
    ow = kit.round_window(0.55 if gw > 8 else 0.42, "Win_Round", lit=True); ow.location = (cx, fy + 0.02, Z_EAVE + gh * 0.42)
    built["windows"].append(ow)
half = 10 + OVH
def roof_z(y): return Z_EAVE + ROOF_H * (half - abs(y)) / half
for sx, side in ((-8.8, -1), (8.8, -1), (-4.5, 1), (4.5, 1)):
    yf = side * (half - 2.2); zr = roof_z(yf)
    dw = kit.wall(2.0, 1.75, 0.12, [("window", 0.55, 0.3, 0.9, 1.2)], "Dormer", WHITE, WHITE)
    cheeks = [kit.box_obj(-1.0, 0, -0.5, -0.88, 3.0, 1.75, "DormerCheek", WHITE), kit.box_obj(0.88, 0, -0.5, 1.0, 3.0, 1.75, "DormerCheek", WHITE)]
    dw.data.transform(Matrix.Translation((-1.0, 0, 0)))
    win = kit.window_frame(0.9, 1.2, "sash", "Win", lit=random.random() < 0.5, backdrop=True); win.location = (0, 0.0, 0.3)   # no attic room behind
    dg = kit.gable(2.3, 0.95, 3.0, "DormerGable", WHITE); dg.location = (0, 0, 1.75)
    dormer = kit.join([dw] + cheeks + [win, dg], "Dormer")
    dormer.location = (sx, yf, zr - 0.05); dormer.rotation_euler = (0, 0, 0 if side < 0 else math.pi)
    built["roof"].append(dormer)

# back gables over the library and kitchen wings
for cx in (-14, 14):
    g = kit.gable(6.4, 3.4, 8.0, "Gable"); g.location = (cx, 10, Z_EAVE); g.rotation_euler = (0, 0, math.pi); built["roof"].append(g)
    ow = kit.round_window(0.42, "Win_Round", lit=True); ow.location = (cx, 10 - 0.02, Z_EAVE + 3.4 * 0.42); ow.rotation_euler = (0, 0, math.pi)
    built["windows"].append(ow)

# turret: full octagon above the west bay, with lit windows and a tall pyramid roof
TZ, TH = 2 * H, 3.6
for k in range(8):
    a, b = oct_v(k), oct_v((k + 1) % 8)
    front = (a[1] + b[1]) / 2 < OCT_C[1] - 0.5
    ops = [("window", (math.dist(a, b) - 0.95) / 2, 0.7, 0.95, 2.1)] if front else []
    w = kit.wall(math.dist(a, b), TH, 0.25, ops, "TurretWall", "M_Brick", WHITE)
    ang = math.atan2(b[1] - a[1], b[0] - a[0]); w.rotation_euler = (0, 0, ang)
    w.location = (a[0], a[1], TZ)
    built["turret"].append(w)
    if ops:
        mid = Vector(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, 0)); n = Vector((-math.sin(ang), math.cos(ang), 0))
        tw = kit.window_frame(0.95, 2.1, "sash", "Win", lit=True)
        c = mid + n * 0.065; tw.location = (c.x, c.y, TZ + 0.7); tw.rotation_euler = (0, 0, ang); built["windows"].append(tw)
OCT_PATH = [oct_v(k) for k in reversed(range(8))]
built["turret"].append(kit.trim_profile([(x, y, TZ) for x, y in OCT_PATH], "belt", "Turret_Belt", closed=True))
built["turret"].append(kit.trim_profile([(x, y, TZ + TH) for x, y in OCT_PATH], "cornice", "Turret_Cornice", closed=True))
built["turret"].append(kit.cone_roof(OCT_C[0], OCT_C[1], TZ + TH + 0.3, OCT_R, 5.2, 8, 0.45, name="Turret_Roof"))

# ---------------------------------------------------------------- front porch with balcony, back portico
# Every joint below is measured, not guessed: rays are cast against the built pieces and the parts are sized to
# meet their surfaces exactly (asserted to 1 mm).
from mathutils.bvhtree import BVHTree
_dg = bpy.context.evaluated_depsgraph_get()


def hit(objs, origin, direction):
    """Nearest surface point of objs along a ray (world space), or None."""
    best = None
    for o in objs:
        bvh = BVHTree.FromObject(o, _dg); inv = o.matrix_world.inverted()
        loc, _, _, d = bvh.ray_cast(inv @ Vector(origin), (inv.to_3x3() @ Vector(direction)).normalized())
        if loc is not None:
            w = o.matrix_world @ loc
            if best is None or (w - Vector(origin)).length < (best - Vector(origin)).length: best = w
    return best


P = built["porch"]
ROOF0, ROOF1 = H - 0.35, H - 0.05          # porch roof slab = balcony floor
P.append(kit.slab(-7.2, -15.2, GROUND_Z - 0.1, 7.2, -12, 0.0, "PorchFloor", "M_Marble", "M_StoneGrey"))
for i in (1, 2):
    P.append(kit.slab(-3.6, -15.2 - 0.34 * i, GROUND_Z - 0.1, 3.6, -15.2 - 0.34 * (i - 1), -STEP_R * i, "PorchStep", "M_StoneGrey"))
cols = {}
for x in (-6.8, -3.4, 3.4, 6.8):
    c = kit.column(ROOF0, 0.2, "PorchColumn"); c.location = (x, -14.8, 0); P.append(c); cols[x] = c
bpy.context.view_layer.update()
P.append(kit.slab(-7.4, -15.35, ROOF0, 7.4, -12, ROOF1, "PorchRoof", WHITE))
# beside the hall bay the facade steps back to y = -10: carry the balcony floor back to that brick face, so the
# balcony doors there open onto the balcony and not onto a 2 m drop
z_mid = (ROOF0 + ROOF1) / 2
face_y = {}
for sg in (-1, 1):
    back = hit(built["ext"], (sg * 6.6, -14.0, z_mid), (0, 1, 0))           # main facade brick face
    side = hit(built["ext"], (sg * 7.0, -11.0, z_mid), (-sg, 0, 0))         # side face of the hall bay
    assert back is not None and side is not None, "porch: facade faces not found"
    face_y[sg] = back.y
    x_in, x_out = (side.x, 7.4) if sg > 0 else (-7.4, side.x)
    P.append(kit.slab(x_in, -12, ROOF0, x_out, back.y, ROOF1, "PorchRoofWing", WHITE))
    assert hit(built["ext"], (sg * 6.6, back.y - 0.05, z_mid), (0, 1, 0)).y - back.y < 1e-3
P.append(kit.trim_profile([(7.4, face_y[1], H - 0.53), (7.4, -15.35, H - 0.53), (-7.4, -15.35, H - 0.53), (-7.4, face_y[-1], H - 0.53)],
                          "belt", "PorchFrieze", WHITE))
# balustrade: modular balusters at their own size, front run plus side runs that end on the brick face
fr = kit.railing(14.6, 0.95, 0.14, "Rail_Balcony", WHITE); fr.location = (-7.3, -15.25, ROOF1); P.append(fr)
for sg in (-1, 1):
    run = face_y[sg] - (-15.25)
    r = kit.railing(run, 0.95, 0.14, "Rail_Balcony", WHITE); r.rotation_euler = (0, 0, math.radians(90)); r.location = (sg * 7.3, -15.25, ROOF1); P.append(r)
# drainpipe (the climb up to the balcony): runs down the outer side of the east corner column, from the underside of the
# balcony floor to the porch floor, touching the column shaft
bpy.context.view_layer.update()
PIPE_R = 0.055
shaft = hit([cols[6.8]], (8.5, -14.8, 1.8), (-1, 0, 0)); floor_top = hit([P[0]], (shaft.x + PIPE_R, -14.8, 1.0), (0, 0, -1))
under = hit([o for o in P if o.name.startswith("PorchRoof")], (shaft.x + PIPE_R, -14.8, 1.0), (0, 0, 1))
assert shaft and floor_top and under, "drainpipe: column, floor or roof not found"
bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=PIPE_R, depth=under.z - floor_top.z,
                                    location=(shaft.x + PIPE_R, -14.8, (under.z + floor_top.z) / 2))
pipe = bpy.context.object; pipe.name = "Drainpipe"; pipe.data.materials.append(bpy.data.materials.get("M_IronBlack") or bpy.data.materials.new("M_IronBlack"))
for k in range(4):   # wall brackets: two rings around the pipe and column
    bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=PIPE_R + 0.012, depth=0.04, location=(shaft.x + PIPE_R, -14.8, floor_top.z + 0.6 + k * 0.85))
    b = bpy.context.object; b.data.materials.append(pipe.data.materials[0]); P.append(b)
P.append(pipe)
print("PORCH faces y:", round(face_y[-1], 3), round(face_y[1], 3), " pipe x:", round(shaft.x + PIPE_R, 3), " z:", round(floor_top.z, 3), round(under.z, 3))
P.append(kit.slab(-2.6, 10, GROUND_Z - 0.1, 2.6, 12.2, 0.0, "PorticoFloor", "M_StoneGrey"))
for i in (1, 2):
    P.append(kit.slab(-1.8, 12.2 + 0.34 * (i - 1), GROUND_Z - 0.1, 1.8, 12.2 + 0.34 * i, -STEP_R * i, "PorticoStep", "M_StoneGrey"))
for x in (-2.2, 2.2):
    c = kit.column(3.1, 0.16, "PorticoColumn"); c.location = (x, 11.85, 0); P.append(c)
P.append(kit.slab(-2.7, 10, 3.1, 2.7, 12.3, 3.3, "PorticoRoof", "M_RoofSlate", WHITE, WHITE))
# classical pediment: white tympanum under a slate roof (a brick face read as a patch of wall)
pg = kit.gable(5.6, 1.3, 2.3, "PorticoGable", WHITE); pg.location = (0, 12.3, 3.3); pg.rotation_euler = (0, 0, math.pi); P.append(pg)

# ---------------------------------------------------------------- anchors
anchors = []
def anchor(name, loc):
    e = bpy.data.objects.new(name, None); e.empty_display_type = "ARROWS"; e.location = loc
    bpy.context.scene.collection.objects.link(e); anchors.append(e); return e

for r, (x0, y0, x1, y1, f) in ROOMS.items():
    if r in VOIDS: continue
    cy = (y0 + y1) / 2 if r != "Hall" else -6.5
    anchor(f"Anchor_Room_{r}", ((x0 + x1) / 2, cy, f * H + 0.05))
for i, (room, (x, y)) in enumerate(VALUABLES, 1):
    anchor(f"Valuable_Slot_{i:02d}", (x, y, ROOMS[room][4] * H + 0.05))
anchor("Anchor_PlayerStart", (16, 36, GROUND_Z + 0.05))  # back-garden corner, out of the patrol line
anchor("Anchor_Exit", (0, 24, GROUND_Z + 0.05))
anchor("Anchor_BackDoor", (0, 11.2, 0.05))
anchor("Anchor_FrontDoor", (0, -13.6, 0.05))
anchor("Anchor_ChandelierLight", (0, -4.5, 2 * H - 1.6 - 1.25))

# ---------------------------------------------------------------- checks
def inside(room, p):
    x0, y0, x1, y1, f = ROOMS[room]
    return x0 < p[0] < x1 and y0 < p[1] < y1 and abs(p[2] - f * H) < 0.5

for r in ROOMS:
    if r in VOIDS: continue
    assert inside(r, bpy.data.objects[f"Anchor_Room_{r}"].location), f"anchor for {r} outside its room"
for i, (room, _) in enumerate(VALUABLES, 1):
    v = bpy.data.objects[f"Valuable_Slot_{i:02d}"].location
    assert room_at(v.x, v.y, ROOMS[room][4]) == room, f"valuable {i} not in {room}"
floors = {ROOMS[r][4] for r, _ in VALUABLES}
assert floors == {0, 1}, "valuables on both floors"
missing = LINKSET - doors_built
assert not missing, f"linked rooms without a shared wall: {[tuple(m) for m in missing]}"
exits = {r: 0 for r in ROOMS if r not in VOIDS}
for a, b in LINKS: exits[a] += 1; exits[b] += 1
exits["Hall"] += 1; exits["Service"] += 1
for r, n in exits.items():
    assert n >= 2, f"{r} has {n} exits, needs 2"
for s in (sl, sr):
    assert abs(s.location.z + s["steps"] * s["step_rise"] - H) < 1e-3, "stairs must reach the upper floor"
    assert abs(s.location.y + s["steps"] * s["step_run"] - GALLERY_Y) < 1e-3, "stairs must land on the gallery edge"
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.data.objects if o.type == "MESH")
assert tris < 600_000, f"too many triangles: {tris}"
print("SHELL CHECKS OK  rooms=", len(ROOMS) - len(VOIDS), " tris=", tris)

# ---------------------------------------------------------------- group + export
def group(key, name):
    return kit.join(built[key], name) if built[key] else None

final = [group("ext", "Walls_Ext"), group("int_g", "Walls_Int_G"), group("int_u", "Walls_Int_U"), group("floors_g", "Floor_Ground"),
         group("floors_u", "Floor_Upper"), group("ceil", "Ceiling"), group("roof", "Roof"), group("trim", "Trim_Exterior"),
         group("windows", "Windows"), group("doors", "Doors"), group("gallery", "Gallery"), group("hall", "Hall_Deco"),
         group("porch", "Porch"), group("foundation", "Foundation"), group("turret", "Turret"),
         INT_TRIM.build("Trim_Interior"), FACADE.build("Trim_Facade")]
ramps = []
for s in (sl, sr):          # parented ramps come out of the FBX with the wrong axes, so export them as top-level objects
    rp = [c for c in s.children if c.name.endswith("_RampCollider")][0]
    rp.parent = None; rp.location = s.location; ramps.append(rp)
final = [o for o in final if o] + [sl, sr, ch] + ramps
root = bpy.data.objects.new("Mansion_Shell", None); bpy.context.scene.collection.objects.link(root)
for o in final + anchors: o.parent = root
os.makedirs(os.path.dirname(EXPORT), exist_ok=True)
kit.export_fbx([root], EXPORT)
os.makedirs(os.path.dirname(UNITY_DST), exist_ok=True)
shutil.copyfile(EXPORT, UNITY_DST)
json.dump(WINDOWS, open(os.path.join(ROOT, "Blender", "export", "windows.json"), "w"), indent=0)
print("EXPORTED", EXPORT, "windows", len(WINDOWS))
