"""Temayin 3D - paso 2: esqueleto. Cada grupo de vertices de la malla ya lleva el nombre de su hueso."""
import bpy, os
from mathutils import Vector

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
bpy.ops.wm.open_mainfile(filepath=os.path.join(OUT, "01_modelo.blend"))

body = bpy.data.objects["Temayin"]
bpy.ops.object.armature_add(enter_editmode=True, location=(0, 0, 0))
arm_obj = bpy.context.active_object
arm_obj.name = "Esqueleto"
arm_obj.data.name = "Esqueleto"
ed = arm_obj.data.edit_bones
ed.remove(ed[0])

# nombre: (padre, cabeza, cola)
BONES = [
    ("root", None, (0, 0, 0), (0, 0, 0.12)),
    ("hips", "root", (0, 0, 0.26), (0, 0, 0.36)),
    ("spine", "hips", (0, 0, 0.36), (0, 0, 0.58)),
    ("head", "spine", (0, 0, 0.58), (0, 0, 1.12)),
    ("ear.L", "head", (0.215, 0.01, 1.0), (0.215, 0.01, 1.14)),
    ("ear.R", "head", (-0.215, 0.01, 1.0), (-0.215, 0.01, 1.14)),
    ("arm.L", "spine", (0.205, 0, 0.50), (0.27, -0.035, 0.27)),
    ("arm.R", "spine", (-0.205, 0, 0.50), (-0.27, -0.035, 0.27)),
    ("leg.L", "hips", (0.09, 0, 0.26), (0.09, 0, 0.05)),
    ("leg.R", "hips", (-0.09, 0, 0.26), (-0.09, 0, 0.05)),
    ("tail1", "hips", (0, 0.13, 0.27), (0, 0.26, 0.27)),
    ("tail2", "tail1", (0, 0.26, 0.27), (0, 0.36, 0.31)),
    ("tail3", "tail2", (0, 0.36, 0.31), (0, 0.44, 0.38)),
]
for name, parent, h, t in BONES:
    b = ed.new(name)
    b.head, b.tail = Vector(h), Vector(t)
    b.roll = 0.0
    if parent:
        b.parent = ed[parent]
        b.use_connect = False
bpy.ops.object.mode_set(mode="OBJECT")

# malla -> armature (pesos rigidos por vertex group)
body.parent = arm_obj
mod = body.modifiers.new("Esqueleto", "ARMATURE")
mod.object = arm_obj

missing = [n for n, *_ in BONES if n not in body.vertex_groups and n not in ("root",)]
print("HUESOS:", [b.name for b in arm_obj.data.bones])
print("HUESOS SIN GRUPO:", missing)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "02_rig.blend"))
