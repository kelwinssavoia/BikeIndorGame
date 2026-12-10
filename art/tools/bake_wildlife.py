"""Pack the four single-mesh Meshy GLBs for the offline Unity player."""
from pathlib import Path
import io
import json
import struct
from PIL import Image

root = Path(__file__).resolve().parents[2]
out = root / "Game/Assets/Trilha/Resources/Wildlife"
out.mkdir(exist_ok=True)
for path in sorted((root / "art/generated/fauna-v7").glob("*.glb")):
    if path.stem == "Deer-Run": continue
    with path.open("rb") as f:
        assert f.read(4) == b"glTF"
        f.read(8)
        size, kind = struct.unpack("<II", f.read(8))
        scene = json.loads(f.read(size))
        size, kind = struct.unpack("<II", f.read(8))
        buf = f.read(size)

    def view(index):
        ref = scene["bufferViews"][index]
        pos = ref.get("byteOffset", 0)
        return buf[pos:pos + ref["byteLength"]]

    def values(index, fmt):
        ref = scene["accessors"][index]
        return list(struct.iter_unpack(fmt, view(ref["bufferView"])))

    (mesh,) = scene["meshes"]
    (primitive,) = mesh["primitives"]
    attrs = primitive["attributes"]
    positions = values(attrs["POSITION"], "<fff")
    normals = values(attrs["NORMAL"], "<fff")
    uvs = values(attrs["TEXCOORD_0"], "<ff")
    indices = values(primitive["indices"], "<I")
    low = min(y for _,y,_ in positions)
    with (out / (path.stem + ".bytes")).open("wb") as f:
        f.write(struct.pack("<II", len(positions), len(indices)))
        for (x,y,z),(nx,ny,nz),(u,v) in zip(positions,normals,uvs):
            f.write(struct.pack("<8f",-x,y-low,z,-nx,ny,nz,u,1-v))
        for i in range(0,len(indices),3):
            f.write(struct.pack("<3H",indices[i][0],indices[i+2][0],indices[i+1][0]))

    material = scene["materials"][primitive["material"]]["pbrMetallicRoughness"]
    image = scene["images"][scene["textures"][material["baseColorTexture"]["index"]]["source"]]
    tex = Image.open(io.BytesIO(view(image["bufferView"]))).convert("RGB")
    tex.thumbnail((1024,1024),Image.Resampling.LANCZOS)
    tex.save(out / (path.stem + ".jpg"),quality=91)
