"""Spline polish of the approved Nova blocking, with gated export."""
from math import floor, radians
from pathlib import Path
import os
import bpy
from mathutils import Vector, Quaternion
from mathutils.bvhtree import BVHTree

scene=bpy.context.scene
rig=scene.objects["Nova_Deform_Preview"]
controls=scene.objects["Nova Controls"]
bones=controls.pose.bones
folder=Path(bpy.data.filepath).parent
original=controls.animation_data.action
action=original.copy()
action.name="AN_Lumenari_FrostNova_V3"
action.use_fake_user=True
controls.animation_data.action=action
controls.animation_data.action_slot=action.slots[0]
curves=action.layers[0].strips[0].channelbag(action.slots[0]).fcurves
retime={15:14,22:23,25:26,32:41}
for curve in curves:
    for key in curve.keyframe_points:
        key.co.x=retime.get(round(key.co.x),key.co.x)
        key.interpolation="BEZIER"
        key.handle_left_type=key.handle_right_type="AUTO_CLAMPED"
    curve.update()
for marker in action.pose_markers:
    marker.frame=retime.get(marker.frame,marker.frame)

staff=bones["CTRL_Staff"]
grip=bones["GRIP_Left"]
def refresh():
    controls.update_tag()
    bpy.context.view_layer.update()
def at(frame):
    scene.frame_set(floor(frame),subframe=frame-floor(frame))
    refresh()
def key_pose(bone,frame):
    bone.keyframe_insert("location",frame=frame,group=bone.name)
    bone.keyframe_insert("rotation_quaternion",frame=frame,group=bone.name)
def turn_in_place(bone,axis,angle):
    q=Quaternion(axis,radians(angle))
    matrix=q.to_matrix().to_4x4()@bone.matrix
    matrix.translation=bone.matrix.translation
    bone.matrix=matrix

# Corrections live in this Action rather than changing the grip offset in Blocking.
for frame in (1,41):
    at(frame)
    grip.location.x += 1.45
    grip.location.y += .85
    grip.rotation_quaternion = Quaternion((0,1,0),radians(13)) @ grip.rotation_quaternion
    key_pose(grip,frame)
mesh=scene.objects["Nova Part_062_Asta_facetada"]
points=[mesh.matrix_world @ v.co for v in mesh.data.vertices]
z=max(v.z for v in points)
rim=[v for v in points if v.z > z-.3]
rest=rig.data.bones["staff"].matrix_local
butt=rest.inverted() @ (sum(rim,Vector())/len(rim))
axis=rest.to_3x3().inverted() @ Vector((0,0,-1))
def place(frame,pos,direction,roll=0):
    at(frame)
    matrix=staff.matrix.copy()
    goal=Vector(direction).normalized()
    q=(matrix.to_3x3()@axis).rotation_difference(goal)
    matrix=(Quaternion(goal,radians(roll)) @ q).to_matrix().to_4x4() @ matrix
    matrix.translation=Vector(pos)-matrix.to_3x3()@butt
    staff.matrix=matrix
    key_pose(staff,frame)

# Charge moves a little. During the strike and rebound the upper shaft stays
# outside the hood, with a planted butt between impact and absorption.
for pose in [
 (7,(1,29,30),(-.14,.02,1),0),
 (16.5,(3,24,44),(-.10,.12,1),1),
 (19,(6,27,29),(.02,.11,1),2),
 (21,(5,28,11),(.035,.10,1),3),
 (23,(5,27,-3.3),(.035,.11,1),3),
 (26,(5,27,-3.3),(.040,.11,1),3),
 (29,(5,27,4),(.04,.105,1),3),
 (32,(6,26,7),(.04,.09,1),2),
 (33,(7,26,8),(.04,.09,1),2),
 (37,(27,28,8),(.06,.05,1),1),
]:
    place(*pose)

# Match the free target to the staff space before taking and releasing it.
free=bones["CTRL_Hand_IK_L"]
for frame in (3.75,4,32,33):
    at(frame)
    free.matrix=grip.matrix.copy()
    key_pose(free,frame)
for frame,value in ((1,0),(2,0),(3.75,1),(4,1),(26,1),(32,1),(33,0),(41,0)):
    at(frame)
    staff["Grip L"]=float(value)
    staff.keyframe_insert('["Grip L"]',frame=frame,group=staff.name)

for curve in curves:
    is_grip=curve.data_path.endswith('["Grip L"]')
    for key in curve.keyframe_points:
        key.interpolation="LINEAR" if is_grip else "BEZIER"
        if not is_grip:
            key.handle_left_type=key.handle_right_type="AUTO_CLAMPED"
    curve.update()
for name,frame in (("ARC",21),("HOLD_PLANT",26),("RELEASE_LEFT",33)):
    action.pose_markers.new(name).frame=frame
scene.frame_start,scene.frame_end=1,41
# Match the neutral lab floor relative to the imported character root.
scene.objects["Blocking Floor"].location.z = -3.3

def tree(objects,graph):
    vertices=[]
    faces=[]
    for obj in objects:
        current=obj.evaluated_get(graph)
        m=current.to_mesh()
        start=len(vertices)
        vertices.extend(current.matrix_world @ vertex.co for vertex in m.vertices)
        faces.extend(tuple(start+i for i in poly.vertices) for poly in m.polygons)
        current.to_mesh_clear()
    return BVHTree.FromPolygons(vertices,faces)

shaft=[obj for obj in scene.objects if obj.name.startswith(tuple(f"Nova Part_{i:03}_" for i in range(62,82)))]
head=[obj for obj in scene.objects if obj.name.startswith("Nova Part_000_")]
robe=[obj for obj in scene.objects if obj.name.startswith("Nova Part_008_")]
legs=[obj for obj in scene.objects if obj.name.startswith("Nova Part_002_")]
collisions=[]
cloth=[]
max_grip=0
right=0
for index in range(161):
    frame=1+index*.25
    at(frame)
    graph=bpy.context.evaluated_depsgraph_get()
    if tree(shaft,graph).overlap(tree(head,graph)):
        collisions.append(frame)
    if tree(robe,graph).overlap(tree(legs,graph)):
        cloth.append(frame)
    if 4<=frame<=32:
        error=(rig.pose.bones["hand.L"].head-grip.head).length
        max_grip=max(max_grip,error)
        if frame%1==0 and error>.25:
            print("GRIP reach",frame,round(error,2),tuple(round(x,1) for x in grip.head))
    right=max(right,(rig.pose.bones["hand.R"].head-bones["GRIP_Right"].head).length)
print("NOVA SWEEP: staff/head",collisions,"robe/legs samples",len(cloth),"grip/max",max_grip,right)
at(23)
print("NOVA CONTACT",(rig.pose.bones["staff"].matrix @ butt).z)
at(14)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(folder/"Lumenari_AnimationPolish_V6.blend"),compress=True)
if os.environ.get("NOVA_TEST_RENDER"):
    output=Path(os.environ["NOVA_TEST_RENDER"])
    output.mkdir(parents=True,exist_ok=True)
    scene.render.resolution_x=384
    scene.render.resolution_y=424
    for angle,position in (("Quarter",(-225,365,180)),("Front",(0,425,155)),("Side",(-430,25,140))):
        scene.camera.location=position
        scene.camera.rotation_euler=(Vector((0,11,100))-scene.camera.location).to_track_quat("-Z","Y").to_euler()
        for frame in range(1,42):
            at(frame)
            scene.render.filepath=str(output / f"{angle}_{frame:02}.png")
            bpy.ops.render.render(write_still=True)
