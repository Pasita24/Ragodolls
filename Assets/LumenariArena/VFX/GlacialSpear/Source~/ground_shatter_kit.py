import bpy, math, random, sys, wave, struct
from pathlib import Path
root=Path(sys.argv[-1])
bpy.ops.wm.read_factory_settings(use_empty=True)
rng=random.Random(2719)
for i in range(12):
    group="Slab" if i<4 else "Debris" if i<9 else "Chip"
    n=rng.choice((5,6,7))
    angles=[(j+rng.uniform(-.24,.24))*math.tau/n for j in range(n)]
    radii=[rng.uniform(.36,.59) for j in range(n)]
    depth=rng.uniform(.17,.31) if i<4 else rng.uniform(.35,.69)
    rim=[(math.cos(a)*r,math.sin(a)*r*.78,rng.uniform(-.025,.025)) for a,r in zip(angles,radii)]
    shoulder=[(x*rng.uniform(.85,1.4),y*rng.uniform(.85,1.4),z-depth*rng.uniform(.30,.65)) for x,y,z in rim]
    heel=[(x*rng.uniform(.30,.78),y*rng.uniform(.35,.75),z-depth*rng.uniform(.78,1.35)) for x,y,z in rim]
    faces=[tuple(range(n)),tuple(reversed(range(2*n,3*n)))]
    for j in range(n):
        k=(j+1)%n
        faces.extend([(j,n+j,n+k),(j,n+k,k),(n+j,2*n+j,2*n+k),(n+j,2*n+k,n+k)])
    name=f"Ground_{group}_{i+1:02}"
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(rim+shoulder+heel,[],faces)
    mesh.update()
    uv=mesh.uv_layers.new(name="Surface classification")
    for polygon in mesh.polygons:
        for idx in polygon.loop_indices:
            uv.data[idx].uv=(1 if polygon.index==0 else 0, rng.random())
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.wm.obj_export(filepath=str(root/"Meshes"/(name+".obj")),export_selected_objects=True,forward_axis="NEGATIVE_Z",up_axis="Y",export_materials=False)
    obj.location=(i%4*1.45,i//4*1.43,0)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/"Source~"/"Lumenari_GroundShatterKit_V1.blend"),compress=True)
# Original short stone cue: tumbling knocks over a filtered, rapidly damped crack.
with wave.open(str(root/"Audio"/"SFX_CryoGroundShatter.wav"),"wb") as out:
    out.setparams((1,2,44100,0,"NONE","not compressed"))
    data=[]
    last=0
    for i in range(22050):
        t=i/44100
        white=rng.uniform(-1,1)
        last=.87*last+.13*white
        y=0
        for at,gain,freq in ((0,.57,104),(.043,.35,161),(.121,.22,121),(.258,.16,87)):
            a=t-at
            if a>=0:y+=gain*(last*.83+white*.18+math.sin(a*freq*math.tau)*.47)*math.exp(-a*51)*min(1,a*1800)
        data.append(int(max(-.94,min(.94,y))*32767))
    out.writeframes(struct.pack("<"+"h"*len(data),*data))
