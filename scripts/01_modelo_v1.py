"""Temayin 3D - paso 1: modelo low-poly estilo plataformas.
Mira hacia -Y (Blender). Izquierda del personaje = +X. Unidades: metros.
Cada pieza se asigna 100 % a un hueso (vertex group) para un rig rigido, robusto en glTF.
"""
import bpy, math, os, random
from mathutils import Vector, Matrix

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")

bpy.ops.wm.read_factory_settings(use_empty=True)

# ---------- materiales ----------
def mat(name, rgb, metal=0.0, rough=0.55):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Metallic"].default_value = metal
    b.inputs["Roughness"].default_value = rough
    return m

M = {
    "naranja": mat("Pelaje_naranja", (0.95, 0.52, 0.05)),
    "crema": mat("Pelaje_crema", (0.99, 0.86, 0.62)),
    "mancha": mat("Mancha", (0.22, 0.10, 0.03)),
    "glifo": mat("Glifo", (0.72, 0.30, 0.04)),
    "verde": mat("Poncho_verde", (0.06, 0.55, 0.38)),
    "verde_osc": mat("Poncho_verde_osc", (0.03, 0.28, 0.20)),
    "negro": mat("Poncho_negro", (0.02, 0.04, 0.035)),
    "oro": mat("Oro", (0.95, 0.66, 0.10), metal=0.85, rough=0.3),
    "rosa": mat("Oreja_interior", (0.95, 0.55, 0.55)),
    "blanco": mat("Blanco", (1, 1, 1), rough=0.3),
    "ojo": mat("Iris", (0.30, 0.13, 0.04), rough=0.2),
    "negro_ojo": mat("Pupila", (0.01, 0.01, 0.01), rough=0.15),
    "nariz": mat("Nariz", (0.30, 0.15, 0.10), rough=0.35),
    "boca": mat("Boca", (0.45, 0.05, 0.08)),
}

PARTS = []


def _finish(obj, material, bone):
    obj.data.materials.append(M[material])
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.shade_smooth()
    vg = obj.vertex_groups.new(name=bone)
    vg.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    PARTS.append(obj)
    return obj


def orient(obj, direction):
    """Gira el eje Z del objeto hacia 'direction'."""
    obj.rotation_euler = Vector(direction).normalized().to_track_quat("Z", "Y").to_euler()


def sphere(loc, scale, material, bone, seg=20, rings=12, normal=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1, location=loc)
    o = bpy.context.active_object
    o.scale = scale if hasattr(scale, "__len__") else (scale,) * 3
    if normal is not None:
        orient(o, normal)
    return _finish(o, material, bone)


def limb(p1, p2, r1, r2, material, bone, caps=True):
    p1, p2 = Vector(p1), Vector(p2)
    d = p2 - p1
    bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=r1, radius2=r2, depth=d.length,
                                    location=(p1 + p2) / 2)
    o = bpy.context.active_object
    orient(o, d)
    _finish(o, material, bone)
    if caps:
        sphere(p1, r1, material, bone, 12, 8)
        sphere(p2, r2, material, bone, 12, 8)


def cylinder(loc, radius, depth, material, bone, direction=(0, 0, 1), verts=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc)
    o = bpy.context.active_object
    orient(o, direction)
    return _finish(o, material, bone)


# ---------- cabeza ----------
HC = Vector((0, 0, 0.82))
HR = Vector((0.315, 0.285, 0.276))  # radios de la elipsoide de la cabeza

sphere(HC, HR, "naranja", "head", 32, 20)


def on_head(d, push=1.0):
    d = Vector(d).normalized()
    return HC + Vector((d.x * HR.x, d.y * HR.y, d.z * HR.z)) * push


# hocico y mejillas
sphere((0, -0.215, 0.735), (0.17, 0.13, 0.115), "crema", "head", 24, 14)
for s in (1, -1):
    sphere((0.105 * s, -0.20, 0.725), (0.115, 0.11, 0.095), "crema", "head", 20, 12)
# nariz y boca
sphere((0, -0.335, 0.785), (0.052, 0.032, 0.036), "nariz", "head", 16, 10)
sphere((0, -0.318, 0.685), (0.075, 0.03, 0.04), "boca", "head", 16, 10)
sphere((0, -0.325, 0.672), (0.04, 0.02, 0.02), "rosa", "head", 12, 8)
sphere((0, -0.335, 0.713), (0.045, 0.012, 0.014), "blanco", "head", 12, 6)  # dientes

# ojos
for s in (1, -1):
    sphere((0.118 * s, -0.245, 0.865), (0.068, 0.052, 0.088), "blanco", "head", 20, 12)
    sphere((0.118 * s, -0.287, 0.865), (0.048, 0.022, 0.062), "ojo", "head", 16, 10)
    sphere((0.118 * s, -0.302, 0.865), (0.028, 0.013, 0.037), "negro_ojo", "head", 12, 8)
    sphere((0.128 * s, -0.312, 0.887), (0.011, 0.007, 0.013), "blanco", "head", 8, 6)
    # ceja/contorno del ojo
    sphere((0.118 * s, -0.236, 0.935), (0.075, 0.03, 0.012), "mancha", "head", 12, 6)

# orejas
for s in (1, -1):
    sphere((0.215 * s, 0.01, 1.03), (0.105, 0.055, 0.105), "naranja", "ear" + (".L" if s > 0 else ".R"), 20, 12)
    sphere((0.215 * s, -0.035, 1.03), (0.068, 0.03, 0.068), "rosa", "ear" + (".L" if s > 0 else ".R"), 16, 10)

# grecas de la frente (dos glifos en espiral)
for dd, sc in (((0, -0.30, 0.95), 0.030), ((0, -0.55, 0.80), 0.024)):
    p = on_head(dd, 1.0)
    n = Vector(((dd[0]) / HR.x, dd[1] / HR.y, dd[2] / HR.z))
    bpy.ops.mesh.primitive_torus_add(major_radius=sc, minor_radius=sc * 0.28,
                                     major_segments=20, minor_segments=8, location=p)
    t = bpy.context.active_object
    orient(t, n)
    _finish(t, "glifo", "head")
    for k in (-1, 1):
        sphere(p + Vector((0.035 * k, 0, 0)) * 1.0, (sc * 0.55, sc * 0.35, sc * 0.55), "glifo", "head", 8, 6, n)

# manchas de jaguar en la cabeza (elipsoides planas sobre la superficie)
random.seed(7)
n_spots = 0
tries = 0
while n_spots < 46 and tries < 1500:
    tries += 1
    d = Vector((random.uniform(-1, 1), random.uniform(-1, 1), random.uniform(-0.15, 1))).normalized()
    if d.y < -0.25 and abs(d.x) < 0.80 and d.z < 0.78:
        continue  # zona de la cara
    if d.z > 0.62 and d.y < 0.0 and abs(d.x) < 0.30:
        continue  # glifos
    if d.z > 0.78 and abs(d.x) > 0.55:
        continue  # orejas
    n = Vector((d.x / HR.x, d.y / HR.y, d.z / HR.z))
    sz = random.uniform(0.03, 0.052)
    sphere(on_head(d, 1.0), (sz * 1.3, sz * 0.9, 0.009), "mancha", "head", 8, 6, n)
    n_spots += 1

# ---------- torso y poncho ----------
sphere((0, 0, 0.30), (0.13, 0.12, 0.10), "naranja", "hips", 16, 10)
sphere((0, 0, 0.44), (0.16, 0.135, 0.17), "naranja", "spine", 20, 12)
bands = [("verde", 0.33, 0.395, 0.225, 0.205),
         ("negro", 0.395, 0.45, 0.205, 0.19),
         ("verde", 0.45, 0.52, 0.19, 0.16),
         ("verde_osc", 0.52, 0.585, 0.16, 0.125)]
for m, z0, z1, r0, r1 in bands:
    bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=r0, radius2=r1, depth=z1 - z0,
                                    location=(0, 0, (z0 + z1) / 2))
    o = bpy.context.active_object
    o.scale = (1.0, 0.86, 1.0)
    _finish(o, m, "spine")
bpy.ops.mesh.primitive_torus_add(major_radius=0.125, minor_radius=0.022, major_segments=32,
                                 minor_segments=8, location=(0, 0, 0.595))
c = bpy.context.active_object
c.scale = (1.0, 0.86, 1.0)
_finish(c, "oro", "spine")
# pectoral dorado con glifo
cylinder((0, -0.168, 0.465), 0.075, 0.022, "oro", "spine", (0, -1, 0), 6)
cylinder((0, -0.182, 0.465), 0.036, 0.012, "glifo", "spine", (0, -1, 0), 6)

# ---------- brazos ----------
for s, sf in ((1, ".L"), (-1, ".R")):
    limb((0.205 * s, 0.0, 0.50), (0.265 * s, -0.03, 0.31), 0.052, 0.045, "naranja", "arm" + sf)
    sphere((0.27 * s, -0.035, 0.275), 0.062, "crema", "arm" + sf, 16, 10)
    for k in (-1, 0, 1):  # deditos
        sphere((0.27 * s + 0.028 * k * 1, -0.085, 0.265), 0.017, "crema", "arm" + sf, 8, 6)

# ---------- piernas ----------
for s, sf in ((1, ".L"), (-1, ".R")):
    limb((0.09 * s, 0.0, 0.26), (0.09 * s, 0.0, 0.085), 0.065, 0.055, "naranja", "leg" + sf)
    sphere((0.09 * s, -0.045, 0.05), (0.08, 0.115, 0.058), "crema", "leg" + sf, 16, 10)
    # mancha en la pierna
    sphere((0.145 * s, -0.01, 0.17), (0.01, 0.025, 0.035), "mancha", "leg" + sf, 8, 6)

# ---------- cola ----------
limb((0, 0.13, 0.27), (0, 0.26, 0.27), 0.055, 0.05, "naranja", "tail1")
limb((0, 0.26, 0.27), (0, 0.36, 0.31), 0.05, 0.045, "naranja", "tail2")
limb((0, 0.36, 0.31), (0, 0.44, 0.38), 0.045, 0.04, "mancha", "tail3")
for y, z in ((0.20, 0.31), (0.30, 0.33)):
    sphere((0, y, z), (0.04, 0.012, 0.012), "mancha", "tail1" if y < 0.26 else "tail2", 8, 6)

# ---------- unir todo ----------
bpy.ops.object.select_all(action="DESELECT")
for o in PARTS:
    o.select_set(True)
bpy.context.view_layer.objects.active = PARTS[0]
bpy.ops.object.join()
body = bpy.context.active_object
body.name = "Temayin"
body.data.name = "Temayin_malla"
tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
print("TRIANGULOS:", tris, "MATERIALES:", len(body.data.materials),
      "GRUPOS:", sorted(v.name for v in body.vertex_groups))

os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "01_modelo.blend"))
