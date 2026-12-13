"""Editable Mantaflow domains and fixed orthographic renders of baked density.
Run Blender 4.5 with --python this_file -- output_root temporary_cache.
"""
import bpy, numpy as np, sys, math, zlib, struct
from pathlib import Path
from mathutils import Vector

args=sys.argv[sys.argv.index("--")+1:]
root,cache=map(Path,args[:2])
use_open_file="--use-open-file" in args
N=64
CELLS=8
PIX=224

def cube(label,loc,size):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    obj=bpy.context.object;obj.name=label;obj.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    return obj

def scene_make(kind):
    scene=bpy.data.scenes.new(kind)
    bpy.context.window.scene=scene
    low=kind=="Frozen Vapor"
    scene.frame_start=1;scene.frame_end=64;scene.render.fps=24
    scene.render.film_transparent=True
    scene.render.resolution_x=scene.render.resolution_y=PIX
    size=(9.,6.,3.9) if low else (10.5,7.4,8.9)
    domain=cube("Mantaflow Gas Domain",(0,0,size[2]/2),size)
    mod=domain.modifiers.new("Gas domain","FLUID");mod.fluid_type="DOMAIN"
    d=mod.domain_settings
    d.domain_type="GAS"
    d.resolution_max=64 if low else 72
    d.cache_type="MODULAR";d.cache_frame_start=1;d.cache_frame_end=N
    d.cache_directory=str(cache/kind.replace(" ","_"))
    d.cache_data_format="OPENVDB"
    d.use_adaptive_domain=False
    d.vorticity=.27 if low else .63
    d.alpha=.04 if low else .19
    d.beta=.02 if low else .35
    d.use_dissolve_smoke=True;d.dissolve_speed=37 if low else 44
    d.use_dissolve_smoke_log=True
    d.use_collision_border_bottom=True
    d.use_collision_border_top=False
    d.use_collision_border_left=False
    d.use_collision_border_right=False
    d.use_collision_border_front=False
    d.use_collision_border_back=False
    d.time_scale=.83 if low else 1
    emitters=[(-.49,.16,.5,.70),(.34,-.19,.52,.80),(.10,.22,.78,.49)] if low else [
          (-.43,.12,1.03,.72),(.52,-.11,1.02,.63),(.08,.31,1.45,.71),(.00,-.38,.72,.58)]
    for i,(x,y,z,r) in enumerate(emitters):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=r,location=(x,y,z))
        obj=bpy.context.object;obj.name=f"Smoke pulse {i+1:02}"
        if low:
            obj.scale=(1.19,.78,.46)
            bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        mod=obj.modifiers.new("Smoke only","FLUID");mod.fluid_type="FLOW"
        f=mod.flow_settings
        f.flow_type="SMOKE";f.flow_behavior="INFLOW";f.density=(.48+i*.13 if low else .88+i*.10)
        f.temperature=.06 if low else .36
        f.use_initial_velocity=True
        f.velocity_normal=1.55 if low else 3.85
        f.velocity_coord=(x*(3.5 if low else 2.7),y*2.6,.06 if low else 1.23+i*.20)
        f.use_inflow=True;f.keyframe_insert("use_inflow",frame=1)
        f.use_inflow=False;f.keyframe_insert("use_inflow",frame=(6+i if low else 5+i))
        obj.hide_render=True

    for i,(location,strength,scale) in enumerate(
        [((.6,.22,1.2),5 if low else 11,1.42),((-.48,.15,1.7),2.2 if low else 5.2,.49)]):
        bpy.ops.object.effector_add(type="TURBULENCE",location=location)
        obj=bpy.context.object;obj.name=f"Eddies {i+1}"
        obj.field.strength=strength;obj.field.size=scale;obj.field.seed=71+i*13
    bpy.ops.object.camera_add(location=(0,-10,2.35 if low else 4.25))
    camera=bpy.context.object;camera.name="Fixed atlas camera"
    dest=Vector((0,0,2.6 if low else 3.95))
    camera.rotation_euler=(dest-camera.location).to_track_quat("-Z","Y").to_euler()
    camera.data.type="ORTHO";camera.data.ortho_scale=10.2 if low else 12.1
    scene.camera=camera
    material=bpy.data.materials.new("Editable smoke render material")
    material.use_nodes=True
    nodes=material.node_tree.nodes;nodes.clear()
    shader=nodes.new("ShaderNodeVolumePrincipled")
    shader.inputs["Density"].default_value=2.9 if low else 4.4
    shader.inputs["Color"].default_value=(.59,.70,.76,1) if low else (.16,.22,.31,1)
    output=nodes.new("ShaderNodeOutputMaterial")
    material.node_tree.links.new(shader.outputs[0],output.inputs["Volume"])
    domain.data.materials.append(material)
    bpy.ops.object.light_add(type="AREA",location=(-3,-2,7))
    lamp=bpy.context.object;lamp.name="Fixed soft key"
    lamp.rotation_euler=(Vector((0,0,1.8))-lamp.location).to_track_quat("-Z","Y").to_euler()
    lamp.data.energy=850;lamp.data.shape="DISK";lamp.data.size=5
    return scene,domain,d

def chunk(k,data):return struct.pack(">I",len(data))+k+data+struct.pack(">I",zlib.crc32(k+data))
def png(path,pixels):
    h,w,_=pixels.shape
    rows=b"".join(b"\x00"+row.tobytes() for row in pixels)
    path.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,6,0,0,0))
                    +chunk(b"IDAT",zlib.compress(rows,6))+chunk(b"IEND",b""))

def sample(grid,x,y,z):
    depth,height,width=grid.shape
    x=x*(width-1);y=y*(height-1);z=z*(depth-1)
    valid=(x>=0)&(x<width-1)&(y>=0)&(y<height-1)&(z>=0)&(z<depth-1)
    ix=np.clip(x.astype("int32"),0,width-2)
    iy=np.clip(y.astype("int32"),0,height-2)
    iz=np.clip(z.astype("int32"),0,depth-2)
    fx=np.clip(x-ix,0,1);fy=np.clip(y-iy,0,1);fz=np.clip(z-iz,0,1)
    result=np.zeros_like(fx,dtype=np.float32)
    for dz in (0,1):
        for dy in (0,1):
            for dx in (0,1):
                result+=grid[iz+dz,iy+dy,ix+dx]*(fz if dz else 1-fz)*(fy if dy else 1-fy)*(fx if dx else 1-fx)
    return result*valid

def render(grid,domain,scene,low):
    # Raymarch the real Mantaflow cache against a fixed orthographic camera.
    p=np.linspace(-.5,.5,PIX,dtype=np.float32)*scene.camera.data.ortho_scale
    px,py=np.meshgrid(p,-p)
    rotation=scene.camera.rotation_euler.to_quaternion().to_matrix()
    right,up,back=[np.array(rotation.col[i],dtype=np.float32) for i in range(3)]
    center=np.array(scene.camera.location,dtype=np.float32)-back*10
    lo=np.array(domain.location)-np.array(domain.dimensions)*.5
    extent=np.array(domain.dimensions)
    x=px[...,None]*right+py[...,None]*up+center
    alpha=np.zeros((PIX,PIX),np.float32);shade=alpha.copy();inner=alpha.copy()
    steps=52
    for pos in np.linspace(4.45,-4.45,steps):
        xyz=(x+pos*back-lo)/extent
        k=sample(grid,*np.moveaxis(xyz,-1,0))
        side=np.minimum(xyz,1-xyz)
        boundary=np.clip(side/np.array([.13,.11,.10]),0,1)
        k*=np.prod(boundary*boundary*(3-2*boundary),axis=-1)
        rim=sample(grid,*np.moveaxis(xyz+np.array([-.031,-.026,.052]),-1,0))
        weight=(1-np.exp(-k*(.53 if low else .61)))*(1-alpha)
        light=np.clip(.43+(k-rim)*1.72, .14,.98)
        shade+=light*weight
        radial=np.exp(-((xyz[...,0]-.48)**2*17+(xyz[...,2]-(.11 if low else .30))**2*13))
        inner+=radial*weight*np.clip(.31+(.67-k)*.56,0,1)
        alpha+=weight
    lum=shade/np.maximum(alpha,.0001)
    energy=inner/np.maximum(alpha,.0001)
    # R = lit volume, G = interior transport window, B = unoccluded light.
    rgb=np.stack([lum,energy,np.clip(.34+lum*.64,0,1),alpha],axis=-1)
    edge=scene.camera.data.ortho_scale*.5
    rgb[...,3]*=np.clip(np.minimum.reduce([px+edge,py+edge,edge-px,edge-py])/(edge*.15),0,1)**2
    return (np.clip(rgb,0,1)*255+.5).astype("uint8")

labels=("Dark Explosion Smoke","Frozen Vapor")
if use_open_file:
    studies=[]
    for label in labels:
        scene=bpy.data.scenes[label]
        domain=next(obj for obj in scene.objects if obj.modifiers.get("Gas domain"))
        studies.append((scene,domain,domain.modifiers["Gas domain"].domain_settings))
else:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    studies=[scene_make(label) for label in labels]
    bpy.context.window.scene=studies[0][0]
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(root/"Source~"/"Lumenari_SmokeDevelopment_V2.blend"),compress=True)
for scene,domain,d in studies:
    bpy.context.window.scene=scene
    bpy.ops.object.select_all(action="DESELECT")
    domain.select_set(True);bpy.context.view_layer.objects.active=domain
    scene.frame_set(1)
    if d.has_cache_baked_data:
        bpy.ops.fluid.free_data()
    d.cache_directory=str(cache/scene.name.replace(" ","_"))
    print("BAKING",scene.name,flush=True)
    bpy.ops.fluid.bake_data()
    atlas=np.zeros((PIX*CELLS,PIX*CELLS,4),np.uint8)
    total=0
    for frame in range(1,N+1):
        scene.frame_set(frame);bpy.context.view_layer.update()
        evaluated=domain.evaluated_get(bpy.context.evaluated_depsgraph_get()).modifiers[0].domain_settings
        data=np.asarray(evaluated.density_grid,dtype=np.float32)
        rx,ry,rz=evaluated.domain_resolution
        if data.size:
            pixels=render(data.reshape((rz,ry,rx)),domain,scene,scene==studies[1][0])
            total+=np.count_nonzero(pixels[...,3])
            row,col=divmod(frame-1,CELLS)
            atlas[row*PIX:(row+1)*PIX,col*PIX:(col+1)*PIX]=pixels
        if frame in (5,16,32,63): print("FRAME",scene.name,frame,data.size,float(data.max()) if data.size else 0,flush=True)
    if total<1000:raise RuntimeError("No usable Mantaflow density: "+scene.name)
    name="DarkSmoke" if scene==studies[0][0] else "FrozenVapor"
    png(root/"Textures"/f"T_VD_{name}_Mantaflow.png",atlas)
    if name=="DarkSmoke":
        comparison=atlas.copy()
        comparison[...,:3]=(32+atlas[...,0:1]*.64).astype(np.uint8)
        png(root/"Textures"/"T_VD_DarkSmoke_LitComparison.png",comparison)





