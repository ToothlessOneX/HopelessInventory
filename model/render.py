# Preview render of the model AS READ BACK by the game's importer (OBJ written from the .mwm tag data),
# textured with the shipped DDS files (decoded). Armor paint = SE paint mask tinted grey.
import bpy, sys, os, math, mathutils
argv = sys.argv[sys.argv.index("--") + 1:]
OBJ, OUT, PREV = argv[0], argv[1], argv[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.obj_import(filepath=OBJ, forward_axis="Y", up_axis="Z")   # raw coordinates (measured: no conversion)
ob = bpy.context.selected_objects[0]
me = ob.data
ob.rotation_euler = (math.pi / 2, 0, 0)   # SE +Y up -> Blender +Z up
bpy.context.view_layer.update()

def img(name, srgb=True):
    i = bpy.data.images.load(os.path.join(PREV, name + ".png"))
    i.colorspace_settings.name = "sRGB" if srgb else "Non-Color"
    i.alpha_mode = "CHANNEL_PACKED"   # SE packs metalness/gloss in alpha; do not premultiply
    return i

def mat_tex(m, cm, ng, add=None, tint=None, emis_color=None, emis_from_add=False):
    m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial"); bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bs.outputs[0], out.inputs[0])
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = img(cm)
    col = t.outputs["Color"]
    if tint is not None:
        mix = nt.nodes.new("ShaderNodeMixRGB"); mix.blend_type = "MULTIPLY"; mix.inputs[0].default_value = 1.0
        mix.inputs[2].default_value = tint; nt.links.new(col, mix.inputs[1]); col = mix.outputs[0]
    nt.links.new(col, bs.inputs["Base Color"])
    nt.links.new(t.outputs["Alpha"], bs.inputs["Metallic"])
    n = nt.nodes.new("ShaderNodeTexImage"); n.image = img(ng, False)
    inv = nt.nodes.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1.0
    nt.links.new(n.outputs["Alpha"], inv.inputs[1]); nt.links.new(inv.outputs[0], bs.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); nt.links.new(n.outputs["Color"], nm.inputs["Color"]); nt.links.new(nm.outputs[0], bs.inputs["Normal"])
    if emis_color is not None:
        bs.inputs["Emission Color"].default_value = emis_color; bs.inputs["Emission Strength"].default_value = 6.0
    elif emis_from_add and add:
        a = nt.nodes.new("ShaderNodeTexImage"); a.image = img(add, False)
        sep = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(a.outputs["Color"], sep.inputs[0])
        nt.links.new(col, bs.inputs["Emission Color"])
        mul = nt.nodes.new("ShaderNodeMath"); mul.operation = "MULTIPLY"; mul.inputs[1].default_value = 4.0
        nt.links.new(sep.outputs[1], mul.inputs[0]); nt.links.new(mul.outputs[0], bs.inputs["Emission Strength"])

for m in me.materials:
    if m.name.startswith("HM_Armor"): mat_tex(m, "PaintedMetalColorable_cm", "PaintedMetalColorable_ng", tint=(0.15, 0.155, 0.165, 1))
    elif m.name.startswith("HM_Yellow"): mat_tex(m, "PaintedMetalYellow_cm", "PaintedMetalColorable_ng")
    elif m.name.startswith("CockpitScreen"):
        # the live LCD: the app's drawable band (rendered from the mod's HudLayout code) as an emissive image
        m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
        out = nt.nodes.new("ShaderNodeOutputMaterial"); em = nt.nodes.new("ShaderNodeEmission"); t = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(os.path.join(PREV, "screen.png")); em.inputs["Strength"].default_value = 1.6
        nt.links.new(t.outputs["Color"], em.inputs["Color"]); nt.links.new(em.outputs[0], out.inputs[0])
    elif m.name.startswith("HM_Status") or m.name.startswith("Emissive"): mat_tex(m, "HI_Detail_cm", "HI_Detail_ng", emis_color=(0.1, 1.0, 0.15, 1))  # game tints it green when working
    else: mat_tex(m, "HI_Detail_cm", "HI_Detail_ng", "HI_Detail_add", emis_from_add=True)

# find the front: centroid of the faces using the screen region material is not unique, so use the Emissive light
em_idx = [i for i, m in enumerate(me.materials) if m.name.startswith("HM_Status") or m.name.startswith("Emissive")][0]
cen = mathutils.Vector((0, 0, 0)); k = 0
for p in me.polygons:
    if p.material_index == em_idx: cen += ob.matrix_world @ p.center; k += 1
cen /= k
size = max(ob.dimensions)
front = mathutils.Vector((0, 0, 0)); ax = max(range(3), key=lambda i: abs(cen[i])); front[ax] = 1 if cen[ax] > 0 else -1
if os.environ.get("FRONT"): front = mathutils.Vector(tuple(float(v) for v in os.environ["FRONT"].split(",")))   # model front given (SE -Z = Blender +Y)
up = mathutils.Vector((0, 0, 1))
side = front.cross(up)
assert abs(front.dot(up)) < 0.5, "front must not be up"
print("front axis (Blender):", tuple(front), "emissive centroid", tuple(round(c, 3) for c in cen))

scene = bpy.context.scene
scene.render.engine = "CYCLES"; scene.cycles.samples = 64; scene.cycles.device = "CPU"
scene.render.resolution_x = 900; scene.render.resolution_y = 900
world = bpy.data.worlds.new("w"); scene.world = world; world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.05, 0.06, 0.08, 1); world.node_tree.nodes["Background"].inputs[1].default_value = 0.6
def light(loc, e):
    l = bpy.data.lights.new("l", "AREA"); l.energy = e * size * size; l.size = size * 2
    o = bpy.data.objects.new("l", l); o.location = loc; scene.collection.objects.link(o)
    o.rotation_euler = (mathutils.Vector((0, 0, 0)) - mathutils.Vector(loc)).to_track_quat("-Z", "Y").to_euler()
light(tuple((front * 3 + side * 2 + up * 1.2) * size), 260); light(tuple((-front * 3 - side * 2 + up * 2) * size), 180)
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); scene.collection.objects.link(cam); scene.camera = cam
cam.data.lens = 50
def shot(dirv, name):
    cam.location = tuple(dirv.normalized() * size * float(os.environ.get("DIST", "3.6")))
    cam.rotation_euler = (mathutils.Vector((0, 0, 0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(OUT, name); bpy.ops.render.render(write_still=True)
if len(argv) > 3 and argv[3] == "thumb":
    # Workshop thumbnail render: transparent, large, more samples (composed with the title by make_thumb.py)
    scene.render.film_transparent = True; scene.render.resolution_x = scene.render.resolution_y = 1024
    scene.cycles.samples = int(os.environ.get("SAMPLES", "160")); cam.data.lens = 60
    wb = [ob.matrix_world @ mathutils.Vector(c) for c in ob.bound_box]; tgt = sum(wb, mathutils.Vector()) / 8
    dirv = (front * 1.0 + side * float(os.environ.get("SIDE", "0.12")) + up * float(os.environ.get("UP", "0.38"))).normalized()
    cam.location = tuple(tgt + dirv * size * float(os.environ.get("DIST", "3.6")))
    cam.rotation_euler = (tgt - mathutils.Vector(cam.location)).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = os.path.join(OUT, "thumb_render.png"); bpy.ops.render.render(write_still=True); sys.exit(0)
if len(argv) > 3 and argv[3] == "icon":
    scene.render.film_transparent = True; scene.render.resolution_x = scene.render.resolution_y = 512
    cam.data.lens = 72
    shot(front * 1.0 + side * 0.75 + up * 0.6, "icon.png"); sys.exit(0)
shot(front * 1.0 + side * 0.75 + up * 0.6, "front34.png")
shot(-front * 1.0 - side * 0.75 + up * 0.6, "rear34.png")
shot(front * 0.3 - side * 1.0 + up * 0.5, "side_right.png")
shot(front * 0.5 + side * 0.4 + up * 1.4, "top.png")
