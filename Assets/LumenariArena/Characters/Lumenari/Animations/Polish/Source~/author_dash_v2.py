"""Author two control Actions from the approved ready pose; export deform-only copies."""
from pathlib import Path
import bpy

folder = Path(bpy.data.filepath).parent
template = (folder / "author_spear_blocking.py").read_text(encoding="utf-8-sig")
exec(template[:template.index("action = bpy.data.actions.new")])
exporter = (folder / "export_spear_v2.py").read_text(encoding="utf-8-sig")
exporter = exporter.replace('assert controls.animation_data.action.name == "AN_Lumenari_GlacialSpear_V2"', '')
exporter = exporter.replace('range(1, 42)', 'range(1, 12)').replace('1,41','1,11')
exporter = exporter.replace('bpy.data.objects["Armature"].name = "SourceArmature"', '')
actions = []
for kind, poses in {
    "Ground": [(1,"READY",0,0,0,0), (2,"ACCELERATION",13,3,-1.4,5),
               (4,"TRAVEL",17,4,-.8,8), (7,"FOLLOW_THROUGH",9,1,0,6),
               (11,"RECOVERY",0,0,0,0)],
    "Air": [(1,"READY",0,0,0,0), (2,"ACCELERATION",19,3,1,7),
            (4,"TRAVEL",26,4,1.5,10), (7,"FOLLOW_THROUGH",13,2,.5,7),
            (11,"RECOVERY",0,0,0,0)],
}.items():
    action = bpy.data.actions.new("AN_Lumenari_Dash_" + kind + "_V2")
    action.use_fake_user = True
    slot = action.slots.new("OBJECT", controls.name)
    controls.animation_data.action = action
    controls.animation_data.action_slot = slot
    for frame, label, lean, forward, drop, sweep in poses:
        scene.frame_set(frame)
        for bone in bones:
            bone.matrix_basis = neutral[bone.name]
        staff["Grip L"] = 0.0
        refresh()
        offset("CTRL_Pelvis", (0,forward,drop), (-lean*.30,0,0))
        offset("CTRL_Chest", angles=(-lean*.70,0,-sweep*.45))
        offset("CTRL_Head", angles=(lean*.47,0,sweep*.30))
        offset("CTRL_Staff", (0,-sweep*.42,0), (-sweep*1.4,0,-sweep*.35))
        offset("CTRL_Hand_IK_L", (-sweep*.2,-sweep*.55,0), (0,0,-sweep))
        offset("CTRL_ElbowPole_L", (-sweep*.4,-sweep*.3,0))
        offset("CTRL_Foot_IK_L", (0,-sweep*.55,drop*.4), (sweep,0,0))
        offset("CTRL_Foot_IK_R", (-sweep*.22,-sweep*.25,drop*.5), (sweep*.8,0,0))
        offset("CTRL_Sleeve_L", angles=(-sweep*.55,0,0))
        offset("CTRL_Sleeve_R", angles=(-sweep*.45,0,0))
        for bone in bones:
            if not bone.name.startswith("MCH_") and bone.name != "GRIP_Right":
                for path in ("location","rotation_quaternion"):
                    bone.keyframe_insert(path,frame=frame,group=bone.name)
        staff.keyframe_insert('["Grip L"]',frame=frame,group=staff.name)
        action.pose_markers.new(label).frame = frame
    for curve in action.layers[0].strips[0].channelbag(slot).fcurves:
        for key in curve.keyframe_points:
            key.interpolation = "BEZIER"
            key.handle_left_type = key.handle_right_type = "AUTO_CLAMPED"
    actions.append((action, slot))

destination = folder / "Lumenari_AnimationPolish_V9.blend"
assert not destination.exists(), destination
scene.frame_set(4)
bpy.ops.wm.save_as_mainfile(filepath=str(destination), compress=True)
original_armature = bpy.data.objects["Armature"]
original_armature.name = "Dash_SourceArmature"
for action, slot in actions:
    controls.animation_data.action = action
    controls.animation_data.action_slot = slot
    bpy.context.window.scene = scene
    exec(exporter, {})
    baked_scene = bpy.context.scene
    baked_armature = baked_scene.objects["Armature"]
    bpy.context.window.scene = scene
    bpy.data.objects.remove(baked_armature, do_unlink=True)
    bpy.data.scenes.remove(baked_scene)
