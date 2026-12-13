"""Author motion on the existing 82-bone export rig. Run against the Phase 3 blend."""
import math
from pathlib import Path
import sys
import bpy
from mathutils import Quaternion, Vector

arguments = sys.argv[sys.argv.index("--") + 1:]
out, original = map(Path, arguments[:2])
selected = set(arguments[2:])
scene = bpy.context.scene
rig = scene.objects["Armature"]
bones = list(rig.pose.bones)
assert len(bones) == 82 and rig.pose.bones["staff"].parent.name == "hand.R"
with bpy.data.libraries.load(str(original)) as (source, destination):
    destination.actions = [name for name in ("UE5_Run", "UE5_Attack", "UE5_Die")
                           if name in source.actions and name not in bpy.data.actions]
assert all(name in bpy.data.actions for name in ("UE5_Run", "UE5_Attack", "UE5_Die"))
for action in destination.actions:
    action.use_fake_user = True

cape = [(b.name, *map(int, b.name.split("_")[1:])) for b in bones if b.name.startswith("cape_0")]
assert len(cape) == 20
axes = [Vector(v) for v in ((1,0,0),(0,1,0),(0,0,1))]

def assign(action):
    rig.animation_data.action = action
    if action.slots:
        rig.animation_data.action_slot = action.slots[0]

assign(bpy.data.actions["UE5_Idle"])
scene.frame_set(1)
world_rotation = {bone.name: bone.matrix.to_quaternion().inverted() for bone in bones}
pelvis = rig.pose.bones["pelvis"]
basis_space = (pelvis.parent.matrix @ pelvis.parent.bone.matrix_local.inverted() @ pelvis.bone.matrix_local).to_3x3().inverted()
root_basis = rig.pose.bones["root"].matrix_basis.copy()

def bend(name, x=0, y=0, z=0):
    bone = rig.pose.bones[name]
    for axis, degrees in zip(axes, (x,y,z)):
        if degrees:
            bone.rotation_quaternion = bone.rotation_quaternion @ Quaternion(world_rotation[name] @ axis, math.radians(degrees))

def lift(amount):
    pelvis.location += basis_space @ Vector((0,0,amount))

# Offset the timing from shoulder to hem, and stagger the five chains.
def mantle(t, pitch, lean, amplitude):
    for name, chain, link in cape:
        phase = (t - .045 * link - .034 * chain) % 1
        accents = [(0, -.35), (.17, .86), (.35, .43), (.53, -.52), (.74, .30), (.89, -.47), (1, -.35)]
        value = next(a+(b-a)*(q*q*(3-2*q)) for (t0,a),(t1,b) in zip(accents,accents[1:])
                     if t0 <= phase <= t1 for q in ((phase-t0)/(t1-t0),))
        bend(name, pitch * (.57 if link == 1 else .29) + amplitude*value*(.38+.14*link),
             lean * (.44 + .05*link) + value*(chain-3)*.62, (chain-3)*lean*.07)

directional = {
 "Hover": (0,0,0,0), "FlyForward": (-6,0,-13,4), "FlyBackward": (5,0,4,2.5),
 "FlyLeft": (0,-5,-4,3), "FlyRight": (-1,5,-5,3),
 "FlyUp": (-3,0,7,2.7), "FlyDown": (5,0,-12,3.2)
}
loops = {name + "_Polish": (name, 72) for name in directional}
loops.update({"Idle_Polish":("UE5_Idle",95), "Walk_Polish":("UE5_Idle",32),
              "Run_Polish":("UE5_Run",47), "FastDescent":("FlyDown",20)})
actions = {
 "Takeoff": ("UE5_Idle", 14, [(0,0,0,0,0),(.16,-5,5,12,1),(.40,11,-9,-12,5),(.68,5,-4,-17,4),(1,2,0,-4,3)]),
 "Landing": ("UE5_Idle", 11, [(0,8,-6,-17,4),(.19,-8,8,-19,-2),(.42,-4,4,9,-1),(.75,5,-2,3,0),(1,0,0,0,0)]),
 "IceBolt": ("UE5_Attack", 24, [(0,0,0,0,0),(.27,-4,2,3,0),(.55,0,0,-21,0),(.77,3,0,-16,0),(1,0,0,0,0)]),
 "FrostNova": ("UE5_Idle", 24, [(0,0,0,0,0),(.22,-9,-9,7,-2),(.43,-15,-18,15,-4),(.55,12,29,-21,1),(.76,5,20,-28,0),(1,0,0,0,0)]),
 "GlacialSpear": ("UE5_Attack", 24, [(0,-5,-5,6,0),(.22,-12,-12,15,0),(.41,-15,-17,-2,0),(.55,-7,6,-28,1),(.74,6,6,-21,0),(1,0,0,0,0)]),
 "GroundDodge": ("UE5_Idle", 6, [(0,0,0,0,0),(.16,-8,-4,11,-2),(.46,16,7,-22,-6),(.74,11,4,-14,-3),(1,0,0,0,0)]),
 "AirDodge": ("Hover", 6, [(0,0,0,0,0),(.16,-8,-8,9,1),(.46,11,12,-26,6),(.74,8,7,-19,3),(1,0,0,-3,0)])
}

def source_time(name, src, t):
    start, end = bpy.data.actions[src].frame_range
    if src == "UE5_Attack":
        return (34 + (64-34)*t/.55) if t <= .55 else (64 + (82-64)*(t-.55)/.45)
    if name in ("Walk_Polish","Takeoff","Landing","FrostNova","GroundDodge"):
        return start
    return start + (end-start)*t

def values(keys, t):
    for a,b in zip(keys,keys[1:]):
        if a[0] <= t <= b[0]:
            q = (t-a[0]) / (b[0]-a[0])
            q = q*q*(3-2*q)
            return tuple(x+(y-x)*q for x,y in zip(a[1:],b[1:]))
    return keys[-1][1:]

def apply_pose(name, source, t, keys):
    if keys:
        torso, opening, cloth, rise = values(keys,t)
        bend("spine_01", torso*.49)
        bend("chest", torso*.51, opening*.16, opening*.23)
        bend("head", -torso*.37, 0, -opening*.12)
        bend("upper_arm.L", -opening*.42, -opening, opening*.36)
        bend("forearm.L", opening*.39, 0, -opening*.48)
        if name == "FrostNova":
            # La mano libre abre la línea radial y el báculo queda como contrapeso.
            bend("upper_arm.L", opening*.18, opening*2.35, -opening*.35)
            bend("forearm.L", -opening*.20, -opening*.22, opening*.30)
        # Staff local transforms remain inherited from the source hand.
        bend("upper_arm.R", -opening*.17, opening*.22, -opening*.16)
        bend("forearm.R", opening*.34, 0, opening*.15)
        if name in ("Takeoff","Landing","GroundDodge","AirDodge","FrostNova"):
            for side, sign in (("L",-1),("R",1)):
                bend("thigh."+side, -rise*1.8+sign*opening*.14, sign*opening*.18)
                bend("shin."+side, rise*2.8)
            lift(rise)
        mantle(t, cloth, opening*.3, 3.1)
        return

    if source in directional:
        x,y,drag,amp = directional[source]
        bend("chest", x*.58, y, y*.36)
        bend("spine_02", x*.42, y*.41)
        bend("head", -x*.46, -y*.42, -y*.24)
        bend("upper_arm.L", x*.9, -abs(y)*1.6-3, y*.55)
        bend("forearm.L", -x*.55, 0, y*.4)
        mantle(t, drag, -y*1.35, amp+1.4)
        if name == "FastDescent":
            bend("spine_01", -11)
            bend("head", 6)
            bend("upper_arm.L", -14, -10, 8)
            bend("forearm.R", -8, 7)
            mantle(t, -28, -4, 4)
        return
    if name == "Walk_Polish":
        steps = [(0,-1,0),(.14,-.54,1.6),(.28,.32,3.2),(.47,1,.4),
                 (.59,.52,1.2),(.76,-.32,2.6),(.92,-.86,.45),(1,-1,0)]
        stride, bob = values(steps,t)
        lift(1.4+bob)
        for side, sign in (("L",-1),("R",1)):
            bend("thigh."+side, 11*stride*sign+4, sign*1.7)
            bend("shin."+side, -5 - max(0, stride*sign)*12)
            bend("foot."+side, -3+3*stride*sign)
        bend("chest", -2, 1.4*stride, 4*stride)
        bend("head", 1, -.6*stride, -1.4*stride)
        bend("upper_arm.L", 7*stride, -3)
        bend("upper_arm.R", -2.5*stride)
        mantle(t,-12,2.7*stride,5.5)
    elif name == "Run_Polish":
        bend("chest", -3)
        bend("head", 2)
        mantle(t,-19,0,5)
    else:
        lift(.75*values([(0,0),(.24,.8),(.62,-.3),(.81,.33),(1,0)],t)[0])
        bend("head", 0, 0, values([(0,0),(.22,-2.4),(.55,.9),(.78,1.6),(1,0)],t)[0])
        mantle(t,-2.8,0,2.1)

def make(name, source, count, keys=None):
    pose_frames = sorted({1, count+1, *(1+round(count*i/12) for i in range(1,12)),
                          *(1+round(count*p[0]) for p in keys or [])})
    poses = []
    for frame in pose_frames:
        t = (frame-1)/count
        sample_t = 0 if keys is None and frame == count+1 else t
        assign(bpy.data.actions[source])
        st = source_time(name,source,sample_t)
        scene.frame_set(int(st), subframe=st%1)
        apply_pose(name, source, sample_t, keys)
        rig.pose.bones["root"].matrix_basis = root_basis
        poses.append([b.matrix_basis.copy() for b in bones])
    if keys is None:
        assert all(a == b for a,b in zip(poses[0],poses[-1]))
    previous = bpy.data.actions.get("AN_Lumenari_" + name)
    if previous:
        bpy.data.actions.remove(previous)
    action = bpy.data.actions.new("AN_Lumenari_" + name)
    action.use_fake_user = True
    assign(action)
    for frame, pose in zip(pose_frames, poses):
        for bone, mat in zip(bones, pose):
            bone.matrix_basis = mat
            for prop in ("location","rotation_quaternion","scale"):
                bone.keyframe_insert(prop, frame=frame, group=bone.name)
    for layer in action.layers:
        for strip in layer.strips:
            for channels in strip.channelbags:
                for curve in channels.fcurves:
                    for point in curve.keyframe_points:
                        point.handle_left_type = point.handle_right_type = "AUTO_CLAMPED"
    scene.frame_start, scene.frame_end = 1, count+1
    scene.frame_set(1)
    old_name = scene.name
    scene.name = action.name
    bpy.ops.export_scene.fbx(filepath=str(out / (action.name + ".fbx")), use_selection=True,
        object_types={"ARMATURE"}, axis_forward="-Y", axis_up="Z", apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False, use_armature_deform_only=False,
        bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_step=1, bake_anim_simplify_factor=.045)
    scene.name = old_name

scene.render.fps = 24
scene.render.fps_base = 1
bpy.ops.object.select_all(action="DESELECT")
rig.hide_set(False)
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
for name,(source,count) in loops.items():
    if not selected or name in selected:
        make(name,source,count)
for name,(source,count,keys) in actions.items():
    if not selected or name in selected:
        make(name,source,count,keys)
assign(bpy.data.actions["AN_Lumenari_Hover_Polish"])
scene.frame_start, scene.frame_end = 1, 73
scene.frame_set(1)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(out / "Source~" / "Lumenari_AnimationPolish_V1.blend"), compress=True)
print("Polish complete:", len(selected) if selected else len(loops)+len(actions), "actions; original actions retained")
