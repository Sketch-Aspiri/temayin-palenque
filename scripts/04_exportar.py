"""Temayin 3D - paso 4: exporta GLB y guarda el .blend final."""
import bpy, os

BASE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(BASE, "salida")
bpy.ops.wm.open_mainfile(filepath=os.path.join(OUT, "03_anim.blend"))

bpy.ops.object.select_all(action="DESELECT")
for o in bpy.data.objects:
    if o.name in ("Temayin", "Esqueleto"):
        o.select_set(True)
bpy.context.view_layer.objects.active = bpy.data.objects["Esqueleto"]

bpy.ops.export_scene.gltf(
    filepath=os.path.join(OUT, "temayin.glb"),
    export_format="GLB",
    use_selection=True,
    export_yup=True,
    export_animations=True,
    export_animation_mode="ACTIONS",
    export_force_sampling=True,
    export_skins=True,
    export_apply=False,
)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "temayin.blend"))
print("EXPORT OK", os.path.getsize(os.path.join(OUT, "temayin.glb")), "bytes")
