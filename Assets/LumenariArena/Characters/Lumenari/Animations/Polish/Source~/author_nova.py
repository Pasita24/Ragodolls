"""Author Frost Nova V2 on V3 without changing the deform skeleton."""
from pathlib import Path
from math import radians
import bpy
from mathutils import Matrix, Vector, Quaternion

scene = bpy.context.scene
rig = scene.objects["Armature"]
bones = rig.pose.bones
folder = Path(bpy.data.filepath).parent.parent
source = bpy.data.actions["AN_Lumenari_Idle_Polish"]
def assign(action):
    rig.animation_data.action = action
    rig.animation_data.action_slot = action.slots[0]

assign(source)
scene.frame_set(1)
base = {b.name:b.matrix_basis.copy() for b in bones}
shaft = bpy.data.objects["Part_062_Asta_facetada"]
points = [shaft.matrix_world @ v.co for v in shaft.data.vertices]
# In rest pose the crystal is on the low-Z end. The high-Z ring is the butt.
bottom = max(p.z for p in points)
ring = [p for p in points if p.z >= bottom - .3]
base_rest = sum(ring,Vector()) / len(ring)
staff_rest = bones["staff"].bone.matrix_local
butt = staff_rest.inverted() @ base_rest
axis_local = staff_rest.to_3x3().inverted() @ Vector((0,0,-1))
right = bones["hand.R"]
right_base = right.matrix.to_quaternion()
staff_basis = right.matrix.inverted() @ bones["staff"].matrix
left_base = bones["hand.L"].matrix.to_quaternion()

def rotate(name, q):
    bone = bones[name]
    rotation = (q.to_matrix().to_4x4() @ bone.matrix)
    rotation.translation = bone.head
    bone.matrix = rotation
    bpy.context.view_layer.update()

def aim(name, direction):
    b = bones[name]
    rotate(name, (b.tail - b.head).rotation_difference(direction))

def reach(names, destination, pole):
    a,b = (bones[name] for name in names)
    start = a.head.copy()
    line = destination - start
    d = min(line.length, a.length+b.length-.05)
    line.normalize()
    pole = (pole - line * pole.dot(line)).normalized()
    along = (a.length**2 + d*d - b.length**2)/(2*d)
    joint = start + line*along + pole*(max(0,a.length**2-along**2)**.5)
    aim(a.name,joint-start)
    aim(b.name,start+line*d-b.head)

def world_orientation(name, q):
    rotate(name,q @ bones[name].matrix.to_quaternion().inverted())

target = bpy.data.objects.new("Nova_SecondaryGrip", None)
scene.collection.objects.link(target)
target.empty_display_type = "ARROWS"
target.empty_display_size = 9
target.parent = rig
target.parent_type = "BONE"
target.parent_bone = "staff"
bpy.context.view_layer.update()
# Position comes from a fixed offset on the shaft. Left wrist pin is on the near side.
target.matrix_world = bones["staff"].matrix @ Matrix.Translation(butt + axis_local*72 + Vector((-3,0,0)))
target.rotation_mode = "QUATERNION"
target.rotation_quaternion = (target.matrix_world.to_quaternion().inverted() @ left_base)
# Custom controls are scene objects, excluded from the Armature-only export.
ik = bones["forearm.L"].constraints.new("IK")
ik.name = "Nova • secondary grip"
ik.target = target
ik.chain_count = 2
ik.use_stretch = False
wrist = bones["hand.L"].constraints.new("COPY_ROTATION")
wrist.name = "Nova • secondary wrist"
wrist.target = target
wrist.target_space = wrist.owner_space = "WORLD"
ik.influence = wrist.influence = 0
action = bpy.data.actions.new("AN_Lumenari_FrostNova_V2")
action.use_fake_user = True
rig.animation_data.action = action
rig.animation_data.action_slot = action.slots.new("OBJECT", rig.name)
X,Y,Z = (Vector(v) for v in ((1,0,0),(0,1,0),(0,0,1)))
ground_feet = {side:(bones["foot."+side].head.copy(),bones["foot."+side].matrix.to_quaternion()) for side in ("L","R")}

# Frame, marker, pelvis xyz, torso pitch/yaw, staff axis & bottom, grip, cloth accent.
poses = [
 (1,"READY",        (0,0,0),    (0,0),    None,None,0,0),
 (6,"GRIP",         (-2,0,-4),  (-3,12),  (.04,.08,1),(-4,21,22),1,2),
 (13,"ANTICIPATION",(-4,-3,-5), (13,-24), (.22,-.63,1),(-7,22,52),1,-10),
 (17,"CHARGE",      (-3,-3,-6), (16,-16), (.19,-.57,1),(-6,23,50),1,-13),
 (20,"",            (1,1,-7),   (-1,-7),  (.03,-.04,1),(-2,25,29),1,-2),
 (23,"IMPACT",      (1,8,-22),  (-25,9),  (.07,-.20,1),(-2,25,-3.4),1,10),
 (25,"ABSORPTION",  (1,8,-24),  (-31,13), (.07,-.20,1),(-2,25,-3.4),1,19),
 (28,"",            (1,4,-13),  (-18,6),  (.04,-.12,1),(-1,26,4),.92,16),
 (33,"RECOVERY",    (0,1,-7),   (-6,-3),  (.06,.13,1),(11,25,21),.3,7),
 (41,"",            (0,0,0),    (0,0),    None,None,0,0),
]
def pose(shift, torso, axis, point, grip, flair):
    pelvis = bones["pelvis"]
    mat = pelvis.matrix.copy()
    mat.translation += Vector(shift)
    pelvis.matrix = mat
    bpy.context.view_layer.update()
    pitch,yaw = torso
    for name,p,y in (("pelvis",.37,.30),("spine_01",.26,.24),("chest",.37,.46),("head",-.41,.20)):
        rotate(name,Quaternion(X,radians(pitch*p)) @ Quaternion(Z,radians(yaw*y)))
    if axis is None:
        return
    for side, sign in (("L",-1),("R",1)):
        position,rotation = ground_feet[side]
        offset = Vector((sign*3.6,sign*-2.7,0)) * min(1,abs(shift[2])/6)
        reach(("thigh."+side,"shin."+side),position+offset,Vector((sign*.12,1,0)))
        world_orientation("foot."+side,rotation)

    original_axis = right_base @ (staff_basis.to_3x3() @ axis_local)
    q = original_axis.rotation_difference(Vector(axis)) @ right_base
    wrist_location = Vector(point) - q @ (staff_basis @ butt)
    reach(("upper_arm.R","forearm.R"),wrist_location,Vector((1,-.25,-.65)))
    world_orientation("hand.R",q)
    for chain in range(1,6):
        for link in range(1,5):
            name = f"cape_{chain:02}_{link:02}"
            # World axis adds a broad panel shape with progressively delayed hem.
            amp = flair * (.14 + link*.08)
            rotate(name,Quaternion(X,radians(amp)) @ Quaternion(Y,radians((chain-3)*flair*.035)))
    if grip:
        # Pre-position the elbow and wrist near the target before handing over to IK.
        goal = target.matrix_world.translation.copy()
        reach(("upper_arm.L","forearm.L"),goal,Vector((-.85,.12,-1)))
        world_orientation("hand.L",target.matrix_world.to_quaternion())

for frame,label,shift,torso,axis,point,grip,flair in poses:
    scene.frame_set(frame)
    ik.influence = wrist.influence = 0
    for b in bones:
        b.matrix_basis = base[b.name]
    bpy.context.view_layer.update()
    pose(shift,torso,axis,point,grip,flair)
    for b in bones:
        b.keyframe_insert("rotation_quaternion",frame=frame,group=b.name)
        if b.name=="pelvis" or frame==1:
            b.keyframe_insert("location",frame=frame,group=b.name)
            b.keyframe_insert("scale",frame=frame,group=b.name)
    for constraint in (ik,wrist):
        constraint.influence = grip
        constraint.keyframe_insert("influence",frame=frame,group="Nova Secondary Grip")
    if label:
        action.pose_markers.new(label).frame = frame

curves = action.layers[0].strips[0].channelbag(action.slots[0]).fcurves
for curve in curves:
    if curve.data_path.endswith("rotation_quaternion") and curve.array_index==0:
        channel = [curves.find(curve.data_path,index=i) for i in range(4)]
        last = None
        for points in zip(*(c.keyframe_points for c in channel)):
            q = Quaternion(tuple(k.co.y for k in points))
            if last and last.dot(q)<0:
                q.negate()
                for i,k in enumerate(points):
                    k.co.y = q[i]
            last = q
    for k in curve.keyframe_points:
        k.interpolation = "BEZIER"
        k.handle_left_type = k.handle_right_type = "AUTO_CLAMPED"
    curve.update()

# Ensure V3's other Actions are completely unaffected by the new constraints.
for constraint in (ik,wrist):
    constraint.influence = 0
    # Runtime influence is evaluated only by this Action. Zero is the unanimated default.
scene.frame_start,scene.frame_end = 1,41
for frame in (6,13,17,23,25,28):
    scene.frame_set(frame)
    evaluated = rig.evaluated_get(bpy.context.evaluated_depsgraph_get())
    print("NOVA POSE",frame,"contact",(evaluated.pose.bones["staff"].matrix @ butt).z,
          "secondary wrist error",(evaluated.pose.bones["hand.L"].head-target.matrix_world.translation).length)
scene.frame_set(23)
bpy.ops.object.select_all(action="DESELECT")
rig.hide_set(False)
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(folder / "Source~" / "Lumenari_AnimationPolish_V4.blend"),compress=True)
scene.frame_set(1)
scene.name = action.name
bpy.ops.export_scene.fbx(filepath=str(folder / (action.name+".fbx")),use_selection=True,
    object_types={"ARMATURE"},axis_forward="-Y",axis_up="Z",apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_UNITS",add_leaf_bones=False,bake_anim=True,
    bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,bake_anim_step=1,
    bake_anim_simplify_factor=.02)
print("NOVA BASE LOCAL",tuple(butt))
