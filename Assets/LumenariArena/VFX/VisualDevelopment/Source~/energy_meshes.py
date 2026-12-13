"""Three sculpted study surfaces. Negative gaps are actual empty geometry."""
from pathlib import Path
from math import sin,cos,pi
import sys
import bpy

root=Path(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True)

def make(name,section_defs):
    verts=[];faces=[];uv=[]
    for count,curve in section_defs:
        head=len(verts)
        for i in range(count):
            t=i/(count-1)
            for side in (-1,1):
                verts.append(curve(t,side))
                uv.append((t,(side+1)*.5))
            if i:
                a=head+2*i
                faces.append((a-2,a,a+1,a-1))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    layer=mesh.uv_layers.new(name="Longitudinal flow")
    for loop in mesh.loops:
        layer.data[loop.index].uv=uv[loop.vertex_index]
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.wm.obj_export(filepath=str(root/"Meshes"/(name+".obj")),export_selected_objects=True,
        forward_axis="NEGATIVE_Y",up_axis="Z",export_materials=False)
    return obj

def trail(t,s,second=False):
    return ((t-.5)*3.75,.69*sin(t*3.65-.56)-.06*t+
            s*(sin(pi*t)**.6)*(.26+.06*sin(t*19))-(.26 if second else 0),
            .17*sin(t*5.1)+(0.09 if second else 0))

make("VD_Energy_Ribbon",[(31,trail),(24,lambda t,s:trail(.16+t*.75,s*.45,True))])
def crescent(t,s,a,arc,radius):
    angle=a+arc*t
    r=radius+.049*sin(angle*9)+.071*sin(angle*3)+s*.16*sin(pi*t)**.82
    return (cos(angle)*r,sin(angle)*r,.13*cos(angle*4))
make("VD_Energy_Ring",[(28,lambda t,s:crescent(t,s,.14,2.21,1.06)),
                       (21,lambda t,s:crescent(t,s,2.72,1.67,1.08)),
                       (19,lambda t,s:crescent(t,s,4.70,1.39,1.06))]).location.x=3.8
def curl(t,s,phase,span,tilt,r):
    a=phase+t*span
    w=s*.16*sin(pi*t)**.72
    radius=r+.11*sin(a*3)+w
    y=sin(a)*radius
    z=.37*sin(phase+t*2.5)+w*.65
    return (cos(a)*radius,y*cos(tilt)-z*sin(tilt),y*sin(tilt)+z*cos(tilt))
make("VD_Energy_Sphere",[(32,lambda t,s:curl(t,s,.51,4.61,.65,.99)),
                        (29,lambda t,s:curl(t,s,2.31,3.93,-.82,.85)),
                        (24,lambda t,s:curl(t,s,-1.90,3.83,1.90,.79)),
                        (23,lambda t,s:curl(t,s,-3.66,3.24,-1.25,.67))]).location.x=7.7
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/"Source~"/"Lumenari_EnergySurfaces_V1.blend"),compress=True)
