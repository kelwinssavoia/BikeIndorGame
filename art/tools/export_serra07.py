"""Export Serra 07 from a fresh background Blender process. See art/generated/serra-07."""
from pathlib import Path
import struct
import zlib

import bpy
import numpy as np

ART = Path(__file__).resolve().parents[1]
OUT = ART / "generated/serra-07"
SOURCE = ART / "source-assets/ciclistas/Serra07.blend"
GRID = 8
TILE = 128
SIZE = GRID * TILE
TINT_MARGIN = .15
TINT_RANGE = 1 - 2 * TINT_MARGIN


def save_jpg(name, pixels):
    # Use raw channel values for all three maps. Only albedo has been encoded to sRGB.
    image = bpy.data.images.new(name, width=SIZE, height=SIZE, is_data=True)
    rgba = np.ones((SIZE, SIZE, 4), dtype=np.float32)
    rgba[:, :, :3] = pixels
    image.pixels.foreach_set(rgba.ravel())
    image.file_format = 'JPEG'
    image.filepath_raw = str(OUT / name)
    image.save(quality=100)
    bpy.data.images.remove(image)


def save_kit(pixels, name="RiderKit.png"):
    # Independent RGBA channels. Transparent RGB must survive the PNG encoder.
    def chunk(key, data):
        return struct.pack(">I", len(data)) + key + data + struct.pack(">I", zlib.crc32(key + data))

    raw = b"".join(b"\x00" + row.tobytes() for row in pixels[::-1])
    header = struct.pack(">2I5B", pixels.shape[1], pixels.shape[0], 8, 6, 0, 0, 0)
    (OUT / name).write_bytes(
        b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header)
        + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    )


def palette(materials):
    if len(materials) > GRID * GRID:
        raise ValueError("The palette exceeds its UV grid")
    color = np.zeros((SIZE, SIZE, 3))
    mask = np.zeros_like(color)
    normal = np.full_like(color, (.5, .5, 1))
    kit = np.zeros((SIZE, SIZE, 4), dtype=np.uint8)
    y, x = np.indices((TILE, TILE))
    weave = np.sin(x * np.pi / 2) * np.sin((y + x // 2) * np.pi / 2)
    for i, material in enumerate(materials):
        row, column = divmod(i, GRID)
        cell = np.s_[row*TILE:(row+1)*TILE, column*TILE:(column+1)*TILE]
        shader = material.node_tree.nodes.get("Principled BSDF")
        linear = np.array(shader.inputs['Base Color'].default_value[:3])
        if material.get("face_tint"):
            # Match the two complexion gradients in Elenco.blend inside one tile.
            def gradient(axis):
                values = ((axis + .5) / TILE - TINT_MARGIN) / TINT_RANGE
                return np.clip(values, 0, 1)[..., None]
            linear = linear * (1 + gradient(x) * np.array([.044, -.27, -.23]))
            linear = np.clip(linear * (1 - gradient(y) * np.array([.48, .68, .55])), 0, 1)
        color[cell] = np.where(linear < .0031308, 12.92*linear, 1.055*linear**(1/2.4)-.055)
        mask[cell] = (1, shader.inputs['Roughness'].default_value, shader.inputs['Metallic'].default_value)
        region = material.get("rider_kit", 0)
        if region:
            kit[cell][:, :, region-1] = 255
        if region in (1, 2):
            normal[cell][:, :, 0] += weave * .025
            normal[cell][:, :, 1] += np.roll(weave, 1, axis=1) * .025
    save_jpg("RiderColor.jpg", color)
    save_jpg("RiderNormal.jpg", normal)
    save_jpg("RiderMask.jpg", mask)
    save_kit(kit)


def assign_uv(mesh):
    # Box projection per palette tile with a generous gutter for mipmaps.
    coords = np.array([v.co[:] for v in mesh.vertices])
    low, high = coords.min(axis=0), coords.max(axis=0)
    uvw = .5 + .72 * (coords - (low + high) / 2) / np.maximum(.001, high - low)
    uv = mesh.uv_layers.new(name="RiderKit").data
    tints = mesh.attributes.get("FaceTint")
    tinted = {i for i, mat in enumerate(mesh.materials) if mat.get("face_tint")}
    if tinted and tints is None:
        raise ValueError("Missing FaceTint coordinates for the facial material")
    for face in mesh.polygons:
        axis = max(range(3), key=lambda i: abs(face.normal[i]))
        row, column = divmod(face.material_index, GRID)
        for i in face.loop_indices:
            index = mesh.loops[i].vertex_index
            u, v = uvw[index, (axis+1) % 3], uvw[index, (axis+2) % 3]
            if face.material_index in tinted:
                flush, shadow, _ = tints.data[index].vector
                # Retain a small projection in evenly colored areas for tangent generation.
                u = TINT_MARGIN + TINT_RANGE * flush + .004 * (u - .5)
                v = TINT_MARGIN + TINT_RANGE * shadow + .004 * (v - .5)
            uv[i].uv = ((column + u) / GRID, (row + v) / GRID)


def export():
    if not bpy.app.background or Path(bpy.data.filepath).resolve() != SOURCE.resolve():
        raise RuntimeError("Run with blender --background art/source-assets/ciclistas/Serra07.blend")
    OUT.mkdir(parents=True, exist_ok=True)
    rig = bpy.data.objects["Serra_07"]
    context = bpy.context
    bpy.ops.object.select_all(action="DESELECT")
    rig.animation_data_clear()
    rig.data.pose_position = 'REST'
    for bone in rig.pose.bones:
        bone.matrix_basis.identity()
    parts = [obj for obj in rig.children if obj.type == 'MESH']
    for obj in parts:
        context.view_layer.objects.active = obj
        obj.select_set(True)
        for modifier in list(obj.modifiers):
            if modifier.type != 'ARMATURE':
                bpy.ops.object.modifier_apply(modifier=modifier.name)
    bpy.ops.object.join()
    rider = context.active_object
    rider.name = "Serra07"
    mesh = rider.data
    palette(mesh.materials)
    assign_uv(mesh)
    mesh.materials.clear()
    material = bpy.data.materials.new("Serra07")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    albedo = nodes.new("ShaderNodeTexImage")
    albedo.image = bpy.data.images.load(str(OUT / "RiderColor.jpg"))
    material.node_tree.links.new(albedo.outputs[0], nodes.get("Principled BSDF").inputs["Base Color"])
    mesh.materials.append(material)
    mesh.calc_loop_triangles()
    print("Serra07", len(mesh.vertices), "vertices,", len(mesh.loop_triangles), "triangles")
    assert all(0 < len(v.groups) <= 4 for v in mesh.vertices)
    rig.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=str(OUT / "Rider.fbx"), use_selection=True, axis_forward='-Z', axis_up='Y',
        apply_scale_options='FBX_SCALE_UNITS', add_leaf_bones=False, bake_anim=False,
        object_types={'ARMATURE', 'MESH'}, path_mode='RELATIVE', use_triangles=True,
    )


if __name__ == "__main__":
    export()
