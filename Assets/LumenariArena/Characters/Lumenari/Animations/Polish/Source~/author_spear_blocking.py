"""Glacial Spear pose blocking on the editable Nova rig from V6."""
from pathlib import Path
from math import radians
import os
import bpy
from mathutils import Matrix, Quaternion, Vector
from mathutils.bvhtree import BVHTree

scene = bpy.context.scene
controls = scene.objects["Nova Controls"]
rig = scene.objects["Nova_Deform_Preview"]
bones = controls.pose.bones
folder = Path(bpy.data.filepath).parent
staff = bones["CTRL_Staff"]
grip = bones["GRIP_Left"]
free = bones["CTRL_Hand_IK_L"]
X, Y, Z = (Vector(v) for v in ((1, 0, 0), (0, 1, 0), (0, 0, 1)))

def refresh():
    controls.update_tag()
    bpy.context.view_layer.update()

def set_control(name, matrix):
    bones[name].matrix = matrix
    refresh()

def offset(name, translation=(0, 0, 0), angles=(0, 0, 0)):
    original = bones[name].matrix.copy()
    matrix = original.copy()
    for axis, angle in zip((X, Y, Z), angles):
        matrix = Quaternion(axis, radians(angle)).to_matrix().to_4x4() @ matrix
    matrix.translation = original.translation + Vector(translation)
    set_control(name, matrix)

scene.frame_set(1)
refresh()
neutral = {bone.name: bone.matrix_basis.copy() for bone in bones}
staff_neutral = staff.matrix.copy()
staff_axis = rig.data.bones["staff"].matrix_local.to_3x3().inverted() @ -Z

action = bpy.data.actions.new("AN_Lumenari_GlacialSpear_V2_Blocking")
action.use_fake_user = True
controls.animation_data.action = action
controls.animation_data.action_slot = action.slots.new("OBJECT", controls.name)

# Staff pivots are measured at the dominant grip; +Y is forward.
# Limiting pelvis drop keeps the existing thigh-weighted tunic clear.
# Frame/name, pelvis position, chest angles, staff position, staff axis, shoulder, cape near/tip.
poses = [
    (1, "READY",        (0,0,0),      (0,0,0),     None,        None,             0,  0, 0),
    (5, "GRIP",         (1,-1,-.4),   (1,0,-9),    (26,23,99),  (-.21,.31,1),    2, -2, -1),
    (8, "ANTICIPATION", (1,-4,-.7),   (6,-3,-22),  (28,20,95),  (-.48,.68,.72),  4, -8, -3),
    (12,"AIM",          (0,-2,-.4),   (-1,0,-13),  (28,22,103), (-.58,1,.14),     5, -6, -7),
    (16,"CHARGE",       (1,-4,-1.3),  (5,-4,-19),  (29,21,100), (-.60,1,.22),     5, -11,-9),
    (20,"RELEASE",      (0,5,-.7),    (-11,1,-5),  (28,25,103), (-.55,1,.045),    8,  4,-5),
    (21,"RECOIL",       (0,-4,-.8),   (17,-5,-17), (27,17,104), (-.62,1,.28),     2, -15,12),
    (22,"ABSORPTION",   (1,-1,-1.4),  (9,-3,-9),   (30,19,102), (-.64,1,.29),     3, -5,19),
    (24,"RECOVERY",     (0,0,0),      (0,0,0),     None,        None,             0,  1, 2),
]

def pose_staff(position, trajectory):
    m = staff_neutral.copy()
    q = (m.to_3x3() @ staff_axis).rotation_difference(Vector(trajectory))
    m = q.to_matrix().to_4x4() @ m
    m.translation = position
    set_control("CTRL_Staff",m)

for frame, label, pelvis, chest, position, trajectory, shoulder, near, hem in poses:
    scene.frame_set(frame)
    for bone in bones:
        bone.matrix_basis = neutral[bone.name]
    staff["Grip L"] = float(position is not None)
    refresh()
    offset("CTRL_Pelvis",pelvis,(chest[0]*.16,0,chest[2]*.15))
    offset("CTRL_Chest",angles=chest)
    focus = 27 if label in {"AIM","CHARGE","RELEASE","RECOIL","ABSORPTION"} else 12 if label in {"GRIP","ANTICIPATION"} else 0
    offset("CTRL_Head",angles=(-chest[0]*.48,0,-chest[2]*1.12+focus))
    if position is not None:
        pose_staff(Vector(position),trajectory)
        offset("CTRL_Clavicle_L",(4,shoulder+4,1),(-3,0,5))
        offset("CTRL_Clavicle_R",(-1,shoulder*.54,0),(-2,0,-4))
        offset("CTRL_ElbowPole_L",(-3,8,-3))
        offset("CTRL_ElbowPole_R",(3,7,-1))
        offset("CTRL_Foot_IK_L",(-5,5,0),(0,0,9))
        offset("CTRL_Foot_IK_R",(3,-5,0),(0,0,-10))
        # Keep the free target coincident for future space-switch breakdowns.
        set_control(free.name,grip.matrix.copy())
    offset("CTRL_CapeMantle",angles=(near*.55,0,near*.19))
    offset("CTRL_CapeHem",angles=(hem*.6,0,hem*.25))
    offset("CTRL_Sleeve_L",angles=(near*.14,0,hem*.1))
    offset("CTRL_Sleeve_R",angles=(-near*.11,0,hem*.08))
    for bone in bones:
        if bone.name.startswith("MCH_") or bone.name=="GRIP_Right":
            continue
        bone.keyframe_insert("location",frame=frame,group=bone.name)
        bone.keyframe_insert("rotation_quaternion",frame=frame,group=bone.name)
    staff.keyframe_insert('["Grip L"]',frame=frame,group=staff.name)
    action.pose_markers.new(label).frame=frame

for curve in action.layers[0].strips[0].channelbag(action.slots[0]).fcurves:
    for key in curve.keyframe_points:
        key.interpolation="CONSTANT"
    curve.update()
scene.frame_start,scene.frame_end=1,24

def tree(items,graph,region=None):
    coordinates,faces=[],[]
    for obj in items:
        eval_obj=obj.evaluated_get(graph)
        mesh=eval_obj.to_mesh()
        vertices=[eval_obj.matrix_world@vertex.co for vertex in mesh.vertices]
        start=len(coordinates)
        coordinates.extend(vertices)
        faces.extend(tuple(start+i for i in p.vertices) for p in mesh.polygons
                     if region is None or all(region(vertices[i]) for i in p.vertices))
        eval_obj.to_mesh_clear()
    return BVHTree.FromPolygons(coordinates,faces)

def parts(numbers):
    return [o for o in scene.objects if o.name.startswith(tuple(f"Nova Part_{i:03}_" for i in numbers))]

for frame,label,*_ in poses:
    scene.frame_set(frame)
    refresh()
    graph=bpy.context.evaluated_depsgraph_get()
    staff_mesh=tree(parts(range(62,82)),graph)
    head=bool(staff_mesh.overlap(tree(parts([0]),graph)))
    fabric=bool(staff_mesh.overlap(tree(parts([8,12,30]),graph)))
    palms=tuple(round((rig.pose.bones["hand."+side].head-bones[goal].head).length,2)
                for side,goal in (("R","GRIP_Right"),("L","MCH_Hand_L")))
    # Compare each pose against the original garments in the render; count only
    # shaft/head hits here as layered cuffs/tunic intentionally contact other shells.
    print("SPEAR",label,"head",head,"staff/fabric",fabric,"wrists",palms)

scene.frame_set(16)
refresh()
for bone in controls.data.bones:
    bone.select=bone.name=="CTRL_Staff"
controls.data.bones.active=controls.data.bones["CTRL_Staff"]
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(folder/"Lumenari_AnimationPolish_V7.blend"),compress=True)

if os.environ.get("SPEAR_REVIEW_RENDER"):
    output=Path(os.environ["SPEAR_REVIEW_RENDER"])
    output.mkdir(parents=True,exist_ok=True)
    scene.render.resolution_x,scene.render.resolution_y=480,520
    camera=scene.camera
    floor=scene.objects["Blocking Floor"]

    def render(label,position):
        camera.location=position
        camera.rotation_euler=(Vector((0,15,100))-camera.location).to_track_quat("-Z","Y").to_euler()
        scene.render.filepath=str(output/f"{label}.png")
        bpy.ops.render.render(write_still=True)

    for frame,label,*_ in poses:
        scene.frame_set(frame)
        render(f"{frame:02}_{label}_Review",(218,375,162))
        if label in {"CHARGE","RELEASE","RECOIL","ABSORPTION"}:
            render(f"{frame:02}_{label}_Side",(-430,32,140))

    # Temporary pose-only overlay from live clip samples. It alters only lower
    # limbs on the preview mesh and creates no revision Action or Unity asset.
    source=bpy.data.scenes["UE5 Export"]
    source_rig=source.objects["Armature"]
    for clip,frame,label in (("AN_Lumenari_Hover_Polish",16,"Hover_Charge"),
                             ("AN_Lumenari_FlyForward_V2",21,"Flight_Recoil")):
        source_action=bpy.data.actions[clip]
        bpy.context.window.scene=source
        source_rig.animation_data.action=source_action
        source_rig.animation_data.action_slot=source_action.slots[0]
        source.frame_set(17)
        deps=bpy.context.evaluated_depsgraph_get()
        animated=source_rig.evaluated_get(deps)
        sample={bone.name:bone.matrix_basis.copy() for bone in animated.pose.bones
                if bone.name.startswith(("thigh.","shin.","foot."))}
        bpy.context.window.scene=scene
        scene.frame_set(frame)
        for name,base in sample.items():
            target=rig.pose.bones[name]
            for constraint in target.constraints:
                constraint.mute=True
            target.matrix_basis=base
        # Raise the preview floor separation without introducing root motion.
        floor.location.z=-25
        refresh()
        render(label,(-430,80,157))
