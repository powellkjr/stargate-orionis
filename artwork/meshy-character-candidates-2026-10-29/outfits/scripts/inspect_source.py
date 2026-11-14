"""Read-only topology/texture audit after importing into a separate batch scene."""
import bpy
import json
from pathlib import Path
from collections import Counter
import numpy as np

BATCH = Path(__file__).resolve().parents[1]
SOURCE = BATCH / "source/Meshy_AI_Stylized_Tactical_Out_1029053538_texture.glb"
NAME = "Meshy Generated Outfits Source Inspection"
scene = bpy.data.scenes.get(NAME)
if scene is None:
    scene = bpy.data.scenes.new(NAME)
    bpy.context.window.scene = scene
    bpy.ops.import_scene.gltf(filepath=str(SOURCE))
else:
    bpy.context.window.scene = scene
objects = [o for o in scene.objects if o.type == 'MESH']
assert len(objects) == 1, "Expected one imported source mesh; preserve unexpected content for review"
obj = objects[0]
obj.name = "Meshy_outfits_Source_Unchanged"
mesh = obj.data
vertices = np.empty((len(mesh.vertices), 3), np.float64)
mesh.vertices.foreach_get('co', vertices.ravel())
edges = np.empty((len(mesh.edges), 2), np.int32)
mesh.edges.foreach_get('vertices', edges.ravel())
parents = np.arange(len(vertices), dtype=np.int32)
def find(a):
    while parents[a] != a:
        parents[a] = parents[parents[a]]
        a = int(parents[a])
    return a
for a, b in edges:
    ra, rb = find(int(a)), find(int(b))
    if ra != rb:
        parents[rb] = ra
labels = np.array([find(i) for i in range(len(vertices))])
counts = Counter(labels.tolist())
face_counts = Counter(int(labels[p.vertices[0]]) for p in mesh.polygons)
components = []
for root, count in counts.most_common():
    points = vertices[labels == root]
    components.append(dict(root=int(root), vertices=count, faces=face_counts[root],
                           minimum=points.min(axis=0).tolist(), maximum=points.max(axis=0).tolist(),
                           center=points.mean(axis=0).tolist()))
mesh.calc_loop_triangles()
textures = [dict(name=i.name, size=list(i.size), channels=i.channels, color_space=i.colorspace_settings.name,
                 packed=bool(i.packed_file)) for i in {n.image for m in mesh.materials if m and m.use_nodes for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image}]
materials = []
for mat in mesh.materials:
    materials.append(dict(name=mat.name, nodes=[dict(type=n.type, image=n.image.name if n.type == 'TEX_IMAGE' and n.image else None)
                                               for n in mat.node_tree.nodes]))
report = dict(blender_version=bpy.app.version_string, scene=scene.name, object=obj.name,
              vertices=len(mesh.vertices), faces=len(mesh.polygons), triangles=len(mesh.loop_triangles),
              edges=len(mesh.edges), uv_layers=[u.name for u in mesh.uv_layers],
              minimum=vertices.min(axis=0).tolist(), maximum=vertices.max(axis=0).tolist(),
              dimensions=list(obj.dimensions), components=components, textures=textures, materials=materials)
(BATCH / 'inspection.json').write_text(json.dumps(report, indent=2))
np.savez_compressed(str(BATCH / 'component-analysis.npz'), labels=labels, vertices=vertices)
print(json.dumps({k: v for k, v in report.items() if k not in {'components', 'materials'}}, indent=2))
print('Connected components:', len(components), 'Largest 20:', json.dumps(components[:20]))
