"""Temayin 3D v3 - paso 2: esqueleto y pesos (estilo caricatura por piezas).
Cada pieza va 100 % a su hueso (propiedad 'hueso'), como los personajes de plataformas 3D clasicos:
nada se estira ni se deforma. La capa sigue al torso. Al final todo se une en 'Temayin'.
Los nombres de huesos son los mismos de siempre (animaciones, Unity y el mundo no cambian)."""
import bpy, os
from mathutils import Vector

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
bpy.ops.wm.open_mainfile(filepath=os.path.join(OUT, "01_modelo.blend"))


def activate(o):
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


BONES = [  # nombre, padre, cabeza, cola  (coinciden con las piezas de 01_modelo.py)
    ("root", None, (0, 0, 0), (0, 0, 0.12)),
    ("hips", "root", (0, 0, 0.25), (0, 0, 0.36)),
    ("spine", "hips", (0, 0, 0.36), (0, 0, 0.58)),
    ("head", "spine", (0, 0, 0.58), (0, 0, 1.10)),
    ("arm.L", "spine", (0.142, 0, 0.535), (0.292, -0.04, 0.318)),
    ("arm.R", "spine", (-0.142, 0, 0.535), (-0.292, -0.04, 0.318)),
    ("leg.L", "hips", (0.085, 0, 0.265), (0.096, -0.01, 0.05)),
    ("leg.R", "hips", (-0.085, 0, 0.265), (-0.096, -0.01, 0.05)),
    ("tail1", "hips", (0, 0.10, 0.275), (0, 0.25, 0.262)),
    ("tail2", "tail1", (0, 0.25, 0.262), (0, 0.38, 0.31)),
    ("tail3", "tail2", (0, 0.38, 0.31), (0, 0.44, 0.45)),
]
for o in bpy.data.objects:
    if o.type == "MESH" and str(o.get("hueso", "")).startswith("lid.") and "pivote" in o:
        c = Vector(o["pivote"]); ax = Vector(o["eje"])
        BONES.append((o["hueso"], "head", tuple(c), tuple(c + ax * 0.05)))
arm_data = bpy.data.armatures.new("Esqueleto")
arm_obj = bpy.data.objects.new("Esqueleto", arm_data)
bpy.context.collection.objects.link(arm_obj)
activate(arm_obj)
bpy.ops.object.mode_set(mode="EDIT")
ed = arm_data.edit_bones
for name, parent, h, t in BONES:
    b = ed.new(name)
    b.head, b.tail, b.roll = h, t, 0.0
    if parent:
        b.parent = ed[parent]
bpy.ops.object.mode_set(mode="OBJECT")
arm_data.bones["root"].use_deform = False

# --- cada pieza a su hueso ---
pieces = []
for o in list(bpy.data.objects):
    if o.type != "MESH" or "hueso" not in o:
        continue
    bone = o["hueso"]
    if bone == "CAPA":
        bone = "spine"
    g = o.vertex_groups.new(name=bone)
    g.add(list(range(len(o.data.vertices))), 1.0, "REPLACE")
    pieces.append(o)
print("PIEZAS:", len(pieces))

# --- unir todo en una sola malla con su modificador de esqueleto ---
base = bpy.data.objects["Temayin_capa"]
bpy.ops.object.select_all(action="DESELECT")
for o in pieces:
    o.select_set(True)
bpy.context.view_layer.objects.active = base
bpy.ops.object.join()
body = bpy.context.active_object
body.name = "Temayin"
body.data.name = "Temayin_malla"
for k in list(body.keys()):
    if k in ("hueso", "pivote", "eje"):
        del body[k]
body.parent = arm_obj
mod = body.modifiers.new("Esqueleto", "ARMATURE")
mod.object = arm_obj
tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
print("GRUPOS:", sorted(g.name for g in body.vertex_groups))
print("MALLA FINAL tris:", tris, "materiales:", len(body.data.materials), "huesos:", len(arm_data.bones))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "02_rig.blend"))
