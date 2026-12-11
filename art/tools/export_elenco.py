"""Export eight independent skinned riders and eight bikes from Elenco.blend."""
import math
from pathlib import Path
import sys
import bpy

TOOLS = Path(__file__).resolve().parent
sys.path.insert(0, str(TOOLS))
import export_serra07 as atlas

SOURCE = TOOLS.parent / "source-assets/ciclistas/Elenco.blend"
OUTPUT = TOOLS.parent / "generated/elenco"
context = bpy.context


# A second UV channel indexes the eight actual panel designs from the Blender
# scenes. Faces stay fitted to their own rider, even when sleeve lengths change.
class Wardrobe:
    def __init__(self, scenes):
        self.rigs = [next(o for o in s.objects if o.type == 'ARMATURE') for s in scenes]
        self.ids = [rig.name.removeprefix("Rig_") for rig in self.rigs]
        self.designs = {}
        for rig in self.rigs:
            for obj in rig.children:
                key = obj.name.split(" · ", 1)[-1]
                if key[:2] not in ("12", "19", "23"):
                    continue
                mesh = obj.data
                self.designs.setdefault(key, []).append(
                    [mesh.materials[f.material_index] for f in mesh.polygons])
        for patterns in self.designs.values():
            assert len(patterns) == 8 and len(set(map(len, patterns))) == 1

    def panels(self, rider):
        mesh = rider.data
        slots = {}
        rows = atlas.np.zeros((8, 128, 4), dtype=atlas.np.uint8)
        skin = bpy.data.materials[rider.name + " · Pele"]

        def panel(materials):
            if materials in slots:
                return slots[materials]
            index = len(slots) + 1
            slots[materials] = index
            for i, mat in enumerate(materials):
                if mat.name.endswith(" · Pele"):
                    mat = skin
                linear = atlas.np.array(mat.diffuse_color[:3])
                srgb = atlas.np.where(linear < .0031308, 12.92*linear, 1.055*linear**(1/2.4)-.055)
                rows[i, index, :3] = atlas.np.rint(255 * srgb)
                rows[i, index, 3] = 255 if mat.get("rider_kit") else 0
            return index

        # Applied after subdivision. The panel attribute survives subdivision and joining.
        uv = mesh.uv_layers.new(name="Uniform", do_init=False).data
        parts = mesh.attributes["Garment"].data
        patterns = mesh.attributes["Pattern"].data
        for face in mesh.polygons:
            part = parts[face.index].value
            if not part:
                continue
            code = patterns[face.index].value
            if code:
                key, polygon = self.patterns[code-1]
                materials = tuple(p[polygon] for p in self.designs[key])
            else:
                mat = mesh.materials[face.material_index]
                suffix = mat.name[3:]
                materials = tuple(bpy.data.materials.get(uid + suffix, mat) for uid in self.ids)
            column = panel(materials)
            for loop in face.loop_indices:
                uv[loop].uv = ((column + .5) / 128, part / 4)
        atlas.save_kit(rows, "RiderStyles.png")

    def tag(self, rig):
        self.patterns = []
        for obj in rig.children:
            key = obj.name.split(" · ", 1)[-1]
            if not key[:2].isdigit() or not 8 <= int(key[:2]) <= 25:
                continue
            number = int(key[:2])
            group = 4 if number < 12 else 3 if number >= 24 else 2 if number in (17, 22, 23) else 1
            mesh = obj.data
            mesh.attributes.new("Garment", 'INT', 'FACE')
            mesh.attributes.new("Pattern", 'INT', 'FACE')
            parts = mesh.attributes["Garment"].data
            patterns = mesh.attributes["Pattern"].data
            for f in mesh.polygons:
                parts[f.index].value = group
                if key in self.designs:
                    self.patterns.append((key, f.index))
                    patterns[f.index].value = len(self.patterns)


def prepare_material(objects, name):
    # Each object shares a palette. Its polygon material indices are local to its slots.
    colors = list(dict.fromkeys(mat for obj in objects for mat in obj.data.materials))
    atlas.OUT.mkdir(exist_ok=True, parents=True)
    if name == "Bike":
        for mat in colors:
            mat["rider_kit"] = int(mat.name.endswith(("MTB  /  Esmalte", "MTB  /  Esmeralda")))
    atlas.palette(colors)
    if name == "Bike":
        (atlas.OUT / "RiderKit.png").replace(atlas.OUT / "BikeKit.png")
        for suffix in ("Color", "Normal", "Mask"):
            (atlas.OUT / f"Rider{suffix}.jpg").replace(atlas.OUT / f"Bike{suffix}.jpg")
    material = bpy.data.materials.new(atlas.OUT.name + " " + name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(str(atlas.OUT / (name + "Color.jpg")))
    material.node_tree.links.new(tex.outputs[0], nodes.get("Principled BSDF").inputs["Base Color"])
    for obj in objects:
        mesh = obj.data
        mapped = [colors.index(mesh.materials[p.material_index]) for p in mesh.polygons]
        mesh.materials.clear()
        for color in colors:
            mesh.materials.append(color)
        for face, index in zip(mesh.polygons, mapped):
            face.material_index = index
        atlas.assign_uv(mesh)
        if name == "Rider":
            wardrobe.panels(obj)
        mesh.materials.clear()
        mesh.materials.append(material)
        mesh.calc_loop_triangles()


def save(name):
    status = bpy.ops.export_scene.fbx(
        filepath=str(atlas.OUT / (name + ".fbx")), use_selection=True, axis_forward="-Z",
        axis_up="Y", apply_scale_options="FBX_SCALE_UNITS", add_leaf_bones=False,
        bake_anim=False, object_types={"ARMATURE", "MESH"}, path_mode="RELATIVE",
        use_triangles=True, colors_type="NONE",  # Face colors are in the atlas.
    )
    assert status == {"FINISHED"}


def simplify_head(obj):
    # Keep the source fully subdivided. Only reduce the rigid meshes in the FBX.
    mesh = obj.data
    if mesh.attributes.get("FaceTint") is not None:
        ratio = .38
    elif "Casco aerodinâmico" in obj.name:
        ratio = .45
    elif "Nuca" in obj.name:
        ratio = .33
    else:
        return
    # Protect the borders of lips, eyelids, hair highlights and stripes on the shell.
    first = {}
    borders = set()
    for face in mesh.polygons:
        for index in face.vertices:
            if first.setdefault(index, face.material_index) != face.material_index:
                borders.add(index)
    interior = obj.vertex_groups.new(name="Interior")
    interior.add(list(first.keys() - borders), 1, 'REPLACE')
    modifier = obj.modifiers.new("Detalhe FBX", "DECIMATE")
    modifier.ratio = ratio
    group_name = interior.name
    modifier.vertex_group = group_name
    bpy.ops.object.modifier_move_to_index(modifier=modifier.name, index=0)
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    obj.vertex_groups.remove(obj.vertex_groups[group_name])


def export_rider(scene):
    rig = next(obj for obj in scene.objects if obj.type == "ARMATURE")
    assert len(rig.data.bones) == 18
    atlas.OUT = OUTPUT / "Ciclistas" / rig.name.removeprefix("Rig_")
    bpy.ops.object.select_all(action="DESELECT")
    wardrobe.tag(rig)
    rig.animation_data_clear()
    rig.data.pose_position = "REST"
    for bone in rig.pose.bones:
        bone.matrix_basis.identity()
    for obj in list(rig.children):
        if obj.type != "MESH":
            continue
        context.view_layer.objects.active = obj
        obj.select_set(True)
        for modifier in list(obj.modifiers):
            if modifier.type != "ARMATURE":
                bpy.ops.object.modifier_apply(modifier=modifier.name)
        simplify_head(obj)
    bpy.ops.object.join()
    rider = context.active_object
    rider.name = atlas.OUT.name
    assert all(0 < len(v.groups) <= 4 for v in rider.data.vertices)
    prepare_material([rider], "Rider")
    rig.select_set(True)
    save("Rider")
    print(atlas.OUT.name, len(rider.data.loop_triangles), "triangles", flush=True)


def export_bike(scene):
    atlas.OUT = OUTPUT / "Bikes" / ("B" + scene["numero"])
    bpy.ops.object.select_all(action="DESELECT")
    parts = [obj for obj in scene.objects if "parte" in obj]
    assert len(parts) == 7
    for obj in parts:
        obj.animation_data_clear()
        obj.select_set(True)
        # Crank angle zero in the game's coordinate system.
        obj.name = obj["parte"]
        obj.rotation_euler.x = math.pi if obj.name == "CrankLeft" else 0
        if obj.name.startswith("Pedal"):
            obj.location.z = .283 if obj.name == "PedalLeft" else .577
            obj.location.y = .07
        if obj.name == "Frame":
            context.view_layer.objects.active = obj
    prepare_material(parts, "Bike")
    save("Bike")
    print(atlas.OUT.name, sum(len(obj.data.loop_triangles) for obj in parts), "triangles", flush=True)
    for obj in parts:
        obj.name = atlas.OUT.name + "_" + obj.name


if __name__ == "__main__":
    if not bpy.app.background or Path(bpy.data.filepath).resolve() != SOURCE.resolve():
        raise RuntimeError("Open Elenco.blend in a fresh background Blender process")
    scenes = sorted((s for s in bpy.data.scenes if "index" in s), key=lambda s: s["index"])
    assert len(scenes) == 8
    riders_only = "--" in sys.argv and "--riders-only" in sys.argv[sys.argv.index("--") + 1:]
    wardrobe = Wardrobe(scenes)
    for scene in scenes:
        context.window.scene = scene
        scene.frame_set(1)
        export_rider(scene)
        if not riders_only:
            export_bike(scene)
