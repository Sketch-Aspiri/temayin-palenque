"""Temayin 3D v3 - estilo caricatura clasica (plataformas 3D de los 90), amigable para ninos.

Piezas simples y limpias (esferas y capsulas suaves), cada una pegada a un solo hueso:
cabeza grande, ojos grandes ovalados, nariz de boton, sonrisa abierta, manos y pies grandes,
cuerpo bajito. Colores planos (sin textura horneada) y manchas como piezas limpias.
La ropa es la misma de siempre: capa de franjas (quechquemitl), collar, dije en rombo y brazaletes.
Mira hacia -Y. Izquierda del personaje = +X. Pies en z = 0. Unidades: metros.
"""
import bpy, bmesh, math, os, random
from mathutils import Vector, Quaternion
from mathutils.bvhtree import BVHTree

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
TEX = os.path.join(OUT, "texturas")
os.makedirs(TEX, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(7)


def lerp(a, b, t):
    return a + (b - a) * t


def qrot(axis, deg):
    return Quaternion(Vector(axis), math.radians(deg))


def activate(o):
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


def modifier_apply(o, mod):
    activate(o)
    bpy.ops.object.modifier_apply(modifier=mod.name)


# =============== materiales (colores planos) ===============
def principled(name, rgb, rough=0.5, metal=0.0, coat=0.0, sheen=0.0, spec=0.5):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    b.inputs["Coat Weight"].default_value = coat
    b.inputs["Sheen Weight"].default_value = sheen
    b.inputs["Specular IOR Level"].default_value = spec
    return m


FUR = (0.90, 0.36, 0.025)       # naranja dorado alegre
CREAM = (1.00, 0.85, 0.60)
SPOT = (0.085, 0.026, 0.008)
MAT = {
    "pelaje": principled("Pelaje", FUR, rough=0.55, sheen=0.2, spec=0.35),
    "crema": principled("Crema", CREAM, rough=0.6, sheen=0.2, spec=0.3),
    "mancha": principled("Manchas", SPOT, rough=0.6, spec=0.3),
    "esclera": principled("Ojo_blanco", (0.97, 0.96, 0.94), rough=0.12, coat=0.6),
    "iris_borde": principled("Iris_borde", (0.06, 0.025, 0.010), rough=0.15, coat=0.6),
    "iris": principled("Iris", (0.30, 0.11, 0.025), rough=0.12, coat=0.8),
    "pupila": principled("Pupila", (0.01, 0.008, 0.006), rough=0.08, coat=0.8),
    "brillo": principled("Brillo_ojo", (1, 1, 1), rough=0.05),
    "linea": principled("Lineas_oscuras", (0.10, 0.04, 0.015), rough=0.55),
    "nariz": principled("Nariz", (0.16, 0.05, 0.035), rough=0.25, coat=0.5),
    "boca": principled("Boca_interior", (0.30, 0.03, 0.05), rough=0.45),
    "lengua": principled("Lengua", (0.95, 0.40, 0.45), rough=0.35, coat=0.3),
    "dientes": principled("Dientes", (0.98, 0.97, 0.93), rough=0.2, coat=0.5),
    "oreja": principled("Oreja_interior", (1.00, 0.80, 0.62), rough=0.6, sheen=0.3),
    "glifo": principled("Glifo_frente", (0.075, 0.025, 0.008), rough=0.55),
    "oro": principled("Oro", (1.0, 0.72, 0.22), rough=0.22, metal=1.0),
    "oro_osc": principled("Oro_grabado", (0.80, 0.50, 0.10), rough=0.35, metal=1.0),
    "parpado": principled("Parpado", FUR, rough=0.55, sheen=0.2, spec=0.35),
}
_b = MAT["brillo"].node_tree.nodes["Principled BSDF"]
_b.inputs["Emission Color"].default_value = (1, 1, 1, 1)
_b.inputs["Emission Strength"].default_value = 1.5

ACCESSORIES = []   # (objeto, hueso)


def finish(o, key, bone, smooth=True):
    o.data.materials.clear()
    o.data.materials.append(MAT[key] if isinstance(key, str) else key)
    activate(o)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if smooth:
        bpy.ops.object.shade_smooth()
    ACCESSORIES.append((o, bone))
    return o


def uvsphere(loc, scale, key, bone, rot=None, seg=24, rings=14, local=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1, location=(0, 0, 0))
    o = bpy.context.active_object
    if local:
        local(o)
    o.scale = scale
    if rot is not None:
        o.rotation_mode = "QUATERNION"
        o.rotation_quaternion = rot
    o.location = loc
    return finish(o, key, bone)


def curve_mesh(name, pts, bevel, key, bone, radii=None, res=3):
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = bevel
    cu.bevel_resolution = res
    cu.use_fill_caps = True
    sp = cu.splines.new("POLY")
    sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts):
        sp.points[i].co = (*p, 1)
        if radii:
            sp.points[i].radius = radii[i]
    co = bpy.data.objects.new(name, cu)
    bpy.context.collection.objects.link(co)
    activate(co)
    bpy.ops.object.convert(target="MESH")
    return finish(bpy.context.active_object, key, bone)


def capsule_mesh(a, b, ra, rb, seg=28, rings=16):
    """Capsula suave de a hacia b con radio que cambia de ra a rb."""
    a, b = Vector(a), Vector(b)
    L = (b - a).length
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1)
    o = bpy.context.active_object
    for v in o.data.vertices:
        x, y, z = v.co
        top = z > 0
        r = rb if top else ra
        v.co = Vector((x * r, y * r, z * r + (L if top else 0.0)))
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = (b - a).normalized().to_track_quat("Z", "Y")
    o.location = a
    return o


def capsule(a, b, ra, rb, key, bone, seg=28, rings=16):
    return finish(capsule_mesh(a, b, ra, rb, seg, rings), key, bone)


# --- superficie de elipsoides alineados a los ejes (para pegar piezas encima) ---
class Ell:
    def __init__(self, c, r):
        self.c, self.r = Vector(c), Vector(r)

    def normal(self, p):
        return Vector(((p - self.c)[i] / self.r[i] ** 2 for i in range(3))).normalized()

    def surf(self, d):
        """Punto de la superficie en la direccion d (desde el centro) y su normal."""
        d = Vector(d).normalized()
        k = 1.0 / math.sqrt(sum((d[i] / self.r[i]) ** 2 for i in range(3)))
        p = self.c + d * k
        return p, self.normal(p)

    def front(self, x, z):
        """Punto de la cara frontal (-Y) a la altura (x, z) absolutos."""
        q = 1 - ((x - self.c.x) / self.r.x) ** 2 - ((z - self.c.z) / self.r.z) ** 2
        y = self.c.y - self.r.y * math.sqrt(max(q, 0.0))
        p = Vector((x, y, z))
        return p, self.normal(p)


def sph(az, el):
    """Direccion por azimut (0 = al frente -Y, + hacia la izquierda +X) y elevacion, en grados."""
    a, e = math.radians(az), math.radians(el)
    return Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))


def decal(p, n, size, key, bone, flat=0.30, seg=14, rings=7):
    """Pieza plana (mancha, puntito) apoyada en la superficie: medio hundida."""
    return uvsphere(p - n * size * flat * 0.35, (size, size * flat, size), key, bone,
                    n.to_track_quat("Y", "Z"), seg, rings)


# =============== 1. cuerpo ===============
HEAD = Ell((0, 0, 0.805), (0.285, 0.262, 0.262))
CHEST = Ell((0, 0, 0.445), (0.165, 0.145, 0.170))
PELVIS = Ell((0, 0.005, 0.310), (0.158, 0.140, 0.110))
BELLY = Ell((0, -0.072, 0.385), (0.118, 0.082, 0.135))
MUZZLE = Ell((0, -0.192, 0.708), (0.150, 0.100, 0.098))

uvsphere(HEAD.c, HEAD.r, "pelaje", "head", None, 48, 28)
uvsphere(CHEST.c, CHEST.r, "pelaje", "spine", None, 40, 22)
uvsphere(PELVIS.c, PELVIS.r, "pelaje", "hips", None, 40, 20)
uvsphere(BELLY.c, BELLY.r, "crema", "spine", None, 36, 20)

# brazos: capsula naranja y mano redonda grande color crema
ARM = {}
for s, sf in ((1, "L"), (-1, "R")):
    sh = Vector((0.142 * s, 0.0, 0.535))
    wr = Vector((0.272 * s, -0.030, 0.360))
    hand = Vector((0.292 * s, -0.040, 0.318))
    capsule(sh, wr, 0.050, 0.044, "pelaje", "arm." + sf)
    uvsphere(hand, (0.068, 0.062, 0.070), "crema", "arm." + sf, None, 32, 18)
    uvsphere(hand + Vector((-0.050 * s, -0.026, 0.020)), (0.026, 0.024, 0.026), "crema", "arm." + sf, None, 16, 10)  # pulgar
    ARM[s] = (sh, wr, hand)

# piernas: cortas, con pies grandes y redondos
LEG = {}
for s, sf in ((1, "L"), (-1, "R")):
    hip = Vector((0.085 * s, 0.0, 0.265))
    ank = Vector((0.092 * s, -0.008, 0.105))
    capsule(hip, ank, 0.062, 0.054, "pelaje", "leg." + sf)
    foot = Vector((0.096 * s, -0.040, 0.058))
    uvsphere(foot, (0.078, 0.118, 0.058), "crema", "leg." + sf, None, 32, 18)
    LEG[s] = (hip, ank, foot)

# cola: tres capsulas (una por hueso) y punta oscura
TAIL = [Vector(p) for p in ((0, 0.10, 0.275), (0, 0.25, 0.262), (0, 0.38, 0.310), (0, 0.44, 0.450))]
TAIL_R = [0.046, 0.042, 0.039, 0.037]
for i in range(3):
    capsule(TAIL[i], TAIL[i + 1], TAIL_R[i], TAIL_R[i + 1], "pelaje", f"tail{i + 1}", 20, 12)
tip_dir = (TAIL[3] - TAIL[2]).normalized()
capsule(TAIL[3] - tip_dir * 0.012, TAIL[3] + tip_dir * 0.050, 0.040, 0.036, "mancha", "tail3", 20, 12)

# =============== 2. cabeza: hocico, orejas, ojos, cejas, nariz, boca ===============
# hocico crema con la boca sonriente tallada (booleana sobre una esfera limpia)
bpy.ops.mesh.primitive_uv_sphere_add(segments=64, ring_count=32, radius=1)
mz = bpy.context.active_object
mz.scale = MUZZLE.r
mz.location = MUZZLE.c
activate(mz)
bpy.ops.object.transform_apply(location=True, scale=True)
bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=24, radius=1)
cut = bpy.context.active_object
for v in cut.data.vertices:
    x, y, z = v.co
    if z > 0:
        z *= 0.22                 # labio de arriba casi recto
    z += 0.38 * x * x             # comisuras hacia arriba: sonrisa en D
    v.co = Vector((x * 0.070, y * 0.080, z * 0.052))
MOUTH_C = Vector((0, MUZZLE.front(0, 0.668)[0].y - 0.020, 0.672))
cut.location = MOUTH_C
bo = mz.modifiers.new("boca", "BOOLEAN"); bo.operation = "DIFFERENCE"; bo.object = cut; bo.solver = "EXACT"
modifier_apply(mz, bo)
bpy.data.objects.remove(cut)
finish(mz, "crema", "head")
YM = MOUTH_C.y
uvsphere((0, YM + 0.078, 0.668), (0.066, 0.034, 0.050), "boca", "head", None, 24, 14)          # interior (dentro)
uvsphere((0, YM + 0.056, 0.650), (0.040, 0.026, 0.016), "lengua", "head", None, 24, 12)
for s in (1, -1):                                                                              # colmillitos
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=0.0095, radius2=0.002, depth=0.020)
    o = bpy.context.active_object
    o.rotation_euler = (math.pi, 0, 0)
    o.location = (0.032 * s, YM + 0.036, 0.680)
    finish(o, "dientes", "head")

# puntitos de bigotes
for s in (1, -1):
    for dx, dz in ((0.050, 0.718), (0.074, 0.708), (0.064, 0.694)):
        p, n = MUZZLE.front(dx * s, dz)
        decal(p, n, 0.0068, "linea", "head", 0.6, 10, 5)

# nariz de boton (triangulo redondeado) y su brillo
NOSE = MUZZLE.front(0, 0.742)[0] + Vector((0, 0.008, 0))


def nose_shape(o):
    for v in o.data.vertices:
        x, y, z = v.co
        w = 0.60 + 0.40 * (z + 1) / 2
        v.co = (x * w, y, z)


uvsphere(NOSE, (0.052, 0.034, 0.034), "nariz", "head", None, 24, 14, nose_shape)
uvsphere(NOSE + Vector((0.016, -0.030, 0.014)), (0.011, 0.005, 0.007), "brillo", "head", None, 12, 6)
# linea de la nariz a la boca
p1 = MUZZLE.front(0, 0.712)[0]
p2 = MUZZLE.front(0, 0.690)[0]
curve_mesh("filtrum", [p1 + Vector((0, -0.002, 0)), p2 + Vector((0, -0.002, 0))], 0.0045, "linea", "head")

# orejas redondas con interior crema
for s, sf in ((1, "L"), (-1, "R")):
    c = Vector((0.185 * s, 0.035, 1.005))
    q = qrot((0, 1, 0), 24 * s) @ qrot((1, 0, 0), -8)
    uvsphere(c, (0.088, 0.042, 0.088), "pelaje", "head", q, 32, 16)
    uvsphere(c + q @ Vector((0, -0.024, -0.004)), (0.060, 0.022, 0.060), "oreja", "head", q, 28, 14)

# ojos grandes ovalados (estilo caricatura)
for s, sf in ((1, "L"), (-1, "R")):
    surf, n = HEAD.front(0.098 * s, 0.842)
    n = (n + Vector((0, -0.35, 0))).normalized()          # mirar un poco mas al frente
    q = n.to_track_quat("-Y", "Z")
    c = surf - n * 0.020

    def at(local, _c=c, _q=q):
        return _c + _q @ Vector(local)

    uvsphere(c, (0.060, 0.034, 0.084), "esclera", "head", q, 32, 18)
    uvsphere(at((0.006 * s, -0.012, -0.010)), (0.046, 0.026, 0.062), "iris_borde", "head", q, 28, 14)
    uvsphere(at((0.006 * s, -0.015, -0.010)), (0.041, 0.026, 0.056), "iris", "head", q, 28, 14)
    uvsphere(at((0.006 * s, -0.020, -0.008)), (0.024, 0.024, 0.034), "pupila", "head", q, 20, 12)
    uvsphere(at((0.020 * s, -0.036, 0.020)), (0.014, 0.006, 0.018), "brillo", "head", q, 12, 6)
    uvsphere(at((-0.006 * s, -0.036, -0.032)), (0.007, 0.004, 0.007), "brillo", "head", q, 10, 5)

    # linea superior del ojo
    pts = []
    for k in range(13):
        a = math.radians(lerp(170, 10, k / 12))
        pts.append(at((0.062 * math.cos(a), -0.010, 0.086 * math.sin(a))))
    rad = [0.45 + 0.75 * math.sin(math.pi * i / 12) for i in range(13)]
    curve_mesh("contorno" + sf, pts, 0.0045, "linea", "head", rad)

    # parpado movil: casquete que en reposo queda dentro de la cabeza y gira 180 grados para cubrir el ojo
    RX, RY, RZ = 0.068, 0.048, 0.092

    def lid_shape(o):
        bm_ = bmesh.new()
        bm_.from_mesh(o.data)
        bmesh.ops.delete(bm_, geom=[v for v in bm_.verts if v.co.y < -0.005], context="VERTS")
        bm_.to_mesh(o.data)
        bm_.free()

    lid = uvsphere(c, (RX, RY, RZ), "parpado", "lid." + sf, q, 32, 16, local=lid_shape)
    lid["pivote"] = list(c)
    lid["eje"] = list(q @ Vector((1, 0, 0)))
    lp = []
    for k in range(13):                                    # pestanas del ojo cerrado (ya giradas)
        x = lerp(-0.060, 0.060, k / 12)
        z = -0.012 - 0.016 * (1 - (x / 0.064) ** 2)
        y = -RY * math.sqrt(max(0.0, 1 - (x / RX) ** 2 - (z / RZ) ** 2)) - 0.0015
        lp.append(at((x, -y, -z)))
    rad = [0.35 + 0.65 * math.sin(math.pi * i / 12) for i in range(13)]
    curve_mesh("pestanas" + sf, lp, 0.0045, "linea", "lid." + sf, rad)

    # ceja corta y redondeada
    bp = []
    for k in range(7):
        t = k / 6
        x = (0.070 + 0.070 * t) * s
        z = 0.958 + 0.014 * math.sin(math.pi * t)
        p, nn = HEAD.front(x, z)
        bp.append(p + nn * 0.004)
    rad = [0.5 + 0.5 * math.sin(math.pi * i / 6) for i in range(7)]
    curve_mesh("ceja" + sf, bp, 0.0085, "linea", "head", rad)


# glifo de la frente: voluta maya doble
def glyph(points2d, name):
    pts = []
    for x, z in points2d:
        p, nn = HEAD.front(x, z)
        pts.append(p + nn * 0.003)
    curve_mesh(name, pts, 0.0055, "glifo", "head", None, 2)


glyph([(0, 0.990 + 0.060 * k / 8) for k in range(9)], "glifo_eje")
for zc in (1.030, 0.998):
    for s in (1, -1):
        pts = [(0, zc + 0.016)]
        for k in range(18):
            t = k / 17
            ang = math.pi * 0.5 - t * math.pi * 1.7
            rad = 0.016 * (1 - 0.72 * t)
            pts.append((0.020 * s + s * rad * math.cos(ang) - s * 0.003, zc + rad * math.sin(ang) - 0.003))
        glyph(pts, f"voluta{zc}{s}")


# =============== 3. manchas de jaguar (rosetas limpias) ===============
def rosette(ell, d, size, bone):
    p, n = ell.surf(d)
    q = n.to_track_quat("Y", "Z")
    k = random.randint(4, 5)
    off = random.uniform(0, math.tau)
    for i in range(k):                       # anillo de manchitas
        a = off + math.tau * i / k + random.uniform(-0.25, 0.25)
        lp = q @ Vector((math.cos(a) * size, 0, math.sin(a) * size))
        pp, nn = ell.surf((p + lp) - ell.c)
        decal(pp, nn, size * random.uniform(0.42, 0.55), "mancha", bone, 0.35, 10, 5)


def dot(ell, d, size, bone):
    p, n = ell.surf(d)
    decal(p, n, size, "mancha", bone, 0.35, 12, 6)


# cabeza: puntos pequenos arriba y atras (lejos de cara, orejas y glifo)
for az, el, sz in ((38, 48, 0.017), (-38, 48, 0.017), (55, 30, 0.014), (-55, 30, 0.014),
                   (130, 35, 0.020), (-130, 35, 0.020), (160, 10, 0.022), (-160, 10, 0.022),
                   (180, 40, 0.018), (115, 0, 0.018), (-115, 0, 0.018), (150, -20, 0.016),
                   (-150, -20, 0.016), (75, 62, 0.014), (-75, 62, 0.014), (95, 20, 0.016), (-95, 20, 0.016),
                   (72, 5, 0.013), (-72, 5, 0.013), (82, -12, 0.015), (-82, -12, 0.015), (62, -22, 0.011), (-62, -22, 0.011)):
    dot(HEAD, sph(az, el), sz, "head")
for az, el, sz in ((150, 20, 0.024), (-150, 20, 0.024), (180, -15, 0.026), (115, -25, 0.022), (-115, -25, 0.022)):
    rosette(CHEST, sph(az, el), sz, "spine")
for az, el, sz in ((160, 15, 0.024), (-160, 15, 0.024), (100, 0, 0.020), (-100, 0, 0.020)):
    rosette(PELVIS, sph(az, el), sz, "hips")


def capsule_spots(a, b, r, bone, ts, angs, size):
    a, b = Vector(a), Vector(b)
    ax = (b - a).normalized()
    e1 = ax.cross(Vector((0, 1, 0)))
    if e1.length < 1e-3:
        e1 = ax.cross(Vector((1, 0, 0)))
    e1.normalize()
    e2 = ax.cross(e1).normalized()
    for t, ang in zip(ts, angs):
        d = e1 * math.cos(math.radians(ang)) + e2 * math.sin(math.radians(ang))
        p = a.lerp(b, t) + d * r
        decal(p, d, size, "mancha", bone, 0.35, 10, 5)


for s, sf in ((1, "L"), (-1, "R")):
    sh, wr, hand = ARM[s]
    capsule_spots(sh, wr, 0.047, "arm." + sf, (0.45, 0.62, 0.55), (0, 60 * s, -50 * s), 0.013)
    hip, ank, foot = LEG[s]
    capsule_spots(hip, ank, 0.058, "leg." + sf, (0.35, 0.55, 0.45, 0.70), (0, 70 * s, 140 * s, -60 * s), 0.014)
for i in range(3):
    capsule_spots(TAIL[i], TAIL[i + 1], TAIL_R[i] * 0.98, f"tail{i + 1}", (0.3, 0.75), (90, -90), 0.012)

# =============== 4. capa (poncho corto tipo quechquemitl): la misma ropa de siempre ===============
Z_NECK = 0.578
_k = math.sqrt(1 - ((Z_NECK - CHEST.c.z) / CHEST.r.z) ** 2)
NRX = CHEST.r.x * _k + 0.016
NRY = CHEST.r.y * _k + 0.016
NU, NT = 12, 56

# apoyo: pecho + brazos (sin cabeza) para que la capa se acomode encima
proxy_parts = []
bpy.ops.mesh.primitive_uv_sphere_add(segments=40, ring_count=22, radius=1)
o = bpy.context.active_object
o.scale = CHEST.r
o.location = CHEST.c
proxy_parts.append(o)
for s in (1, -1):
    sh, wr, hand = ARM[s]
    proxy_parts.append(capsule_mesh(sh, wr, 0.050, 0.044, 24, 14))
activate(proxy_parts[0])
for p in proxy_parts:
    p.select_set(True)
bpy.ops.object.join()
proxy = bpy.context.active_object
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)


def cape_point(u, th):
    zb = 0.405 + 0.030 * max(0.0, math.sin(th)) + 0.008 * abs(math.cos(th))
    rxb, ryb = 0.300, 0.215
    e = math.sin(min(1.0, u * 1.35) * math.pi / 2)
    rx = NRX + (rxb - NRX) * e
    ry = NRY + (ryb - NRY) * e
    z = Z_NECK - (Z_NECK - zb) * u
    wave = 0.012 * u ** 2.5 * math.sin(6 * th + 0.6)
    return Vector(((rx + wave) * math.cos(th), (ry + wave) * math.sin(th), z))


bm = bmesh.new()
grid = [[bm.verts.new(cape_point(i / (NU - 1), 2 * math.pi * j / NT)) for j in range(NT)] for i in range(NU)]
uvl = bm.loops.layers.uv.new("UVMap")
for i in range(NU - 1):
    for j in range(NT):
        j2 = (j + 1) % NT
        f = bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j2], grid[i][j2]))
        for loop, (ii, jj) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))):
            loop[uvl].uv = (jj / NT, 1 - ii / (NU - 1))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
mesh = bpy.data.meshes.new("capa")
bm.to_mesh(mesh)
bm.free()
cape = bpy.data.objects.new("Temayin_capa", mesh)
bpy.context.collection.objects.link(cape)
if sum((p.center - Vector((0, 0, p.center.z))).dot(p.normal) for p in mesh.polygons) < 0:
    activate(cape)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.flip_normals()
    bpy.ops.object.mode_set(mode="OBJECT")
sub = cape.modifiers.new("sub", "SUBSURF"); sub.levels = 1
modifier_apply(cape, sub)
for k in range(2):
    sw = cape.modifiers.new("envolver", "SHRINKWRAP")
    sw.target = proxy
    sw.wrap_method = "NEAREST_SURFACEPOINT"
    sw.wrap_mode = "OUTSIDE"
    sw.offset = 0.016
    modifier_apply(cape, sw)
    if k == 0:
        sm = cape.modifiers.new("suave", "SMOOTH"); sm.factor = 0.4; sm.iterations = 4
        modifier_apply(cape, sm)
so = cape.modifiers.new("grosor", "SOLIDIFY"); so.thickness = 0.007; so.offset = 1; so.use_rim = True
modifier_apply(cape, so)
bv = cape.modifiers.new("canto", "BEVEL"); bv.width = 0.002; bv.segments = 2; bv.limit_method = "ANGLE"
modifier_apply(cape, bv)
activate(cape)
bpy.ops.object.shade_smooth()
bpy.data.objects.remove(proxy)

CAPE_BANDS = [
    (0.00, (0.80, 0.74, 0.53)),    # crema
    (0.22, (0.075, 0.095, 0.052)), # verde olivo oscuro
    (0.38, (0.13, 0.50, 0.38)),    # verde menta
    (0.54, (0.075, 0.095, 0.052)), # verde olivo oscuro hasta el cuello
]
W, Hh = 64, 512
img = bpy.data.images.new("temayin_capa", W, Hh, alpha=False)
px = []
for y in range(Hh):
    v = (y + 0.5) / Hh
    col = CAPE_BANDS[0][1]
    for v0, c in CAPE_BANDS:
        if v >= v0:
            col = c
    knit = 0.93 + 0.07 * (1 if (y // 3) % 2 else 0)
    for x in range(W):
        px.extend((col[0] * knit, col[1] * knit, col[2] * knit, 1.0))
img.pixels = px
img.filepath_raw = os.path.join(TEX, "temayin_capa.png")
img.file_format = "PNG"
img.save()
cm = bpy.data.materials.new("Capa")
cm.use_nodes = True
b = cm.node_tree.nodes["Principled BSDF"]
tex = cm.node_tree.nodes.new("ShaderNodeTexImage")
tex.image = img
tex.interpolation = "Linear"
cm.node_tree.links.new(tex.outputs["Color"], b.inputs["Base Color"])
b.inputs["Roughness"].default_value = 0.85
b.inputs["Sheen Weight"].default_value = 0.6
b.inputs["Sheen Roughness"].default_value = 0.35
b.inputs["Specular IOR Level"].default_value = 0.25
cape.data.materials.clear()
cape.data.materials.append(cm)
cape["hueso"] = "CAPA"
print("CAPA caras:", len(cape.data.polygons))

# =============== 5. collar, dije en rombo y brazaletes ===============
bpy.ops.mesh.primitive_torus_add(major_radius=1.0, minor_radius=0.019 / NRX, major_segments=40, minor_segments=10)
o = bpy.context.active_object
o.scale = (NRX, NRY, NRX)
o.location = (0, 0.0, Z_NECK + 0.004)
finish(o, "oro", "spine")

cbvh = BVHTree.FromObject(cape, bpy.context.evaluated_depsgraph_get())
loc, nor, _, _ = cbvh.ray_cast(Vector((0, -0.6, 0.512)), Vector((0, 1, 0)))
rot = nor.to_track_quat("-Y", "Z")
outline = [(0.0, 0.042), (0.048, 0.0), (0.0, -0.052), (-0.048, 0.0)]
bm = bmesh.new()
f = bm.faces.new([bm.verts.new((x, 0, z)) for x, z in outline])
ext = bmesh.ops.extrude_face_region(bm, geom=[f])
for v in [e for e in ext["geom"] if isinstance(e, bmesh.types.BMVert)]:
    v.co.y -= 0.010
mesh = bpy.data.meshes.new("dije")
bm.to_mesh(mesh)
bm.free()
em = bpy.data.objects.new("dije", mesh)
bpy.context.collection.objects.link(em)
bv = em.modifiers.new("bisel", "BEVEL"); bv.width = 0.004; bv.segments = 3; bv.limit_method = "NONE"
modifier_apply(em, bv)
em.rotation_mode = "QUATERNION"
em.rotation_quaternion = rot
em.location = loc + nor * 0.002
EM_LOC = em.location.copy()
finish(em, "oro", "spine")
GLY = [((0.036, 0.003, 0.042), (0.0, -0.011, -0.002), "oro_osc"),
       ((0.009, 0.003, 0.027), (-0.007, -0.013, 0.0), "oro"),
       ((0.009, 0.003, 0.009), (0.009, -0.013, 0.009), "oro"),
       ((0.009, 0.003, 0.009), (0.009, -0.013, -0.007), "oro"),
       ((0.024, 0.003, 0.005), (0.0, -0.013, -0.018), "oro")]
for size, lp, key in GLY:
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.active_object
    o.scale = size
    activate(o)
    bpy.ops.object.transform_apply(scale=True)
    b2 = o.modifiers.new("b", "BEVEL"); b2.width = 0.0012; b2.segments = 2
    modifier_apply(o, b2)
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = rot
    o.location = EM_LOC + rot @ Vector(lp)
    finish(o, key, "spine")


def cuff(center, axis, R, bone, height=0.034):
    """Brazalete dorado alrededor de una extremidad, con bordes y volutas grabadas."""
    axis = axis.normalized()
    q = axis.to_track_quat("Z", "Y")
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=R, depth=height, end_fill_type="NOTHING")
    o = bpy.context.active_object
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = q
    o.location = center
    activate(o)
    bpy.ops.object.transform_apply(location=True, rotation=True)
    sol = o.modifiers.new("g", "SOLIDIFY"); sol.thickness = 0.004; sol.offset = 1
    modifier_apply(o, sol)
    b2 = o.modifiers.new("b", "BEVEL"); b2.width = 0.0012; b2.segments = 2
    modifier_apply(o, b2)
    finish(o, "oro", bone)
    for h in (-height / 2, height / 2):
        bpy.ops.mesh.primitive_torus_add(major_radius=R + 0.004, minor_radius=0.0032,
                                         major_segments=40, minor_segments=8)
        t = bpy.context.active_object
        t.rotation_mode = "QUATERNION"
        t.rotation_quaternion = q
        t.location = center + axis * h
        finish(t, "oro", bone)
    e1 = q @ Vector((1, 0, 0))
    e2 = q @ Vector((0, 1, 0))
    for k in range(6):
        phi0 = 2 * math.pi * k / 6
        pts = []
        for i in range(18):
            tt = i / 17
            ang = tt * math.pi * 1.6
            rr_ = 0.0075 * (1 - 0.55 * tt)
            sgn = 1 if k % 2 else -1
            dphi = (0.012 * (tt - 0.5) * 2 + sgn * rr_ * math.cos(ang)) / R
            dh = sgn * rr_ * math.sin(ang)
            phi = phi0 + dphi
            pts.append(center + (e1 * math.cos(phi) + e2 * math.sin(phi)) * (R + 0.0045) + axis * dh)
        curve_mesh(f"voluta_{bone}_{k}", pts, 0.0016, "oro_osc", bone, None, 1)


for s, sf in ((1, "L"), (-1, "R")):
    sh, wr, hand = ARM[s]
    ax = wr - sh
    cuff(wr - ax.normalized() * 0.012, ax, 0.051, "arm." + sf)                    # muneca
    hip, ank, foot = LEG[s]
    cuff(ank + (hip - ank).normalized() * 0.022, hip - ank, 0.062, "leg." + sf)   # tobillo

# =============== guardar ===============
for o, b in ACCESSORIES:
    o["hueso"] = b
meshes = [o for o in bpy.data.objects if o.type == "MESH"]
tris = sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons)
print("TRIANGULOS TOTALES:", tris, "PIEZAS:", len(meshes))
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "01_modelo.blend"))
