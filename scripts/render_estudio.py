"""Render de presentacion en estudio: frente, perfil y tres cuartos.
Uso: blender -b archivo.blend -P render_estudio.py -- prefijo [muestras] [resolucion]"""
import bpy, os, sys, math
from mathutils import Vector

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
prefix = args[0] if args else "estudio"
samples = int(args[1]) if len(args) > 1 else 128
res = int(args[2]) if len(args) > 2 else 1400

sc = bpy.context.scene
for o in list(bpy.data.objects):          # sin el esqueleto visible
    if o.type in ("ARMATURE", "LIGHT", "CAMERA"):
        o.hide_render = True
sc.render.engine = "CYCLES"
sc.cycles.device = "CPU"
sc.cycles.samples = samples
sc.cycles.use_denoising = True
sc.render.resolution_x = res
sc.render.resolution_y = res
try:
    sc.view_settings.view_transform = "Khronos PBR Neutral"
except TypeError:
    sc.view_settings.view_transform = "Standard"
sc.view_settings.exposure = -0.35

# fondo neutro
w = bpy.data.worlds.new("estudio")
sc.world = w
w.use_nodes = True
bg = w.node_tree.nodes["Background"]
bg.inputs["Color"].default_value = (0.62, 0.62, 0.64, 1)
bg.inputs["Strength"].default_value = 0.22

# ciclorama (piso curvo continuo)
bpy.ops.mesh.primitive_plane_add(size=1)
cyc = bpy.context.active_object
cyc.name = "ciclorama"
me = cyc.data
import bmesh
bm = bmesh.new()
prof = []
for i in range(25):
    t = i / 24
    if t < 0.6:
        prof.append((lerp_y := -3 + t / 0.6 * 4.0, 0.0))
    else:
        a = (t - 0.6) / 0.4 * (math.pi / 2)
        prof.append((1.0 + math.sin(a) * 1.5, 1.5 - math.cos(a) * 1.5))
prof.append((2.5, 4.0))
rows = []
for y, z in prof:
    rows.append([bm.verts.new((x, y, z)) for x in (-4, 4)])
for a, b in zip(rows, rows[1:]):
    bm.faces.new((a[0], a[1], b[1], b[0]))
bm.to_mesh(me); bm.free()
cyc.location = (0, 0.6, 0)
for p in me.polygons:
    p.use_smooth = True
mat = bpy.data.materials.new("fondo")
mat.use_nodes = True
b = mat.node_tree.nodes["Principled BSDF"]
b.inputs["Base Color"].default_value = (0.72, 0.72, 0.74, 1)
b.inputs["Roughness"].default_value = 0.9
me.materials.append(mat)


def area(name, loc, target, power, size, color=(1, 1, 1)):
    l = bpy.data.lights.new(name, "AREA")
    l.energy = power
    l.size = size
    l.color = color
    o = bpy.data.objects.new(name, l)
    sc.collection.objects.link(o)
    o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    return o


T = Vector((0, 0, 0.55))
area("clave", (-1.6, -2.2, 2.2), T, 150, 2.2, (1.0, 0.97, 0.92))     # principal, suave y calida
area("relleno", (2.2, -1.6, 1.2), T, 55, 2.8, (0.92, 0.96, 1.0))    # relleno frio
area("contra", (0.8, 2.0, 2.2), T + Vector((0, 0, 0.3)), 190, 1.4)   # contraluz que separa del fondo
area("cenital", (0, 0, 3.0), T, 25, 3.0)

cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
cam.data.lens = 85
cam.data.dof.use_dof = False
sc.collection.objects.link(cam)
sc.camera = cam
# el personaje gira; camara, luces y fondo quedan fijos (el fondo nunca se ve de canto)
giro = bpy.data.objects.new("giro", None)
sc.collection.objects.link(giro)
for o in bpy.data.objects:
    if o.type == "MESH" and o.name != "ciclorama" and o.parent is None:
        o.parent = giro
    elif o.type == "ARMATURE":
        o.parent = giro
cam.location = T + Vector((0, -3.5, 0.30))
cam.rotation_euler = (T + Vector((0, 0, 0.03)) - cam.location).to_track_quat("-Z", "Y").to_euler()
views = {"frente": 0.0, "perfil": -90.0, "tres_cuartos": -35.0}
for name, deg in views.items():
    giro.rotation_euler = (0, 0, math.radians(deg))
    sc.render.filepath = os.path.join(OUT, f"{prefix}_{name}.png")
    bpy.ops.render.render(write_still=True)
print("RENDERS OK")
