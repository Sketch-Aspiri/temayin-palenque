"""Princesa Nicte - mismo estilo que Temayin: piezas limpias, colores planos, cada pieza 100 % a un hueso.
La historia solo dice que es la princesa maya que guarda los nombres y lleva un collar de jade
(el collar de 20 cuentas lo pone la cinematica, porque se rompe). El resto del aspecto es propuesta:
huipil bordado, trenza larga, diadema de jade con plumas y flor de mayo (nicte') en el pelo.
Modelo, esqueleto y FBX en un solo paso. Mira hacia -Y, izquierda = +X, pies en z = 0, en metros.
Uso: blender -b -P 06_princesa.py
"""
import bpy, bmesh, math, os
from mathutils import Matrix, Vector

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
DEST = os.path.join(BASE, "unity", "TemayinPalenque", "Assets", "Nicte")
os.makedirs(OUT, exist_ok=True)
os.makedirs(DEST, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


def activate(o):
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


# =============== materiales (los mismos valores van en Construir.cs, tabla MAT_N) ===============
def material(name, rgb, rough=0.5, metal=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    return m


MAT = {
    "piel": material("N_Piel", (0.50, 0.23, 0.11), 0.65),
    "pelo": material("N_Pelo", (0.018, 0.010, 0.008), 0.45),
    "huipil": material("N_Huipil", (0.88, 0.84, 0.72), 0.8),
    "jade": material("N_Jade", (0.03, 0.40, 0.24), 0.25),
    "rojo": material("N_Rojo", (0.48, 0.035, 0.045), 0.7),
    "oro": material("N_Oro", (1.0, 0.72, 0.22), 0.25, 1.0),
    "esclera": material("N_Ojo_blanco", (0.97, 0.96, 0.94), 0.12),
    "iris": material("N_Iris", (0.11, 0.04, 0.012), 0.12),
    "pupila": material("N_Pupila", (0.01, 0.008, 0.006), 0.08),
    "brillo": material("N_Brillo", (1, 1, 1), 0.05),
    "labio": material("N_Labios", (0.42, 0.07, 0.07), 0.35),
    "rubor": material("N_Rubor", (0.62, 0.17, 0.12), 0.7),
    "petalo": material("N_Petalo", (0.98, 0.95, 0.86), 0.5),
    "polen": material("N_Polen", (0.98, 0.62, 0.03), 0.5),
    "huarache": material("N_Huarache", (0.20, 0.085, 0.025), 0.7),
}


def finish(o, key, bone):
    o.data.materials.clear()
    o.data.materials.append(MAT[key])
    activate(o)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.shade_smooth()
    o["hueso"] = bone
    return o


def uvsphere(loc, scale, key, bone, rot=None, seg=24, rings=14, local=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1)
    o = bpy.context.active_object
    if local:
        local(o)
    o.scale = scale
    if rot is not None:
        o.rotation_mode = "QUATERNION"
        o.rotation_quaternion = rot
    o.location = loc
    return finish(o, key, bone)


def capsule(a, b, ra, rb, key, bone, seg=24, rings=14):
    a, b = Vector(a), Vector(b)
    L = (b - a).length
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1)
    o = bpy.context.active_object
    for v in o.data.vertices:
        x, y, z = v.co
        r = rb if z > 0 else ra
        v.co = Vector((x * r, y * r, z * r + (L if z > 0 else 0.0)))
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = (b - a).normalized().to_track_quat("Z", "Y")
    o.location = a
    return finish(o, key, bone)


def curve_mesh(name, pts, bevel, key, bone, radii=None, closed=False):
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = bevel
    cu.bevel_resolution = 3
    cu.use_fill_caps = True
    sp = cu.splines.new("POLY")
    sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts):
        sp.points[i].co = (*p, 1)
        if radii:
            sp.points[i].radius = radii[i]
    sp.use_cyclic_u = closed
    co = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(co)
    activate(co)
    bpy.ops.object.convert(target="MESH")
    return finish(bpy.context.active_object, key, bone)


class Ell:
    def __init__(self, c, r):
        self.c, self.r = Vector(c), Vector(r)

    def normal(self, p):
        return Vector(((p - self.c)[i] / self.r[i] ** 2 for i in range(3))).normalized()

    def surf(self, d):
        d = Vector(d).normalized()
        k = 1.0 / math.sqrt(sum((d[i] / self.r[i]) ** 2 for i in range(3)))
        p = self.c + d * k
        return p, self.normal(p)

    def front(self, x, z):
        q = 1 - ((x - self.c.x) / self.r.x) ** 2 - ((z - self.c.z) / self.r.z) ** 2
        p = Vector((x, self.c.y - self.r.y * math.sqrt(max(q, 0.0)), z))
        return p, self.normal(p)


# =============== 1. huipil (perfil de revolucion) y bordados ===============
PERFIL = [(0.105, 0.205, 0.165), (0.20, 0.182, 0.147), (0.35, 0.142, 0.115), (0.46, 0.122, 0.098),
          (0.545, 0.134, 0.104), (0.605, 0.102, 0.084), (0.635, 0.050, 0.046)]


def radios(z):
    for (z0, x0, y0), (z1, x1, y1) in zip(PERFIL, PERFIL[1:]):
        if z0 <= z <= z1:
            t = (z - z0) / (z1 - z0)
            return x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
    return PERFIL[0][1:] if z < PERFIL[0][0] else PERFIL[-1][1:]


def tubo(name, niveles, key, bone, extra=0.0, seg=48, tapa=False):
    bm = bmesh.new()
    filas = []
    for z in niveles:
        rx, ry = radios(z)
        filas.append([bm.verts.new(((rx + extra) * math.cos(math.tau * j / seg),
                                    (ry + extra) * math.sin(math.tau * j / seg), z)) for j in range(seg)])
    for a, b in zip(filas, filas[1:]):
        for j in range(seg):
            k = (j + 1) % seg
            bm.faces.new((a[j], a[k], b[k], b[j]))
    if tapa:
        bm.faces.new(list(reversed(filas[0])))
        bm.faces.new(filas[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    return finish(o, key, bone)


tubo("huipil", [p[0] for p in PERFIL], "huipil", "spine", tapa=True)
for z0, z1, key in ((0.125, 0.150, "rojo"), (0.153, 0.185, "jade"), (0.188, 0.200, "oro"), (0.455, 0.478, "rojo")):
    tubo(f"banda{z0}", [z0, (z0 + z1) / 2, z1], key, "spine", 0.004)
for k in range(18):                                   # rombos bordados en la franja de jade
    a = math.tau * k / 18
    rx, ry = radios(0.169)
    uvsphere(((rx + 0.006) * math.cos(a), (ry + 0.006) * math.sin(a), 0.169), (0.009, 0.009, 0.012),
             "huipil", "spine", None, 8, 6)
tubo("cuello_bordado", [0.575, 0.592, 0.605], "jade", "spine", 0.005)
tubo("cuello_rojo", [0.607, 0.615, 0.624], "rojo", "spine", 0.005)

# =============== 2. piernas y huaraches ===============
for s in (1, -1):
    capsule((0.062 * s, 0.0, 0.20), (0.068 * s, -0.004, 0.055), 0.036, 0.030, "piel", "root")
    uvsphere((0.070 * s, -0.030, 0.030), (0.045, 0.074, 0.030), "piel", "root", None, 24, 12)
    uvsphere((0.070 * s, -0.030, 0.010), (0.052, 0.082, 0.014), "huarache", "root", None, 24, 10)
    curve_mesh(f"correa{s}", [(0.070 * s + 0.043 * math.cos(a), -0.040, 0.030 + 0.031 * math.sin(a))
                              for a in [math.pi * i / 10 for i in range(11)]], 0.006, "huarache", "root")

# =============== 3. brazos ===============
for s, sf in ((1, "L"), (-1, "R")):
    hombro = Vector((0.112 * s, 0.0, 0.555))
    codo = Vector((0.178 * s, -0.008, 0.462))
    mano = Vector((0.236 * s, -0.030, 0.352))
    capsule(hombro, codo, 0.048, 0.044, "huipil", "arm." + sf)
    curve_mesh("puno" + sf, [codo + Vector((0.044 * math.cos(a) * 0.82 * s, 0.044 * math.sin(a), 0.044 * math.cos(a) * 0.57))
                             for a in [math.tau * i / 24 for i in range(24)]], 0.008, "jade", "arm." + sf, closed=True)
    capsule(codo, mano, 0.029, 0.025, "piel", "arm." + sf)
    uvsphere(mano + Vector((0.008 * s, -0.004, -0.014)), (0.037, 0.033, 0.040), "piel", "arm." + sf, None, 20, 12)
    uvsphere(mano + Vector((-0.020 * s, -0.020, -0.004)), (0.014, 0.014, 0.016), "piel", "arm." + sf, None, 12, 8)
    eje = (mano - codo).normalized()
    q = eje.to_track_quat("Z", "Y")
    c = mano - eje * 0.025
    curve_mesh("pulsera" + sf, [c + q @ Vector((0.029 * math.cos(a), 0.029 * math.sin(a), 0))
                                for a in [math.tau * i / 24 for i in range(24)]], 0.007, "jade", "arm." + sf, closed=True)

# =============== 4. cuello, cabeza y cara ===============
capsule((0, 0, 0.60), (0, 0, 0.67), 0.043, 0.043, "piel", "spine")
HEAD = Ell((0, 0, 0.855), (0.232, 0.215, 0.228))
uvsphere(HEAD.c, HEAD.r, "piel", "head", None, 48, 28)

for s, sf in ((1, "L"), (-1, "R")):
    surf, n = HEAD.front(0.080 * s, 0.852)
    n = (n + Vector((0, -0.55, 0))).normalized()
    q = n.to_track_quat("-Y", "Z")
    c = surf - n * 0.018

    def at(local, _c=c, _q=q):
        return _c + _q @ Vector(local)

    uvsphere(c, (0.045, 0.028, 0.060), "esclera", "head", q, 28, 16)
    uvsphere(at((0.003 * s, -0.012, -0.006)), (0.032, 0.020, 0.044), "iris", "head", q, 24, 12)
    uvsphere(at((0.003 * s, -0.017, -0.006)), (0.019, 0.018, 0.027), "pupila", "head", q, 18, 10)
    uvsphere(at((0.013 * s, -0.032, 0.016)), (0.010, 0.005, 0.012), "brillo", "head", q, 10, 6)
    uvsphere(at((-0.006 * s, -0.032, -0.022)), (0.005, 0.003, 0.005), "brillo", "head", q, 8, 5)

    arco = [at((0.047 * math.cos(math.radians(a)), -0.008, 0.062 * math.sin(math.radians(a)))) for a in range(170, 0, -14)]
    curve_mesh("contorno" + sf, arco, 0.0045, "pelo", "head")
    for k, (a, largo) in enumerate(((38, 0.022), (20, 0.026))):                  # pestanas
        a = a if s > 0 else 180 - a
        d = Vector((math.cos(math.radians(a)), 0, math.sin(math.radians(a))))
        p0 = at((0.046 * d.x, -0.010, 0.061 * d.z))
        curve_mesh(f"pest{sf}{k}", [p0, p0 + q @ (d * largo)], 0.0036, "pelo", "head", [1.0, 0.25])

    RX, RY, RZ = 0.052, 0.040, 0.067

    def mitad(o):
        bm = bmesh.new()
        bm.from_mesh(o.data)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.y < -0.005], context="VERTS")
        bm.to_mesh(o.data)
        bm.free()

    lid = uvsphere(c, (RX, RY, RZ), "piel", "lid." + sf, q, 28, 14, local=mitad)
    lid["pivote"] = list(c)
    linea = []
    for k in range(11):                                       # linea del ojo cerrado (ya girada)
        x = -0.044 + 0.088 * k / 10
        z = -0.008 - 0.012 * (1 - (x / 0.048) ** 2)
        y = -RY * math.sqrt(max(0.0, 1 - (x / RX) ** 2 - (z / RZ) ** 2)) - 0.0015
        linea.append(at((x, -y, -z)))
    curve_mesh("cerrado" + sf, linea, 0.004, "pelo", "lid." + sf)

    ceja = []
    for k in range(7):
        t = k / 6
        p, nn = HEAD.front((0.045 + 0.065 * t) * s, 0.938 + 0.014 * math.sin(math.pi * t))
        ceja.append(p + nn * 0.004)
    curve_mesh("ceja" + sf, ceja, 0.0055, "pelo", "head", [0.5 + 0.5 * math.sin(math.pi * i / 6) for i in range(7)])

    p, n = HEAD.front(0.132 * s, 0.790)                       # chapitas
    uvsphere(p - n * 0.004, (0.030, 0.007, 0.019), "rubor", "head", n.to_track_quat("Y", "Z"), 16, 8)

p, n = HEAD.front(0, 0.802)
uvsphere(p + n * 0.002, (0.021, 0.019, 0.018), "piel", "head", None, 16, 10)    # nariz
boca = []
for k in range(11):
    x = -0.042 + 0.084 * k / 10
    p, nn = HEAD.front(x, 0.752 + 0.016 * (x / 0.042) ** 2)
    boca.append(p + nn * 0.002)
curve_mesh("boca", boca, 0.0075, "labio", "head", [0.35 + 0.65 * math.sin(math.pi * i / 10) for i in range(11)])


# =============== 5. pelo: casco con la cara descubierta, mechones y trenza ===============
def casco(o):
    bm = bmesh.new()
    bm.from_mesh(o.data)

    def fuera(v):
        u, w, h = v.co
        cara = w < -0.30 and h < 0.56 - 0.50 * u * u and abs(u) < 0.90      # y local = frente
        nuca = h < -0.62
        return cara or nuca

    bmesh.ops.delete(bm, geom=[v for v in bm.verts if fuera(v)], context="VERTS")
    for v in bm.verts:                      # el borde de la frente se ajusta a la curva (sin dientes)
        u, w, h = v.co
        linea = 0.56 - 0.50 * u * u
        if v.is_boundary and w < -0.20 and abs(u) < 0.86 and h < linea + 0.16:
            r = math.sqrt(max(0.0, 1 - u * u - linea * linea))
            v.co = (u, -r, linea)
    bm.to_mesh(o.data)
    bm.free()


uvsphere(HEAD.c + Vector((0, 0.006, 0.004)), HEAD.r * 1.07, "pelo", "head", None, 64, 40, local=casco)
for s in (1, -1):                                                                    # mechones laterales
    pts = [(0.205 * s, -0.095, 0.93), (0.226 * s, -0.095, 0.84), (0.215 * s, -0.090, 0.74),
           (0.182 * s, -0.085, 0.655), (0.160 * s, -0.095, 0.60)]
    curve_mesh(f"mechon{s}", pts, 0.030, "pelo", "head", [0.8, 1.0, 0.9, 0.6, 0.2])
for k, (y, z, r) in enumerate(((0.185, 0.745, 0.070), (0.192, 0.665, 0.063), (0.180, 0.590, 0.056),
                                (0.168, 0.522, 0.050), (0.164, 0.458, 0.044), (0.167, 0.400, 0.038))):
    uvsphere((0.012 * (-1) ** k, y, z), (r, r * 0.72, r * 0.82), "pelo", "braid", None, 20, 12)
curve_mesh("lazo", [(0.030 * math.cos(a), 0.172 + 0.024 * math.sin(a), 0.362)
                    for a in [math.tau * i / 20 for i in range(20)]], 0.011, "jade", "braid", closed=True)
capsule((0, 0.172, 0.350), (0, 0.178, 0.290), 0.026, 0.008, "pelo", "braid", 14, 10)

# =============== 6. diadema de jade, plumas, aretes y flor de mayo ===============
BANDA = Ell(HEAD.c + Vector((0, 0.006, 0.004)), HEAD.r * 1.085)
aro = []
for i in range(48):
    a = math.tau * i / 48
    h = 0.60 + 0.06 * math.cos(a)                      # un poco mas alta al frente
    rr = math.sqrt(1 - h * h)
    aro.append(BANDA.c + Vector((BANDA.r.x * rr * math.sin(a), -BANDA.r.y * rr * math.cos(a), BANDA.r.z * h)))
curve_mesh("diadema", aro, 0.014, "jade", "head", closed=True)
frente = aro[0]
uvsphere(frente + Vector((0, -0.008, 0.004)), (0.036, 0.014, 0.036), "oro", "head")
uvsphere(frente + Vector((0, -0.021, 0.004)), (0.019, 0.010, 0.019), "jade", "head")
for i, (x, alto) in enumerate(((-0.075, 0.115), (-0.038, 0.150), (0.0, 0.175), (0.038, 0.150), (0.075, 0.115))):
    p0 = Vector((x, -0.088, 1.052 - 0.012 * abs(x) / 0.075))
    p1 = p0 + Vector((x * 0.55, 0.030, alto))
    eje = (p1 - p0)
    uvsphere((p0 + p1) / 2, (0.019, 0.007, eje.length / 2), "jade" if i % 2 == 0 else "rojo", "head",
             eje.normalized().to_track_quat("Z", "Y"), 16, 10)
for s in (1, -1):
    uvsphere((0.240 * s, -0.058, 0.795), (0.022, 0.022, 0.022), "jade", "head", None, 14, 8)
    uvsphere((0.240 * s, -0.058, 0.763), (0.012, 0.012, 0.016), "oro", "head", None, 10, 6)

FLOR = Vector((0.188, -0.118, 0.985))
nf = (FLOR - HEAD.c).normalized()
qf = nf.to_track_quat("Y", "Z")
for k in range(5):
    a = math.tau * k / 5 + 0.3
    d = qf @ Vector((math.cos(a), 0, math.sin(a)))
    uvsphere(FLOR + d * 0.032 + nf * 0.006, (0.036, 0.010, 0.025), "petalo", "head",
             Matrix((d, nf, d.cross(nf))).transposed().to_quaternion(), 14, 8)
uvsphere(FLOR + nf * 0.016, (0.017, 0.017, 0.017), "polen", "head", None, 12, 8)

# =============== 7. esqueleto, pesos y union ===============
BONES = [("root", None, (0, 0, 0), (0, 0, 0.10)),
         ("spine", "root", (0, 0, 0.30), (0, 0, 0.62)),
         ("head", "spine", (0, 0, 0.64), (0, 0, 1.08)),
         ("arm.L", "spine", (0.112, 0, 0.555), (0.236, -0.03, 0.352)),
         ("arm.R", "spine", (-0.112, 0, 0.555), (-0.236, -0.03, 0.352)),
         ("braid", "spine", (0, 0.17, 0.76), (0, 0.17, 0.30))]
for o in bpy.data.objects:
    if o.type == "MESH" and "pivote" in o:
        c = Vector(o["pivote"])
        BONES.append((o["hueso"], "head", tuple(c), tuple(c + Vector((0.05, 0, 0)))))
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

pieces = [o for o in bpy.data.objects if o.type == "MESH"]
for o in pieces:
    g = o.vertex_groups.new(name=o["hueso"])
    g.add(list(range(len(o.data.vertices))), 1.0, "REPLACE")
bpy.ops.object.select_all(action="DESELECT")
for o in pieces:
    o.select_set(True)
bpy.context.view_layer.objects.active = bpy.data.objects["huipil"]
bpy.ops.object.join()
body = bpy.context.active_object
body.name = "Nicte"
body.data.name = "Nicte_malla"
for k in list(body.keys()):
    if k in ("hueso", "pivote"):
        del body[k]
body.parent = arm_obj
mod = body.modifiers.new("Esqueleto", "ARMATURE")
mod.object = arm_obj
print("TRIANGULOS:", sum(len(p.vertices) - 2 for p in body.data.polygons), "HUESOS:", len(arm_data.bones))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "nicte.blend"))

bpy.ops.object.select_all(action="DESELECT")
arm_obj.select_set(True)
body.select_set(True)
bpy.context.view_layer.objects.active = arm_obj
bpy.ops.export_scene.fbx(
    filepath=os.path.join(DEST, "Nicte.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
    use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
    primary_bone_axis="Y", secondary_bone_axis="X", bake_anim=False)
print("FBX OK", os.path.getsize(os.path.join(DEST, "Nicte.fbx")))
