# Written with Claude: builds every kit piece, checks player-scale metrics, exports FBX, renders a preview.
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
import importlib, kit; importlib.reload(kit)
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
EXP = os.path.join(ROOT, "Blender", "export", "kit"); os.makedirs(EXP, exist_ok=True)
PREV = os.path.join(ROOT, "Blender", "previews", "kit.png")

kit.reset_scene()
pieces = {}
pieces["Wall_Door"] = kit.wall(4.0, 3.6, 0.25, [("door", 1.4, 0.0, 1.2, 2.4)], "Wall_Door", "M_Brick", "M_Wallpaper")
pieces["Wall_Window"] = kit.wall(4.0, 3.6, 0.25, [("window", 1.25, 0.8, 1.5, 2.2)], "Wall_Window", "M_Brick", "M_Wallpaper")
pieces["Stairs"] = kit.stair_flight(3.6, 1.6, name="Stairs")
pieces["Railing"] = kit.railing(3.0, name="Railing")
pieces["Baluster"] = kit.baluster()
pieces["Window_Sash"] = kit.window_frame(1.5, 2.2, "sash", "Window_Sash")
pieces["Window_Arched"] = kit.window_frame(1.5, 2.0, "arched", "Window_Arched", lit=True)
pieces["Window_Round"] = kit.round_window(0.45, "Window_Round", lit=True)
pieces["Door_Double"] = kit.door(1.6, 2.6, True, "Door_Double")
pieces["Column"] = kit.column(3.0)
pieces["Cornice"] = kit.trim_profile([(0, 0, 0), (3, 0, 0), (3, 2, 0)], "cornice", "Cornice")
pieces["Gable"] = kit.gable(5.0, 2.6, 3.0, "Gable")

# ---- checks (fail loudly)
d = [o for o in kit.bpy.data.objects if o.name == "Wall_Door"][0]
xs = sorted({round(v.co.x, 3) for v in d.data.vertices}); zs = sorted({round(v.co.z, 3) for v in d.data.vertices})
assert 1.4 in xs and 2.6 in xs and 2.4 in zs, "door opening must be 1.2 x 2.4"
assert (2.6 - 1.4) >= 1.0 and 2.4 >= 2.2, "door below player metrics"
st = pieces["Stairs"]
assert st["steps"] == 20, f"expected 20 steps, got {st['steps']}"
assert abs(st["step_run"] - 0.28) < 1e-3 and abs(st["step_rise"] - 0.18) < 1e-3
assert any(c.name == "Stairs_RampCollider" for c in st.children), "stairs need a ramp collider"
for name in ("Wall_Door", "Wall_Window", "Stairs", "Baluster", "Door_Double", "Column"):
    n = kit.check_manifold(pieces[name]); assert n == 0, f"{name} has {n} non-manifold edges"
for name, ob in pieces.items():
    assert len(ob.data.polygons) > 0 and ob.data.uv_layers, f"{name} empty or no UVs"
print("KIT CHECKS OK")

# ---- export
for name, ob in pieces.items():
    kit.export_fbx([ob], os.path.join(EXP, name + ".fbx"))

# ---- layout + preview
x = 0.0
for name, ob in pieces.items():
    ob.location = Vector((x, 0, 0)); ob.rotation_euler = (0, 0, 0)
    x += max(ob.dimensions.x, 1.0) + 1.2
kit.render_preview(PREV, (x / 2, -14, 5), (x / 2, 0, 1.5), night=False, lens=20)
print("PREVIEW", PREV)
