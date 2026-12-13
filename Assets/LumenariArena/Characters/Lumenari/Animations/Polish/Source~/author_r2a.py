"""Sparse, editable pose beats on the original armature. Run with Blender 4.5."""
from math import radians
from pathlib import Path
import bpy
from mathutils import Quaternion, Vector

scene = bpy.context.scene
rig = scene.objects["Armature"]
bones = rig.pose.bones
folder = Path(bpy.data.filepath).parent.parent
X, Z = Vector((1, 0, 0)), Vector((0, 0, 1))

def select_action(action):
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]

def sample(name):
    select_action(bpy.data.actions[name])
    scene.frame_set(1)
    return {bone.name: bone.matrix_basis.copy() for bone in bones}

def rotate(name, q):
    bone = bones[name]
    world = bone.matrix.copy()
    world = (q.to_matrix().to_4x4() @ world)
    world.translation = bone.head
    bone.matrix = world
    bpy.context.view_layer.update()

def aim(name, vector):
    bone = bones[name]
    rotate(name, (bone.tail - bone.head).rotation_difference(Vector(vector)))

def key_pose(action, frame, label, base, edit):
    scene.frame_set(frame)
    for name, matrix in base.items():
        bones[name].matrix_basis = matrix
    bpy.context.view_layer.update()
    edit()
    for name, bone in bones.items():
        bone.keyframe_insert("rotation_quaternion", frame=frame, group=name)
        if name == "pelvis" or frame == 1:
            bone.keyframe_insert("location", frame=frame, group=name)
            bone.keyframe_insert("scale", frame=frame, group=name)
    if label:
        action.pose_markers.new(label).frame = frame

def new_action(name):
    action = bpy.data.actions.new("AN_Lumenari_" + name)
    action.use_fake_user = True
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots.new("OBJECT", rig.name)
    return action

def compact(accent):
    rotate("pelvis", Quaternion(X, radians(-38 + accent)))
    rotate("spine_01", Quaternion(X, radians(-8)))
    rotate("chest", Quaternion(X, radians(-8)))
    rotate("head", Quaternion(X, radians(33 - accent)))
    for side, sign in (("R", 1), ("L", -1)):
        rotate("clavicle." + side, Quaternion(Z, radians(-sign * 9)))
        aim("upper_arm." + side, (-sign * .16, -.73, -.66))
        aim("forearm." + side, (sign * .14, .69 if sign > 0 else -.06, .70 if sign > 0 else -1))
        aim("thigh." + side, (-sign * .16, -.72, -.69))
        aim("shin." + side, (sign * .025, -.89, -.45))
        aim("foot." + side, (sign * .015, -.9, -.3))
    staff_axis = bones["staff_crystal_1"].head - bones["staff"].head
    rotate("hand.R", staff_axis.rotation_difference(Vector((.04,.83,.54))))

def foot_to(side, goal, foot_rotation):
    thigh, shin, foot = ("thigh." + side, "shin." + side, "foot." + side)
    origin = bones[thigh].head.copy()
    offset = goal - origin
    first, second = bones[thigh].length, bones[shin].length
    distance = min(offset.length, first + second - .03)
    axis = offset.normalized()
    along = (first * first + distance * distance - second * second) / (2 * distance)
    pole = Vector((0, 1, 0))
    pole = (pole - axis * pole.dot(axis)).normalized()
    knee = origin + axis * along + pole * max(0, first * first - along * along) ** .5
    aim(thigh, knee - origin)
    aim(shin, origin + axis * distance - bones[shin].head)
    rotate(foot, foot_rotation @ bones[foot].matrix.to_quaternion().inverted())

def turn(direction, yaw, lift_first, lift_second, recovery):
    for name, factor in (("pelvis", .12), ("spine_02", .16), ("chest", .16), ("head", .44)):
        rotate(name, Quaternion(Z, radians(-direction * yaw * factor)))
    pelvis = bones["pelvis"]
    position = pelvis.matrix.copy()
    position.translation += Vector((direction * recovery, 0, -(lift_first + lift_second) * .19))
    pelvis.matrix = position
    bpy.context.view_layer.update()
    for side, lift, counter in (("R" if direction > 0 else "L", lift_first, -.75),
                                ("L" if direction > 0 else "R", lift_second, .85)):
        p, orientation = ground_feet[side]
        twist = Quaternion(Z, radians(direction * yaw * counter))
        foot_to(side, twist @ p + Vector((0, 0, lift)), twist @ orientation)

def finish(action):
    for curve in action.layers[0].strips[0].channelbag(action.slots[0]).fcurves:
        if curve.data_path.endswith("rotation_quaternion"):
            # Quaternion components are kept in the same hemisphere across a pose.
            group = action.layers[0].strips[0].channelbag(action.slots[0]).fcurves
            if curve.array_index == 0:
                components = [group.find(curve.data_path, index=i) for i in range(4)]
                prior = None
                for keys in zip(*(c.keyframe_points for c in components)):
                    q = Quaternion(tuple(k.co.y for k in keys))
                    if prior and prior.dot(q) < 0:
                        q.negate()
                        for i, k in enumerate(keys):
                            k.co.y = q[i]
                    prior = q
        for key in curve.keyframe_points:
            key.interpolation = "BEZIER"
            key.handle_left_type = key.handle_right_type = "AUTO_CLAMPED"
        curve.update()
    scene.frame_start, scene.frame_end = map(int, action.frame_range)
    scene.frame_set(scene.frame_start)
    original = scene.name
    scene.name = action.name
    bpy.ops.export_scene.fbx(filepath=str(folder / (action.name + ".fbx")), use_selection=True,
        object_types={"ARMATURE"}, axis_forward="-Y", axis_up="Z", apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False, bake_anim=True,
        bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_step=1,
        bake_anim_simplify_factor=.045)
    scene.name = original

bpy.ops.object.select_all(action="DESELECT")
rig.hide_set(False)
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
hover = sample("AN_Lumenari_Hover_Polish")
idle = sample("AN_Lumenari_Idle_Polish")
ground_feet = {side: (bones["foot." + side].head.copy(),
                      bones["foot." + side].matrix.to_quaternion()) for side in ("R", "L")}
fast = new_action("FastFlight_V3")
for frame, label, accent in [(1,"COMPACT",0), (9,"SETTLE",-2), (22,"HOLD",1), (37,"",0)]:
    key_pose(fast, frame, label, hover, lambda: compact(accent))
finish(fast)
for side, sign in [("Left",-1),("Right",1)]:
    action = new_action("Turn" + side + "_V3")
    for frame, label, data in [(1,"RECOGNIZE",(0,0,0,0)), (4,"ANTICIPATE",(21,0,0,-2)),
                               (7,"STEP",(30,9,0,-1)), (10,"CONTACT",(21,0,0,2.5)),
                               (13,"FOLLOW",(14,0,6,1)), (17,"SETTLE",(0,0,0,0))]:
        key_pose(action, frame, label, idle, lambda: turn(sign, *data))
    finish(action)
select_action(fast)
scene.frame_start, scene.frame_end = map(int,fast.frame_range)
scene.frame_set(1)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(folder / "Source~" / "Lumenari_AnimationPolish_V3.blend"), compress=True)
print("R2A editable actions:", len(bpy.data.actions))
