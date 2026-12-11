"""Ayudas comunes para los personajes por piezas (mismo estilo que Temayin y Nicte):
colores planos y cada pieza 100 % a un hueso. Mira hacia -Y, izquierda = +X, pies en z = 0, metros."""
import bpy, bmesh, math, os
from mathutils import Matrix, Vector

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
DEST = os.path.join(BASE, "unity", "TemayinPalenque", "Assets", "Cap1", "Modelos")
MAT = {}


def nuevo():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MAT.clear()


def activate(o):
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


def material(nombre, rgb, rough=0.55, metal=0.0):
    """El nombre llega a Unity; los mismos colores van en Cap1Mundo.cs."""
    if nombre not in MAT:
        m = bpy.data.materials.new(nombre)
        m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (*rgb, 1)
        b.inputs["Roughness"].default_value = rough
        b.inputs["Metallic"].default_value = metal
        MAT[nombre] = m
    return MAT[nombre]


def finish(o, mat, hueso):
    o.data.materials.clear()
    o.data.materials.append(mat)
    activate(o)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.shade_smooth()
    o["hueso"] = hueso
    return o


def bola(loc, scale, mat, hueso, rot=None, seg=24, rings=14):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1)
    o = bpy.context.active_object
    o.scale = scale
    if rot is not None:
        o.rotation_mode = "QUATERNION"
        o.rotation_quaternion = rot
    o.location = loc
    return finish(o, mat, hueso)


def capsula(a, b, ra, rb, mat, hueso, seg=22, rings=12):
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
    return finish(o, mat, hueso)


def curva(nombre, pts, grosor, mat, hueso, radios=None, cerrada=False):
    cu = bpy.data.curves.new(nombre, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = grosor
    cu.bevel_resolution = 3
    cu.use_fill_caps = True
    sp = cu.splines.new("POLY")
    sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts):
        sp.points[i].co = (*p, 1)
        if radios:
            sp.points[i].radius = radios[i]
    sp.use_cyclic_u = cerrada
    o = bpy.data.objects.new(nombre, cu)
    bpy.context.collection.objects.link(o)
    activate(o)
    bpy.ops.object.convert(target="MESH")
    return finish(bpy.context.active_object, mat, hueso)


def aro(c, rx, ry, grosor, mat, hueso, n=32, nombre="aro"):
    c = Vector(c)
    return curva(nombre, [c + Vector((rx * math.cos(math.tau * i / n), ry * math.sin(math.tau * i / n), 0))
                          for i in range(n)], grosor, mat, hueso, cerrada=True)


def torno(nombre, perfil, mat, hueso, seg=40, tapa=True):
    """Revolucion de un perfil [(z, rx, ry)] de abajo hacia arriba."""
    bm = bmesh.new()
    filas = [[bm.verts.new((rx * math.cos(math.tau * j / seg), ry * math.sin(math.tau * j / seg), z))
              for j in range(seg)] for z, rx, ry in perfil]
    for a, b in zip(filas, filas[1:]):
        for j in range(seg):
            k = (j + 1) % seg
            bm.faces.new((a[j], a[k], b[k], b[j]))
    if tapa:
        bm.faces.new(list(reversed(filas[0])))
        bm.faces.new(filas[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(nombre)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(nombre, me)
    bpy.context.collection.objects.link(o)
    return finish(o, mat, hueso)


def frente(c, r, x, z):
    """Punto y normal de la cara frontal (-Y) de un elipsoide de centro c y radios r."""
    c, r = Vector(c), Vector(r)
    q = 1 - ((x - c.x) / r.x) ** 2 - ((z - c.z) / r.z) ** 2
    p = Vector((x, c.y - r.y * math.sqrt(max(q, 0.0)), z))
    n = Vector(((p - c)[i] / r[i] ** 2 for i in range(3))).normalized()
    return p, n


def ojos(c, r, x, z, tam, iris=(0.05, 0.02, 0.008), nombre="X"):
    blanco = material(nombre + "_Blanco", (0.97, 0.96, 0.94), 0.12)
    ir = material(nombre + "_Iris", iris, 0.12)
    brillo = material(nombre + "_Brillo", (1, 1, 1), 0.05)
    for s in (1, -1):
        p, n = frente(c, r, x * s, z)
        n = (n + Vector((0, -0.6, 0))).normalized()
        q = n.to_track_quat("-Y", "Z")
        o = p - n * tam * 0.30

        def at(v, _o=o, _q=q):
            return _o + _q @ (Vector(v) * tam)

        bola(o, (0.75 * tam, 0.45 * tam, tam), blanco, "head", q, 20, 12)
        bola(at((0, -0.20, -0.08)), (0.52 * tam, 0.34 * tam, 0.70 * tam), ir, "head", q, 18, 10)
        bola(at((0.18 * s, -0.55, 0.24)), (0.17 * tam, 0.09 * tam, 0.20 * tam), brillo, "head", q, 8, 6)


def cerrar(nombre, huesos, mira=True):
    """Une las piezas, crea el esqueleto, exporta FBX y guarda el .blend."""
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(DEST, exist_ok=True)
    datos = bpy.data.armatures.new("Esqueleto")
    esq = bpy.data.objects.new("Esqueleto", datos)
    bpy.context.collection.objects.link(esq)
    activate(esq)
    bpy.ops.object.mode_set(mode="EDIT")
    for n, padre, h, t in huesos:
        b = datos.edit_bones.new(n)
        b.head, b.tail, b.roll = h, t, 0.0
        if padre:
            b.parent = datos.edit_bones[padre]
    bpy.ops.object.mode_set(mode="OBJECT")
    piezas = [o for o in bpy.data.objects if o.type == "MESH"]
    for o in piezas:
        g = o.vertex_groups.new(name=o["hueso"])
        g.add(list(range(len(o.data.vertices))), 1.0, "REPLACE")
    bpy.ops.object.select_all(action="DESELECT")
    for o in piezas:
        o.select_set(True)
    bpy.context.view_layer.objects.active = piezas[0]
    bpy.ops.object.join()
    cuerpo = bpy.context.active_object
    cuerpo.name = nombre
    cuerpo.data.name = nombre + "_malla"
    for k in list(cuerpo.keys()):
        if k == "hueso":
            del cuerpo[k]
    cuerpo.parent = esq
    cuerpo.modifiers.new("Esqueleto", "ARMATURE").object = esq
    print(nombre, "TRIANGULOS:", sum(len(p.vertices) - 2 for p in cuerpo.data.polygons), "HUESOS:", len(datos.bones))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, nombre + ".blend"))
    bpy.ops.object.select_all(action="DESELECT")
    esq.select_set(True)
    cuerpo.select_set(True)
    bpy.context.view_layer.objects.active = esq
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(DEST, nombre + ".fbx"), use_selection=True, object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False,
        primary_bone_axis="Y", secondary_bone_axis="X", bake_anim=False)
    print("FBX OK", nombre)
