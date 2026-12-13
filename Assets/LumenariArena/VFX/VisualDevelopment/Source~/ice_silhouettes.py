"""Artist-editable ice silhouettes, with a small bevel on selected sharp faces."""
from math import cos,sin,tau
from pathlib import Path
import sys
import bpy

root=Path(sys.argv[-1]).resolve()
bpy.ops.wm.read_factory_settings(use_empty=True)

def section(points, z, origin, width, lift):
    return [(origin[0]+x*width,origin[1]+y*width,z+lift[i]) for i,(x,y) in enumerate(points)]

def build(name, rings, apex, fractures, bevel):
    count=len(rings[0])
    vertices=[v for ring in rings for v in ring]
    faces=[tuple(reversed(range(count)))]
    for k in range(len(rings)-1):
        for i in range(count):
            a=k*count+i
            b=k*count+(i+1)%count
            c=b+count
            d=a+count
            if (k,i) in fractures:
                faces.extend(((a,b,d),(b,c,d)))
            else:
                faces.append((a,b,c,d))
    start=(len(rings)-1)*count
    if apex is not None:
        tip=len(vertices)
        vertices.append(apex)
        faces.extend((start+i,start+(i+1)%count,tip) for i in range(count))
    else:
        tip=len(vertices)
        vertices.extend(((-.12,.05,.83),(.31,.08,1.02)))
        faces.extend((start+i,start+(i+1)%count,tip+(i in (0,1,2))) for i in range(count))
        faces.extend(((start+3,tip,tip+1),(start,tip+1,tip)))
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    uv=mesh.uv_layers.new(name="Ice column")
    for face in mesh.polygons:
        for loop_index in face.loop_indices:
            j=mesh.loops[loop_index].vertex_index
            if face.index==0:
                x,y,_=mesh.vertices[j].co
                uv.data[loop_index].uv=(x*.55+.5,y*.55+.5)
            else:
                i=j%count
                side=1.0 if i==0 and any(v%count==count-1 for v in face.vertices) else i/count
                uv.data[loop_index].uv=(side if j<start+count else .5,mesh.vertices[j].co.z*.53)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bevel_mod=obj.modifiers.new("Glancing bevel", "BEVEL")
    bevel_mod.width=bevel
    bevel_mod.segments=1
    bevel_mod.limit_method="ANGLE"
    bevel_mod.angle_limit=.39
    bpy.context.view_layer.objects.active=obj
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.ops.wm.obj_export(filepath=str(root/"Meshes"/(name+".obj")),export_selected_objects=True,
                          forward_axis="NEGATIVE_Z",up_axis="Y",export_materials=False)
    return obj

a=[(.52,.04),(.30,.51),(-.17,.56),(-.49,.20),(-.43,-.36),(-.03,-.54),(.45,-.32)]
b=[(.62,.02),(.38,.46),(-.22,.53),(-.58,.19),(-.52,-.37),(.02,-.52),(.52,-.28)]
c=[(.31,0),(.14,.27),(-.23,.29),(-.34,-.09),(-.12,-.28),(.23,-.24)]
specs=[
 ("VD_Ice_MainGlacier",[
   section(a,0,(0,0),1,(0,)*7),
   section(a,.36,(-.09,.03),1.10,(.02,-.06,.10,.16,-.07,.02,-.04)),
   section(a,1.23,(.05,-.01),.83,(.13,.19,-.11,.06,.20,-.04,.0)),
   section(a,1.63,(.21,.06),.52,(.18,.04,.10,-.11,.08,-.02,.24))],
   (.47,.07,2.29),{(0,0),(0,4),(1,2),(1,5),(2,1),(2,6)},.026),
 ("VD_Ice_BrokenIce",[
   section(b,0,(0,0),1,(0,)*7),
   section(b,.34,(-.03,-.04),1.06,(-.07,-.01,.07,-.07,.07,-.02,.08)),
   section(b,1.01,(.05,.025),.81,(-.02,.16,-.14,.23,-.23,.10,-.16))],
   None,{(0,0),(0,4),(1,1),(1,3),(1,6)},.024),
 ("VD_Ice_SecondaryShard",[
   section(c,0,(0,0),.94,(0,)*6),
   section(c,.36,(.02,.035),1.17,(.02,-.03,.10,-.04,.06,0)),
   section(c,1.06,(.19,-.055),.69,(.21,.10,-.06,.08,-.13,.07)),
   section(c,1.41,(.30,-.10),.32,(.09,-.07,-.10,.08,.10,0))],
   (.63,-.18,1.91),{(0,1),(0,4),(1,2),(2,0)},.015),
]
for i,spec in enumerate(specs):
    build(*spec).location.x=(i-1)*1.8
scene=bpy.context.scene
scene.name="Ice visual development"
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/"Source~"/"Lumenari_IceVisualDevelopment_V1.blend"),compress=True)
