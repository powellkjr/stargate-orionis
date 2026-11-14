"""Run in background Blender with the neck-interface-v2 master open."""
import json
import math
from pathlib import Path

import bpy
import numpy as np
from mathutils import Quaternion, Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import barycentric_transform
from mathutils.kdtree import KDTree

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "rigged-modular" / "toon-weight-review"
VENDOR = ROOT.parents[1] / "unity/OrionisArtLab/Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX"
DONORS = [
    "TS_Body_05_engineer", "TS_Body_05_engineer", "TS_Body_02_gunner",
    "TS_Body_03_scout", "TS_Body_08_trench", "TS_Body_06_medic",
    "TS_Body_09_general", "TS_Body_09_general", "TS_Body_09_general",
]
POSES = {
    "Bent arms": [
        ("L UpperArm", (0, 1, 0), 24), ("R UpperArm", (0, 1, 0), -30),
        ("L Forearm", (0, 0, 1), -65), ("R Forearm", (0, 0, 1), 75),
        ("L Hand", (0, 1, 0), 18), ("R Hand", (0, 1, 0), -20),
    ],
    "Crouch and reach": [
        ("L UpperArm", (0, 1, 0), 40), ("R UpperArm", (0, 1, 0), -38),
        ("L Forearm", (0, 0, 1), -48), ("R Forearm", (0, 0, 1), 48),
        ("L Thigh", (1, 0, 0), -48), ("R Thigh", (1, 0, 0), -40),
        ("L Calf", (1, 0, 0), 70), ("R Calf", (1, 0, 0), 62),
        ("Spine", (1, 0, 0), 12),
    ],
}


def weights(obj, names):
    columns = {name: index for index, name in enumerate(names)}
    result = np.zeros((len(obj.data.vertices), len(names)))
    for vertex in obj.data.vertices:
        for group in vertex.groups:
            column = columns.get(obj.vertex_groups[group.group].name)
            if column is not None:
                result[vertex.index, column] = group.weight
    assert np.all(result.sum(axis=1) > 0), obj.name
    return result / result.sum(axis=1)[:, None]


def surface(obj, names):
    obj.data.calc_loop_triangles()
    points = [obj.matrix_world @ v.co for v in obj.data.vertices]
    triangles = np.array([t.vertices[:] for t in obj.data.loop_triangles])
    return points, triangles, weights(obj, names)


def sample_surface(source, points, mask):
    vertices, triangles, source_weights = source
    faces = triangles[mask]
    tree = BVHTree.FromPolygons(vertices, faces.tolist(), all_triangles=True)
    result = np.empty((len(points), source_weights.shape[1]))
    distances = np.empty(len(points))
    for index, point in enumerate(points):
        closest, _, face, distances[index] = tree.find_nearest(Vector(point))
        triangle = faces[face]
        bary = barycentric_transform(closest, *(vertices[i] for i in triangle),
                                     Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1)))
        result[index] = np.maximum(bary[:], 0) @ source_weights[triangle]
    return result / result.sum(axis=1)[:, None], distances


def sample_anatomy(donor, plain, points):
    x, _, z = points.T
    sources = np.where((abs(x) > 1.02) & (z > 1.5) | (z < .30), 1, 0)
    # Keep sampling within the matching arm/leg. Central torso may use both sides.
    region = np.where((abs(x) > .49) & (z > 1.52), np.sign(x) * 2,
                      np.where((z < 1.06) & (abs(x) > .045), np.sign(x), 0))
    result = np.zeros((len(points), donor[2].shape[1]))
    distances = np.zeros(len(points))
    for index, source in enumerate((donor, plain)):
        vertices, faces, _ = source
        centers = np.asarray(vertices)[faces].mean(axis=1)
        for part in (-2, -1, 0, 1, 2):
            selected = (sources == index) & (region == part)
            if not selected.any():
                continue
            if abs(part) == 2:
                mask = (centers[:, 0] * np.sign(part) > .33) & (centers[:, 2] > 1.55)
            elif abs(part) == 1:
                mask = (centers[:, 0] * np.sign(part) > .035) & (centers[:, 2] < 1.25)
            else:
                mask = abs(centers[:, 0]) < .64
            result[selected], distances[selected] = sample_surface(source, points[selected], mask)
    return result, distances


def smooth(value):
    value = np.clip(value, 0, 1)
    return value ** 2 * (3 - 2 * value)


def transfer(obj, points, original, sampled, distance, number):
    x, _, z = points.T
    confidence = 1 - smooth((distance - .065) / .15)
    # Preserve the fitted neck overlap and the envoy's authored panel weights.
    confidence *= 1 - smooth((z - 1.97) / .05) * (1 - smooth((abs(x) - .16) / .12))
    if number == 9:
        confidence *= 1 - smooth((1.48 - z) / .18) * (1 - smooth((.72 - z) / .25))

    # Weld correspondence only in the weight calculation, never in the mesh.
    tree = KDTree(len(points))
    for i, point in enumerate(points):
        tree.insert(Vector(point), i)
    tree.balance()
    parents = list(range(len(points)))
    def root(i):
        while parents[i] != i:
            parents[i] = parents[parents[i]]
            i = parents[i]
        return i
    for i, point in enumerate(points):
        for _, j, _ in tree.find_range(Vector(point), 1e-5):
            parents[root(j)] = root(i)
    groups = {}
    for i in range(len(points)):
        groups.setdefault(root(i), []).append(i)
    seams = [ids for ids in groups.values() if len(ids) > 1]
    edges = np.array([edge.vertices[:] for edge in obj.data.edges])
    src, dst = np.concatenate((edges, edges[:, ::-1])).T
    degree = np.maximum(np.bincount(dst, minlength=len(points)), 1)

    def candidate(amount, same_joints=False):
        blend = (confidence * amount)[:, None]
        target = sampled
        if same_joints:
            target = np.where(original > 0, sampled, 0)
            total = target.sum(axis=1)[:, None]
            target = np.where(total > 0, target / np.maximum(total, 1e-12), original)
        anchor = original + (target - original) * blend
        result = anchor.copy()
        # A few anchored passes soften triangle boundaries without diffusing
        # weights across joints or between nearby disconnected garment layers.
        for _ in range(4):
            average = np.zeros_like(result)
            np.add.at(average, dst, result[src])
            result = anchor + (average / degree[:, None] - anchor) * blend * .25
        if same_joints:
            result = np.where(original > 0, result, 0)
        for ids in seams:
            result[ids] = result[ids].mean(axis=0)
        keep = np.argsort(result, axis=1)[:, -4:]
        limited = np.zeros_like(result)
        np.put_along_axis(limited, keep, np.take_along_axis(result, keep, axis=1), axis=1)
        return limited / limited.sum(axis=1)[:, None]
    return candidate, confidence, edges, src, dst


def pose(rig, rotations):
    for bone in rig.pose.bones:
        bone.rotation_mode = "QUATERNION"
        bone.rotation_quaternion = (1, 0, 0, 0)
    for name, axis, angle in rotations:
        bone = rig.pose.bones["Bip001 " + name]
        basis = (rig.matrix_world @ bone.bone.matrix_local).to_quaternion()
        bone.rotation_quaternion = basis.inverted() @ Quaternion(axis, math.radians(angle)) @ basis
    bpy.context.view_layer.update()


def pose_matrices(obj, rig, names):
    matrices = {}
    for name, rotations in POSES.items():
        pose(rig, rotations)
        matrices[name] = np.array([
            rig.matrix_world @ rig.pose.bones[bone].matrix
            @ rig.data.bones[bone].matrix_local.inverted() @ rig.matrix_world.inverted()
            for bone in names
        ])
    pose(rig, [])
    return matrices


def posed_edge_ratios(points, edges, matrices, skin):
    a, b = edges.T
    lengths = np.linalg.norm(points[a] - points[b], axis=1)
    meaningful = lengths > .003
    homogeneous = np.column_stack((points, np.ones(len(points))))
    result = {}
    for name, transforms in matrices.items():
        moved = np.einsum("vb,bij,vj->vi", skin, transforms[:, :3], homogeneous)
        ratios = np.linalg.norm(moved[a] - moved[b], axis=1)[meaningful] / lengths[meaningful]
        result[name] = ratios
    return meaningful, result


def edge_metrics(ratios):
    return {name: {"p99_9": float(np.quantile(values, .999)), "max": float(values.max())}
            for name, values in ratios.items()}


def set_weights(obj, names, skin):
    obj.vertex_groups.clear()
    for index, name in enumerate(names):
        group = obj.vertex_groups.new(name=name)
        for vertex in np.flatnonzero(skin[:, index] > 0):
            group.add([int(vertex)], float(skin[vertex, index]), "REPLACE")


def duplicate(obj, rig, scene, label, offset, rotations, color):
    rig_copy = rig.copy()
    rig_copy.name = label + " Rig"
    scene.collection.objects.link(rig_copy)
    mesh = obj.copy()
    mesh.name = label
    scene.collection.objects.link(mesh)
    world = obj.matrix_world.copy()
    mesh.parent = rig_copy
    mesh.matrix_world = world
    mesh.color = color
    next(mod for mod in mesh.modifiers if mod.type == "ARMATURE").object = rig_copy
    rig_copy.location += Vector(offset)
    pose(rig_copy, rotations)
    return mesh


def main():
    assert Path(bpy.data.filepath).name == "Modular-Neck-Interface-v2.blend"
    OUTPUT.mkdir(exist_ok=True)
    references = bpy.data.scenes.new("Native Toon Soldiers donors")
    bpy.context.window.scene = references
    bpy.ops.import_scene.fbx(filepath=str(VENDOR), use_anim=False)
    donor_rig = next(o for o in references.objects if o.type == "ARMATURE")
    donors = {o.name: o for o in references.objects if o.type == "MESH"}
    names = [bone.name for bone in donor_rig.data.bones]
    plain = surface(donors["TS_Body_07_unequipped"], names)
    review = bpy.data.scenes.new("Weight review - Toon reference, previous Meshy, matched Meshy")
    report = []
    comparisons = {}
    for number, donor_name in enumerate(DONORS, 1):
        scene = bpy.data.scenes[f"Fitted Modular body-{number:02d}"]
        bpy.context.window.scene = scene
        obj = next(o for o in scene.objects if o.type == "MESH")
        rig = next(o for o in scene.objects if o.type == "ARMATURE")
        assert set(names) == {bone.name for bone in rig.data.bones}
        points = np.array([obj.matrix_world @ v.co for v in obj.data.vertices])
        original = weights(obj, names)
        sampled, distance = sample_anatomy(surface(donors[donor_name], names), plain, points)
        candidate, confidence, edges, src, dst = transfer(obj, points, original, sampled, distance, number)
        matrices = pose_matrices(obj, rig, names)
        meaningful, baseline_ratios = posed_edge_ratios(points, edges, matrices, original)
        baseline = edge_metrics(baseline_ratios)
        influence = np.full(len(points), .85)
        for attempt in range(8):
            skin = candidate(influence)
            _, ratios = posed_edge_ratios(points, edges, matrices, skin)
            metrics = edge_metrics(ratios)
            failed = [p for p in POSES if metrics[p]["p99_9"] > baseline[p]["p99_9"] * 1.06
                      or metrics[p]["max"] > baseline[p]["max"] * 1.12]
            if not failed:
                break
            # Reduce transfer around offending edges, tapering into their neighbors.
            # Keep the donor blend elsewhere instead of discarding the whole body.
            hot = np.zeros(len(points), dtype=bool)
            for p in failed:
                threshold = np.maximum(baseline_ratios[p] * 1.04, baseline[p]["p99_9"] * 1.02)
                hot[edges[meaningful][ratios[p] > threshold].ravel()] = True
            nearby = hot.copy()
            nearby[dst[hot[src]]] = True
            influence[hot] *= .45
            influence[nearby & ~hot] *= .75
        else:
            # On tightly fitted layers, first adjust amplitudes without
            # introducing joints that were absent from the original vertex.
            for strength in (.75, .50, .30, .15, .07, .03):
                trial = candidate(strength, same_joints=True)
                _, ratios = posed_edge_ratios(points, edges, matrices, trial)
                trial_metrics = edge_metrics(ratios)
                if all(trial_metrics[p]["p99_9"] <= baseline[p]["p99_9"] * 1.06
                       and trial_metrics[p]["max"] <= baseline[p]["max"] * 1.12 for p in POSES):
                    skin, metrics = trial, trial_metrics
                    influence[:] = strength
                    break
            else:
                skin, metrics = original, baseline
                influence[:] = 0
        if number in (2, 9):
            before = obj.copy()
            before.data = obj.data.copy()
            before.name = obj.name + " Previous"
            review.collection.objects.link(before)
            comparisons[number] = (donors[donor_name], before, obj, rig)
        set_weights(obj, names, skin)
        assert np.isfinite(skin).all() and np.allclose(skin.sum(axis=1), 1)
        assert np.count_nonzero(skin, axis=1).max() <= 4
        assert np.array_equal(points, np.array([obj.matrix_world @ v.co for v in obj.data.vertices]))
        changed = (confidence > .5)
        error = lambda w: float(np.mean(np.abs(w[changed] - sampled[changed]).sum(axis=1)))
        amount = float(influence[changed].mean())
        report.append({"body": obj.name, "donor": donor_name, "mean_blend": amount,
                       "native_weight_error_before": error(original),
                       "native_weight_error_after": error(skin), "poses_before": baseline,
                       "poses_after": metrics})
        print(f"Body {number:02d}: blend {amount:.2f}, weight error {error(original):.3f} -> {error(skin):.3f}", flush=True)

    bpy.context.window.scene = review
    for number, row, name in ((2, 0, "Bent arms"), (9, -3, "Crouch and reach")):
        donor, before, after, rig = comparisons[number]
        for index, (mesh, skeleton, label, color) in enumerate((
            (donor, donor_rig, "Toon reference", (.43, .47, .54, 1)),
            (before, rig, "Previous Meshy", (.62, .43, .32, 1)),
            (after, rig, "Matched Meshy", (.30, .57, .51, 1)),
        )):
            duplicate(mesh, skeleton, review, f"{number:02d} {label}", ((index - 1) * 3.1, 0, row), POSES[name], color)
        review.collection.objects.unlink(before)
    camera = bpy.data.objects.new("Comparison camera", bpy.data.cameras.new("Comparison camera"))
    review.collection.objects.link(camera)
    camera.location = (3.7, -18, 3.0)
    camera.rotation_euler = (Vector((0, 0, -.35)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 10
    review.camera = camera
    review.render.engine = "BLENDER_WORKBENCH"
    review.display.shading.light = "STUDIO"
    review.display.shading.color_type = "OBJECT"
    review.display.shading.show_cavity = True
    review.render.resolution_x = 1360
    review.render.resolution_y = 820
    review.render.resolution_percentage = 100
    review.render.filepath = str(OUTPUT / "comparison.png")
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                area.spaces.active.region_3d.view_perspective = "CAMERA"
                area.spaces.active.overlay.show_overlays = False
    (OUTPUT / "weight-review.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(OUTPUT / "Toon-Meshy-Weight-Review.blend"), compress=True)
    bpy.ops.render.render(write_still=True)


main()
