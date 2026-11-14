"""Refine the Light Field Technician in the forearm comparison blend."""

from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector


def skin_data(body):
    names = {group.name: group.index for group in body.vertex_groups}
    points = np.array([body.matrix_world @ vertex.co for vertex in body.data.vertices])
    weights = np.zeros((len(points), len(names)))
    for vertex in body.data.vertices:
        for influence in vertex.groups:
            weights[vertex.index, influence.group] = influence.weight
    return points, weights, names


def arm_indices(names, side):
    return [names[f"Bip001 {side} {joint}"] for joint in ("UpperArm", "Forearm", "Hand")]


def joint_weights(points, before, columns, elbow, wrist):
    axis = wrist - elbow
    length = np.linalg.norm(axis)
    station = (points - elbow) @ (axis / length) / length
    x = np.sign(axis[0]) * points[:, 0]
    mask = (x > .37) & (points[:, 2] > 1.54)
    distance = station[mask]
    shoulder = np.clip((x[mask] - .46) / .17, 0, 1)
    shoulder = shoulder ** 2 * (3 - 2 * shoulder)

    # Planes through the actual joints follow the tilted forearm. The two
    # ramps reach yellow (75%) on the joint and end before the rigid zones.
    elbow_ramp = np.interp(distance, (-.19, 0, .08), (0, .75, 1))
    hand = np.interp(distance, (.90, 1, 1.09), (0, .25, 1))
    forearm = elbow_ramp - hand
    upper = 1 - elbow_ramp

    result = before[mask].copy()
    # Any residual forearm influence near the shoulder goes back to the
    # upper arm before fading the new profile into the existing shoulder.
    result[:, columns[0]] += result[:, columns[1]]
    result[:, columns[1]] = 0
    result *= 1 - shoulder[:, None]
    result[:, columns] += shoulder[:, None] * np.column_stack((upper, forearm, hand))
    core = (distance >= .08) & (distance <= .90)
    assert core.any() and np.any(distance >= 1.09) and np.any(distance <= -.19)
    assert np.allclose(result[core, columns[1]], 1)
    assert np.allclose(result[distance >= 1.09, columns[2]], 1)
    assert np.allclose(result[distance <= -.19, columns[1]], 0)
    assert np.allclose(result[distance >= .08, columns[0]], 0)
    return mask, result


def paint_color(weight):
    colors = [Vector(color) for color in ((0, 0, 1), (0, 1, 1), (0, 1, 0), (1, 1, 0), (1, 0, 0))]
    index = min(int(weight * 4), 3)
    return (*colors[index].lerp(colors[index + 1], weight * 4 - index), 1)


def main():
    source = Path(bpy.data.filepath)
    if source.name != "Toon-Meshy-Forearm-Weights.blend":
        raise ValueError("Open the side-by-side forearm comparison first.")

    scene = bpy.context.scene
    body = scene.objects["Meshy Light Field Technician · Reweighted"]
    points, before, names = skin_data(body)
    rig = body.parent
    offset = body.matrix_world.translation
    points -= np.array(offset)
    after = before.copy()

    for side in ("L", "R"):
        elbow, wrist = (
            np.array(rig.matrix_world @ rig.data.bones[f"Bip001 {side} {joint}"].head_local - offset)
            for joint in ("Forearm", "Hand")
        )
        columns = arm_indices(names, side)
        mask, after_arm = joint_weights(points, before, columns, elbow, wrist)
        after[mask] = after_arm

    changed = np.any(after != before, axis=1)
    after[abs(after) < 1e-10] = 0
    if not np.allclose(after.sum(axis=1), 1, atol=1e-5) or np.any(after < 0) or (after > 0).sum(axis=1).max() > 4:
        raise ValueError("Invalid arm influences")
    for index in np.flatnonzero(changed):
        for group in body.vertex_groups:
            value = float(after[index, group.index])
            if value > 0:
                group.add([int(index)], value, "REPLACE")
            elif before[index, group.index] > 0:
                group.remove([int(index)])

    heat = body.data.color_attributes["Forearm influence"]
    groups = [arm_indices(names, side)[1] for side in ("L", "R")]
    for index, value in enumerate(after[:, groups].max(axis=1)):
        heat.data[index].color = paint_color(value)
    body.name = "Meshy Light Field Technician · Forearm revision"
    scene.objects["Meshy Light Field Technician · Reweighted label"].data.body = "Meshy Technician · Tight joint bands"
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(source.with_name("Toon-Meshy-Tight-Joint-Bands.blend")), compress=True)


if __name__ == "__main__":
    main()
