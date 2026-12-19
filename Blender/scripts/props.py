# Written with Claude: procedural Victorian furniture and security props for Rob Night.
# Every builder makes one object at the origin, standing on z = 0, front facing -Y, back at +Y (against a wall).
import math, random
import bmesh, bpy
from mathutils import Matrix, Vector
import kit

BOOK_MATS = ["M_BookRed", "M_BookGreen", "M_BookBlue", "M_BookBrown", "M_BookBlack"]


def boxes(name, parts):
    """parts: (material, x0, y0, z0, x1, y1, z1) -> one object, one slot per material."""
    mats, bm = [], bmesh.new()
    for m, *c in parts:
        if m not in mats: mats.append(m)
        kit.add_box(bm, mats.index(m), *c)
    return kit.new_obj(name, bm, mats)


def at(ob, x=0.0, y=0.0, z=0.0, rz=0.0, rx=0.0, ry=0.0):
    ob.location = (x, y, z); ob.rotation_euler = (rx, ry, rz); return ob


def turned_leg(h, r=0.045, mat="M_WoodDark"):
    return kit.lathe([(r * 0.7, 0), (r, 0.05), (r * 0.75, 0.12), (r * 1.25, h * 0.3), (r * 0.7, h * 0.55), (r * 1.1, h * 0.75),
                      (r * 0.8, h - 0.04), (r * 1.05, h), (0.0, h)], 10, "Leg", mat)


def table(w, d, h=0.76, top="M_WoodDark", runner=None, name="Table"):
    parts = [boxes(name, [(top, -w / 2, -d / 2, h - 0.05, w / 2, d / 2, h), (top, -w / 2 + 0.06, -d / 2 + 0.06, h - 0.16, w / 2 - 0.06, d / 2 - 0.06, h - 0.05)]
                   + ([(runner, -w / 2 + 0.25, -0.2, h, w / 2 - 0.25, 0.2, h + 0.006)] if runner else []))]
    for sx in (-1, 1):
        for sy in (-1, 1):
            parts.append(at(turned_leg(h - 0.05), sx * (w / 2 - 0.12), sy * (d / 2 - 0.12)))
    return kit.join(parts, name)


def bookshelf(w, h=2.7, d=0.42, seed=1, name="Bookshelf"):
    rng = random.Random(seed); t = 0.04; W = "M_WoodDark"
    car = [(W, -w / 2, 0, 0, w / 2, d, 0.1), (W, -w / 2, 0, 0, -w / 2 + t, d, h), (W, w / 2 - t, 0, 0, w / 2, d, h),
           (W, -w / 2, d - 0.02, 0, w / 2, d, h), (W, -w / 2 - 0.04, -0.04, h - 0.09, w / 2 + 0.04, d, h)]
    bays = max(1, round(w / 0.9)); books = []
    for i in range(1, bays):
        x = -w / 2 + i * w / bays; car.append((W, x - t / 2, 0, 0.1, x + t / 2, d, h - 0.09))
    nshelf = max(1, int((h - 0.35) / 0.42))
    for k in range(nshelf):
        z = 0.1 + k * 0.42
        car.append((W, -w / 2, 0, z, w / 2, d, z + 0.03))
        for b in range(bays):
            x0, x1 = -w / 2 + b * w / bays + t, -w / 2 + (b + 1) * w / bays - t
            x = x0 + 0.01
            while True:
                bw = rng.uniform(0.025, 0.065)
                if x + bw > x1 - 0.01: break
                if rng.random() < 0.05: x += rng.uniform(0.06, 0.16); continue
                bh, bd = rng.uniform(0.22, 0.35), rng.uniform(0.2, 0.3)
                books.append((rng.choice(BOOK_MATS), x, d - 0.03 - bd, z + 0.03, x + bw, d - 0.03, z + 0.03 + bh))
                x += bw + 0.002
    return boxes(name, car + books)


def fireplace(w=2.1, h=1.5, d=0.55, name="Fireplace"):
    M, I = "M_FireMarble", "M_IronBlack"; j = 0.36; top = h - 0.55
    P = [(M, -w / 2, 0, 0, -w / 2 + j, d, h - 0.16), (M, w / 2 - j, 0, 0, w / 2, d, h - 0.16), (M, -w / 2 + j, 0, top, w / 2 - j, d, h - 0.16),
         (M, -w / 2 - 0.08, -0.06, h - 0.16, w / 2 + 0.08, d, h - 0.08), ("M_WoodDark", -w / 2 - 0.13, -0.11, h - 0.08, w / 2 + 0.13, d, h),
         (M, -w / 2 - 0.18, -0.5, 0, w / 2 + 0.18, d, 0.05),
         (I, -w / 2 + j, d - 0.06, 0.05, w / 2 - j, d, top), (I, -w / 2 + j, 0.1, 0.05, w / 2 - j, d, 0.07)]
    for x in (-0.3, -0.1, 0.1, 0.3):  # grate bars
        P.append((I, x - 0.012, 0.12, 0.07, x + 0.012, d - 0.1, 0.2))
    P += [("M_WoodDark", -0.38, 0.18, 0.2, 0.38, 0.3, 0.3), ("M_WoodDark", -0.32, 0.3, 0.26, 0.34, 0.42, 0.36),
          ("M_Ember", -0.34, 0.16, 0.19, 0.34, 0.44, 0.215), ("M_Ember", -0.25, 0.25, 0.3, 0.25, 0.3, 0.33)]
    return boxes(name, P)


def display_case(w=0.8, d=0.6, base=0.92, glass=0.55, name="DisplayCase"):
    B = "M_Brass"
    P = [("M_WoodDark", -w / 2, -d / 2, 0, w / 2, d / 2, base - 0.05), ("M_WoodDark", -w / 2 - 0.03, -d / 2 - 0.03, base - 0.05, w / 2 + 0.03, d / 2 + 0.03, base),
         ("M_Velvet", -w / 2 + 0.04, -d / 2 + 0.04, base, w / 2 - 0.04, d / 2 - 0.04, base + 0.02),
         ("M_WoodDark", -w / 2 - 0.04, -d / 2 - 0.04, 0, w / 2 + 0.04, d / 2 + 0.04, 0.08)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            P.append((B, sx * w / 2 - 0.015, sy * d / 2 - 0.015, base, sx * w / 2 + 0.015, sy * d / 2 + 0.015, base + glass))
    P.append((B, -w / 2 - 0.015, -d / 2 - 0.015, base + glass, w / 2 + 0.015, d / 2 + 0.015, base + glass + 0.03))
    case = boxes(name, P)
    g = boxes(name + "_Glass", [("M_GlassWindow", -w / 2 + 0.01, -d / 2 + 0.01, base + 0.02, w / 2 - 0.01, d / 2 - 0.01, base + glass)])
    return kit.join([case, g], name), base + 0.02


def pedestal(h=1.05, name="Pedestal"):
    ob = kit.lathe([(0.24, 0), (0.24, 0.08), (0.18, 0.13), (0.14, 0.2), (0.12, h - 0.15), (0.17, h - 0.09), (0.22, h - 0.05), (0.22, h), (0.0, h)],
                   16, name, "M_Marble")
    return ob, h


def safe(name="Safe"):
    I, B = "M_IronBlack", "M_Brass"
    P = [(I, -0.4, -0.35, 0.05, 0.4, 0.35, 1.05), (I, -0.36, -0.37, 0.12, 0.36, -0.35, 0.98), (B, -0.33, -0.375, 0.15, -0.3, -0.37, 0.95),
         (B, 0.22, -0.42, 0.45, 0.25, -0.37, 0.75), (I, -0.42, -0.37, 0.0, 0.42, 0.37, 0.05)]
    body = boxes(name, P)
    dial = kit.lathe([(0.0, 0), (0.08, 0), (0.08, 0.03), (0.05, 0.05), (0.0, 0.05)], 16, "Dial", B)
    dial.rotation_euler = (math.radians(90), 0, 0); dial.location = (0, -0.37, 0.68)
    return kit.join([body, dial], name), 1.05


def piano(name="Piano"):
    K = "M_PianoBlack"
    outline = [(-0.75, 0), (0.75, 0), (0.75, 0.55), (0.6, 0.85), (0.38, 1.1), (0.28, 1.35), (0.27, 1.6), (0.16, 1.85), (-0.1, 2.0),
               (-0.45, 2.02), (-0.7, 1.92), (-0.75, 1.7)]
    body = kit.poly_slab(outline, 0.62, 0.95, name, K)
    lid = kit.poly_slab([(x + 0.75, y) for x, y in outline], 0.0, 0.025, "Lid", K)
    lid.location = (-0.75, 0, 0.95); lid.rotation_euler = (0, math.radians(-32), 0)
    parts = [body, lid, boxes("Keybed", [(K, -0.72, -0.28, 0.6, 0.72, 0.0, 0.7), ("M_TrimWhite", -0.66, -0.25, 0.7, 0.66, -0.02, 0.725),
                                       (K, -0.72, -0.28, 0.7, -0.66, 0.0, 0.78), (K, 0.66, -0.28, 0.7, 0.72, 0.0, 0.78),
                                       (K, -0.6, -0.02, 0.95, 0.6, 0.02, 1.25), ("M_Brass", 0.3, 1.0, 0.95, 0.32, 1.02, 1.62)])]
    blacks = []
    for i in range(52):
        if i % 7 in (2, 6): continue
        x = -0.66 + (i + 1) * (1.32 / 52)
        blacks.append((K, x - 0.006, -0.18, 0.725, x + 0.006, -0.02, 0.745))
    parts.append(boxes("Keys", blacks))
    for x, y in ((-0.62, 0.12), (0.62, 0.12), (-0.3, 1.8)):
        parts.append(at(turned_leg(0.62, 0.06, K), x, y))
    parts.append(boxes("Bench", [(K, -0.45, -0.85, 0.42, 0.45, -0.5, 0.5), ("M_Velvet", -0.43, -0.83, 0.5, 0.43, -0.52, 0.54),
                                 (K, -0.42, -0.82, 0, -0.38, -0.78, 0.42), (K, 0.38, -0.82, 0, 0.42, -0.78, 0.42),
                                 (K, -0.42, -0.57, 0, -0.38, -0.53, 0.42), (K, 0.38, -0.57, 0, 0.42, -0.53, 0.42)]))
    return kit.join(parts, name)


def billiard_table(name="BilliardTable"):
    W, F = "M_WoodDark", "M_Felt"; L, D, h = 2.9, 1.6, 0.8
    P = [(F, -D / 2 + 0.12, -L / 2 + 0.12, h - 0.06, D / 2 - 0.12, L / 2 - 0.12, h), (W, -D / 2, -L / 2, h - 0.2, D / 2, L / 2, h - 0.06),
         (W, -D / 2, -L / 2, h - 0.06, -D / 2 + 0.12, L / 2, h + 0.05), (W, D / 2 - 0.12, -L / 2, h - 0.06, D / 2, L / 2, h + 0.05),
         (W, -D / 2, -L / 2, h - 0.06, D / 2, -L / 2 + 0.12, h + 0.05), (W, -D / 2, L / 2 - 0.12, h - 0.06, D / 2, L / 2, h + 0.05),
         (F, -D / 2 + 0.12, -L / 2 + 0.12, h, -D / 2 + 0.16, L / 2 - 0.12, h + 0.04), (F, D / 2 - 0.16, -L / 2 + 0.12, h, D / 2 - 0.12, L / 2 - 0.12, h + 0.04)]
    for sx in (-1, 1):
        for sy in (-1, 0, 1):
            P.append(("M_IronBlack", sx * (D / 2 - 0.16) - 0.05, sy * (L / 2 - 0.16) - 0.05, h - 0.059, sx * (D / 2 - 0.16) + 0.05, sy * (L / 2 - 0.16) + 0.05, h - 0.055))
    parts = [boxes(name, P)]
    for sx in (-1, 1):
        for sy in (-1, 0, 1):
            parts.append(at(turned_leg(h - 0.2, 0.09), sx * (D / 2 - 0.15), sy * (L / 2 - 0.2)))
    rng = random.Random(3)
    for i, m in enumerate(["M_TrimWhite", "M_BookRed", "M_BookBlue", "M_BookGreen", "M_BookBrown", "M_BookBlack", "M_Brass", "M_BookRed"]):
        b = kit.lathe([(0.0, 0), (0.02, 0.006), (0.028, 0.028), (0.02, 0.05), (0.0, 0.057)], 10, "Ball", m)
        b.location = (rng.uniform(-0.55, 0.55), rng.uniform(-1.1, 1.1), h); parts.append(b)
    return kit.join(parts, name)


def bed_bench(name="BedBench"):
    return boxes(name, [("M_WoodDark", -0.6, -0.2, 0, 0.6, 0.2, 0.42), ("M_Velvet", -0.58, -0.18, 0.42, 0.58, 0.18, 0.5)])


def kitchen_run(length, uppers=True, sink_at=None, name="KitchenRun"):
    """Base cabinets with marble top along +X from x=0, back against y=0.6, optional upper cabinets."""
    C, M = "M_PlasterCream", "M_Marble"; P = []; d = 0.62
    P += [("M_WoodDark", 0, 0.05, 0, length, d, 0.1), (C, 0, 0.0, 0.1, length, d, 0.88), (M, -0.02, -0.03, 0.88, length + 0.02, d, 0.92)]
    n = max(1, round(length / 0.6))
    for i in range(n):
        x0 = i * length / n
        P += [(C, x0 + 0.03, -0.015, 0.14, x0 + length / n - 0.03, 0.0, 0.84), ("M_Brass", x0 + length / n / 2 - 0.06, -0.035, 0.74, x0 + length / n / 2 + 0.06, -0.015, 0.76)]
    if sink_at is not None:
        P += [("M_IronBlack", sink_at - 0.4, 0.08, 0.7, sink_at + 0.4, 0.52, 0.921), ("M_Brass", sink_at - 0.02, 0.5, 0.92, sink_at + 0.02, 0.56, 1.25),
              ("M_Brass", sink_at - 0.02, 0.3, 1.21, sink_at + 0.02, 0.56, 1.25)]
    if uppers:
        P += [(C, 0, 0.27, 1.5, length, d, 2.35), (M, 0, 0.0, 0.92, length, d, 0.93)]
        for i in range(n):
            x0 = i * length / n
            P += [(C, x0 + 0.03, 0.255, 1.54, x0 + length / n - 0.03, 0.27, 2.31), ("M_Brass", x0 + length / n / 2 - 0.05, 0.235, 1.6, x0 + length / n / 2 + 0.05, 0.255, 1.62)]
    return boxes(name, P)


def range_stove(name="Stove"):
    I, B = "M_IronBlack", "M_Brass"
    return boxes(name, [(I, -0.65, -0.05, 0.08, 0.65, 0.62, 0.9), (I, -0.7, -0.07, 0.9, 0.7, 0.62, 0.95), (B, -0.68, -0.14, 0.82, 0.68, -0.11, 0.85),
                        (I, -0.6, -0.06, 0.15, -0.05, -0.05, 0.75), (I, 0.05, -0.06, 0.15, 0.6, -0.05, 0.75), (B, -0.4, -0.08, 0.6, -0.25, -0.06, 0.62),
                        (B, 0.25, -0.08, 0.6, 0.4, -0.06, 0.62), (I, -0.6, 0.35, 0.95, 0.6, 0.62, 1.6), (I, -0.75, 0.0, 2.0, 0.75, 0.62, 2.45),
                        (I, -0.2, 0.3, 2.45, 0.2, 0.62, 3.6), (I, -0.65, 0.0, 0.0, 0.65, 0.55, 0.08)])


def security_camera(name="SecurityCam"):
    Wt, I = "M_TrimWhite", "M_IronBlack"
    cam = boxes(name, [(Wt, -0.07, -0.02, -0.09, 0.07, 0.0, 0.09), (Wt, -0.02, -0.2, -0.02, 0.02, -0.02, 0.02), (Wt, -0.07, -0.46, -0.14, 0.07, -0.16, 0.0),
                       (Wt, -0.08, -0.5, 0.0, 0.08, -0.14, 0.02), (I, -0.04, -0.49, -0.11, 0.04, -0.46, -0.03), ("M_LedRed", 0.035, -0.465, -0.02, 0.055, -0.458, -0.005)])
    return cam


def keypad(name="AlarmKeypad"):
    P = [("M_TrimWhite", -0.08, -0.025, -0.12, 0.08, 0.0, 0.12), ("M_ScreenCCTV", -0.06, -0.03, 0.04, 0.06, -0.025, 0.1), ("M_LedRed", 0.045, -0.031, -0.1, 0.06, -0.025, -0.085)]
    for r in range(4):
        for c in range(3):
            x, z = -0.045 + c * 0.045, 0.005 - r * 0.03
            P.append(("M_IronBlack", x - 0.015, -0.032, z - 0.01, x + 0.015, -0.025, z + 0.01))
    return boxes(name, P)


def monitor_desk(name="MonitorDesk"):
    I, W = "M_IronBlack", "M_WoodDark"
    P = [(W, -1.4, -0.4, 0.72, 1.4, 0.4, 0.76), (I, -1.35, -0.35, 0, -1.3, 0.35, 0.72), (I, 1.3, -0.35, 0, 1.35, 0.35, 0.72), (I, -1.3, 0.3, 0.3, 1.3, 0.34, 0.72),
         (I, -1.2, 0.15, 0.76, 1.2, 0.22, 2.05), (I, -0.3, -0.25, 0.76, 0.3, -0.05, 0.78)]
    for r in range(2):
        for c in range(3):
            x, z = -0.8 + c * 0.8, 0.85 + r * 0.6
            P += [(I, x - 0.38, 0.1, z, x + 0.38, 0.16, z + 0.5), ("M_ScreenCCTV", x - 0.35, 0.095, z + 0.03, x + 0.35, 0.1, z + 0.47)]
    return boxes(name, P)


def server_rack(name="ServerRack"):
    I = "M_IronBlack"; P = [(I, -0.3, -0.5, 0, 0.3, 0.5, 2.0)]
    for k in range(14):
        z = 0.2 + k * 0.12
        P += [("M_TrimWhite", -0.27, -0.505, z, 0.27, -0.5, z + 0.09), ("M_LedRed" if k % 3 == 0 else "M_ScreenCCTV", 0.18, -0.51, z + 0.03, 0.22, -0.505, z + 0.05)]
    return boxes(name, P)


def sconce(name="Sconce"):
    B = "M_Brass"
    parts = [boxes(name, [(B, -0.05, -0.02, -0.12, 0.05, 0.0, 0.12), (B, -0.015, -0.18, -0.02, 0.015, -0.02, 0.01), (B, -0.2, -0.2, -0.02, 0.2, -0.16, 0.01)])]
    for x in (-0.18, 0.18):
        cup = kit.lathe([(0.0, 0), (0.035, 0.0), (0.045, 0.05), (0.0, 0.05)], 10, "Cup", B); cup.location = (x, -0.18, 0.0); parts.append(cup)
        b = kit.lathe([(0.0, 0), (0.018, 0.0), (0.018, 0.1), (0.0, 0.1)], 8, "Candle", "M_TrimWhite"); b.location = (x, -0.18, 0.05); parts.append(b)
        f = kit.lathe([(0.0, 0), (0.014, 0.015), (0.0, 0.05)], 8, "Flame", "M_LampBulb"); f.location = (x, -0.18, 0.15); parts.append(f)
    return kit.join(parts, name)


def rug(w, d, name="Rug"):
    return boxes(name, [("M_Velvet", -w / 2, -d / 2, 0, w / 2, d / 2, 0.01), ("M_Carpet", -w / 2 + 0.18, -d / 2 + 0.18, 0.01, w / 2 - 0.18, d / 2 - 0.18, 0.014)])


def curtain_pair(win_w, top_z, bottom_z, mat="M_Velvet", name="Curtain"):
    """Two gathered drapes and a brass rod, centred on x, hung in front of y = 0 (the wall), front facing -Y."""
    bm = bmesh.new(); panel = 0.32 * win_w + 0.3
    for side in (-1, 1):
        x_in, x_out = side * (win_w / 2 - 0.12), side * (win_w / 2 - 0.12 + panel)
        n = max(6, int(panel / 0.05))
        for face_y, flip in ((-0.13, False), (-0.12, True)):
            prev = None
            for i in range(n + 1):
                x = x_in + (x_out - x_in) * i / n
                y = face_y - 0.045 * math.sin(i * math.pi / 2.5)
                v0, v1 = bm.verts.new((x, y, bottom_z)), bm.verts.new((x, y, top_z))
                if prev:
                    q = [prev[0], v0, v1, prev[1]]
                    if (side < 0) != flip: q.reverse()
                    bm.faces.new(q)
                prev = (v0, v1)
    ob = kit.new_obj(name, bm, [mat])
    rod = boxes("Rod", [("M_Brass", -win_w / 2 - panel + 0.05, -0.15, top_z + 0.02, win_w / 2 + panel - 0.05, -0.12, top_z + 0.05)])
    return kit.join([ob, rod], name)
