# Written with Claude: first-person arms for Rob Night. Two gloved hands in a two-handed grip around the SG226,
# built from simple shapes, fused with a voxel remesh and smoothed, plus dark sleeves. Everything is authored in the
# Unity "Pistol" model's local space (x right, y up, z forward, metres) so Unity can parent it with no offset.
# Usage: blender --background --factory-startup --python fp_arms.py -- <gun_ref.obj> <out.obj> <preview_prefix>
import bpy, sys, math
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
REF, OUT, PNG = argv[0], argv[1], argv[2]


def U(x, y, z):
    """Unity model-local point to Blender space (matches the default OBJ import/export axes)."""
    return Vector((-x, -z, y))


bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene


def material(name, rgb, rough):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (*rgb, 1); b.inputs["Roughness"].default_value = rough
    return m


GLOVE = material("Glove", (0.035, 0.033, 0.032), 0.45)
SLEEVE = material("Sleeve", (0.05, 0.055, 0.065), 0.85)
GUNM = material("GunRef", (0.25, 0.25, 0.27), 0.4)

parts = {"glove": [], "sleeve": []}


def sphere(group, c, r, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=r, location=U(*c))
    o = bpy.context.object; o.scale = (scale[0], scale[2], scale[1]); parts[group].append(o); return o


def seg(group, a, b, r0, r1=None):
    """Tapered capsule from a to b (Unity coords)."""
    r1 = r0 if r1 is None else r1
    A, B = U(*a), U(*b); d = B - A
    bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=r0, radius2=r1, depth=d.length, location=(A + B) / 2)
    o = bpy.context.object; o.rotation_mode = "QUATERNION"; o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    parts[group].append(o); sphere(group, a, r0); sphere(group, b, r1)


def chain(group, pts, r0, r1):
    n = len(pts) - 1
    for i in range(n):
        seg(group, pts[i], pts[i + 1], r0 + (r1 - r0) * i / n, r0 + (r1 - r0) * (i + 1) / n)


# --- right hand: palm on the back-right of the grip, three fingers wrapped round the front, index along the frame
F = 0.0072                       # finger radius
for h in (-0.030, -0.048, -0.066):
    chain("glove", [(0.026, h, -0.040), (0.024, h, -0.010), (0.010, h, 0.004), (-0.008, h, 0.000), (-0.016, h, -0.010)], F * 1.05, F * 0.85)
chain("glove", [(0.026, -0.012, -0.040), (0.020, -0.008, -0.005), (0.018, -0.006, 0.025), (0.017, -0.006, 0.045)], F, F * 0.85)   # index on frame
chain("glove", [(0.012, -0.020, -0.075), (-0.010, -0.010, -0.050), (-0.018, -0.004, -0.020), (-0.018, -0.002, 0.000)], F * 1.25, F * 0.95)  # thumb, left side
sphere("glove", (0.030, -0.045, -0.060), 0.03, (0.55, 1.15, 0.9))          # palm
sphere("glove", (0.006, -0.012, -0.072), 0.016, (1.1, 0.8, 0.8))           # web on the beavertail
seg("glove", (0.036, -0.055, -0.075), (0.058, -0.085, -0.125), 0.022, 0.024)  # wrist

# --- left hand: palm on the left, fingers over the right hand's fingers, thumb forward under the right thumb
for h in (-0.036, -0.053, -0.070, -0.085):
    r = F * (0.9 if h < -0.08 else 1.0)
    chain("glove", [(-0.034, h, -0.010), (-0.026, h, 0.016), (-0.004, h, 0.020), (0.020, h, 0.012), (0.030, h, -0.004)], r * 1.05, r * 0.85)
chain("glove", [(-0.040, -0.040, -0.050), (-0.030, -0.022, -0.030), (-0.022, -0.014, 0.000), (-0.020, -0.012, 0.018)], F * 1.25, F * 0.95)  # thumb
sphere("glove", (-0.042, -0.058, -0.028), 0.03, (0.55, 1.1, 0.95))         # palm
seg("glove", (-0.050, -0.070, -0.045), (-0.068, -0.095, -0.100), 0.022, 0.024)  # wrist

# --- sleeves: cuffs over the wrists, forearms down and back out of the frame
seg("sleeve", (0.060, -0.088, -0.130), (0.150, -0.240, -0.430), 0.030, 0.038)
seg("sleeve", (-0.070, -0.098, -0.105), (-0.190, -0.250, -0.400), 0.030, 0.038)
sphere("sleeve", (0.062, -0.090, -0.135), 0.034, (1, 1, 0.5))
sphere("sleeve", (-0.072, -0.100, -0.110), 0.034, (1, 1, 0.5))


def fuse(name, objs, voxel, smooth_iter, mat, ratio):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join(); o = bpy.context.object; o.name = name
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    m = o.modifiers.new("r", "REMESH"); m.mode = "VOXEL"; m.voxel_size = voxel
    s = o.modifiers.new("s", "SMOOTH"); s.factor = 0.6; s.iterations = smooth_iter
    d = o.modifiers.new("d", "DECIMATE"); d.ratio = ratio
    for mod in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.ops.object.shade_smooth(); o.data.materials.clear(); o.data.materials.append(mat)
    return o


gl = fuse("Gloves", parts["glove"], 0.0009, 8, GLOVE, 0.09)
sl = fuse("Sleeves", parts["sleeve"], 0.003, 6, SLEEVE, 0.08)
print("OK tris", sum(len(p.vertices) - 2 for p in gl.data.polygons), sum(len(p.vertices) - 2 for p in sl.data.polygons))

bpy.ops.object.select_all(action="DESELECT"); gl.select_set(True); sl.select_set(True)
bpy.ops.wm.obj_export(filepath=OUT, export_selected_objects=True, export_materials=True, export_uv=False)

# --- previews: the game camera's view, and a three-quarter view
bpy.ops.wm.obj_import(filepath=REF)
for o in bpy.context.selected_objects: o.data.materials.clear(); o.data.materials.append(GUNM)
sc.render.engine = [e for e in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE") if e in [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]][0]
sc.render.resolution_x, sc.render.resolution_y = 1280, 720
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.25, 0.27, 0.3, 1)
bpy.ops.object.light_add(type="SUN", rotation=(math.radians(50), 0, math.radians(30))); bpy.context.object.data.energy = 4
cam_d = bpy.data.cameras.new("c"); cam_d.sensor_fit = "VERTICAL"; cam_d.angle = math.radians(72); cam_d.clip_start = 0.01
cam = bpy.data.objects.new("c", cam_d); sc.collection.objects.link(cam); sc.camera = cam
cam.location = U(-0.054, 0.079, -0.208); cam.rotation_euler = (math.radians(90), 0, math.radians(180))
sc.render.filepath = PNG + "_eye.png"; bpy.ops.render.render(write_still=True)
cam.location = U(-0.25, 0.05, 0.15); cam.rotation_mode = "QUATERNION"
cam.rotation_quaternion = (U(0, -0.05, -0.03) - cam.location).to_track_quat("-Z", "Z"); cam_d.angle = math.radians(50)
sc.render.filepath = PNG + "_side.png"; bpy.ops.render.render(write_still=True)
cam.location = U(0.0, -0.06, 0.2); cam.rotation_quaternion = (U(0, -0.05, -0.03) - cam.location).to_track_quat("-Z", "Z")
sc.render.filepath = PNG + "_front.png"; bpy.ops.render.render(write_still=True)
