"""Bake the KayKit City Builder Bits glTF selection to the game's vertex colour format.

Pass a checkout of KayKit-Game-Assets/KayKit-City-Builder-Bits-1.0 as the argument.
"""
import io
import json
import struct
import sys
from zipfile import ZipFile
from pathlib import Path
from PIL import Image

assets = Path(sys.argv[1]) / "addons/kaykit_city_builder_bits/Assets/gltf"
out = Path(__file__).resolve().parents[2] / "Game/Assets/Trilha/Resources/Neon/CityKit.bytes"
atlas = Image.open(assets / "citybits_texture.png").convert("RGB")
names = ["road_straight", "streetlight", "car_taxi", "car_sedan", "car_hatchback"]
names += [f"building_{letter}_withoutBase" for letter in "ACDEFH"]
buffer = io.BytesIO()
buffer.write(struct.pack("<i", len(names) + 1))

for name in names:
    model = json.loads((assets / f"{name}.gltf").read_text())
    binary = (assets / model["buffers"][0]["uri"]).read_bytes()

    def read(index):
        a = model["accessors"][index]
        view = model["bufferViews"][a["bufferView"]]
        kind = {5126: "f", 5123: "H", 5125: "I", 5121: "B"}[a["componentType"]]
        fmt = "<" + kind * {"SCALAR": 1, "VEC3": 3, "VEC2": 2}[a["type"]]
        offset = a.get("byteOffset", 0) + view.get("byteOffset", 0)
        stride = view.get("byteStride", struct.calcsize(fmt))
        return [struct.unpack_from(fmt, binary, offset + i * stride) for i in range(a["count"])]

    verts, faces = [], []
    for node in model["nodes"]:
        # The selected models use identity roots and translation-only wheel mounts.
        assert not {"scale", "rotation", "matrix"}.intersection(node)
        shift = node.get("translation", [0, 0, 0])
        for prim in model["meshes"][node["mesh"]]["primitives"]:
            base = len(verts)
            verts.extend(tuple(p[k] + shift[k] for k in range(3)) for p in read(prim["attributes"]["POSITION"]))
            uvs = read(prim["attributes"]["TEXCOORD_0"])
            ids = [v[0] for v in read(prim["indices"])]
            for i in range(0, len(ids), 3):
                tri = ids[i:i+3]
                u, v = (sum(uvs[j][k] for j in tri) / 3 for k in range(2))
                color = atlas.getpixel((int((u % 1) * atlas.width), int((v % 1) * atlas.height)))
                faces.append(struct.pack("<HHHBBB", *(j+base for j in tri), *color))
    # Center every piece horizontally and normalize its bounding box to one metre.
    low, high = ([f(v[k] for v in verts) for k in range(3)] for f in (min, max))
    buffer.write(bytes([len(name)]) + name.encode() + struct.pack("<ii", len(verts), len(faces)))
    for p in verts:
        q = [(p[k]-low[k]) / (high[k]-low[k]) for k in range(3)]
        buffer.write(struct.pack("<fff", q[0]-.5, q[1], q[2]-.5))
    buffer.writelines(faces)
# Kenney's palm, already present in the project source archive.
palm_name = "tree_palmDetailedTall"
with ZipFile(Path(__file__).resolve().parents[1] / "source-assets/nature-kit.zip") as nature:
    rows = nature.read("Models/OBJ format/" + palm_name + ".obj").decode().splitlines()
verts, faces = [], []
for row in rows:
    words = row.split()
    if words[:1] == ["v"]:
        verts.append(tuple(map(float, words[1:4])))
    if words[:1] == ["usemtl"]:
        ink = bytes.fromhex("927784" if words[1] == "woodBark" else "4AB3A2")
    if words[:1] == ["f"]:
        tri = [int(c.split("/")[0])-1 for c in words[1:]]
        for k in range(1,len(tri)-1):
            faces.append(struct.pack("<HHH",tri[0],tri[k],tri[k+1]) + ink)
buffer.write(bytes([len(palm_name)]) + palm_name.encode() + struct.pack("<ii",len(verts),len(faces)))
for p in verts:
    buffer.write(struct.pack("<fff",*p))
buffer.writelines(faces)
out.write_bytes(buffer.getvalue())
