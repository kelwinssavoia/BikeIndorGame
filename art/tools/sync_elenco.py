"""Install the Blender exports in Unity. Preserve existing import settings and GUIDs."""
from pathlib import Path
import re
import shutil
import uuid

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "art/generated/elenco"
RESOURCES = ROOT / "Game/Assets/Trilha/Resources"
DEST = RESOURCES / "Elenco"
TEMPLATES = RESOURCES / "Neon/Orla"


def meta(path, template, style_table=False):
    target = Path(str(path) + ".meta")
    if target.exists():
        return
    settings = Path(str(template) + ".meta").read_text()
    guid = uuid.uuid5(uuid.NAMESPACE_URL, path.relative_to(ROOT).as_posix()).hex
    settings = re.sub(r"(?m)^guid: .*", "guid: " + guid, settings)
    if style_table:
        settings = settings.replace("filterMode: 1", "filterMode: 0").replace(
            "enableMipMap: 1", "enableMipMap: 0").replace("sRGBTexture: 0", "sRGBTexture: 1")
    if path.name == "Bike.fbx":
        settings = settings.replace("importAnimation: 1", "importAnimation: 0").replace(
            "animationType: 2", "animationType: 0").replace("optimizeBones: 1", "optimizeBones: 0")
    target.write_text("\n".join(line.rstrip() for line in settings.splitlines()) + "\n")


def install():
    for folder in (DEST, DEST / "Ciclistas", DEST / "Bikes"):
        folder.mkdir(exist_ok=True)
        meta(folder, TEMPLATES)
    count = 0
    for code in ("M07", "M12", "M24", "M36", "F15", "F28", "F43", "F58"):
        for model, sub in (("Rider", "Ciclistas/" + code), ("Bike", "Bikes/B" + code[1:])):
            folder = DEST / sub
            folder.mkdir(exist_ok=True)
            meta(folder, TEMPLATES)
            files = [".fbx", "Color.jpg", "Normal.jpg", "Mask.jpg", "Kit.png"]
            if model == "Rider":
                files.append("Styles.png")
            for suffix in files:
                path = folder / (model + suffix)
                source = SOURCE / sub / path.name
                table = suffix == "Styles.png"
                meta(path, TEMPLATES / ("Rider" + ("Kit.png" if table else suffix)), table)
                if not path.exists() or source.read_bytes() != path.read_bytes():
                    shutil.copyfile(source, path)
                    count += 1
    print(f"Elenco: {count} arquivos atualizados.")


if __name__ == "__main__":
    install()
