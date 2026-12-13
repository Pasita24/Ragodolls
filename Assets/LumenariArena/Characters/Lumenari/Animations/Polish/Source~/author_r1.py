"""Author four local revisions from Lumenari_AnimationPolish_V1.blend."""
from pathlib import Path
from math import radians
import sys
import bpy
from mathutils import Vector, Quaternion

folder = Path(sys.argv[sys.argv.index("--") + 1]).resolve()
scene = bpy.context.scene
rig = scene.objects["Armature"]
assert len(rig.data.bones) == 82 and rig.pose.bones["staff"].parent.name == "hand.R"
axes = [Vector(v) for v in ((1,0,0),(0,1,0),(0,0,1))]
local = {pb.name: pb.bone.matrix_local.to_quaternion().inverted() for pb in rig.pose.bones}

# These are offsets in armature axes. Wrist offsets turn the held assembly;
# the staff and its crystal children's transforms are inherited unchanged.
flight_poses = {
    "FlyForward": {"spine_02":(-3,0,0), "chest":(-3,1,-4), "head":(4,-1,3),
        "clavicle.R":(5,-2,-9), "upper_arm.R":(20,-9,-12), "forearm.R":(-23,8,10), "hand.R":(10,1,-10),
        "clavicle.L":(-4,-3,7), "upper_arm.L":(-16,15,14), "forearm.L":(-9,-8,12), "hand.L":(5,3,-8)},
    "FlyLeft": {"spine_02":(-1,-6,0), "chest":(-1,-5,-7), "head":(1,10,-4),
        "clavicle.R":(2,1,-5), "upper_arm.R":(9,-17,-9), "forearm.R":(-10,17,10), "hand.R":(3,0,-11),
        "clavicle.L":(1,5,5), "upper_arm.L":(7,24,11), "forearm.L":(19,-7,-8), "hand.L":(-3,4,3)},
    "FlyRight": {"spine_02":(-2,7,2), "chest":(-1,6,8), "head":(2,-10,5),
        "clavicle.R":(6,-5,7), "upper_arm.R":(-8,-16,11), "forearm.R":(20,7,-9), "hand.R":(-9,4,11),
        "clavicle.L":(3,-2,-6), "upper_arm.L":(-6,18,-12), "forearm.L":(13,6,-10), "hand.L":(-5,-5,3)}
}
# Pose beats for a one-second source, retimed in Unity. Release: normalized .55.
# Each beat controls torso yaw, right shoulder/elbow/wrist, left counterweight, and gaze.
beats = [
    (1, "PREPARE",      4, (6,-4,-5),   (-9,2,9),    (3,0,-3),   (3,7,3),   (-2,3,2)),
    (5, "ANTICIPATION", -12,(-18,-12,5), (21,-4,-8),  (-8,8,4),   (10,18,-7), (-6,-4,-8)),
    (10,"CAST",         -9, (-10,15,-6), (28,9,13),   (-15,4,-8), (13,28,14), (-8,3,5)),
    (12,"",             -4, (-5,7,-4),   (16,3,9),    (-8,1,-4),  (10,22,9),  (-4,3,4)),
    (14,"RELEASE",       2, (2,-2,1),    (-2,0,3),    (1,1,1),    (4,12,-5),  (2,-1,-1)),
    (15,"",              3, (3,-2,0),    (-4,3,2),    (2,0,1),    (3,11,-5),  (2,-1,-2)),
    (17,"RECOIL",       -8, (-12,3,-8),  (20,-2,10),  (-10,1,-4), (9,18,4),   (-4,1,6)),
    (20,"RECOVERY",      5, (6,1,4),     (-6,-1,-4),  (3,0,2),    (3,9,2),    (1,1,-2)),
    (25,"",              0, (0,0,0),     (0,0,0),     (0,0,0),    (0,0,0),    (0,0,0)),
]

def assign(action):
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]

def channelbag(action):
    return action.layers[0].strips[0].channelbag(action.slots[0])

def offset(name, delta):
    q = Quaternion()
    for axis, degrees in zip(axes, delta):
        if degrees:
            q = q @ Quaternion(local[name] @ axis, radians(degrees))
    return q

def revise(source, target, samples, markers, flight):
    assign(source)
    batches = {}
    for frame, changes in samples:
        scene.frame_set(frame)
        for name, delta in changes.items():
            q = rig.pose.bones[name].rotation_quaternion.copy() @ offset(name, delta)
            prev = batches.get(name)
            if prev:
                q.make_compatible(prev[-1][1])
            if flight and frame == 73:
                q = prev[0][1].copy()
            batches.setdefault(name, []).append((frame,q))
    result = source.copy()
    result.name = target
    result.use_fake_user = True
    bag = channelbag(result)
    for name, keys in batches.items():
        path = rig.pose.bones[name].path_from_id("rotation_quaternion")
        for index in range(4):
            curve = bag.fcurves.find(path, index=index)
            assert curve, (name, index)
            curve.keyframe_points.clear()
            for frame, q in keys:
                key = curve.keyframe_points.insert(frame,q[index],options={"FAST"})
                key.interpolation = "BEZIER"
                key.handle_left_type = key.handle_right_type = "AUTO_CLAMPED"
            curve.update()
    for marker, frame in markers:
        result.pose_markers.new(marker).frame = frame
    return result

def export(action):
    assign(action)
    scene.frame_start, scene.frame_end = map(int,action.frame_range)
    scene.frame_set(scene.frame_start)
    old = scene.name
    scene.name = action.name
    bpy.ops.export_scene.fbx(filepath=str(folder / (action.name + ".fbx")), use_selection=True,
        object_types={"ARMATURE"}, axis_forward="-Y", axis_up="Z", apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False, use_armature_deform_only=False,
        bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_step=1, bake_anim_simplify_factor=.045)
    scene.name = old

bpy.ops.object.select_all(action="DESELECT")
rig.hide_set(False)
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
for name, offsets in flight_poses.items():
    source = bpy.data.actions["AN_Lumenari_" + name + "_Polish"]
    samples = [(f, {bone:tuple(d*weight for d in value) for bone,value in offsets.items()})
               for f,weight in ((1,.91),(7,.95),(15,1.01),(27,1.07),(38,.98),(49,.93),(63,1.025),(73,.91))]
    export(revise(source,"AN_Lumenari_" + name + "_V2",samples,[],True))

attack = []
for frame,label,turn,shoulder,elbow,wrist,free,gaze in beats:
    attack.append((frame, {"spine_01":(turn*.22,0,turn*.48), "spine_02":(turn*.13,turn*.23,0),
        "chest":(turn*.32,turn*.11,turn*.63), "head":gaze, "clavicle.R":tuple(x*.28 for x in shoulder),
        "upper_arm.R":shoulder,"forearm.R":elbow,"hand.R":wrist,
        "clavicle.L":tuple(x*.18 for x in free),"upper_arm.L":free,"forearm.L":(free[0]*1.32,-free[1]*.35,free[2]*.55),
        "hand.L":(free[0]*.5,0,-free[2]*.4)}))
bolt = revise(bpy.data.actions["AN_Lumenari_IceBolt"],"AN_Lumenari_IceBolt_V2",attack,
              [(label,frame) for frame,label,*_ in beats if label],False)
export(bolt)
assign(bolt)
scene.frame_set(10)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(folder / "Source~" / "Lumenari_AnimationPolish_V2.blend"), compress=True)
print("R1: four editable actions exported. Previous actions retained:", len(bpy.data.actions))
