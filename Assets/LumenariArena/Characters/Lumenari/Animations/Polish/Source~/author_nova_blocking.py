"""Build the isolated, editable Nova blocking scene. The V4 scene remains intact."""
from math import radians, pi
from pathlib import Path
import os
import bpy
from mathutils import Matrix, Quaternion, Vector

folder = Path(bpy.data.filepath).parent
original = bpy.context.scene
deform = original.objects["Armature"]
preview = bpy.data.scenes.new("Frost Nova | Blocking")
bpy.context.window.scene = preview
preview.render.fps = 24
original.frame_set(23)
# Freeze the new preview rig at Idle without touching the V4 action assignment.
rig = deform.copy()
rig.name = "Nova_Deform_Preview"
preview.collection.objects.link(rig)
idle = bpy.data.actions["AN_Lumenari_Idle_Polish"]
rig.animation_data_clear()
rig.animation_data_create()
rig.animation_data.action = idle
rig.animation_data.action_slot = idle.slots[0]
for bone in rig.pose.bones:
    for constraint in list(bone.constraints):
        bone.constraints.remove(constraint)
preview.frame_set(2)
preview.frame_set(1)
bpy.context.view_layer.update()
evaluated = rig.evaluated_get(bpy.context.evaluated_depsgraph_get())
base = {b.name:b.matrix_basis.copy() for b in evaluated.pose.bones}
initial = {b.name:b.matrix.copy() for b in evaluated.pose.bones}
print("BIND",[(n,tuple(initial[n].translation)) for n in ("pelvis","chest","staff","thigh.L")])
rig.animation_data_clear()
for bone in rig.pose.bones:
    bone.matrix_basis = base[bone.name]
rig.hide_select = True
# Keep identical mesh datablocks and weight groups; redirect only preview modifiers.
for obj in original.objects:
    if obj.type != "MESH":
        continue
    copy = obj.copy()
    copy.name = "Nova " + obj.name
    preview.collection.objects.link(copy)
    world = obj.matrix_world.copy()
    if copy.parent == deform:
        copy.parent = rig
    copy.matrix_world = world
    for modifier in copy.modifiers:
        if modifier.type == "ARMATURE" and modifier.object == deform:
            modifier.object = rig
    # Review colours distinguish arms, knees and cloth in Workbench.
    number = int(obj.name.split("_")[1])
    if number in (1, 82):
        color = (.29,.32,.40)
    elif number in (83,84):
        color = (.18,.34,.51)
    elif number in (8,12):
        color = (.26,.34,.53)
    elif number in (9,10,11,13,14,15,16,31,32,33,34,35,36):
        color = (.74,.57,.29)
    elif 62 <= number <= 77:
        color = (.50,.34,.21)
    elif 78 <= number <= 81:
        color = (.30,.74,.93)
    elif number in (5,6,7):
        color = (.73,.79,.91)
    elif number in (2,3,4):
        color = (.25,.26,.32)
    else:
        color = (.18,.24,.36)
    copy.color = (*color,1)

X,Y,Z = (Vector(v) for v in ((1,0,0),(0,1,0),(0,0,1)))
def point(location):
    matrix = Matrix.Identity(4)
    matrix.translation = Vector(location)
    return matrix

data = bpy.data.armatures.new("Nova Controls")
controls = bpy.data.objects.new("Nova Controls", data)
preview.collection.objects.link(controls)
bpy.context.view_layer.objects.active = controls
controls.select_set(True)
controls.show_in_front = True
bpy.ops.object.mode_set(mode="EDIT")
specs = {}
def control(name, matrix, parent=None, group="Body", size=9):
    bone = data.edit_bones.new(name)
    bone.head = matrix.translation
    bone.tail = bone.head + matrix.to_quaternion() @ Y * size
    bone.align_roll(matrix.to_quaternion() @ Z)
    bone.use_deform = False
    if parent:
        bone.parent = data.edit_bones[parent]
    specs[name] = (group,size)

control("CTRL_Master",point((0,0,0)),size=24)
control("CTRL_Pelvis",initial["pelvis"],"CTRL_Master",size=15)
control("CTRL_Chest",initial["chest"],"CTRL_Pelvis",size=17)
control("CTRL_Head",initial["head"],"CTRL_Chest",size=11)
control("CTRL_Staff",initial["staff"],"CTRL_Master","Staff",16)
control("GRIP_Right",initial["hand.R"],"CTRL_Staff","Grip offsets",6)

shaft = original.objects["Part_062_Asta_facetada"]
vertices = [shaft.matrix_world @ v.co for v in shaft.data.vertices]
highest = max(v.z for v in vertices)
ring = [v for v in vertices if v.z > highest-.3]
staff_rest = rig.data.bones["staff"].matrix_local
butt = staff_rest.inverted() @ (sum(ring,Vector())/len(ring))
staff_axis = staff_rest.to_3x3().inverted() @ -Z
# Left wrist sits above the right grip and to the left of the shaft.
left = initial["hand.L"].copy()
left.translation = initial["staff"] @ (butt + staff_axis*104) + Vector((-7,-3,0))
control("GRIP_Left",left,"CTRL_Staff","Grip offsets",6)
left_free = left.copy()
left_free.translation = Vector((-31,19,87))
control("CTRL_Hand_IK_L",left_free,"CTRL_Master","Arms",8)
control("MCH_Hand_L",left_free,"CTRL_Master","Mechanism",6)
for side,sign in (("L",-1),("R",1)):
    control("CTRL_Clavicle_"+side,initial["clavicle."+side],"CTRL_Chest","Arms",8)
    control("CTRL_ElbowPole_"+side,point((sign*60,17,96)),"CTRL_Master","Arms",7)
    control("CTRL_Foot_IK_"+side,initial["foot."+side],"CTRL_Master","Feet",9)
    control("CTRL_KneePole_"+side,point((sign*22,53,33)),"CTRL_Master","Feet",7)
    control("CTRL_Sleeve_"+side,point((sign*38,2,108)),"CTRL_Master","Cloth",8)
control("CTRL_CapeMantle",point((0,-20,112)),"CTRL_Master","Cloth",11)
control("CTRL_CapeHem",point((0,-30,42)),"CTRL_Master","Cloth",13)
bpy.ops.object.mode_set(mode="OBJECT")

colors = {"Body":"THEME04","Staff":"THEME03","Grip offsets":"THEME09","Arms":"THEME02","Feet":"THEME05","Cloth":"THEME06","Mechanism":"DEFAULT"}
shapes = bpy.data.collections.new("Hidden shape library")
preview.collection.children.link(shapes)
shapes.hide_render = True
shapes.hide_viewport = True
def shape(name, coords, edges):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(coords,edges,[])
    obj = bpy.data.objects.new(name,mesh)
    shapes.objects.link(obj)
    return obj
ring_shape = shape("Control ring",[(.72,0,0),(.5,0,.5),(0,0,.72),(-.5,0,.5),(-.72,0,0),(-.5,0,-.5),(0,0,-.72),(.5,0,-.5)],[(i,(i+1)%8) for i in range(8)])
diamond = shape("Control diamond",[(0,.55,0),(.5,0,0),(0,-.55,0),(-.5,0,0),(0,0,.5),(0,0,-.5)],[(i,j) for i in (0,2) for j in (1,3,4,5)])
staff_shape = shape("Staff control",[(u,v,0) for u,v in ((-.55,-.65),(.55,-.65),(.55,.65),(-.55,.65))],[(0,1),(1,2),(2,3),(3,0)])
for group,color in colors.items():
    collection = data.collections.new(group)
    collection.is_visible = group != "Mechanism"
    for name,(category,size) in specs.items():
        if category != group:
            continue
        pb = controls.pose.bones[name]
        pb.rotation_mode = "QUATERNION"
        collection.assign(pb)
        pb.color.palette = color
        pb.custom_shape = diamond if "Pole" in name or name.startswith("GRIP") else staff_shape if name=="CTRL_Staff" else ring_shape
        if "Pole" in name:
            pb.lock_rotation = (True,)*3
        pb.lock_scale = (True,)*3

def copy_transforms(owner, source, kind="COPY_TRANSFORMS", local=False):
    c = owner.constraints.new(kind)
    c.target = controls
    c.subtarget = source
    c.owner_space = c.target_space = "LOCAL" if local else "WORLD"
    return c

bones = rig.pose.bones
for target in ("pelvis","chest","head","clavicle.L","clavicle.R"):
    copy_transforms(bones[target],"CTRL_"+target.title().replace(".","_"))
for side in ("L","R"):
    foot = "CTRL_Foot_IK_"+side
    copy_transforms(bones["foot."+side],foot,"COPY_ROTATION")
    for suffix in (f"sleeve_03.{side}",f"sleeve_15.{side}"):
        c = copy_transforms(bones[suffix],"CTRL_Sleeve_"+side,"COPY_ROTATION",True)
        c.mix_mode = "AFTER"
        c.influence = .60
for name in ("mantle",) + tuple(f"cape_{i:02}_03" for i in range(1,6)):
    c = copy_transforms(bones[name],"CTRL_CapeMantle" if name=="mantle" else "CTRL_CapeHem","COPY_ROTATION",True)
    c.mix_mode = "AFTER"
    c.influence = .44

staff = controls.pose.bones["CTRL_Staff"]
staff["Grip L"] = 0.
staff.id_properties_ui("Grip L").update(min=0,max=1,description="0 = mano libre; 1 = agarre secundario sobre el asta")
helper = controls.pose.bones["MCH_Hand_L"]
copy_transforms(helper,"CTRL_Hand_IK_L")
blend = copy_transforms(helper,"GRIP_Left")
driver = blend.driver_add("influence").driver
driver.type = "AVERAGE"
variable = driver.variables.new()
variable.name = "grip"
variable.type = "SINGLE_PROP"
variable.targets[0].id = controls
variable.targets[0].data_path = 'pose.bones["CTRL_Staff"]["Grip L"]'

chains = []
for side in ("L","R"):
    for limb,end,tip,pole,target,first in (
        ("arm","forearm","hand","ElbowPole","MCH_Hand_L" if side=="L" else "GRIP_Right","upper_arm"),
        ("leg","shin","foot","KneePole","CTRL_Foot_IK_"+side,"thigh"),
    ):
        pb = bones[end+"."+side]
        c = pb.constraints.new("IK")
        c.name = "Nova "+limb+" "+side
        c.target = controls
        c.subtarget = target
        c.pole_target = controls
        c.pole_subtarget = "CTRL_"+pole+"_"+side
        c.chain_count = 2
        c.use_stretch = False
        if limb=="arm":
            copy_transforms(bones[tip+"."+side],target,"COPY_ROTATION")
        chains.append((pb,c,target,c.pole_subtarget,first+"."+side))

def refresh():
    bpy.context.view_layer.update()

def matrix_of(name):
    return controls.pose.bones[name].matrix.copy()
def set_control(name, matrix):
    controls.pose.bones[name].matrix = matrix
    refresh()
def offset(name, pos=(0,0,0), angles=(0,0,0)):
    m = matrix_of(name)
    location = m.translation.copy() + Vector(pos)
    for axis,angle in zip((X,Y,Z),angles):
        m = Quaternion(axis,radians(angle)).to_matrix().to_4x4() @ m
    m.translation = location
    set_control(name,m)

# Choose the pole offset that makes the bend face its actual pole, accounting for bone roll.
refresh()
for joint,constraint,target,pole,root in chains:
    def score(angle):
        constraint.pole_angle = angle
        refresh()
        start = bones[root].head
        axis = (matrix_of(target).translation-start).normalized()
        k = joint.head-start
        p = matrix_of(pole).translation-start
        return (k-axis*k.dot(axis)).normalized().dot((p-axis*p.dot(axis)).normalized())
    best = max(((-pi + i*pi/12 for i in range(25))),key=score)
    constraint.pole_angle = max((max(-pi,min(pi,best+i*pi/120)) for i in range(-10,11)),key=score)
    print("POLE",joint.name,round(constraint.pole_angle,2))

# Frames intentionally separate the held charge from the three-frame strike.
# All actor values below drive controls, and each pose can be overwritten in Blender.
beats = [
 (1,"READY",        (0,0,0),   (0,0,0),    None, None,      0, (-31,19,87), 0),
 (4,"GRIP",         (0,0,-1),  (-1,0,6),   (0,.02,1),(4,27,16), 1, None, 0),
 (7,"ANTICIPATION", (-2,-2,-4),(6,0,-10),  (-.17,-.18,1),(3,30,30),1,None,-4),
 (11,"LIFT",        (-1,-4,2), (9,0,-8),   (.06,.05,1),(-5,23,49),1,None,-8),
 (15,"CHARGE",      (-1,-3,0), (10,-3,-14), (-.16,.065,1),(1,23,46),1,None,-11),
 (19,"STRIKE",      (0,2,-3),  (-9,0,5),   (.04,.075,1),(4,31,29),1,None,5),
 (22,"IMPACT",      (1,1,-1.6),  (-18,0,9),  (.055,-.12,1),(2,39,0),1,None,13),
 (25,"ABSORPTION",  (1,1.5,-2.2),  (-21,-4,8), (.06,-.13,1),(2,40,0),1,None,22),
 (32,"RECOVERY",    (0,0,0),   (0,0,0),    None,None,0,(-31,19,87),3),
]
action = bpy.data.actions.new("AN_Lumenari_FrostNova_V3_Blocking")
action.use_fake_user = True
controls.animation_data_create()
controls.animation_data.action = action
controls.animation_data.action_slot = action.slots.new("OBJECT",controls.name)
preview.frame_start,preview.frame_end = 1,32

for frame,label,pelvis,chest,axis,staff_butt,grip,free,cloth in beats:
    preview.frame_set(frame)
    for pb in controls.pose.bones:
        pb.matrix_basis = Matrix.Identity(4)
    staff["Grip L"] = float(grip)
    refresh()
    offset("CTRL_Pelvis",pelvis,(chest[0]*.17,0,0))
    offset("CTRL_Chest",angles=chest)
    offset("CTRL_Head",angles=(-chest[0]*.42,0,-chest[2]*.40))
    if axis:
        m = initial["staff"].copy()
        direction = m.to_3x3() @ staff_axis
        m = direction.rotation_difference(Vector(axis)).to_matrix().to_4x4() @ m
        m.translation = Vector(staff_butt) - m.to_3x3() @ butt
        set_control("CTRL_Staff", m)
        high = label in {"LIFT","CHARGE"}
        offset("CTRL_Clavicle_R",(0,1,3 if high else 0),(-6 if high else 0,0,-4))
        offset("CTRL_Clavicle_L",(1,3,5 if high else 0),(-6 if high else 0,0,5))
    if free:
        m = matrix_of("CTRL_Hand_IK_L")
        m.translation = Vector(free)
        set_control("CTRL_Hand_IK_L",m)
    if label not in {"READY","RECOVERY"}:
        offset("CTRL_Foot_IK_L",(-4,1,0), (0,0,8))
        offset("CTRL_Foot_IK_R",(3,-1,0), (0,0,-6))
        offset("CTRL_ElbowPole_L",(-2,6,7 if label=="LIFT" else 0))
        offset("CTRL_ElbowPole_R",(1,3,7 if label=="LIFT" else 0))
    offset("CTRL_CapeMantle",angles=(cloth*.40,0,cloth*.11))
    offset("CTRL_CapeHem",angles=(cloth*.75,0,cloth*.19))
    offset("CTRL_Sleeve_L",angles=(cloth*.11,0,cloth*.09))
    offset("CTRL_Sleeve_R",angles=(-cloth*.11,0,cloth*.09))
    for pb in controls.pose.bones:
        if pb.name.startswith("MCH_") or pb.name.startswith("GRIP_"):
            continue
        pb.keyframe_insert("location",frame=frame,group=pb.name)
        pb.keyframe_insert("rotation_quaternion",frame=frame,group=pb.name)
    staff.keyframe_insert('["Grip L"]',frame=frame,group=staff.name)
    action.pose_markers.new(label).frame = frame

for curve in action.layers[0].strips[0].channelbag(action.slots[0]).fcurves:
    for key in curve.keyframe_points:
        key.interpolation = "CONSTANT"
    curve.update()
for frame,label,*_ in beats:
    preview.frame_set(frame)
    refresh()
    print("POSE",label,"butt",round((bones["staff"].matrix@butt).z,2),
          "grip",*(round((bones["hand."+s].head-matrix_of(t).translation).length,2)
                   for s,t in (("R","GRIP_Right"),("L","MCH_Hand_L"))))

# Review studio with a neutral floor; no VFX or mesh visibility changes.
mesh = bpy.data.meshes.new("Blocking Floor")
mesh.from_pydata([(-400,-400,0),(400,-400,0),(400,400,0),(-400,400,0)],[],[(0,1,2,3)])
floor = bpy.data.objects.new("Blocking Floor",mesh)
preview.collection.objects.link(floor)
floor.color = (.26,.29,.34,1)
camera = bpy.data.objects.new("Blocking Camera",bpy.data.cameras.new("Blocking Camera"))
preview.collection.objects.link(camera)
preview.camera = camera
camera.data.type = "ORTHO"
camera.data.ortho_scale = 255
camera.data.clip_end = 1500
def view(location):
    camera.location = location
    camera.rotation_euler = (Vector((0,11,100))-camera.location).to_track_quat("-Z","Y").to_euler()
view((-225,365,180))
preview.render.engine = "BLENDER_WORKBENCH"
preview.render.resolution_x,preview.render.resolution_y = 540,600
preview.render.resolution_percentage = 100
shading = preview.display.shading
shading.light = "STUDIO"
shading.color_type = "OBJECT"
shading.show_shadows = True
shading.show_cavity = True
shading.cavity_type = "BOTH"
shading.show_object_outline = True
shading.background_type = "WORLD"

preview.frame_set(15)
bpy.context.view_layer.objects.active = controls
bpy.ops.object.mode_set(mode="POSE")
for b in controls.data.bones:
    b.select = b.name=="CTRL_Staff"
controls.data.bones.active = controls.data.bones["CTRL_Staff"]
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=="VIEW_3D":
            space = area.spaces.active
            space.clip_end = 1600
            space.region_3d.view_location = Vector((0,14,100))
            space.region_3d.view_distance = 375
            space.region_3d.view_rotation = camera.rotation_euler.to_quaternion()
            space.shading.color_type = "OBJECT"
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(folder/"Lumenari_AnimationPolish_V5.blend"),compress=True)

if os.environ.get("NOVA_BLOCKING_RENDER"):
    output = Path(os.environ["NOVA_BLOCKING_RENDER"])
    output.mkdir(parents=True,exist_ok=True)
    for frame,label,*_ in beats:
        preview.frame_set(frame)
        for angle,position in [("Review",(-225,365,180)),("Side",(-430,24,140))]:
            if angle=="Side" and label not in {"GRIP","LIFT","CHARGE","IMPACT"}:
                continue
            view(position)
            preview.render.filepath = str(output/f"{frame:02}_{label}_{angle}.png")
            bpy.ops.render.render(write_still=True)
