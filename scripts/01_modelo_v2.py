"""Temayin 3D v2 - modelo pulido (estilo cartoon low-poly).

Cuerpo continuo: metaballs por familias (cabeza+torso, brazos, piernas, cola) -> union voxel
-> boca tallada con booleana -> QuadriFlow (quads limpios) -> suavizado.
Manchas (rosetas) y capa: texturas generadas/horneadas a textura (sirve en glTF).
Rasgos faciales: piezas separadas colocadas sobre la superficie por raycast.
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
random.seed(11)
K = 0.575          # superficie de un metaball = K * radio
CHAIN = 1.30       # una cadena de esferas engorda 30 %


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


def socket(node, ident, out=False):
    for s in (node.outputs if out else node.inputs):
        if s.identifier == ident:
            return s
    for s in (node.outputs if out else node.inputs):
        if s.name == ident:
            return s
    raise KeyError(ident)


# =============== materiales ===============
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


MAT = {
    "esclera": principled("Ojo_blanco", (0.97, 0.96, 0.94), rough=0.12, coat=0.6),
    "iris_borde": principled("Iris_borde", (0.07, 0.030, 0.012), rough=0.15, coat=0.6),
    "iris": principled("Iris", (0.36, 0.14, 0.035), rough=0.12, coat=0.8),
    "pupila": principled("Pupila", (0.01, 0.008, 0.006), rough=0.08, coat=0.8),
    "brillo": principled("Brillo_ojo", (1, 1, 1), rough=0.05),
    "linea": principled("Lineas_oscuras", (0.16, 0.08, 0.035), rough=0.55),
    "nariz": principled("Nariz", (0.30, 0.10, 0.075), rough=0.28, coat=0.4),
    "boca": principled("Boca_interior", (0.36, 0.05, 0.07), rough=0.45),
    "lengua": principled("Lengua", (0.93, 0.45, 0.50), rough=0.35, coat=0.3),
    "dientes": principled("Dientes", (0.98, 0.97, 0.93), rough=0.2, coat=0.5),
    "oreja": principled("Oreja_interior", (0.95, 0.78, 0.56), rough=0.6, sheen=0.3),
    "glifo": principled("Glifo_frente", (0.075, 0.025, 0.008), rough=0.55),
    "oro": principled("Oro", (1.0, 0.72, 0.22), rough=0.22, metal=1.0),
    "oro_osc": principled("Oro_grabado", (0.80, 0.50, 0.10), rough=0.35, metal=1.0),
    "parpado": principled("Parpado", (0.82, 0.33, 0.035), rough=0.6, sheen=0.3, spec=0.3),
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


# =============== 1. cuerpo con metaballs ===============
def family(name):
    mb = bpy.data.metaballs.new(name)
    mb.resolution = 0.006
    mb.threshold = 0.6
    o = bpy.data.objects.new(name, mb)
    bpy.context.collection.objects.link(o)
    return mb


def ell(mb, c, r, rot=None):
    e = mb.elements.new(type="ELLIPSOID")
    mx = max(r)
    e.co = c
    e.radius = mx / K
    e.size_x, e.size_y, e.size_z = r[0] / mx, r[1] / mx, r[2] / mx
    e.stiffness = 2.0
    if rot:
        e.rotation = rot
    return e


def ball(mb, c, r):
    e = mb.elements.new()
    e.co = c
    e.radius = r / K
    e.stiffness = 2.0


def chain(mb, pts, radii):
    pts = [Vector(p) for p in pts]
    for j, ((a, b), (ra, rb)) in enumerate(zip(zip(pts, pts[1:]), zip(radii, radii[1:]))):
        L = (b - a).length
        n = max(2, int(L / (0.3 * min(ra, rb))))
        last = j == len(pts) - 2
        for i in range(n + (1 if last else 0)):
            t = i / n
            ball(mb, a.lerp(b, t), lerp(ra, rb, t) / CHAIN)


HC = Vector((0, 0, 0.80))
EYE = {s: Vector((0.112 * s, -0.20, 0.835)) for s in (1, -1)}

# --- cabeza y torso (una familia: transiciones suaves) ---
mb = family("MB_cuerpo")
ell(mb, HC, (0.306, 0.276, 0.262))                                                   # craneo
for s in (1, -1):
    ell(mb, (0.172 * s, -0.10, 0.708), (0.128, 0.122, 0.100), qrot((0, 1, 0), -18 * s))   # mejillas
    ell(mb, (0.262 * s, -0.035, 0.690), (0.060, 0.062, 0.046), qrot((0, 1, 0), -30 * s))  # pelaje esponjado
    ell(mb, (0.058 * s, -0.234, 0.738), (0.080, 0.078, 0.066))                       # almohadillas
    ell(mb, (0.205 * s, 0.025, 1.010), (0.096, 0.044, 0.096), qrot((0, 1, 0), 20 * s))    # orejas
ell(mb, (0, -0.19, 0.726), (0.125, 0.112, 0.090))                                    # hocico
ell(mb, (0, -0.175, 0.662), (0.070, 0.070, 0.045))                                   # barbilla
ell(mb, (0, -0.205, 0.895), (0.09, 0.07, 0.05))                                      # entrecejo
ell(mb, (0, 0.0, 0.585), (0.085, 0.080, 0.06))                                       # cuello
ell(mb, (0, 0.0, 0.475), (0.150, 0.125, 0.115))                                      # pecho
ell(mb, (0, -0.016, 0.375), (0.168, 0.150, 0.114))                                   # pancita
ell(mb, (0, 0.006, 0.285), (0.150, 0.130, 0.085))                                    # cadera

# --- brazos (pose A, familia aparte para que no se peguen al torso) ---
ARM = {}
for s, sf in ((1, "L"), (-1, "R")):
    m = family("MB_brazo" + sf)
    sh, el, wr = (0.135 * s, 0.0, 0.515), (0.225 * s, -0.012, 0.425), (0.285 * s, -0.03, 0.335)
    chain(m, [sh, el, wr], [0.058, 0.050, 0.046])
    hand = Vector((0.300 * s, -0.04, 0.290))
    ell(m, hand, (0.056, 0.052, 0.058))
    for dx in (-0.022, 0.0, 0.022):                                 # dedos redondeados
        ball(m, (hand.x + dx * 0.9 + 0.006 * s, hand.y - 0.040, hand.z - 0.030 + abs(dx) * 0.25), 0.021)
    ball(m, (hand.x - 0.045 * s, hand.y - 0.030, hand.z + 0.012), 0.020)   # pulgar
    ARM[s] = (Vector(sh), Vector(wr), hand)

# --- piernas ---
LEG = {}
for s, sf in ((1, "L"), (-1, "R")):
    m = family("MB_pierna" + sf)
    hip, knee, ank = (0.082 * s, 0.0, 0.255), (0.088 * s, -0.008, 0.165), (0.090 * s, -0.008, 0.085)
    chain(m, [hip, knee, ank], [0.072, 0.064, 0.058])
    foot = Vector((0.092 * s, -0.050, 0.046))
    ell(m, foot, (0.072, 0.108, 0.046))
    for dx in (-0.028, 0.0, 0.028):                                 # deditos
        ball(m, (foot.x + dx, foot.y - 0.088, 0.034), 0.025)
    LEG[s] = (Vector(hip), foot)

# --- cola ---
m = family("MB_cola")
TAIL = [(0, 0.10, 0.275), (0, 0.25, 0.262), (0, 0.38, 0.300), (0, 0.455, 0.395), (0, 0.475, 0.505), (0, 0.445, 0.590)]
chain(m, TAIL, [0.050, 0.045, 0.041, 0.038, 0.037, 0.038])
TIP = Vector(TAIL[-1])

# --- convertir cada familia y unir ---
parts = []
for o in [o for o in bpy.data.objects if o.type == "META"]:
    activate(o)
    bpy.ops.object.convert(target="MESH")
    parts.append(bpy.context.active_object)
activate(parts[0])
for p in parts:
    p.select_set(True)
bpy.ops.object.join()
body = bpy.context.active_object
body.name = "Temayin_cuerpo"

r = body.modifiers.new("unir", "REMESH"); r.mode = "VOXEL"; r.voxel_size = 0.0045
modifier_apply(body, r)

# --- boca sonriente: cortador en forma de D ---
bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20, radius=1)
cut = bpy.context.active_object
for v in cut.data.vertices:
    x, y, z = v.co
    if z > 0:
        z *= 0.28
    z += 0.42 * x * x            # comisuras hacia arriba (sonrisa)
    v.co = Vector((x * 0.084, y * 0.085, z * 0.056))
cut.location = (0, -0.318, 0.688)
bo = body.modifiers.new("boca", "BOOLEAN"); bo.operation = "DIFFERENCE"; bo.object = cut; bo.solver = "EXACT"
modifier_apply(body, bo)
bpy.data.objects.remove(cut)

r = body.modifiers.new("fino", "REMESH"); r.mode = "VOXEL"; r.voxel_size = 0.004
modifier_apply(body, r)
sm = body.modifiers.new("suave", "CORRECTIVE_SMOOTH"); sm.iterations = 6; sm.factor = 0.5; sm.use_only_smooth = True
modifier_apply(body, sm)

activate(body)
bpy.ops.object.quadriflow_remesh(target_faces=7200, use_preserve_sharp=False, use_mesh_symmetry=True, smooth_normals=True)
sm = body.modifiers.new("suave2", "SMOOTH"); sm.factor = 0.35; sm.iterations = 2
modifier_apply(body, sm)
bpy.ops.object.shade_smooth()
print("CUERPO caras:", len(body.data.polygons), "tris:", sum(len(p.vertices) - 2 for p in body.data.polygons))

BVH = BVHTree.FromObject(body, bpy.context.evaluated_depsgraph_get())


def hit(origin, direction=(0, 1, 0)):
    loc, nor, idx, d = BVH.ray_cast(Vector(origin), Vector(direction).normalized())
    if loc is None:
        raise RuntimeError(f"sin superficie desde {origin}")
    return loc, nor


def front(x, z):
    return hit((x, -0.6, z), (0, 1, 0))


# =============== 2. mascaras de color (vertex color) ===============
def eld(p, c, r):
    return math.sqrt(sum(((p[i] - c[i]) / r[i]) ** 2 for i in range(3)))


def fall(d, a=0.85, b=1.15):
    return 1 - min(1, max(0, (d - a) / (b - a)))


me = body.data
ca = me.color_attributes.new("mascara", "FLOAT_COLOR", "POINT")
for i, v in enumerate(me.vertices):
    p = v.co
    cream = max(
        fall(eld(p, (0, -0.21, 0.716), (0.168, 0.125, 0.112))),                                   # hocico
        fall(eld(p, (0, -0.17, 0.660), (0.115, 0.12, 0.07))),                                     # barbilla
        fall(eld(p, (0, -0.10, 0.50), (0.095, 0.10, 0.11))),                                      # pecho
        max(fall(eld(p, (0.118 * s, -0.20, 0.835), (0.085, 0.085, 0.098)), 0.8, 1.1) for s in (1, -1)),  # ojos
        max(fall(eld(p, (0.18 * s, -0.12, 0.685), (0.115, 0.13, 0.075))) for s in (1, -1)),       # mejilla baja
        max(fall(eld(p, ARM[s][2], (0.075, 0.075, 0.075))) for s in (1, -1)),                     # manos
        max(fall(eld(p, LEG[s][1], (0.09, 0.13, 0.065))) for s in (1, -1)),                       # pies
        fall(eld(p, (0, -0.07, 0.37), (0.13, 0.12, 0.13))),                                       # pancita
    )
    spots = 1 - cream
    spots = min(spots, 1 - fall(eld(p, (0, -0.2, 1.0), (0.085, 0.2, 0.095))))                    # glifos
    spots = min(spots, 1 - fall(eld(p, (0, -0.24, 0.81), (0.05, 0.08, 0.06))))                   # puente nariz
    for s in (1, -1):
        spots = min(spots, 1 - fall(eld(p, (0.118 * s, -0.20, 0.86), (0.11, 0.12, 0.13))))       # ojo
        spots = min(spots, 1 - fall(eld(p, (0.20 * s, 0.0, 1.03), (0.11, 0.08, 0.10))))          # oreja
    tail_tip = fall((p - TIP).length / 0.085, 0.80, 1.0) if p.y > 0.30 else 0.0
    ca.data[i].color = (cream, max(0.0, spots), tail_tip, 1)


# =============== 3. UV + materiales horneados ===============
def smart_uv(o, margin=0.004):
    activate(o)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=margin)
    bpy.ops.object.mode_set(mode="OBJECT")


class G:
    """Pequeno ayudante para armar arboles de nodos."""

    def __init__(self, nt):
        self.nt = nt

    def node(self, t, **kw):
        n = self.nt.nodes.new(t)
        for k, v in kw.items():
            setattr(n, k, v)
        return n

    def link(self, a, b):
        self.nt.links.new(a, b)

    def _feed(self, sock, src):
        if isinstance(src, (tuple, list)):
            sock.default_value = (*src, 1) if len(src) == 3 else src
        elif isinstance(src, (int, float)):
            sock.default_value = src
        else:
            self.link(src, sock)

    def mix(self, fac, a, b):
        m = self.node("ShaderNodeMix", data_type="RGBA")
        self._feed(socket(m, "Factor_Float"), fac)
        self._feed(socket(m, "A_Color"), a)
        self._feed(socket(m, "B_Color"), b)
        return socket(m, "Result_Color", out=True)

    def math(self, op, a, b=None):
        n = self.node("ShaderNodeMath", operation=op)
        self._feed(n.inputs[0], a)
        if b is not None:
            self._feed(n.inputs[1], b)
        return n.outputs[0]

    def step(self, src, a, b):
        n = self.node("ShaderNodeMapRange", interpolation_type="SMOOTHSTEP")
        self.link(src, n.inputs["Value"])
        n.inputs["From Min"].default_value = a
        n.inputs["From Max"].default_value = b
        return n.outputs["Result"]


HONEY = (0.82, 0.33, 0.035)
HONEY_DARK = (0.62, 0.20, 0.014)
CREAM = (0.96, 0.82, 0.60)
SPOT = (0.075, 0.025, 0.008)


def fur_material():
    m = bpy.data.materials.new("Pelaje")
    m.use_nodes = True
    g = G(m.node_tree)
    bsdf = m.node_tree.nodes["Principled BSDF"]
    tc = g.node("ShaderNodeTexCoord")
    noise = g.node("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 9
    g.link(tc.outputs["Object"], noise.inputs["Vector"])
    sub = g.node("ShaderNodeVectorMath", operation="SUBTRACT")
    sub.inputs[1].default_value = (0.5, 0.5, 0.5)
    g.link(noise.outputs["Color"], sub.inputs[0])
    off = g.node("ShaderNodeVectorMath", operation="SCALE")
    socket(off, "Scale").default_value = 0.035
    g.link(sub.outputs[0], off.inputs[0])
    add = g.node("ShaderNodeVectorMath", operation="ADD")
    g.link(tc.outputs["Object"], add.inputs[0])
    g.link(off.outputs[0], add.inputs[1])
    vor = g.node("ShaderNodeTexVoronoi", voronoi_dimensions="3D", feature="F1")
    vor.inputs["Scale"].default_value = 16.0
    vor.inputs["Randomness"].default_value = 0.85
    g.link(add.outputs[0], vor.inputs["Vector"])
    d = vor.outputs["Distance"]
    ring = g.math("SUBTRACT", g.step(d, 0.13, 0.165), g.step(d, 0.30, 0.335))
    center = g.math("SUBTRACT", 1.0, g.step(d, 0.13, 0.165))
    solid = g.math("SUBTRACT", 1.0, g.step(d, 0.17, 0.20))
    brk_n = g.node("ShaderNodeTexNoise")
    brk_n.inputs["Scale"].default_value = 38
    g.link(tc.outputs["Object"], brk_n.inputs["Vector"])
    brk = g.step(brk_n.outputs["Fac"], 0.30, 0.37)                    # anillos rotos (rosetas)
    sep_c = g.node("ShaderNodeSeparateColor")
    g.link(vor.outputs["Color"], sep_c.inputs[0])
    keep = g.step(sep_c.outputs["Red"], 0.12, 0.16)                    # algunas celdas sin mancha
    is_dot = g.math("LESS_THAN", sep_c.outputs["Green"], 0.38)          # celdas con mancha solida
    va = g.node("ShaderNodeVertexColor")
    va.layer_name = "mascara"
    sep = g.node("ShaderNodeSeparateColor")
    g.link(va.outputs["Color"], sep.inputs[0])
    cream, allow, tip = sep.outputs["Red"], sep.outputs["Green"], sep.outputs["Blue"]
    sz = g.node("ShaderNodeSeparateXYZ")
    g.link(tc.outputs["Object"], sz.inputs[0])
    back = g.step(sz.outputs["Y"], -0.05, 0.25)                        # lomo un poco mas oscuro
    col = g.mix(g.math("MULTIPLY", back, 0.55), HONEY, HONEY_DARK)
    col = g.mix(cream, col, CREAM)
    a = g.math("MULTIPLY", allow, keep)
    rosette = g.math("SUBTRACT", 1.0, is_dot)
    col = g.mix(g.math("MULTIPLY", g.math("MULTIPLY", center, a), g.math("MULTIPLY", rosette, 0.6)), col, HONEY_DARK)
    col = g.mix(g.math("MULTIPLY", g.math("MULTIPLY", g.math("MULTIPLY", ring, brk), a), rosette), col, SPOT)
    col = g.mix(g.math("MULTIPLY", g.math("MULTIPLY", solid, a), is_dot), col, SPOT)
    col = g.mix(tip, col, SPOT)
    g.link(col, bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.62
    bsdf.inputs["Sheen Weight"].default_value = 0.35
    bsdf.inputs["Sheen Roughness"].default_value = 0.4
    bsdf.inputs["Specular IOR Level"].default_value = 0.35
    return m


def bake_to_image(o, mat, name, size):
    """Hornea el color difuso del material procedural a una textura y la conecta en su lugar."""
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 16
    sc.cycles.device = "CPU"
    nt = mat.node_tree
    img = bpy.data.images.new(name, size, size, alpha=False)
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = img
    nt.nodes.active = tex
    activate(o)
    bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}, margin=12, use_clear=True)
    img.filepath_raw = os.path.join(TEX, name + ".png")
    img.file_format = "PNG"
    img.save()
    bsdf = nt.nodes["Principled BSDF"]
    for l in list(bsdf.inputs["Base Color"].links):
        nt.links.remove(l)
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    for n in list(nt.nodes):
        if n not in (tex, bsdf) and n.type != "OUTPUT_MATERIAL":
            nt.nodes.remove(n)
    return img


smart_uv(body)
fur = fur_material()
body.data.materials.clear()
body.data.materials.append(fur)
bake_to_image(body, fur, "temayin_pelaje", 2048)
print("PELAJE horneado")

# =============== 4. rostro ===============
for s in (1, -1):
    sf = "L" if s > 0 else "R"
    surf, _ = front(EYE[s].x, EYE[s].z)
    yaw = qrot((0, 0, 1), 14 * s) @ qrot((1, 0, 0), 4)
    c = Vector((EYE[s].x, surf.y + 0.026, EYE[s].z))

    def at(local, _c=c, _q=yaw):
        return _c + _q @ Vector(local)

    uvsphere(c, (0.076, 0.052, 0.092), "esclera", "head", yaw, 24, 14)
    uvsphere(at((0, -0.031, -0.006)), (0.064, 0.026, 0.076), "iris_borde", "head", yaw, 24, 12)
    uvsphere(at((0, -0.034, -0.006)), (0.057, 0.026, 0.068), "iris", "head", yaw, 24, 12)
    uvsphere(at((0, -0.043, -0.004)), (0.030, 0.017, 0.037), "pupila", "head", yaw, 16, 10)
    uvsphere(at((0.019 * s, -0.058, 0.024)), (0.018, 0.007, 0.021), "brillo", "head", yaw, 8, 5)
    uvsphere(at((-0.017 * s, -0.058, -0.030)), (0.009, 0.004, 0.009), "brillo", "head", yaw, 8, 5)

    # parpado superior: linea gruesa al centro con remate hacia afuera
    pts, rad = [], []
    for k in range(15):
        t = k / 14
        a = math.radians(lerp(195, -15, t)) if s > 0 else math.radians(lerp(-15, 195, t))
        if 0.094 * math.sin(a) < -0.008:
            continue
        pts.append(at((0.080 * math.cos(a), -0.030, 0.095 * math.sin(a))))
    rad = [0.5 + 0.8 * math.sin(math.pi * i / (len(pts) - 1)) for i in range(len(pts))]
    curve_mesh("parpado" + sf, pts, 0.0052, "linea", "head", rad)

    # parpado movil: casquete de piel que en reposo queda detras del ojo (dentro de la cabeza)
    # y al parpadear gira 180 grados sobre el eje X del ojo para cubrirlo por delante
    RX, RY, RZ = 0.090, 0.073, 0.106

    def lid_shape(o):
        bm_ = bmesh.new()
        bm_.from_mesh(o.data)
        bmesh.ops.delete(bm_, geom=[v for v in bm_.verts if v.co.y < -0.005], context="VERTS")
        bm_.to_mesh(o.data)
        bm_.free()

    lid = uvsphere(c, (RX, RY, RZ), "parpado", "lid." + sf, yaw, 28, 16, local=lid_shape)
    lid["pivote"] = list(c)
    lid["eje"] = list(yaw @ Vector((1, 0, 0)))
    # pestanas del ojo cerrado: arco hacia abajo, dibujado ya en la posicion de reposo (girado 180)
    lp = []
    for k in range(13):
        x = lerp(-0.076, 0.076, k / 12)
        z = -0.010 - 0.020 * (1 - (x / 0.078) ** 2)
        y = -RY * math.sqrt(max(0.0, 1 - (x / RX) ** 2 - (z / RZ) ** 2)) - 0.0015
        lp.append(at((x, -y, -z)))
    rad = [0.35 + 0.65 * math.sin(math.pi * i / 12) for i in range(13)]
    curve_mesh("pestanas" + sf, lp, 0.0050, "linea", "lid." + sf, rad)

    # ceja arqueada proyectada sobre la frente
    bp = []
    for k in range(9):
        t = k / 8
        x = (0.068 + 0.090 * t) * s
        z = 0.952 + 0.020 * math.sin(math.pi * t) - 0.006 * t
        p, n = front(x, z)
        bp.append(p + n * 0.003)
    rad = [0.35 + 0.65 * math.sin(math.pi * min(1.0, 0.1 + i / (len(bp) - 1) * 0.95)) for i in range(len(bp))]
    curve_mesh("ceja" + sf, bp, 0.0068, "linea", "head", rad)


def nose_shape(o):
    for v in o.data.vertices:
        x, y, z = v.co
        w = 0.62 + 0.38 * (z + 1) / 2
        v.co = (x * w, y, z - 0.12 * (1 - abs(x)))


p, n = front(0, 0.775)
uvsphere(p + Vector((0, 0.010, 0)), (0.056, 0.036, 0.036), "nariz", "head", qrot((1, 0, 0), -12), 20, 12, nose_shape)
uvsphere(p + Vector((0.018, -0.030, 0.012)), (0.010, 0.004, 0.006), "brillo", "head", None, 12, 6)
# filtrum
p2, _ = front(0, 0.735)
top_z, bot_z = p.z - 0.030, 0.712
bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.0042, depth=top_z - bot_z)
o = bpy.context.active_object
o.location = (0, p2.y + 0.002, (top_z + bot_z) / 2)
finish(o, "linea", "head")
# puntitos de bigotes
for s in (1, -1):
    for dx, dz in ((0.045, 0.748), (0.072, 0.740), (0.060, 0.722), (0.088, 0.727)):
        q, nq = front(dx * s, dz)
        uvsphere(q + nq * 0.001, (0.0065, 0.004, 0.0065), "linea", "head", None, 8, 4)

# boca: cavidad, lengua, dientes y colmillos
YL = front(0, 0.728)[0].y            # superficie del labio superior
uvsphere((0, YL + 0.050, 0.684), (0.086, 0.045, 0.056), "boca", "head", None, 20, 12)
uvsphere((0, YL + 0.040, 0.660), (0.050, 0.032, 0.020), "lengua", "head", None, 20, 10)
uvsphere((0, YL + 0.016, 0.706), (0.058, 0.016, 0.010), "dientes", "head", None, 16, 8)
for s in (1, -1):
    bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=0.0085, radius2=0.001, depth=0.020)
    o = bpy.context.active_object
    o.rotation_euler = (math.pi, 0, 0)
    o.location = (0.040 * s, YL + 0.010, 0.697)
    finish(o, "dientes", "head")

# interior de las orejas
for s in (1, -1):
    q, nr = hit((0.205 * s, -0.5, 1.015), (0, 1, 0))
    uvsphere(q - nr * 0.006, (0.064, 0.014, 0.066), "oreja", "ear." + ("L" if s > 0 else "R"),
             nr.to_track_quat("-Y", "Z"), 24, 12)

# glifos de la frente (volutas mayas)
def dome(x, z, z0=0.99, a0=48.0):
    """Proyecta (x, z) sobre la cupula de la frente: z se convierte en angulo sobre la cabeza."""
    a = math.radians(a0) + (z - z0) / 0.265
    o = HC + Vector((x, -math.cos(a) * 0.8, math.sin(a) * 0.8))
    return hit(o, HC + Vector((x, 0, 0)) - o)


def glyph(points2d, name):
    pts = []
    for x, z in points2d:
        q, nr = dome(x, z)
        pts.append(q + nr * 0.002)
    curve_mesh(name, pts, 0.0058, "glifo", "head", None, 2)


glyph([(0, 0.965 + 0.11 * k / 10) for k in range(11)], "glifo_eje")
for lvl, zc in ((0, 1.045), (1, 0.990)):
    for s in (1, -1):
        pts = [(0, zc + 0.024)]
        for k in range(22):
            t = k / 21
            ang = math.pi * 0.5 - t * math.pi * 1.7
            rad = 0.024 * (1 - 0.72 * t)
            pts.append((0.028 * s + s * rad * math.cos(ang) - s * 0.004, zc + rad * math.sin(ang) - 0.004))
        glyph(pts, f"voluta{lvl}{'L' if s > 0 else 'R'}")

# =============== 5. capa (poncho corto tipo quechquemitl) ===============
# Cono desde el cuello que cae sobre hombros y brazos; se "envuelve" sobre el cuerpo con shrinkwrap
# (solo empuja lo que quedaria dentro), y las franjas siguen el borde gracias a la UV construida.
neck = [v.co for v in body.data.vertices if abs(v.co.z - 0.585) < 0.008 and v.co.y < 0.30]   # sin la cola
NRX = max(abs(c.x) for c in neck) + 0.014
NRY = max(abs(c.y) for c in neck) + 0.014
Z_NECK = 0.578
NU, NT = 12, 56


def cape_point(u, th):
    # borde inferior: mas bajo al frente y a los lados, un poco mas alto atras
    zb = 0.365 + 0.035 * max(0.0, math.sin(th)) + 0.010 * abs(math.cos(th))
    rxb, ryb = 0.30, 0.225
    e = math.sin(min(1.0, u * 1.35) * math.pi / 2)   # hombro redondeado: abre rapido y luego cae casi vertical
    rx = NRX + (rxb - NRX) * e
    ry = NRY + (ryb - NRY) * e
    z = Z_NECK - (Z_NECK - zb) * u
    wave = 0.016 * u ** 2.5 * math.sin(6 * th + 0.6)   # pliegues suaves de la tela hacia el borde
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
# que las normales apunten hacia afuera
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
    sw.target = body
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

# franjas paralelas al borde (V = 1 en el cuello, 0 en el borde)
CAPE_BANDS = [  # (desde v, color) del borde hacia el cuello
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
    knit = 0.93 + 0.07 * (1 if (y // 3) % 2 else 0)          # textura de tejido muy sutil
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
ACCESSORIES.append((cape, "CAPA"))
print("CAPA caras:", len(cape.data.polygons))

# =============== 6. collar, dije en rombo y brazaletes ===============
bpy.ops.mesh.primitive_torus_add(major_radius=1.0, minor_radius=0.019 / NRX, major_segments=40, minor_segments=10)
o = bpy.context.active_object
o.scale = (NRX, NRY, NRX)
o.location = (0, 0.0, 0.583)
finish(o, "oro", "spine")

cbvh = BVHTree.FromObject(cape, bpy.context.evaluated_depsgraph_get())
loc, nor, _, _ = cbvh.ray_cast(Vector((0, -0.6, 0.522)), Vector((0, 1, 0)))
rot = nor.to_track_quat("-Y", "Z")
outline = [(0.0, 0.046), (0.052, 0.0), (0.0, -0.056), (-0.052, 0.0)]    # rombo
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
# glifo tipo circuito en relieve, como en el peluche
GLY = [((0.040, 0.003, 0.046), (0.0, -0.011, -0.002), "oro_osc"),
       ((0.010, 0.003, 0.030), (-0.008, -0.013, 0.0), "oro"),
       ((0.010, 0.003, 0.010), (0.010, -0.013, 0.010), "oro"),
       ((0.010, 0.003, 0.010), (0.010, -0.013, -0.008), "oro"),
       ((0.026, 0.003, 0.005), (0.0, -0.013, -0.020), "oro")]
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


def cuff(center, axis, bone, height=0.034):
    """Brazalete dorado alrededor de una extremidad, con bordes y volutas grabadas."""
    axis = axis.normalized()
    near = [v.co for v in body.data.vertices
            if abs((v.co - center).dot(axis)) < height * 0.6
            and ((v.co - center) - axis * (v.co - center).dot(axis)).length < 0.10]
    R = max(((p - center) - axis * (p - center).dot(axis)).length for p in near) + 0.007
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
    for h in (-height / 2, height / 2):          # bordes redondeados
        bpy.ops.mesh.primitive_torus_add(major_radius=R + 0.004, minor_radius=0.0032,
                                         major_segments=40, minor_segments=8)
        t = bpy.context.active_object
        t.rotation_mode = "QUATERNION"
        t.rotation_quaternion = q
        t.location = center + axis * h
        finish(t, "oro", bone)
    e1 = q @ Vector((1, 0, 0))
    e2 = q @ Vector((0, 1, 0))
    for k in range(6):                            # volutas en S alrededor del brazalete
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
    el = Vector((0.225 * s, -0.012, 0.425))
    axw = wr - el
    cuff(wr - axw.normalized() * 0.03, axw, "arm." + sf)               # muneca
    hip, foot = LEG[s]
    knee = Vector((0.088 * s, -0.008, 0.165))
    ank = Vector((0.090 * s, -0.008, 0.085))
    cuff(Vector((ank.x, ank.y, 0.118)), knee - ank, "leg." + sf)       # tobillo

# =============== guardar ===============
for o, b in ACCESSORIES:
    o["hueso"] = b
body["hueso"] = "AUTO"
tris = sum(len(p.vertices) - 2 for o in [body] + [a for a, _ in ACCESSORIES] for p in o.data.polygons)
print("TRIANGULOS TOTALES:", tris, "PIEZAS:", 1 + len(ACCESSORIES))
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "01_modelo.blend"))
