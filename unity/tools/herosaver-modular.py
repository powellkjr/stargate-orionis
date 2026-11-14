"""Stage modular HeroSaver candidates and a separate Humanoid import probe."""

import hashlib
import json
from pathlib import Path
import shutil
import sys

from PIL import Image, ImageChops


root = Path(__file__).resolve().parents[1] / "StargateOrionis/Assets/ImportTests/HeroSaver"
source = Path("C:/Users/Powel/Documents/projects/git/herosaver_v2/experiments/modular")
output = root / "Modular"
if "--check" in sys.argv:
    manifest = json.loads((output / "manifest.json").read_text())
    for entry in manifest["files"]:
        relative = entry["name"]
        target = output / ("Textures/" + Path(relative).name if relative.startswith("textures/") else "Source/" + relative)
        assert hashlib.sha256((source / relative).read_bytes()).hexdigest() == entry["sha256"]
        assert hashlib.sha256(target.read_bytes()).hexdigest() == entry["sha256"]
    for part in manifest["parts"]:
        name = part["name"]
        packed = Image.open(output / "Textures" / f"{name}-metallic-smoothness.png")
        metallic = Image.open(output / "Textures" / f"{name}-metallic.png").convert("L")
        roughness = Image.open(output / "Textures" / f"{name}-roughness.png").convert("L")
        assert ImageChops.difference(packed.getchannel("R"), metallic).getbbox() is None
        assert ImageChops.difference(packed.getchannel("A"), roughness.point(lambda value: 255 - value)).getbbox() is None
    assert (output / "Source/HeroSaver-Humanoid.fbx").read_bytes() == (root / "Source/HeroSaver-FULLBODY-COLOR.fbx").read_bytes()
    print(f"Verified {len(manifest['files'])} source/staged files, five packed maps and the preserved Humanoid FBX copy.")
    raise SystemExit
(output / "Source").mkdir(parents=True, exist_ok=True)
(output / "Textures").mkdir(exist_ok=True)
files = []
for name in ("chest.fbx", "bodyUpper.fbx", "bodyLower.fbx", "itemR-character-space.fbx", "itemL-character-space.fbx",
             "UNITY-HANDOFF.md", "blender-validation.json", "compatibility.json", "weapon-attachment.json"):
    original = source / name
    destination = output / "Source" / name
    shutil.copy2(original, destination)
    files.append({"name": name, "sha256": hashlib.sha256(original.read_bytes()).hexdigest()})
shutil.copy2(root / "Source/HeroSaver-FULLBODY-COLOR.fbx", output / "Source/HeroSaver-Humanoid.fbx")
crouch = root.parents[3] / "OrionisArtLab/Assets/Toon_Soldiers/ToonSoldiers_2/animation/Infantry/crouch/infantry_crouch_idle.FBX"
shutil.copy2(crouch, output / "Source/Crouch.FBX")
parts = []
assets = json.loads((source / "assets.json").read_text())
for asset in assets:
    name = asset["name"]
    textures = {}
    for kind in ("colorAtlasMap", "emissiveAtlasMap", "roughness", "metallic"):
        original = source / "textures" / f"{name}-{kind}.png"
        destination = output / "Textures" / original.name
        shutil.copy2(original, destination)
        files.append({"name": "textures/" + original.name, "sha256": hashlib.sha256(original.read_bytes()).hexdigest()})
        textures[kind] = "Assets/ImportTests/HeroSaver/Modular/Textures/" + original.name
    roughness = Image.open(output / "Textures" / f"{name}-roughness.png").convert("L")
    metallic = Image.open(output / "Textures" / f"{name}-metallic.png").convert("L")
    empty = Image.new("L", roughness.size)
    packed = f"{name}-metallic-smoothness.png"
    Image.merge("RGBA", (metallic, empty, empty, roughness.point(lambda value: 255 - value))).save(output / "Textures" / packed)
    textures["packed"] = "Assets/ImportTests/HeroSaver/Modular/Textures/" + packed
    parts.append({"name": name, "textures": textures, "vertices": len(asset["part"]["pos"]) // 3,
                  "triangles": len(asset["part"]["indices"]) // 3, "socket": asset["socket"]})
(output / "manifest.json").write_text(json.dumps({"source": str(source), "files": files, "parts": parts,
    "crouchSource": str(crouch), "crouchSha256": hashlib.sha256(crouch.read_bytes()).hexdigest()}, indent=2) + "\n")
print("Staged five modular candidates and a separate byte-identical Humanoid probe.")
