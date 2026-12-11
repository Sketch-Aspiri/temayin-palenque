"""Reimporta salida/temayin.glb en una escena limpia, lista animaciones y renderiza poses."""
import bpy, os, math
from mathutils import Vector

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=os.path.join(OUT, "temayin.glb"))

arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
print("ARMATURES:", [a.name for a in arms], "HUESOS:", len(arms[0].data.bones))
print("MALLAS:", [(m.name, len(m.data.vertices)) for m in meshes])
print("MATERIALES:", len(bpy.data.materials), "IMAGENES:", [(i.name, i.size[:]) for i in bpy.data.images])
acts = {a.name: tuple(int(x) for x in a.frame_range) for a in bpy.data.actions}
print("ANIMACIONES:", acts)

sc = bpy.context.scene
sc.render.engine = "CYCLES"; sc.cycles.samples = 24; sc.cycles.device = "CPU"
sc.render.resolution_x = sc.render.resolution_y = 480
sc.view_settings.view_transform = "Standard"
sc.world = bpy.data.worlds.new("w"); sc.world.use_nodes = True
sc.world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.55, 0.75, 0.9, 1)
sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN")); sun.data.energy = 3.5
sun.rotation_euler = (math.radians(50), 0, math.radians(-30)); sc.collection.objects.link(sun)
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); cam.data.type = "ORTHO"; cam.data.ortho_scale = 1.5
sc.collection.objects.link(cam); sc.camera = cam
t = Vector((0, 0, 0.6))
cam.location = t + Vector((3, -2.6, 0.6))  # vista de perfil (glTF/Blender: personaje mira a -Y tras importar)
cam.rotation_euler = (t - cam.location).to_track_quat("-Z", "Y").to_euler()

arm = arms[0]
arm.animation_data_create()
for name, frame in (("Swim", 1), ("Swim", 8), ("Swim", 16)):
    arm.animation_data.action = bpy.data.actions[name]
    sc.frame_set(frame)
    sc.render.filepath = os.path.join(OUT, f"pose_{name}_{frame}.png")
    bpy.ops.render.render(write_still=True)
print("VERIF OK")
