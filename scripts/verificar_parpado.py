"""Comprueba que la cabeza se mueva como un solido (sin deformarse hacia los lados) y renderiza el parpadeo."""
import bpy, os, math
from mathutils import Vector

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
bpy.ops.wm.open_mainfile(filepath=os.path.join(OUT, "temayin.blend"))
sc = bpy.context.scene
arm = bpy.data.objects["Esqueleto"]
body = bpy.data.objects["Temayin"]
for tr in arm.animation_data.nla_tracks:
    tr.mute = True

# vertices de la cabeza (cara, orejas, cachetes) en reposo
rest = {v.index: v.co.copy() for v in body.data.vertices if v.co.z > 0.66}
head_rest = arm.data.bones["head"].matrix_local


def head_deform(action, frames):
    """Mayor distancia (mm) entre un vertice de la cabeza y donde estaria si la cabeza fuera rigida."""
    arm.animation_data.action = bpy.data.actions[action]
    worst = 0.0
    for f in frames:
        sc.frame_set(f)
        hm = arm.pose.bones["head"].matrix @ head_rest.inverted()
        dg = bpy.context.evaluated_depsgraph_get()
        me = body.evaluated_get(dg).to_mesh()
        lid = {g.index for g in body.vertex_groups if g.name.startswith("lid.")}
        for i, co in rest.items():
            if any(e.group in lid for e in body.data.vertices[i].groups):
                continue
            worst = max(worst, (me.vertices[i].co - hm @ co).length)
        body.evaluated_get(dg).to_mesh_clear()
    return round(worst * 1000, 3)


for a, n in (("Idle", 72), ("Walk", 24), ("Run", 16), ("Jump", 30)):
    print("CABEZA", a, "deformacion maxima (mm):", head_deform(a, range(1, n + 2, 2)))
print("ACCIONES:", sorted(a.name for a in bpy.data.actions))

# --- render del ojo abierto y cerrado ---
for o in bpy.data.objects:
    if o.type == "ARMATURE":
        o.hide_render = True
sc.render.engine = "CYCLES"; sc.cycles.samples = 40; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True
sc.render.resolution_x = sc.render.resolution_y = 700
sc.view_settings.view_transform = "Khronos PBR Neutral"
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.7, 0.7, 0.72, 1)
w.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.8
for name, loc in (("k", (-1.2, -1.8, 1.6)), ("r", (1.5, 1.2, 1.4))):
    l = bpy.data.lights.new(name, "AREA"); l.energy = 90 if name == "k" else 60; l.size = 1.5
    o = bpy.data.objects.new(name, l); sc.collection.objects.link(o); o.location = loc
    o.rotation_euler = (Vector((0, 0, 0.8)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
cam = bpy.data.objects.new("c", bpy.data.cameras.new("c")); cam.data.lens = 85
sc.collection.objects.link(cam); sc.camera = cam
T = Vector((0, -0.1, 0.84))
arm.animation_data.action = bpy.data.actions["Blink"]
for name, off, f in (("parpado_abierto", (0, -1.6, 0.05), 1), ("parpado_medio", (0, -1.6, 0.05), 3),
                     ("parpado_cerrado", (0, -1.6, 0.05), 5), ("parpado_cerrado_34", (-1.0, -1.25, 0.1), 5),
                     ("parpado_abierto_perfil", (1.6, -0.2, 0.05), 1)):
    sc.frame_set(f)
    cam.location = T + Vector(off)
    cam.rotation_euler = (T - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(OUT, name + ".png")
    bpy.ops.render.render(write_still=True)
print("VERIF OK")
