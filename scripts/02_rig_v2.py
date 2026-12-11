"""Temayin 3D v2 - paso 2: esqueleto y pesos.
Cuerpo: pesos automaticos (deformacion suave). Camiseta: copia los pesos del cuerpo.
Rasgos y accesorios: 100 % a su hueso (propiedad 'hueso'). Al final todo se une en 'Temayin'.
Los nombres de huesos son los mismos que en v1 (las animaciones y el mundo no cambian)."""
import bpy, os
from mathutils import Vector

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
bpy.ops.wm.open_mainfile(filepath=os.path.join(OUT, "01_modelo.blend"))


def activate(o):
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


body = bpy.data.objects["Temayin_cuerpo"]
shirt = bpy.data.objects["Temayin_capa"]

BONES = [  # nombre, padre, cabeza, cola
    ("root", None, (0, 0, 0), (0, 0, 0.12)),
    ("hips", "root", (0, 0, 0.25), (0, 0, 0.36)),
    ("spine", "hips", (0, 0, 0.36), (0, 0, 0.58)),
    ("head", "spine", (0, 0, 0.58), (0, 0, 1.10)),
    ("arm.L", "spine", (0.135, 0, 0.515), (0.300, -0.04, 0.29)),
    ("arm.R", "spine", (-0.135, 0, 0.515), (-0.300, -0.04, 0.29)),
    ("leg.L", "hips", (0.082, 0, 0.255), (0.092, -0.01, 0.05)),
    ("leg.R", "hips", (-0.082, 0, 0.255), (-0.092, -0.01, 0.05)),
    ("tail1", "hips", (0, 0.10, 0.275), (0, 0.25, 0.262)),
    ("tail2", "tail1", (0, 0.25, 0.262), (0, 0.40, 0.32)),
    ("tail3", "tail2", (0, 0.40, 0.32), (0, 0.465, 0.56)),
]
# parpados: un hueso por ojo, con la cabeza en el centro del ojo y apuntando por su eje X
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

# --- cuerpo: pesos automaticos ---
bpy.ops.object.select_all(action="DESELECT")
body.select_set(True)
arm_obj.select_set(True)
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.object.parent_set(type="ARMATURE_AUTO")
empty = [g.name for g in body.vertex_groups
         if not any(g.index in [e.group for e in v.groups if e.weight > 0.01] for v in body.data.vertices)]
print("GRUPOS DEL CUERPO:", sorted(g.name for g in body.vertex_groups), "SIN PESO:", empty)

# --- cabeza rigida: nada fuera del hueso de la cabeza deforma la cara ni las orejas ---
def smooth01(a, b, x):
    u = min(max((x - a) / (b - a), 0.0), 1.0)
    return u * u * (3 - 2 * u)


hg = body.vertex_groups["head"]
for v in body.data.vertices:
    h = smooth01(0.585, 0.645, v.co.z)
    if h <= 0:
        continue
    for e in list(v.groups):
        g = body.vertex_groups[e.group]
        if g.name != "head":
            g.add([v.index], e.weight * (1 - h), "REPLACE")
    cur = next((e.weight for e in v.groups if e.group == hg.index), 0.0)
    hg.add([v.index], cur * (1 - h) + h, "REPLACE")
for g in list(body.vertex_groups):
    if g.name.startswith("lid."):
        body.vertex_groups.remove(g)

# --- capa: copia los pesos del cuerpo ---
for g in body.vertex_groups:
    shirt.vertex_groups.new(name=g.name)
dt = shirt.modifiers.new("pesos", "DATA_TRANSFER")
dt.object = body
dt.use_vert_data = True
dt.data_types_verts = {"VGROUP_WEIGHTS"}
dt.vert_mapping = "POLYINTERP_NEAREST"
dt.layers_vgroup_select_src = "ALL"
dt.layers_vgroup_select_dst = "NAME"
activate(shirt)
bpy.ops.object.modifier_apply(modifier=dt.name)
# la capa sigue sobre todo al torso: los brazos solo la empujan un poco
gi = {g.name: g.index for g in shirt.vertex_groups}
for v in shirt.data.vertices:
    w = {shirt.vertex_groups[e.group].name: e.weight for e in v.groups}
    moved = 0.0
    for side in ("arm.L", "arm.R"):
        if w.get(side, 0) > 0:
            keep = w[side] * 0.25
            moved += w[side] - keep
            shirt.vertex_groups[side].add([v.index], keep, "REPLACE")
    if moved:
        shirt.vertex_groups["spine"].add([v.index], w.get("spine", 0) + moved, "REPLACE")

# --- piezas rigidas ---
pieces = []
for o in list(bpy.data.objects):
    if o.type != "MESH" or o in (body, shirt) or "hueso" not in o:
        continue
    bone = o["hueso"]
    if bone.startswith("ear."):
        bone = "head"
    g = o.vertex_groups.new(name=bone)
    g.add(list(range(len(o.data.vertices))), 1.0, "REPLACE")
    pieces.append(o)

# --- unir todo en una sola malla ---
bpy.ops.object.select_all(action="DESELECT")
for o in [shirt] + pieces:
    o.select_set(True)
body.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
body.name = "Temayin"
body.data.name = "Temayin_malla"
for o in body.modifiers:
    if o.type == "ARMATURE":
        o.object = arm_obj
tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
print("MALLA FINAL tris:", tris, "materiales:", len(body.data.materials), "huesos:", len(arm_data.bones))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "02_rig.blend"))
