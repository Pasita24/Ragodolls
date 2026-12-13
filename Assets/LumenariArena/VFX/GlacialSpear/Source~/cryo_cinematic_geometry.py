"""Editable cinematic ribbon and fracture geometry. V2 kit is read-only."""
from pathlib import Path
import math,random,sys
import bpy

root=Path(sys.argv[-1])
source=root/"Source~"/"Lumenari_CryoPillarKit.blend"
bpy.ops.wm.open_mainfile(filepath=str(source))
scene=bpy.context.scene
collection=bpy.data.collections.new("Cinematic energy V3")
scene.collection.children.link(collection)

def save(name,verts,faces,uvs):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    mesh.update()
    layer=mesh.uv_layers.new(name="Flow")
    for loop in mesh.loops:
        layer.data[loop.index].uv=uvs[loop.vertex_index]
    obj=bpy.data.objects.new(name,mesh)
    collection.objects.link(obj)
    doc=["o "+name]
    doc.extend("v "+" ".join(f"{x:.6f}" for x in vertex) for vertex in verts)
    doc.extend("vt "+" ".join(f"{x:.6f}" for x in uv) for uv in uvs)
    doc.append("s off")
    doc.extend("f "+" ".join(f"{i+1}/{i+1}" for i in face) for face in faces)
    (root/"Meshes"/(name+".obj")).write_text("\n".join(doc)+"\n")
    return obj

for variant in ("VortexRibbon","BeamRibbon"):
    verts=[];faces=[];uv=[]
    for run in range(3):
        start=len(verts)
        for i in range(27):
            t=i/26
            angle=run*2.13+t*(4.6 if variant=="VortexRibbon" else 6.9)
            ride=.62+.08*math.cos(t*23+run)+.04*math.sin(t*57)
            w=(.035+.14*math.sin(math.pi*t)**1.1)*(.84+.16*math.cos(t*45+run))
            for edge in (-1,1):
                radius=ride+edge*w
                x=math.cos(angle)*radius
                y=math.sin(angle)*radius
                z=(.24*math.sin(angle*.66+run) if variant=="VortexRibbon" else -.96+.94*t)
                verts.append((x,y,z))
                uv.append((0 if edge<0 else 1,t))
            if i:
                p=start+i*2
                faces.append((p-2,p-1,p+1,p))
    obj=save(variant,verts,faces,uv)
    obj.location.y=4 if variant=="VortexRibbon" else 7

rng=random.Random(9027)
verts=[];faces=[];uv=[]
def fracture(points,width,start=0):
    first=len(verts)
    for i,p in enumerate(points):
        a=points[max(0,i-1)]
        b=points[min(len(points)-1,i+1)]
        dx,dy=b[0]-a[0],b[1]-a[1]
        d=math.hypot(dx,dy)
        t=start+(1-start)*i/(len(points)-1)
        w=width*max(.10,(1-t)**.65)*rng.uniform(.66,1.31)
        verts.extend(((p[0]-dy/d*w,p[1]+dx/d*w,0),(p[0]+dy/d*w,p[1]-dx/d*w,0)))
        uv.extend(((t,0),(t,1)))
        if i:
            j=first+i*2
            faces.extend(((j-2,j-1,j+1),(j-2,j+1,j)))

for k in range(7):
    angle=k*math.tau/7+rng.uniform(-.25,.25)
    length=rng.uniform(2.0,4.45)
    p=[(.06*math.cos(angle),.06*math.sin(angle))]
    for i in range(1,11):
        step=length/10
        heading=angle+rng.uniform(-.47,.47)
        p.append((p[-1][0]+math.cos(heading)*step,p[-1][1]+math.sin(heading)*step))
    fracture(p,.15 if k%3==0 else .107)
    for point,turn in ((3,.9),(6,-.76)):
        anchor=p[point]
        b=[anchor]
        for j in range(4):
            heading=angle+turn+rng.uniform(-.42,.42)
            m=length*.09
            b.append((b[-1][0]+math.cos(heading)*m,b[-1][1]+math.sin(heading)*m))
        fracture(b,.055,point/10)
save("CryoGroundFracture",verts,faces,uv).location.y=-6
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/"Source~"/"Lumenari_CryoPillarKit_V3.blend"),compress=True)
