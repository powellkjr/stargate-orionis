"""Read source metadata and UV alpha coverage for the isolated Unity import."""

import json
from pathlib import Path

import bpy
from mathutils import Vector


root = Path(__file__).resolve().parents[1] / "StargateOrionis/Assets/ImportTests/HeroSaver"
manifest = json.loads((root / "import-manifest.json").read_text())
collection = bpy.data.collections["EXPERIMENT_FULLBODY"]
rig = next(obj for obj in collection.objects if obj.type == "ARMATURE")
scene = bpy.context.scene
scene.frame_set(1)
report = {"bones": [bone.name for bone in rig.data.bones], "fps": scene.render.fps / scene.render.fps_base,
          "frames": [scene.frame_start, scene.frame_end], "parts": []}
for obj in collection.objects:
    if obj.type != "MESH" or not obj.vertex_groups:
        continue
    name = obj.name.split(".")[0]
    source = next(row for row in manifest["parts"] if row["mesh"] == name)
    image_path = root.parents[2] / source["files"]["colorAtlasMap"]
    image = bpy.data.images.load(str(image_path), check_existing=False)
    pixels = list(image.pixels)
    width, height = image.size
    alpha = []
    obj.data.calc_loop_triangles()
    uvs = obj.data.uv_layers.active.data
    for triangle in obj.data.loop_triangles:
        samples = [uvs[index].uv for index in triangle.loops]
        samples.append(sum(samples, Vector((0, 0))) / 3)
        for uv in samples:
            x = min(width - 1, max(0, int(uv.x * width)))
            y = min(height - 1, max(0, int(uv.y * height)))
            alpha.append(pixels[(y * width + x) * 4 + 3])
    source["alphaMode"] = "cutout" if sum(a < .5 for a in alpha) / len(alpha) > .001 else "opaque"
    bounds = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    report["parts"].append({
        "name": name, "vertices": len(obj.data.vertices), "triangles": len(obj.data.loop_triangles),
        "bounds": [[min(p[i] for p in bounds) for i in range(3)], [max(p[i] for p in bounds) for i in range(3)]],
        "alphaMin": min(alpha), "alphaBelowHalfFraction": sum(a < .5 for a in alpha) / len(alpha),
        "alphaMode": source["alphaMode"],
        "groups": [group.name for group in obj.vertex_groups],
    })
(root / "Source/blender-inspection.json").write_text(json.dumps(report, indent=2) + "\n")
(root / "import-manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")
print(json.dumps(report))
