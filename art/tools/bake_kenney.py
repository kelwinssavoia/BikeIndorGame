"""Bake community and Meshy models into the trail mesh library and extract rider motion."""
from PIL import Image
import math
import io
import json
import struct
from pathlib import Path
from zipfile import ZipFile

root = Path(__file__).resolve().parents[2]
parts = {}
kit = ZipFile(root / 'art/source-assets/nature-kit.zip')
palette = {'woodBark':'85503A','leafsGreen':'4CB678','leafsDark':'277E68',
           'leafs':'429B66','stone':'8F9B99','rock':'9C9F99'}
for name in ['tree_pineRoundF','rock_largeA','grass_large','flower_yellowA','flower_redA',
             'stump_old','flower_purpleA','log_stack']:
    path = 'Models/OBJ format/' + name
    materials = {}
    for line in kit.read(path+'.mtl').decode().splitlines():
        row = line.split()
        if row[:1] == ['newmtl']: label = row[1]
        if row[:1] == ['Kd']:
            if name.startswith(('rock_', 'stone_')):
                materials[label] = bytes.fromhex('9A9E98' if label == 'dirt' else 'B9BCAB')
            else:
                materials[label] = bytes.fromhex(palette[label]) if label in palette else bytes(round(float(x)*225) for x in row[1:4])
    verts, faces = [], []
    for line in kit.read(path+'.obj').decode().splitlines():
        row = line.split()
        if row[:1] == ['v']: verts.append(tuple(map(float,row[1:4])))
        if row[:1] == ['usemtl']: color = materials[row[1]]
        if row[:1] == ['f']:
            ids = [int(i.split('/')[0])-1 for i in row[1:]]
            faces.extend(((ids[0],ids[i],ids[i+1]),color) for i in range(1,len(ids)-1))
    parts[name] = verts,faces

# Recover head and jersey geometry from the medium protagonist, in bind pose.
z = ZipFile(root / 'art/source-assets/animated-characters-protagonists.zip')
b = z.read('Models/GLB format/character-medium.glb')
n, = struct.unpack_from('<I',b,12)
j = json.loads(b[20:20+n]); binary = b[28+n:]
def accessor(i):
    a = j['accessors'][i]; view = j['bufferViews'][a['bufferView']]
    fmt = '<' + {5126:'f',5121:'B',5123:'H',5125:'I'}[a['componentType']]*{'VEC4':4,'VEC3':3,'VEC2':2,'SCALAR':1}[a['type']]
    return [struct.unpack_from(fmt,binary,view.get('byteOffset',0)+a.get('byteOffset',0)+k*view.get('byteStride',struct.calcsize(fmt))) for k in range(a['count'])]
vs, joints, weights, indices = [accessor(i) for i in (0,5,6,7)]
names = [j['nodes'][x]['name'] for x in j['skins'][0]['joints']]
for part, bones, color in [('head',{'Head','Neck'},'C78D64'),('jersey',{'Chest','Spine','UpperChest','Hips','LeftShoulder','RightShoulder'},'F56B31')]:
    tris=[]
    for i in range(0,len(indices),3):
        tri=[x[0] for x in indices[i:i+3]]
        labels=[names[joints[v][max(range(4),key=lambda k:weights[v][k])]] for v in tri]
        if sum(x in bones for x in labels)>=2: tris.append(tri)
    used=sorted({i for tri in tris for i in tri}); remap={v:k for k,v in enumerate(used)}
    lo=[min(vs[v][d] for v in used) for d in range(3)]
    hi=[max(vs[v][d] for v in used) for d in range(3)]
    coords=[tuple((vs[v][d]-(lo[d]+hi[d])/2)/(hi[d]-lo[d]) for d in range(3)) for v in used]
    parts[part]=coords,[(tuple(remap[v] for v in tri),bytes.fromhex(color)) for tri in tris]
# Flatten the KayKit gradient atlas onto the small foliage/stone triangles for batching.
b = (root/'art/source-assets/kaykit-forest-selection.glb').read_bytes()
n = struct.unpack_from('<I',b,12)[0]
j = json.loads(b[20:20+n]); binary = b[28+n:]
v = j['bufferViews'][j['images'][0]['bufferView']]
start = v.get('byteOffset',0)
atlas = Image.open(io.BytesIO(binary[start:start+v['byteLength']])).convert('RGB')
for m in j['meshes']:
    name = m['name'].replace('_Color1','')
    if name not in {'Tree_1_C','Tree_3_C','Tree_4_A','Tree_4_C','Rock_1_J','Rock_2_G',
                    'Rock_3_E','Rock_3_Q','Grass_2_D','Bush_1_E','Bush_3_B'}: continue
    prim = m['primitives'][0]
    verts = accessor(prim['attributes']['POSITION'])
    coords = accessor(prim['attributes']['TEXCOORD_0'])
    indices = [v[0] for v in accessor(prim['indices'])]
    ymin = min(v[1] for v in verts); ymax = max(v[1] for v in verts)
    base = ymin if name.startswith('Tree') else 0
    scale = (1.55 if name.startswith('Tree') else .55 if name.startswith('Bush') else .3 if name.startswith('Grass') else 1)/(ymax-ymin)
    verts = [(x*scale,(y-base)*scale,z*scale) for x,y,z in verts]
    faces=[]
    for off in range(0,len(indices),3):
        ids=indices[off:off+3]
        u,v=(sum(coords[i][d] for i in ids)/3 for d in range(2))
        rgb=atlas.getpixel((min(atlas.width-1,int((u%1)*atlas.width)),min(atlas.height-1,int((v%1)*atlas.height))))
        faces.append((ids,bytes(rgb)))
    parts[name]=verts,faces

# Bind the approved Meshy meshes to the same local palette as the community assets.
for name in ('helmet', 'log'):
    b = (root/'art/generated'/name/'source.glb').read_bytes()
    n, = struct.unpack_from('<I', b, 12)
    j = json.loads(b[20:20+n]); binary = b[28+n:]
    prim = j['meshes'][0]['primitives'][0]
    verts = accessor(prim['attributes']['POSITION'])
    indices = [v[0] for v in accessor(prim['indices'])]
    faces = []
    for off in range(0, len(indices), 3):
        ids = indices[off:off+3]
        x,y,zpos = (sum(verts[v][d] for v in ids)/3 for d in range(3))
        if name == 'helmet':
            rgb = '253C3C' if y < -.10 else ('168C8C' if y < -.03 else '26C1B4')
        else:
            growth = math.sin(x*19 + math.atan2(y,zpos)*12)
            rgb = ('D99F69' if abs(x) > .44 else '855036' if growth < -.4 else 'A3633F' if growth > .5 else '925637')
        faces.append((ids,bytes.fromhex(rgb)))
    parts['meshy_'+name] = verts,faces

# Retarget the authored upper-body motion while retaining procedural pedal and grip contacts.
motion = {}
for name in ('idle','crouch'):
    b = z.read('Animations/GLB format/'+name+'.glb')
    n, = struct.unpack_from('<I', b, 12)
    j = json.loads(b[20:20+n]); binary = b[28+n:]
    clip = next(a for a in j['animations'] if a['name'].lower()==name)
    curves = {}
    for channel in clip['channels']:
        target=channel['target']; bone=j['nodes'][target['node']]['name']
        if (bone,target['path']) not in [('Spine','rotation'),('Head','rotation'),('HipsCtrl','translation')]: continue
        sampler=clip['samplers'][channel['sampler']]
        times=accessor(sampler['input']); values=accessor(sampler['output'])
        curves[bone]=[{'t':t[0],'v':dict(zip('xyzw',v))} for t,v in zip(times,values)]
    motion[name]=curves
(root/'Game/Assets/Trilha/Resources/RiderMotion.json').write_text(json.dumps(motion,separators=(',',':')))

out = io.BytesIO()
out.write(struct.pack('<i',len(parts)))
for name,(vertices,faces) in parts.items():
    label=name.encode(); out.write(bytes([len(label)])+label+struct.pack('<ii',len(vertices),len(faces)))
    for v in vertices: out.write(struct.pack('<fff',*v))
    for tri,color in faces: out.write(struct.pack('<HHH',*tri)+color)
(root/'Game/Assets/Trilha/Resources/ForestKit.bytes').write_bytes(out.getvalue())
