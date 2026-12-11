"""Comprueba que en Idle la cabeza y los pies queden quietos, y renderiza acercamientos de la camiseta."""
import bpy, os, math
from mathutils import Vector

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
bpy.ops.wm.open_mainfile(filepath=os.path.join(OUT, "temayin.blend"))
sc = bpy.context.scene
arm = bpy.data.objects["Esqueleto"]
arm.animation_data.action = bpy.data.actions["Idle"]
for tr in arm.animation_data.nla_tracks:
    tr.mute = True


def world(bone, at="tail"):
    pb = arm.pose.bones[bone]
    return arm.matrix_world @ (pb.tail if at == "tail" else pb.head)


def head_dir():
    pb = arm.pose.bones["head"]
    return (arm.matrix_world.to_3x3() @ (pb.matrix.to_3x3() @ Vector((0, 0, -1)))).normalized()


ref = None
mx_pos = {"cabeza": 0, "pie.L": 0, "pie.R": 0}
mx_ang = 0
for f in range(1, 74, 3):
    sc.frame_set(f)
    cur = {"cabeza": world("head"), "pie.L": world("leg.L"), "pie.R": world("leg.R"), "dir": head_dir()}
    if ref is None:
        ref = cur
    for k in mx_pos:
        mx_pos[k] = max(mx_pos[k], (cur[k] - ref[k]).length)
    mx_ang = max(mx_ang, math.degrees(cur["dir"].angle(ref["dir"])))
print("IDLE desplazamiento maximo (mm):", {k: round(v * 1000, 2) for k, v in mx_pos.items()},
      "giro maximo de la cabeza (grados):", round(mx_ang, 2))

# --- acercamientos de la camiseta ---
arm.animation_data.action = None
sc.frame_set(1)
for o in bpy.data.objects:
    if o.type == "ARMATURE":
        o.hide_render = True
sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True
sc.render.resolution_x = sc.render.resolution_y = 900
sc.view_settings.view_transform = "Khronos PBR Neutral"
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.7, 0.7, 0.72, 1)
w.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8
for name, loc in (("k", (-1.2, -1.8, 1.6)), ("r", (1.5, 1.2, 1.4))):
    l = bpy.data.lights.new(name, "AREA"); l.energy = 90 if name == "k" else 60; l.size = 1.5
    o = bpy.data.objects.new(name, l); sc.collection.objects.link(o); o.location = loc
    o.rotation_euler = (Vector((0, 0, 0.45)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); cam.data.lens = 85
sc.collection.objects.link(cam); sc.camera = cam
T = Vector((0, 0, 0.43))
for name, off in (("camiseta_perfil", (1.5, 0, 0.1)), ("camiseta_tres_cuartos", (-1.0, -1.15, 0.15)),
                  ("camiseta_espalda", (0.6, 1.4, 0.1))):
    cam.location = T + Vector(off)
    cam.rotation_euler = (T - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
print("VERIF OK")
