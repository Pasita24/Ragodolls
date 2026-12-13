"""Build the editable beam/crystal kit. Imports only named meshes from the source."""
import bpy, math, random, sys
from pathlib import Path

source, destination = map(Path,sys.argv[sys.argv.index("--")+1:])
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
beam=bpy.data.collections.new("Beam — original normalized")
crystals=bpy.data.collections.new("Cryo pillars")
scene.collection.children.link(beam)
scene.collection.children.link(crystals)
with bpy.data.libraries.load(str(source)) as (available, chosen):
    chosen.objects=[name for name in available.objects if name.startswith("Rayo · ")]

def mesh(name,vertices,faces,group):
    data=bpy.data.meshes.new(name)
    data.from_pydata(vertices,[],faces)
    data.update()
    obj=bpy.data.objects.new(name,data)
    group.objects.link(obj)
    return obj

def write(name,objects,pillar=False):
    lines=[]
    offset=1
    for obj in objects:
        lines.append("o "+obj.name)
        for v in obj.data.vertices:
            x,y,z=v.co
            v=(x,z,-y) if pillar else (x,y,z)
            lines.append("v "+" ".join(f"{n:.6f}" for n in v))
        # Beam UVs: longitudinal coordinate is used by the animated shell.
        for v in obj.data.vertices:
            x,y,z=v.co
            lines.append(f"vt {math.atan2(y,x)/(2*math.pi)+.5:.5f} {z:.5f}")
        lines.append("s off")
        for f in obj.data.polygons:
            lines.append("f "+" ".join(f"{i+offset}/{i+offset}" for i in f.vertices))
        offset+=len(obj.data.vertices)
    (destination/"Meshes"/(name+".obj")).write_text("\n".join(lines)+"\n")

streaks=[]
for original in chosen.objects:
    display=original.name
    vertices=[tuple(v.co) for v in original.data.vertices]
    faces=[tuple(p.vertices) for p in original.data.polygons]
    depth=max(v[2] for v in vertices)
    if "núcleo" in display:
        name="BeamCore"
    elif "celeste" in display:
        name="CyanEnergyShell"
    else:
        name="EnergyStreak_"+display[-1]
    if name=="BeamCore":
        for end in (0,depth):
            rim=[i for i,v in enumerate(vertices) if abs(v[2]-end)<.0001]
            rim.sort(key=lambda i:math.atan2(vertices[i][1],vertices[i][0]),reverse=end==0)
            if len(rim)>2:
                faces.append(tuple(rim))
    result=mesh(name,[(x*.5,y*.5,z/depth-1) for x,y,z in vertices],faces,beam)
    if name.startswith("EnergyStreak"):
        streaks.append(result)
    else:
        write(name,[result])
    bpy.data.objects.remove(original)
# A single combined strip asset avoids separate draws for all seven source filaments.
verts=[]
faces=[]
for obj in streaks:
    start=len(verts)
    verts.extend(tuple(v.co) for v in obj.data.vertices)
    faces.extend(tuple(start+i for i in p.vertices) for p in obj.data.polygons)
combined=mesh("EnergyStreaks",verts,faces,beam)
write("EnergyStreaks",[combined])
for obj in streaks:
    bpy.data.objects.remove(obj)

kit=[]
for index in range(6):
    rng=random.Random(305+index*17)
    sides=5+index%3
    radii=[rng.uniform(.65,1.22) for _ in range(sides)]
    angle=rng.uniform(.2,1)
    direction=rng.uniform(-1,1)
    vertices=[]
    for height,width,cx,cy in ((0,.76,0,0),(.24,1,.03,0),(.69,.83,.11,.08),(.84,.54,.18,.105)):
        for j,r in enumerate(radii):
            phi=angle+2*math.pi*j/sides
            wobble=rng.uniform(-.07,.07) if height else 0
            vertices.append((math.cos(phi)*r*width*.46+cx*direction,math.sin(phi)*r*width*.38+cy,height+wobble))
    vertices.append((direction*.28+rng.uniform(-.08,.09),.19,1.03+rng.uniform(-.04,.06)))
    faces=[tuple(reversed(range(sides)))]
    for i in range(3):
        for j in range(sides):
            a=i*sides+j;b=i*sides+(j+1)%sides;c=b+sides;d=a+sides
            faces.extend(((a,b,c),(a,c,d)))
    for j in range(sides):
        faces.append((3*sides+j,3*sides+(j+1)%sides,4*sides))
    obj=mesh(f"CryoPillar_{index+1:02}",vertices,faces,crystals)
    write(obj.name,[obj],True)
    obj.location.x=(index-2.5)*1.45
    kit.append(obj)
for obj in beam.objects:
    obj.location.y=2
bpy.context.view_layer.objects.active=kit[0]
kit[0].select_set(True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(destination/"Source~"/"Lumenari_CryoPillarKit.blend"),compress=True)
