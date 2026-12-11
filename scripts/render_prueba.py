"""Render de vistas de revision. Uso: blender -b archivo.blend -P render_prueba.py -- prefijo"""
import bpy, os, sys, math
from mathutils import Vector

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
prefix = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "vista"

sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = 32
sc.cycles.device = "CPU"
sc.render.resolution_x = 640
sc.render.resolution_y = 640
sc.render.film_transparent = False
sc.view_settings.view_transform = "Standard"

w = bpy.data.worlds.new("w") if not sc.world else sc.world
sc.world = w
w.use_nodes = True
bg = w.node_tree.nodes["Background"]
bg.inputs["Color"].default_value = (0.55, 0.75, 0.9, 1)
bg.inputs["Strength"].default_value = 1.0

sun = bpy.data.objects.new("sol", bpy.data.lights.new("sol", "SUN"))
sun.data.energy = 3.5
sun.rotation_euler = (math.radians(50), 0, math.radians(-30))
sc.collection.objects.link(sun)

cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
cam.data.type = "ORTHO"
cam.data.ortho_scale = 1.45
sc.collection.objects.link(cam)
sc.camera = cam
target = Vector((0, 0.05, 0.58))
views = {"frente": (0, -4, 0), "perfil": (4, 0, 0), "tres_cuartos": (2.6, -3, 1.2)}
for name, off in views.items():
    cam.location = target + Vector((off[0], off[1], off[2] if off[2] else 0))
    d = target - cam.location
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(OUT, f"{prefix}_{name}.png")
    bpy.ops.render.render(write_still=True)
print("RENDERS OK")
