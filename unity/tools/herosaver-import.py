"""Stage the HeroSaver handoff without modifying the source repository."""

import hashlib
import json
from pathlib import Path
import shutil
import sys

from PIL import Image, ImageChops


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    source = Path("C:/Users/Powel/Documents/projects/git/herosaver_v2/experiments/color")
    project = Path(__file__).resolve().parents[1] / "StargateOrionis"
    output = project / "Assets/ImportTests/HeroSaver"
    if "--check" in sys.argv:
        manifest = json.loads((output / "import-manifest.json").read_text())
        for entry in manifest["files"]:
            relative = entry["file"]
            assert digest(source / relative) == entry["sha256"], relative
            target = output / ("Textures/" + Path(relative).name if relative.startswith("textures/") else "Source/" + relative)
            assert digest(target) == entry["sha256"], str(target)
        for part in manifest["parts"]:
            files = part["files"]
            packed = Image.open(project / files["packed"])
            metallic = Image.open(project / files["metallic"]).convert("L")
            roughness = Image.open(project / files["roughness"]).convert("L")
            assert ImageChops.difference(packed.getchannel("R"), metallic).getbbox() is None
            assert ImageChops.difference(packed.getchannel("A"), roughness.point(lambda value: 255 - value)).getbbox() is None
        print(f"Verified {len(manifest['files'])} source/staged file hashes and {len(manifest['parts'])} packed maps.")
        return
    textures = output / "Textures"
    inputs = output / "Source"
    textures.mkdir(parents=True, exist_ok=True)
    inputs.mkdir(exist_ok=True)
    rows = json.loads((source / "material-mapping.json").read_text())
    manifest = {"source": str(source), "files": [], "parts": []}

    for name in ("HeroSaver-FULLBODY-COLOR.fbx", "material-mapping.json", "validation.json", "fbx-roundtrip.json"):
        original = source / name
        target = inputs / name
        before = digest(original)
        shutil.copy2(original, target)
        assert digest(target) == before
        manifest["files"].append({"file": name, "sha256": before})

    for row in rows:
        files = {}
        for kind in ("colorAtlasMap", "roughness", "metallic", "emissiveAtlasMap"):
            original = Path(row["files"][kind])
            target = textures / original.name
            before = digest(original)
            shutil.copy2(original, target)
            assert digest(target) == before
            manifest["files"].append({"file": "textures/" + original.name, "sha256": before})
            files[kind] = "Assets/ImportTests/HeroSaver/Textures/" + target.name
        roughness = Image.open(textures / Path(files["roughness"]).name).convert("L")
        metallic = Image.open(textures / Path(files["metallic"]).name).convert("L")
        assert roughness.size == metallic.size
        smoothness = roughness.point(lambda value: 255 - value)
        empty = Image.new("L", roughness.size)
        packed = Image.merge("RGBA", (metallic, empty, empty, smoothness))
        packed_name = row["mesh"] + "-metallic-smoothness.png"
        packed.save(textures / packed_name)
        files["packed"] = "Assets/ImportTests/HeroSaver/Textures/" + packed_name
        manifest["parts"].append({"mesh": row["mesh"], "files": files, "alphaMode": "pending UV inspection"})

    joint_report = source.parent / "arm-rig/fullbody-validation.json"
    manifest["joints"] = json.loads(joint_report.read_text())["joints"]
    (output / "import-manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")
    print(f"Staged {len(rows)} parts and {len(manifest['files'])} byte-identical source files.")


if __name__ == "__main__":
    main()
