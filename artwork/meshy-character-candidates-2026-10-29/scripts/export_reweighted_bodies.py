"""Export the fitted bodies from Toon-Meshy-Weight-Review.blend to the Art Lab."""

import json
from pathlib import Path

import bpy


def main():
    if Path(bpy.data.filepath).name != "Toon-Meshy-Weight-Review.blend":
        raise ValueError("Open the Toon-Meshy weight review blend before exporting.")

    lab = Path(__file__).resolve().parents[3] / "unity/OrionisArtLab"
    modular = lab / "Assets/Orionis/Art/GeneratedCharacters/RiggedModular"
    original = json.loads((modular / "manifest.json").read_text(encoding="utf-8"))
    output = modular / "Reweighted"
    output.mkdir(exist_ok=True)
    assets = []
    for entry in original["assets"]:
        if entry["kind"] != "body":
            continue
        scene = bpy.data.scenes[entry["scene"]]
        bpy.context.window.scene = scene
        mesh, = (obj for obj in scene.objects if obj.type == "MESH")
        rig, = (obj for obj in scene.objects if obj.type == "ARMATURE")
        bpy.ops.object.select_all(action="DESELECT")
        mesh.select_set(True)
        rig.select_set(True)
        bpy.context.view_layer.objects.active = mesh
        bpy.context.view_layer.update()
        mesh.data.calc_loop_triangles()
        if len(mesh.data.loop_triangles) != entry["triangles"]:
            raise ValueError(f"Unexpected triangle count in {scene.name}")
        points = [mesh.matrix_world @ vertex.co for vertex in mesh.data.vertices]
        bpy.ops.export_scene.fbx(
            filepath=str(output / entry["fbx"]), use_selection=True,
            object_types={"ARMATURE", "MESH"}, add_leaf_bones=False, bake_anim=False,
            axis_forward="-Z", axis_up="Y", apply_unit_scale=True, path_mode="STRIP",
        )
        assets.append({
            "kind": "body",
            "name": entry["name"].replace("Generated_Body_", "Reweighted_Body_", 1),
            "fbx": entry["fbx"],
            "triangles": entry["triangles"],
            "fitted_minimum_blender": [min(axis) for axis in zip(*points)],
            "fitted_maximum_blender": [max(axis) for axis in zip(*points)],
        })
    (output / "manifest.json").write_text(json.dumps({"assets": assets}, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
