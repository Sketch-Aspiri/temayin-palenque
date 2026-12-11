"""Temayin 3D - paso 5: FBX para Unity (malla + esqueleto + una toma por animacion, texturas incrustadas)."""
import bpy, os

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
DEST = os.path.join(BASE, "unity", "TemayinPalenque", "Assets", "Temayin")
os.makedirs(DEST, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=os.path.join(OUT, "temayin.blend"))

arm = bpy.data.objects["Esqueleto"]
body = bpy.data.objects["Temayin"]
arm.animation_data.action = None
for tr in arm.animation_data.nla_tracks:
    tr.mute = False
    for st in tr.strips:
        st.name = tr.name          # la toma en Unity se llama como la accion
bpy.ops.object.select_all(action="DESELECT")
arm.select_set(True)
body.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.file.unpack_all(method="USE_LOCAL")
bpy.ops.export_scene.fbx(
    filepath=os.path.join(DEST, "Temayin.fbx"),
    use_selection=True,
    object_types={"ARMATURE", "MESH"},
    apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z", axis_up="Y",
    use_mesh_modifiers=True,
    mesh_smooth_type="FACE",
    add_leaf_bones=False,
    use_armature_deform_only=False,
    primary_bone_axis="Y", secondary_bone_axis="X",
    bake_anim=True,
    bake_anim_use_all_bones=True,
    bake_anim_use_nla_strips=True,
    bake_anim_use_all_actions=False,
    bake_anim_force_startend_keying=True,
    bake_anim_step=1.0,
    bake_anim_simplify_factor=0.0,
    path_mode="COPY", embed_textures=True,
)
print("FBX OK", os.path.getsize(os.path.join(DEST, "Temayin.fbx")))
