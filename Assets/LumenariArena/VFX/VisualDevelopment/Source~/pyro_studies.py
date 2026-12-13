"""Blender 4.5 LTS: two editable Mantaflow studies and six-direction flipbooks."""
import argparse
import math
from pathlib import Path
import struct
import sys
import zlib

import bpy
import numpy as np
from mathutils import Vector

parser = argparse.ArgumentParser()
parser.add_argument("root", type=Path)
parser.add_argument("cache", type=Path)
parser.add_argument("--create", action="store_true")
parser.add_argument("--pilot", action="store_true")
parser.add_argument("--bake", action="store_true")
parser.add_argument("--review", type=Path)
parser.add_argument("--atlases", action="store_true")
parser.add_argument("--sample", type=Path)
options = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
scenes = ("Pyro Explosion", "Frozen Ground Drift")
end = 58


def collection(scene, label):
    group = bpy.data.collections.new(label)
    scene.collection.children.link(group)
    return group


def into(obj, group):
    owners=list(obj.users_collection)
    group.objects.link(obj)
    for owner in owners:
        owner.objects.unlink(obj)
    return obj


def new_box(name, position, size, group):
    bpy.ops.mesh.primitive_cube_add(size=1, location=position)
    obj = bpy.context.object
    obj.name, obj.dimensions = name, size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return into(obj, group)


def set_camera(name, point, focus, size, group):
    bpy.ops.object.camera_add(location=point)
    camera = bpy.context.object
    camera.name = name
    camera.rotation_euler = (Vector(focus) - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type, camera.data.ortho_scale = "ORTHO", size
    return into(camera, group)


def build_scene(label):
    vapor = label == scenes[1]
    scene = bpy.data.scenes.new(label)
    bpy.context.window.scene = scene
    scene.frame_end = end
    scene.render.fps = 24
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.cycles.volume_bounces = 2
    scene.world = bpy.data.worlds.new(label + " neutral world")
    scene.world.use_nodes = True
    background = scene.world.node_tree.nodes.get("Background")
    background.inputs["Color"].default_value = (.19, .19, .19, 1)
    background.inputs["Strength"].default_value = .18
    scene.view_settings.view_transform = "AgX"
    scene.render.film_transparent = True

    domain_group = collection(scene, "Smoke Domain")
    emitter_group = collection(scene, "Frozen Vapor" if vapor else "Emitters")
    fields_group = collection(scene, "Force Fields")
    ground_group = collection(scene, "Collision Ground")
    lights_group = collection(scene, "Lighting")
    cameras_group = collection(scene, "Cameras")

    size = (8.5, 6.8, 4.1) if vapor else (10.4, 8.0, 8.0)
    domain = new_box("Gas volume", (0, 0, size[2] * .5), size, domain_group)
    modifier = domain.modifiers.new("Mantaflow", "FLUID")
    modifier.fluid_type = "DOMAIN"
    gas = modifier.domain_settings
    gas.domain_type = "GAS"
    gas.cache_type = "MODULAR"
    gas.cache_frame_end = end
    gas.cache_data_format = "OPENVDB"
    gas.cache_directory = str(options.cache / label.replace(" ", "_"))
    gas.resolution_max = 64 if options.pilot else (80 if vapor else 96)
    gas.use_adaptive_domain = False
    gas.use_collision_border_bottom = True
    for wall in ("front", "back", "left", "right", "top"):
        setattr(gas, "use_collision_border_" + wall, False)
    gas.alpha, gas.beta = (.015, .01) if vapor else (.10, .23)
    gas.vorticity = .42 if vapor else .84
    gas.time_scale = .80 if vapor else .87
    gas.use_dissolve_smoke = True
    gas.use_dissolve_smoke_log = True
    gas.dissolve_speed = 62 if vapor else 66

    if vapor:
        pulses = [
            ((-.55,.07,.65), (1.00,.57,.52), (-1.7,.5,.18), .72, 1, 7),
            ((.43,-.31,.48), (.84,.52,.38), (2.8,-1.3,.12), .81, 2, 8),
            ((.48,.48,.82), (.65,.53,.46), (1.9,1.37,.28), .67, 5, 11),
            ((-.80,-.46,.40), (.58,.48,.31), (-2.1,-1.3,.06), .63, 5, 10),
        ]
    else:
        pulses = [
            ((.02,.21,1.04), (.82,.73,.92), (.02,.2,2.8), 1, 1, 7),
            ((-.53,-.03,.81), (.59,.53,.56), (-4.6,-.7,1.5), .92, 1, 5),
            ((.61,-.27,.86), (.53,.52,.62), (4.0,-1.7,2.0), .91, 2, 6),
            ((.48,.62,.83), (.60,.52,.53), (1.8,4.8,1.7), .89, 2, 6),
            ((-.46,-.48,.46), (.60,.58,.35), (-2.2,-4.0,.34), .77, 2, 6),
            ((-.34,.46,1.44), (.48,.45,.56), (-1.1,1.3,2.65), .82, 4, 8),
            ((.32,-.05,.39), (.53,.51,.33), (3.1,1.8,.28), .79, 3, 7),
        ]
    for index, (position, scale, velocity, density, start, stop) in enumerate(pulses, 1):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=1, location=position)
        obj = bpy.context.object
        obj.name, obj.scale = f"Burst {index:02d}", scale
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        obj.hide_render = True
        flow = obj.modifiers.new("Gas pulse", "FLUID")
        flow.fluid_type = "FLOW"
        f = flow.flow_settings
        f.flow_type, f.flow_behavior = "SMOKE", "INFLOW"
        f.density, f.temperature = density, .02 if vapor else .22
        f.use_initial_velocity = True
        f.velocity_coord = velocity
        f.velocity_normal = .54 if vapor else 1.83
        for frame, active in ((1, start == 1), (start, True), (stop, False)):
            f.use_inflow = active
            f.keyframe_insert(data_path="use_inflow", frame=frame)
        into(obj, emitter_group)

    for index, (point, strength, eddy_size) in enumerate((
        ((-.65,.15,.66), 4.4 if vapor else 10, 1.28),
        ((.84,.52,1.08), 2.1 if vapor else 6.2, .52),
        ((.00,-.36,.5), 1.15 if vapor else 3.2, .24),
    )):
        bpy.ops.object.effector_add(type="TURBULENCE", location=point)
        field = bpy.context.object
        field.name = f"Eddy {index + 1}"
        field.field.size, field.field.seed = eddy_size, 46 + 23 * index
        for frame, influence in ((1,.2),(5,1),(18,.75),(37,.30),(58,.13)):
            field.field.strength = strength * influence
            field.field.keyframe_insert(data_path="strength", frame=frame)
        into(field, fields_group)

    ground = new_box("Ground deflector", (0, 0, .03), (size[0], size[1], .20), ground_group)
    ground.hide_render = True
    ground.display_type = "WIRE"
    collision = ground.modifiers.new("Gas collider", "FLUID")
    collision.fluid_type = "EFFECTOR"

    focus = (0, 0, 1.12 if vapor else 2.8)
    # The vapor is baked from a higher angle so its low lobes retain depth.
    scene.camera = set_camera("Atlas Camera", (0,-12,6.2 if vapor else 4.4), focus,
                              9.2 if vapor else 10.2, cameras_group)
    set_camera("Three-quarter review", (8,-10,7.1), focus, 9.8 if vapor else 10.5, cameras_group)

    volume = bpy.data.materials.new(label + " · neutral density")
    volume.use_nodes = True
    graph = volume.node_tree
    graph.nodes.clear()
    info = graph.nodes.new("ShaderNodeVolumeInfo")
    gain = graph.nodes.new("ShaderNodeMath")
    gain.operation = "MULTIPLY"
    gain.inputs[1].default_value = 8.0 if vapor else 13.0
    scatter = graph.nodes.new("ShaderNodeVolumePrincipled")
    scatter.inputs["Color"].default_value = (.76,.77,.79,1) if vapor else (.45,.43,.40,1)
    scatter.inputs["Anisotropy"].default_value = .16
    output_node = graph.nodes.new("ShaderNodeOutputMaterial")
    graph.links.new(info.outputs["Density"], gain.inputs[0])
    graph.links.new(gain.outputs[0], scatter.inputs["Density"])
    graph.links.new(scatter.outputs[0], output_node.inputs["Volume"])
    domain.data.materials.append(volume)
    for name, location, power, width in (
        ("White key",(-6,-3,5),2050,2.4),("White rim",(3,4,6),590,2.7),
    ):
        bpy.ops.object.light_add(type="AREA", location=location)
        lamp = bpy.context.object
        lamp.name, lamp.data.energy, lamp.data.size = name, power, width
        lamp.rotation_euler = (Vector(focus) - lamp.location).to_track_quat("-Z", "Y").to_euler()
        into(lamp, lights_group)
    activate(scene, domain)
    return scene, domain


def activate(scene, domain):
    bpy.context.window.scene = scene
    bpy.ops.object.select_all(action="DESELECT")
    domain.select_set(True)
    bpy.context.view_layer.objects.active = domain


def png(path, pixels):
    def block(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    height, width, _ = pixels.shape
    rows = b"".join(b"\x00" + row.tobytes() for row in pixels)
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + block(b"IHDR",struct.pack(">IIBBBBB",width,height,8,6,0,0,0))
                     + block(b"IDAT",zlib.compress(rows,5)) + block(b"IEND",b""))


def density(scene, domain, frame):
    scene.frame_set(frame)
    bpy.context.view_layer.update()
    evaluated = domain.evaluated_get(bpy.context.evaluated_depsgraph_get()).modifiers["Mantaflow"].domain_settings
    x, y, z = evaluated.domain_resolution
    values = np.array(evaluated.density_grid, dtype=np.float32)
    if values.size == 0:
        raise RuntimeError(f"Missing simulation density at {scene.name}: {frame}")
    return values.reshape(z,y,x)


def trilinear(grid, x, y, z):
    nz,ny,nx = grid.shape
    x,y,z = x*(nx-1),y*(ny-1),z*(nz-1)
    valid = (x>=0)&(x<nx-1)&(y>=0)&(y<ny-1)&(z>=0)&(z<nz-1)
    ix,iy,iz = [np.clip(p.astype(np.int32),0,n-2) for p,n in ((x,nx),(y,ny),(z,nz))]
    fx,fy,fz = [np.clip(p-i,0,1) for p,i in ((x,ix),(y,iy),(z,iz))]
    sampled = np.zeros_like(x,dtype=np.float32)
    for dz in (0,1):
        for dy in (0,1):
            for dx in (0,1):
                sampled += grid[iz+dz,iy+dy,ix+dx]*(fx if dx else 1-fx)*(fy if dy else 1-fy)*(fz if dz else 1-fz)
    return sampled*valid


def project(grid, domain, camera, vapor, pixels):
    # Resample in camera-aligned coordinates so light axes agree with UVs.
    # Per-voxel paths accumulate extinction before the camera integrates scattering.
    n = 96
    diameter = camera.data.ortho_scale
    pos = np.linspace(-diameter*.5, diameter*.5, n, dtype=np.float32)
    down, near, right = np.meshgrid(pos[::-1], pos[::-1], pos, indexing="ij")
    basis = np.array(camera.rotation_euler.to_matrix(),dtype=np.float32)
    origin = np.array(camera.location,dtype=np.float32)
    origin -= basis[:,2]*np.linalg.norm(origin-np.array((0,0,1.12 if vapor else 2.8),dtype=np.float32))
    extent = np.array(domain.dimensions,dtype=np.float32)
    low = np.array(domain.location,dtype=np.float32)-extent*.5
    sample = [(origin[i]-low[i]+basis[i,0]*right+basis[i,1]*down+basis[i,2]*near)/extent[i] for i in range(3)]
    d = trilinear(grid,*sample)
    for coordinate, edge in zip(sample,(.08,.08,.065)):
        soft=np.clip(np.minimum(coordinate,1-coordinate)/edge,0,1)
        d *= soft*soft*(3-2*soft)
    d *= (15 if vapor else 23)*diameter/(n-1)
    depth = np.cumsum(d, axis=1)
    weight = -np.expm1(-d)*np.exp(-(depth-d))
    alpha = weight.sum(axis=1)
    total = np.maximum(alpha, 1e-6)
    maps = []
    # +X, +Y and +Z in camera space, followed by the negative axes.
    for positive in (True, False):
        for axis, plus_forward in ((2,False),(0,True),(1,True)):
            forward = positive == plus_forward
            paths = np.cumsum(d if forward else np.flip(d,axis), axis=axis)
            if not forward:
                paths = np.flip(paths,axis)
            shadow = np.exp(-np.maximum(paths-d*.67,0)*.88)
            multiple_scatter = .11*np.exp(-np.maximum(paths-d*.67,0)*.19)
            maps.append((weight*(shadow*.89+multiple_scatter)).sum(axis=1)/total)
    # Store optical coverage separately; secondary alpha stores normalized front depth.
    average_depth = (weight * np.linspace(0,1,n,dtype=np.float32)[None,:,None]).sum(axis=1)/total
    data=np.stack(maps+[alpha,average_depth], axis=-1)
    # Transparent padding per cell; interpolate opacity-weighted RGB when enlarging.
    guard = 5
    values = np.linspace(0,n-1,pixels-2*guard,dtype=np.float32)
    iy = values.astype(np.int32).clip(0,n-2)
    f = values-iy
    def stretch(image):
        horizontal = image[:,iy]*(1-f[None,:])+image[:,iy+1]*f[None,:]
        return horizontal[iy,:]*(1-f[:,None])+horizontal[iy+1,:]*f[:,None]
    opacity = stretch(data[...,6])
    axis = np.linspace(-1,1,len(values),dtype=np.float32)
    xr, yr = np.meshgrid(axis,axis)
    # Optical taper inside the sensor removes the rectangular silhouettes when late diffuse smoke
    # reaches an atlas border. Widen the taper near the floor without chopping off the roll.
    distance=np.sqrt((xr*.96)**2+((yr-.13)*.82)**2)
    radial=np.clip((.995-distance)/.31,0,1)
    screen=np.clip((1-np.maximum(np.abs(xr),np.abs(yr)))/.18,0,1)
    feather=radial*radial*(3-2*radial)*screen*screen*(3-2*screen)
    sheet = np.zeros((pixels,pixels,8),dtype=np.float32)
    interior = sheet[guard:-guard,guard:-guard,:]
    for index in (0,1,2,3,4,5,7):
        interior[...,index]=stretch(data[...,index]*alpha)/np.maximum(opacity,1e-6)
    interior[...,6]=opacity*feather
    return sheet


def rgba(data, indices):
    return (np.clip(data[...,indices],0,1)*255+.5).astype(np.uint8)


def render_review(scene, directory):
    directory.mkdir(parents=True,exist_ok=True)
    first=scene.camera
    third=next(o for o in scene.objects if o.name.startswith("Three-quarter review"))
    scene.render.resolution_x=scene.render.resolution_y=360
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format="PNG"
    scene.render.image_settings.color_mode="RGBA"
    for frame in ((1,4,8,15,28,49) if scene.name==scenes[0] else (5,13,25,44)):
        for camera in ((first,third) if frame in (8,15,13,25) else (first,)):
            scene.camera=camera
            scene.frame_set(frame)
            name=scene.name.replace(" ","_")
            scene.render.filepath=str(directory/f"{name}_{frame:02d}_{'Front' if camera==first else 'Orbit'}.png")
            bpy.ops.render.render(write_still=True)
    scene.camera=first


def atlas(scene, domain):
    vapor=scene.name==scenes[1]
    name="Vapor" if vapor else "Pyro"
    if options.sample:
        raw=project(density(scene,domain,13 if vapor else 12), domain,scene.camera,vapor,320)
        for index in range(6):
            shade=(.037+raw[...,index]*.68)**(1/2.2)
            rgba_out=np.stack((shade,shade,shade,raw[...,6]),axis=-1)
            png(options.sample/f"{name}_Direction_{index}.png",rgba(rgba_out,[0,1,2,3]))
        return
    tiles, cell=6,320
    size=tiles*cell
    positive=np.zeros((size,size,4),dtype=np.uint8)
    negative=positive.copy()
    # Nonlinear playback remaps burst timing in the editable Unity curve.
    for step, frame in enumerate(np.rint(np.linspace(1,end,tiles**2)).astype(int)):
        y,x=divmod(step,tiles)
        field=density(scene,domain,int(frame))
        diffuse_gain=1-np.clip((frame-(20 if vapor else 16))/(29 if vapor else 26),0,1)*.63
        raw=project(field*diffuse_gain, domain,scene.camera,vapor,cell)
        area=np.s_[y*cell:(y+1)*cell,x*cell:(x+1)*cell]
        positive[area]=rgba(raw,[0,1,2,6])
        negative[area]=rgba(raw,[3,4,5,7])
    if not vapor:
        y,x=divmod(7,tiles)
        cell_slice=positive[y*cell:(y+1)*cell,x*cell:(x+1)*cell]
        grey=cell_slice.copy()
        grey[...,:3]=(20+cell_slice[...,1:2]*.80).astype(np.uint8)
        png(options.root/"Textures"/"T_VD_Pyro_WhiteReference_V3.png",grey)
    for pole, data in (("Positive",positive),("Negative",negative)):
        png(options.root/"Textures"/f"T_VD_{name}_SixWay_{pole}_V3.png",data)


if options.create:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    entries=[build_scene(name) for name in scenes]
    activate(*entries[0])
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(options.root/"Source~"/"Lumenari_SmokeDevelopment_V3.blend"),compress=True)
else:
    entries=[(bpy.data.scenes[name],next(o for o in bpy.data.scenes[name].objects if o.modifiers.get("Mantaflow")))
             for name in scenes]
for scene, domain in entries:
    activate(scene,domain)
    gas=domain.modifiers["Mantaflow"].domain_settings
    gas.cache_directory=str(options.cache/scene.name.replace(" ","_"))
    scene.frame_set(1)
    if options.bake:
        if gas.has_cache_baked_data:
            bpy.ops.fluid.free_data()
        print("Baking",scene.name,flush=True)
        bpy.ops.fluid.bake_data()
    if options.review:
        render_review(scene,options.review)
    if options.atlases or options.sample:
        atlas(scene,domain)



