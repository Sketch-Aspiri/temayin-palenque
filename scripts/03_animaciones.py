"""Temayin 3D - paso 3: acciones Idle, Walk, Run, Jump (rotaciones definidas en ejes del mundo)."""
import bpy, os, math
from mathutils import Vector, Quaternion, Matrix

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
bpy.ops.wm.open_mainfile(filepath=os.path.join(OUT, "02_rig.blend"))

arm = bpy.data.objects["Esqueleto"]
bpy.context.view_layer.objects.active = arm
bpy.ops.object.mode_set(mode="POSE")
pb = arm.pose.bones
for p in pb:
    p.rotation_mode = "QUATERNION"

X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
REST = {p.name: p.bone.matrix_local.to_quaternion() for p in pb}


def local_q(bone, axis, deg):
    """Rotacion deseada en ejes del mundo -> cuaternion local del hueso."""
    r = REST[bone]
    qw = Quaternion(axis, math.radians(deg))
    return r.inverted() @ qw @ r


def pose(bone, rots=(), loc=None, scale=None):
    """rots: lista de (eje_mundo, grados) aplicada en orden. scale: en ejes locales del hueso (Y = a lo largo)."""
    q = Quaternion((1, 0, 0, 0))
    for axis, deg in rots:
        q = local_q(bone, axis, deg) @ q
    pb[bone].rotation_quaternion = q
    pb[bone].location = (REST[bone].inverted() @ Vector(loc)) if loc else (0, 0, 0)
    pb[bone].scale = scale if scale else (1, 1, 1)


LIDS = [p.name for p in pb if p.name.startswith("lid.")]


def key(frame, bones=None):
    """Por omision no toca los parpados: asi Blink se mezcla encima de cualquier accion."""
    for p in pb:
        if (bones is None and p.name in LIDS) or (bones is not None and p.name not in bones):
            continue
        p.keyframe_insert("rotation_quaternion", frame=frame)
        p.keyframe_insert("location", frame=frame)
        p.keyframe_insert("scale", frame=frame)


def reset():
    for p in pb:
        p.rotation_quaternion = (1, 0, 0, 0)
        p.location = (0, 0, 0)
        p.scale = (1, 1, 1)


def new_action(name):
    reset()
    a = bpy.data.actions.new(name)
    a.use_fake_user = True
    arm.animation_data_create()
    arm.animation_data.action = a
    return a


def cycle(name, frames, fn, loop=True):
    """fn(t) con t en [0,1) por fotograma."""
    new_action(name)
    n = frames
    for i in range(n + 1):
        t = (i / n) if loop else i / n
        fn(t)
        key(1 + i)
    bpy.context.scene.frame_start = 1


S = math.sin
TAU = math.tau


# ---- Idle: respiracion en el pecho; cabeza y pies quietos ----
def pulse(t, a, b):
    """0 fuera de [a, b], sube y baja suave dentro (para gestos ocasionales)."""
    if t < a or t > b:
        return 0.0
    return math.sin(math.pi * (t - a) / (b - a)) ** 2


def idle(t):
    br = (1 - math.cos(t * TAU)) / 2            # 0 exhala .. 1 inhala, ciclo suave
    k = 1 + 0.018 * br                           # el pecho se expande
    pose("spine", [(X, 0.8 * br)], scale=(k, 1 + 0.006 * br, k))
    # la cabeza compensa el giro y la escala del torso: queda quieta
    pose("head", [(X, -0.8 * br)], scale=(1 / k, 1 / (1 + 0.006 * br), 1 / k))
    pose("arm.L", [(Y, -1.5 * br)])
    pose("arm.R", [(Y, 1.5 * br)])
    # cola: vaiven lento en forma de S
    pose("tail1", [(Z, 9 * S(t * TAU))])
    pose("tail2", [(Z, 12 * S(t * TAU - 0.7))])
    pose("tail3", [(Z, 15 * S(t * TAU - 1.4)), (X, 6 * br)])


# ---- Walk / Run ----
def locomotion(amp_leg, amp_arm, bounce, lean, tail, arm_out):
    def f(t):
        ph = t * TAU
        s = S(ph)
        low = (1 + math.cos(2 * ph)) / 2             # 1 al pisar, 0 al pasar la pierna
        pose("root", loc=(0, 0, bounce * (1 - low)))  # sube suave al pasar, baja al pisar
        hips_yaw, spine_yaw = 5 * s, -7 * s
        pose("hips", [(Z, hips_yaw)])
        pose("spine", [(Z, spine_yaw), (X, -lean - 1.5 * low)])
        # la cabeza compensa el balanceo del torso y mira al frente
        pose("head", [(Z, -(hips_yaw + spine_yaw)), (X, lean * 0.85 + 1.5 * low)])
        pose("leg.L", [(X, amp_leg * s)])
        pose("leg.R", [(X, -amp_leg * s)])
        pose("arm.L", [(X, -amp_arm * s), (Y, -arm_out)])
        pose("arm.R", [(X, amp_arm * s), (Y, arm_out)])
        pose("tail1", [(Z, tail * S(ph)), (X, 6)])
        pose("tail2", [(Z, tail * 1.2 * S(ph - 0.7))])
        pose("tail3", [(Z, tail * 1.4 * S(ph - 1.4))])
    return f


# ---- Jump: agacharse, impulso, aire, caida (no cicla) ----
def jump(t):
    # 0..0.2 agacha, 0.2..0.35 impulso, 0.35..0.75 aire, 0.75..1 aterriza
    def sm(a, b, x):
        u = min(max((x - a) / (b - a), 0), 1)
        return u * u * (3 - 2 * u)
    crouch = sm(0, 0.2, t) - sm(0.2, 0.3, t)
    air = sm(0.2, 0.35, t) - sm(0.75, 0.95, t)
    h = 0.55 * 4 * max(0, (t - 0.3) / 0.45) * (1 - max(0, (t - 0.3) / 0.45)) if 0.3 <= t <= 0.75 else 0
    land = sm(0.75, 0.85, t) - sm(0.85, 1.0, t)
    pose("root", loc=(0, 0, h - 0.07 * crouch - 0.05 * land))
    pose("spine", [(X, 12 * crouch - 8 * air + 8 * land)])
    pose("head", [(X, -3 * crouch + 3 * air)])
    pose("hips", [(X, 6 * crouch)])
    pose("leg.L", [(X, 35 * crouch + 25 * air - 20 * land)])
    pose("leg.R", [(X, 35 * crouch - 20 * air - 20 * land)])
    pose("arm.L", [(X, 20 * crouch - 35 * air + 20 * land), (Y, -55 * air)])
    pose("arm.R", [(X, 20 * crouch - 35 * air + 20 * land), (Y, 55 * air)])
    pose("tail1", [(X, 20 * air - 10 * crouch)])
    pose("tail2", [(X, 25 * air)])
    pose("tail3", [(X, 30 * air)])


# ---- Swim: nado de perrito, cuerpo inclinado y cabeza fuera del agua ----
def swim(t):
    ph = t * TAU
    pose("root", [(X, 45)], loc=(0, 0, 0.025 * S(2 * ph)))
    pose("hips", [(Z, 4 * S(ph))])
    pose("spine", [(X, 5), (Z, -4 * S(ph))])
    pose("head", [(X, -40)])                      # mira al frente aunque el cuerpo vaya inclinado
    for side, sg, off in (("arm.L", -1, 0.0), ("arm.R", 1, math.pi)):
        a = ph + off
        pose(side, [(X, -70 + 50 * S(a)), (Y, sg * (20 + 14 * math.cos(a)))])
    pose("leg.L", [(X, 28 + 26 * S(2 * ph))])
    pose("leg.R", [(X, 28 - 26 * S(2 * ph))])
    pose("tail1", [(X, 25), (Z, 14 * S(ph))])
    pose("tail2", [(Z, 18 * S(ph - 0.7))])
    pose("tail3", [(Z, 22 * S(ph - 1.4))])


# ---- Blink: solo los parpados (se reproduce encima de las demas) ----
def blink():
    new_action("Blink")
    axes = {}
    for n in LIDS:
        r = REST[n]
        axes[n] = r @ Vector((1, 0, 0))       # eje X del ojo (eje Y del hueso en mundo = cola)
    # el hueso apunta por el eje X del ojo: girar sobre su eje Y local = girar sobre el eje del ojo
    seq = [(1, 0), (2, 70), (3, 140), (4, 180), (5, 180), (6, 135), (7, 85), (8, 40), (9, 0), (10, 0)]
    for f, deg in seq:
        for n in LIDS:
            pb[n].rotation_quaternion = Quaternion((0, 1, 0), math.radians(deg))
        key(f, LIDS)
    bpy.context.scene.frame_start = 1


cycle("Idle", 72, idle)
blink()
cycle("Walk", 24, locomotion(28, 25, 0.02, 3, 12, 4))
cycle("Run", 16, locomotion(48, 45, 0.04, 11, 18, 8))
cycle("Jump", 30, jump, loop=False)
cycle("Swim", 30, swim)

# empujar cada accion a su pista NLA para que se exporte y se conserve
arm.animation_data.action = None
for a in bpy.data.actions:
    tr = arm.animation_data.nla_tracks.new()
    tr.name = a.name
    tr.strips.new(a.name, 1, a)
reset()
print("ACCIONES:", [(a.name, [int(x) for x in a.frame_range]) for a in bpy.data.actions])
bpy.ops.object.mode_set(mode="OBJECT")
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "03_anim.blend"))
