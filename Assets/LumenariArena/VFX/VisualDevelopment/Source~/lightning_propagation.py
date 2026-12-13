"""Editable ribbon strokes. Different trunks and forks, not uniform zigzags."""
import bpy
from math import hypot
from pathlib import Path
import sys

root=Path(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True)
patterns=[
 ("VD_Lightning_Arc",[(0,0),(.18,.10),(.49,-.128),(.76,.095),(1.16,-.15),(1.41,.067),(1.82,.003),(2.04,.105),(2.5,-.031)],[]),
 ("VD_Lightning_Fork",[(0,0),(.22,.09),(.54,-.145),(.88,.035),(1.15,.23),(1.46,-.047),(1.63,.14),(1.96,.10),(2.41,.32)],
    [(2,[(.65,-.42),(.94,-.46),(1.052,-.68)]),(4,[(1.30,.47),(1.58,.57),(1.62,.71)]),
     (6,[(1.91,-.11),(2.09,-.013),(2.25,-.19)])]),
 ("VD_Lightning_Rupture",[(0,0),(.35,-.062),(.53,.15),(.81,.18),(1.04,-.108),(1.29,-.031),(1.67,-.29),(2.02,-.167),(2.39,-.29)],
    [(1,[(.44,-.31),(.71,-.49),(.91,-.42)]),(3,[(1.015,.31),(1.29,.34),(1.57,.59)]),
     (5,[(1.55,.21),(1.61,.38),(1.84,.37)]),(7,[(2.14,-.012),(2.41,.08)])]),
]

def distances(points):
    result=[0.]
    for a,b in zip(points,points[1:]):
        result.append(result[-1]+hypot(b[0]-a[0],b[1]-a[1]))
    return result

def line(points,width,z,vertices,uv,faces,attachment=0.,span=0.,parent=0.):
    arc=distances(points)
    band=0 if z==0 else 1+round(attachment*127)*256+round(min(span,1)*15)*16+round(min(parent,1)*15)
    base=len(vertices)
    steps=len(points)-1
    for j,p in enumerate(points):
        a=points[max(0,j-1)]
        b=points[min(steps,j+1)]
        x,y=b[0]-a[0],b[1]-a[1]
        length=hypot(x,y)
        t=j/steps
        width_j=width*(.04 if j in (0,steps) else ([1,.82,1.12,.69,.88][j%5]*(1-.41*t)))
        for side in (-1,1):
            vertices.append((p[0]-1.2-side*y/length*width_j,p[1]+side*x/length*width_j,z))
            uv.append((arc[j]/arc[-1],(side+1)*.5+band*2))
        if j:
            k=base+j*2
            faces.append((k-2,k,k+1,k-1))

for variant,(name,main,branches) in enumerate(patterns):
    vertices=[];uv=[];faces=[]
    arc=distances(main)
    line(main,.060,0,vertices,uv,faces)
    for index,(j,tail) in enumerate(branches):
        branch=[main[j],*tail]
        branch_arc=distances(branch)
        attachment=arc[j]/arc[-1]
        line(branch,.032+.003*(index%2),.002*(index+1),vertices,uv,faces,attachment,branch_arc[-1]/arc[-1])
        if len(tail)>2:
            end=tail[-2]
            tips=[end,(end[0]+.15,end[1]-.045),(end[0]+.24,end[1]-.145)]
            line(tips,.020,.005,vertices,uv,faces,attachment,distances(tips)[-1]/arc[-1],branch_arc[-2]/arc[-1])
    name += "_Propagating"
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    uv_layer=mesh.uv_layers.new(name="Stroke")
    for corner in mesh.loops:
        uv_layer.data[corner.index].uv=uv[corner.vertex_index]
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.wm.obj_export(filepath=str(root/"Meshes"/(name+".obj")),export_selected_objects=True,
                          forward_axis="NEGATIVE_Y",up_axis="Z",export_materials=False)
    obj.location.y=variant*1.9
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/"Source~"/"Lumenari_AnimeLightning_Propagation.blend"),compress=True)

