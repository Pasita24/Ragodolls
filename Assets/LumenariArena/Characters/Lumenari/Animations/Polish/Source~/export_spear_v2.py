"""Bake and export only Glacial Spear V2, leaving the Blender source untouched."""
from pathlib import Path
import bpy

source = bpy.context.scene
rig = source.objects["Nova_Deform_Preview"]
controls = source.objects["Nova Controls"]
assert controls.animation_data.action.name == "AN_Lumenari_GlacialSpear_V2"
name = controls.animation_data.action.name
poses = {}
for frame in range(1, 42):
    source.frame_set(frame)
    depsgraph = bpy.context.evaluated_depsgraph_get()
    evaluated = rig.evaluated_get(depsgraph)
    poses[frame] = {bone.name: bone.matrix.copy() for bone in evaluated.pose.bones}

# Use the source armature name and exactly the same deform skeleton.
settings = bpy.data.scenes["UE5 Export"].unit_settings
bpy.data.objects["Armature"].name = "SourceArmature"
scene = bpy.data.scenes.new(name)
scene.unit_settings.system = settings.system
scene.unit_settings.scale_length = settings.scale_length
bpy.context.window.scene = scene
copy = rig.copy()
copy.data = rig.data.copy()
copy.name = "Armature"
copy.data.name = "Armature"
copy.animation_data_clear()
scene.collection.objects.link(copy)
copy.hide_select = False
bpy.context.view_layer.objects.active = copy
copy.select_set(True)
scene.render.fps = 24
scene.frame_start, scene.frame_end = 1,41
last = {}
for b in copy.pose.bones:
    b.rotation_mode = "QUATERNION"
    for c in list(b.constraints):
        b.constraints.remove(c)
for frame, pose in poses.items():
    scene.frame_set(frame)
    for bone in copy.pose.bones:
        rest = bone.bone.matrix_local
        parents = ({"parent_matrix":pose[bone.parent.name],
                    "parent_matrix_local":bone.parent.bone.matrix_local} if bone.parent else {})
        local = bone.bone.convert_local_to_pose(pose[bone.name],rest,invert=True,**parents)
        bone.matrix_basis = local
        q = bone.rotation_quaternion.copy()
        if bone.name in last:
            q.make_compatible(last[bone.name])
        last[bone.name] = q
        bone.rotation_quaternion = q
        for path in ("location","rotation_quaternion","scale"):
            bone.keyframe_insert(path,frame=frame,group=bone.name)
copy.animation_data.action.name = name + "_BakeOnly"
scene.frame_set(1)
destination = Path(bpy.data.filepath).parent.parent / (name + ".fbx")
bpy.ops.export_scene.fbx(filepath=str(destination),use_selection=True,object_types={"ARMATURE"},
    axis_forward="-Y",axis_up="Z",apply_unit_scale=True,apply_scale_options="FBX_SCALE_UNITS",
    add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,
    bake_anim_step=1,bake_anim_simplify_factor=.02)
