"""Finish the approved Spear poses. Only the new control Action is edited."""
from pathlib import Path
from math import floor, radians
import os
import bpy
from mathutils import Quaternion, Vector
from mathutils.bvhtree import BVHTree

scene = bpy.context.scene
rig = scene.objects["Nova_Deform_Preview"]
controls = scene.objects["Nova Controls"]
bones = controls.pose.bones
folder = Path(bpy.data.filepath).parent
staff = bones["CTRL_Staff"]
grip = bones["GRIP_Left"]
free = bones["CTRL_Hand_IK_L"]
action = controls.animation_data.action.copy()
action.name = "AN_Lumenari_GlacialSpear_V2"
action.use_fake_user = True
controls.animation_data.action = action
controls.animation_data.action_slot = action.slots[0]
curves = action.layers[0].strips[0].channelbag(action.slots[0]).fcurves
timing = {16:18,20:23,21:28,22:33,24:41}

def shape_curves():
    for curve in curves:
        if curve.data_path.endswith("rotation_quaternion") and curve.array_index == 0:
            parts = [curves.find(curve.data_path,index=i) for i in range(4)]
            previous = None
            for keys in zip(*(c.keyframe_points for c in parts)):
                q = Quaternion(tuple(key.co.y for key in keys))
                if previous and previous.dot(q) < 0:
                    q.negate()
                    for i,key in enumerate(keys):
                        key.co.y=q[i]
                previous=q
        for key in curve.keyframe_points:
            key.interpolation = "LINEAR" if curve.data_path.endswith('["Grip L"]') else "BEZIER"
            if key.interpolation == "BEZIER":
                key.handle_left_type = key.handle_right_type = "AUTO_CLAMPED"
        curve.update()

for curve in curves:
    for key in curve.keyframe_points:
        key.co.x = timing.get(round(key.co.x),key.co.x)
    curve.update()
for marker in action.pose_markers:
    marker.frame=timing.get(marker.frame,marker.frame)
shape_curves()

def at(f):
    scene.frame_set(floor(f),subframe=f-floor(f))
    controls.update_tag()
    bpy.context.view_layer.update()

def key(bone,f):
    bone.keyframe_insert("location",frame=f,group=bone.name)
    bone.keyframe_insert("rotation_quaternion",frame=f,group=bone.name)

def offset(name, f, position, axis=None, degrees=0):
    at(f)
    pb=bones[name]
    m=pb.matrix.copy()
    translation=m.translation+Vector(position)
    if axis:
        m=Quaternion(Vector(axis),radians(degrees)).to_matrix().to_4x4()@m
    m.translation=translation
    pb.matrix=m
    key(pb,f)

# Lead with the sternum; preserve the approved impact pose at frame 23.
offset("CTRL_Chest",20.5,(0,1,.4),(1,0,0),-4)
offset("CTRL_Staff",20.5,(0,-1.2,0),(1,0,0),1.3)
offset("CTRL_Staff",25,(0,-2,.4),(1,0,0),2.5)
offset("CTRL_CapeMantle",26,(0,0,0),(1,0,0),-2.5)
offset("CTRL_CapeHem",30,(0,0,0),(1,0,0),6)
offset("CTRL_Head",30,(0,0,0),(1,0,0),-3)
offset("CTRL_Sleeve_L",29,(0,0,0),(0,1,0),3)
offset("CTRL_Sleeve_R",30,(0,0,0),(0,1,0),-3)

# Keep the shaft outside the shoulder during return, then open the left hand.
offset("CTRL_Staff",6,(3.8,2,0))
offset("CTRL_Staff",35,(1.8,2,0))
offset("CTRL_Staff",38.4,(10,6,0),(0,1,0),-6)
for f in (4.5,5,34,35):
    at(f)
    free.matrix=grip.matrix.copy()
    key(free,f)
for f,value in ((1,0),(2.2,0),(4.5,1),(5,1),(33,1),(34,1),(35,0),(41,0)):
    at(f)
    staff["Grip L"]=float(value)
    staff.keyframe_insert('["Grip L"]',frame=f,group=staff.name)

# Keep the upper-body timing separate from the long trailing hem.
shape_curves()
scene.frame_start,scene.frame_end=1,41
for name,f in (("CHEST_LEAD",20.5),("RETURN_LEFT",35)):
    action.pose_markers.new(name).frame=round(f)

def bvh(items,graph):
    vertices,faces=[],[]
    for obj in items:
        current=obj.evaluated_get(graph)
        mesh=current.to_mesh()
        start=len(vertices)
        vertices.extend(current.matrix_world@v.co for v in mesh.vertices)
        faces.extend(tuple(start+i for i in p.vertices) for p in mesh.polygons)
        current.to_mesh_clear()
    return BVHTree.FromPolygons(vertices,faces)

def parts(numbers):
    return [o for o in scene.objects if o.name.startswith(tuple(f"Nova Part_{i:03}_" for i in numbers))]

errors={}
clearance=[]
for index in range(161):
    f=1+index*.25
    at(f)
    graph=bpy.context.evaluated_depsgraph_get()
    shaft=bvh(parts(range(62,82)),graph)
    hit=[tag for tag,refs in (("head",[0]),("cloth",[8,12,30]))
         if shaft.overlap(bvh(parts(refs),graph))]
    if hit:
        clearance.append((f,hit))
    if 5<=f<=34:
        for side,name in (("L","GRIP_Left"),("R","GRIP_Right")):
            delta=(rig.pose.bones["hand."+side].head-bones[name].head).length
            if delta>.6:
                errors.setdefault(side,[]).append((f,round(delta,2)))
print("SPEAR SWEEP",clearance)
print("SPEAR GRIP",errors)
at(18)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(folder/"Lumenari_AnimationPolish_V8.blend"),compress=True)
if os.environ.get("SPEAR_FINAL_RENDER"):
    output=Path(os.environ["SPEAR_FINAL_RENDER"])
    output.mkdir(parents=True,exist_ok=True)
    scene.render.resolution_x=384
    scene.render.resolution_y=424
    for label,position in (("Quarter",(218,375,162)),("Front",(0,425,155)),("Side",(-430,32,140))):
        scene.camera.location=position
        scene.camera.rotation_euler=(Vector((0,15,100))-scene.camera.location).to_track_quat("-Z","Y").to_euler()
        for f in range(1,42):
            at(f)
            scene.render.filepath=str(output/f"{label}_{f:02}.png")
            bpy.ops.render.render(write_still=True)
