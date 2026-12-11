"""Edit a local copy of the established Generic export rig and bake animation-only FBX files.

blender -b Lumenari_UE5.blend --python-exit-code 1 --python author_flight.py -- <Flight directory>
"""
from math import cos, pi, radians, sin
from pathlib import Path
import sys

import bpy
from mathutils import Quaternion, Vector

out = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
scene = bpy.data.scenes["UE5 Export"]
bpy.context.window.scene = scene
rig = scene.objects["Armature"]
bones = list(rig.pose.bones)
assert len(bones) == 82 and rig.pose.bones["staff"].parent.name == "hand.R"
idle = bpy.data.actions["UE5_Idle"]
vortex = bpy.data.actions["UE5_Loop"]
scene.render.fps = 24
scene.render.fps_base = 1
frames = 73
cape_names = [bone.name for bone in bones if bone.name.startswith("cape_0")]

rig.animation_data.action = idle
scene.frame_set(1)
basis = {bone.name: bone.matrix_basis.copy() for bone in bones}
armature_rotations = {bone.name: bone.matrix.to_quaternion() for bone in bones}
pelvis = rig.pose.bones["pelvis"]
parent = pelvis.parent
pelvis_space = (parent.matrix @ parent.bone.matrix_local.inverted() @ pelvis.bone.matrix_local).to_3x3().inverted()

# El vórtice sirve de referencia de textura de la capa, con un aporte pequeño
# y una envolvente periódica que mantiene el primer y último fotograma idénticos.
rig.animation_data.action = vortex
cape_reference = []
for frame in range(1, frames + 1):
    scene.frame_set(min(96, 1 + round((frame - 1) * 95 / (frames - 1))))
    cape_reference.append({n: rig.pose.bones[n].rotation_quaternion.copy() for n in cape_names})

bpy.ops.object.select_all(action="DESELECT")
rig.hide_set(False)
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
scene.frame_start = 1
scene.frame_end = frames

# X y Y son la base horizontal de este archivo Blender. Su dirección frontal es +Y.
x_axis, y_axis, z_axis = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
poses = {
    "Hover": (0, 0, 0),
    "FlyForward": (0, 1, 0),
    "FlyBackward": (0, -1, 0),
    "FlyLeft": (-1, 0, 0),
    "FlyRight": (1, 0, 0),
    "FlyUp": (0, 0, 1),
    "FlyDown": (0, 0, -1),
}


def rotate(name, axis, angle):
    bone = rig.pose.bones[name]
    local_axis = armature_rotations[name].inverted() @ axis
    bone.rotation_quaternion = bone.rotation_quaternion @ Quaternion(local_axis, radians(angle))


def pose(frame, side, forward, vertical):
    phase = 2 * pi * ((frame - 1) % (frames - 1)) / (frames - 1)
    for bone in bones:
        bone.matrix_basis = basis[bone.name]

    pelvis.location += pelvis_space @ Vector((side * .8 + .45 * sin(phase),
                                               .45 * cos(phase), 3.4 + 1.55 * sin(phase)))
    rotate("spine_01", x_axis, -3 * forward - 2.2 * vertical + .9 * sin(phase))
    rotate("spine_02", y_axis, 2.7 * side + .9 * sin(phase - .45))
    rotate("chest", z_axis, -3.0 * side + 1.1 * sin(phase - .65))
    rotate("head", y_axis, -1.8 * side - .55 * sin(phase - .75))
    rotate("head", x_axis, 1.1 * forward - 3.0 * vertical + .8 * cos(phase))
    rotate("clavicle.L", z_axis, 3 * side + .7 * sin(phase - .9))
    rotate("upper_arm.L", y_axis, -5 - 4 * abs(side) + 1.55 * sin(phase - 1.0))
    rotate("upper_arm.L", x_axis, 5 * forward - 4 * vertical + 1.1 * cos(phase - .7))
    rotate("forearm.L", x_axis, 5 + 3 * max(0, -forward) + 1.6 * sin(phase - 1.3))
    rotate("forearm.L", z_axis, -3 * side + 1.4 * cos(phase - 1.1))
    rotate("upper_arm.R", x_axis, -1.5 * forward - 1.4 * vertical + .45 * cos(phase - .8))
    rotate("forearm.R", y_axis, 1.3 * side + .45 * sin(phase - 1.2))

    for label, sign in (("L", -1), ("R", 1)):
        # Las piernas quedan recogidas con asimetría y movimiento secundario lento.
        tuck = 6 + 4 * max(0, forward) + 3 * max(0, vertical) + 2 * sign
        drift = sin(phase - .55 + sign * .30)
        rotate("thigh." + label, x_axis, tuck + 2 * forward + 1.35 * drift)
        rotate("thigh." + label, y_axis, sign * 1.5 - side * 3.5 + .75 * cos(phase))
        rotate("shin." + label, x_axis, -12 - 4 * max(0, forward) - 4 * vertical - 2 * sign + 1.65 * drift)
        rotate("foot." + label, x_axis, -4 + 2.5 * vertical - 1.15 * drift)

    for name in cape_names:
        chain, segment = (int(part) for part in name[5:].split("_"))
        lag = segment * .48 + chain * .18
        bone = rig.pose.bones[name]
        bone.rotation_quaternion = bone.rotation_quaternion.slerp(
            cape_reference[frame - 1][name], .11 * sin(phase / 2) ** 2)
        rotate(name, x_axis, -forward * (5.0 if segment == 1 else 2.6)
               + vertical * (3.0 if segment == 1 else 1.6) + (1.2 + segment * .25) * sin(phase - lag))
        rotate(name, y_axis, side * (3 + segment * .4) + (1 + segment * .35) * cos(phase - lag))


for name, (side, forward, vertical) in poses.items():
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data.action = action
    previous = {}
    first = {}
    for frame in range(1, frames + 1):
        pose(frame, side, forward, vertical)
        for bone in bones:
            q = bone.rotation_quaternion.copy()
            if bone.name in previous:
                q.make_compatible(previous[bone.name])
            previous[bone.name] = q.copy()
            bone.rotation_quaternion = q
            if frame == 1:
                first[bone.name] = bone.matrix_basis.copy()
            if frame == frames:
                assert max(abs(a - b) for row_a, row_b in zip(first[bone.name], bone.matrix_basis)
                           for a, b in zip(row_a, row_b)) < 1e-4, (name, bone.name)
            for prop in ("location", "rotation_quaternion", "scale"):
                bone.keyframe_insert(prop, frame=frame, group=bone.name)
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(
        filepath=str(out / (name + ".fbx")), use_selection=True, object_types={"ARMATURE"},
        axis_forward="-Y", axis_up="Z", apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
        add_leaf_bones=False, use_armature_deform_only=False, bake_anim=True,
        bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_step=1,
        bake_anim_simplify_factor=.08,
    )

rig.animation_data.action = bpy.data.actions["Hover"]
scene.frame_set(1)
for obj in scene.objects:
    if obj.type == "MESH" and obj.data.shape_keys:
        for key in obj.data.shape_keys.key_blocks:
            if key.name == "Agarre_del_baston_mano_derecha":
                key.value = 1
editable = str(out / "Source~" / "Lumenari_FlightAnimations.blend")
bpy.data.libraries.write(editable,
                         {scene, idle, vortex, *(bpy.data.actions[name] for name in poses)},
                         fake_user=True, compress=True)
bpy.ops.wm.open_mainfile(filepath=editable)
bpy.context.window.scene = bpy.data.scenes["UE5 Export"]
empty = bpy.data.scenes.get("Scene")
if empty and not empty.objects:
    bpy.data.scenes.remove(empty)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=editable, compress=True)
print("Flight export complete: seven 72-interval cycles, 82 bones, matching loop endpoints.")
