"""Run from the repository root with Blender 4.5 -b -Y Fish_Stomp.blend -P Tools/export_fish.py."""
import bpy as b
from pathlib import Path
from math import radians, sin, tau
from mathutils import Quaternion

out = Path.cwd() / 'BigFatFish/Assets/Private'
out.mkdir(parents=True, exist_ok=True)
scene = b.context.scene
arm = b.data.objects['Armature']
head = b.data.objects['head.001'].data.shape_keys
for name, tex in {
    'body':'Ucupaint body Color', 'head':'head Color.png',
    'clothing':'Ucupaint clothing Color', 'hair':'Ucupaint hair Color',
    'expression':'bq.png', 'TiePen':'TiPen_Color_Studio.png', 'headWidth':'head MD'
}.items():
    img = b.data.images[tex]
    assert img.packed_file
    (out / (name+'.png')).write_bytes(img.packed_file.data)

with b.data.libraries.load(str(Path.cwd()/'Fish_Motion.blend')) as (src,dst):
    dst.actions = ['Jump','Walk']

# Sample independent sources first, keeping the original 24 fps and shared rest pose.
bones = arm.pose.bones
samples = []
for name, count in [('Jump',1), ('Walk',25), ('Jump',49), ('Game Over | Stomp',120)]:
    arm.animation_data.action = b.data.actions[name]
    for frame in range(1,count+1):
        scene.frame_set(frame)
        samples.append(([p.matrix_basis.copy() for p in bones],
                        [k.value if name.startswith('Game') else 0 for k in head.key_blocks]))

arm.animation_data_clear()
head.animation_data_clear()
def key(frame,sample,phase=None):
    matrices,face = sample
    for p,mat in zip(bones,matrices):
        p.rotation_mode='QUATERNION'
        p.matrix_basis=mat
        if phase is not None:
            # Breathing, a small ear flick, a travelling wave down the tail.
            def tilt(axis,angle):
                q=p.bone.matrix_local.to_quaternion()
                p.rotation_quaternion=q.inverted()@Quaternion(axis,radians(angle))@q@p.rotation_quaternion
            if p.name=='root': p.location.y+=.006*sin(phase)
            if p.name=='spine': tilt((1,0,0),1.4*sin(phase))
            if p.name=='head': tilt((0,1,0),2.8*sin(phase-.4))
            if p.name in ['ErDuo.L','ErDuo.R']: tilt((0,1,0),(1 if p.name.endswith('L') else -1)*3*sin(phase*2))
            if p.name in ['WeiBa','WeiBa.001','WeiBa.002','WeiBa.003']:
                tilt((0,0,1),5*sin(phase-.45*int(p.name[-1]) if '.' in p.name else phase))
            if p.name=='DaiMao': tilt((1,0,0),4*sin(phase*2))
        p.keyframe_insert('rotation_quaternion', frame=frame)
        if p.name=='root':p.keyframe_insert('location',frame=frame)
    for k,v in zip(head.key_blocks,face):
        if k.name!='Basis':
            k.value=v
            k.keyframe_insert('value',frame=frame)

for f in range(73): key(f,samples[0],tau*f/72)
for f,sample in enumerate(samples[1:],73): key(f,sample)
scene.frame_start=0
scene.frame_end=266
scene.frame_set(0)
b.ops.object.select_all(action='DESELECT')
for obj in scene.objects:
    if obj.type=='MESH':
        for mod in list(obj.modifiers):
            if mod.type!='ARMATURE': obj.modifiers.remove(mod)
        obj.select_set(True)
arm.select_set(True)
b.context.view_layer.objects.active=arm
result=b.ops.export_scene.fbx(filepath=str(out/'Fish.fbx'),use_selection=True,
    object_types={'ARMATURE','MESH'}, use_mesh_modifiers=False, add_leaf_bones=False,
    bake_anim=True,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,
    bake_anim_simplify_factor=0, path_mode='STRIP', axis_forward='-Z',axis_up='Y')
assert 'FINISHED' in result
