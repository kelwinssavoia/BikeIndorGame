"""Blender background script: bake the Meshy deer rig into one looping vertex clip."""
import bpy
from pathlib import Path
import struct

root=Path(__file__).resolve().parents[2]
out=root/'Game/Assets/Trilha/Resources/Wildlife'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(root/'art/generated/fauna-v7/Deer-Run.glb'))
scene=bpy.context.scene
deer=max((o for o in scene.objects if o.type=='MESH'),key=lambda o:len(o.data.vertices))
rig=next(o for o in scene.objects if o.type=='ARMATURE')
action=rig.animation_data.action if rig.animation_data else None
if not action:
    action=max(bpy.data.actions,key=lambda a:a.frame_range[1]-a.frame_range[0])
    rig.animation_data_create().action=action
start,end=action.frame_range
assert end>start
deer.data.calc_loop_triangles()
mapping={}; points=[]; triangles=[]
uv=deer.data.uv_layers.active.data
for tri in deer.data.loop_triangles:
    for loop in reversed(tri.loops):
        v=deer.data.loops[loop].vertex_index
        key=(v,tuple(uv[loop].uv))
        if key not in mapping:
            mapping[key]=len(points);points.append(key)
        triangles.append(mapping[key])
def unity(p): return (-p.x,p.z,-p.y)
frames=[]
for k in range(24):
    f=start+(end-start)*k/24
    scene.frame_set(int(f),subframe=f-int(f))
    obj=deer.evaluated_get(bpy.context.evaluated_depsgraph_get())
    verts=obj.data.vertices
    world=[unity(obj.matrix_world @ v.co) for v in verts]
    if k==0:
        mat=obj.matrix_world.to_3x3().inverted().transposed()
        normals=[unity((mat @ v.normal).normalized()) for v in verts]
    frames.append(world)
scale=max(max(v[1] for v in frame)-min(v[1] for v in frame) for frame in frames)
def normalized(frame):
    xs,ys,zs=zip(*frame)
    midx=(max(xs)+min(xs))/2;midz=(max(zs)+min(zs))/2;floor=min(ys)
    return [((x-midx)/scale,(y-floor)/scale,(z-midz)/scale) for x,y,z in frame]
frames=[normalized(f) for f in frames]
with (out/'Deer.bytes').open('wb') as f:
    f.write(struct.pack('<II',len(points),len(triangles)))
    for v,st in points:
        f.write(struct.pack('<8f',*frames[0][v],*normals[v],*st))
    f.write(struct.pack('<'+'H'*len(triangles),*triangles))
with (out/'DeerGait.bytes').open('wb') as f:
    f.write(struct.pack('<II',len(frames),len(points)))
    for frame in frames:
        for v,_ in points:
            f.write(struct.pack('<3h',*(round(x*16000) for x in frame[v])))
print('Deer gait:',action.name,tuple(action.frame_range),len(points),'vertices',len(frames),'poses')
