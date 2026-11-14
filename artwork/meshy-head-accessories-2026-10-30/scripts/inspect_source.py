"""Audit the untouched supplied accessory grid in an isolated Blender process."""
import bpy,json,hashlib,shutil,math
import numpy as np
from pathlib import Path
from collections import Counter
from mathutils import Vector
BATCH=Path(__file__).resolve().parents[1]
SOURCE=Path('C:/Users/Powel/Downloads/Meshy_AI_Low_Poly_Hair_and_Eye_1029233933_texture.glb')
for d in ['source','review','textures','exports','scripts']:(BATCH/d).mkdir(exist_ok=True)
copy=BATCH/'source'/SOURCE.name
if not copy.exists():shutil.copy2(SOURCE,copy)
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
assert sha(copy)==sha(SOURCE)
reference=Path('C:/Users/Powel/Downloads/Low-Poly Modular Hair and Facial Accessories Grid.png')
if not (BATCH/'source'/reference.name).exists():shutil.copy2(reference,BATCH/'source'/reference.name)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene;scene.name='Meshy Accessories Untouched Source'
bpy.ops.import_scene.gltf(filepath=str(copy))
obj=next(o for o in scene.objects if o.type=='MESH');obj.name='Accessories_SOURCE_UNCHANGED';mesh=obj.data
vertices=np.empty((len(mesh.vertices),3));mesh.vertices.foreach_get('co',vertices.ravel())
edges=np.empty((len(mesh.edges),2),np.int32);mesh.edges.foreach_get('vertices',edges.ravel())
parents=np.arange(len(vertices),dtype=np.int32)
def find(a):
    while parents[a]!=a:parents[a]=parents[parents[a]];a=int(parents[a])
    return a
for a,b in edges:
    ra,rb=find(int(a)),find(int(b))
    if ra!=rb:parents[rb]=ra
labels=np.array([find(i) for i in range(len(vertices))]);counts=Counter(labels.tolist());faces=Counter(int(labels[p.vertices[0]]) for p in mesh.polygons)
components=[]
for root,count in counts.most_common():
    p=vertices[labels==root];components.append(dict(root=int(root),vertices=count,triangles=faces[root],minimum=p.min(axis=0).tolist(),maximum=p.max(axis=0).tolist(),center=p.mean(axis=0).tolist()))
report=dict(source_sha256=sha(copy),source_file=copy.name,vertices=len(vertices),triangles=len(mesh.polygons),minimum=vertices.min(axis=0).tolist(),maximum=vertices.max(axis=0).tolist(),components=components)
(BATCH/'inspection.json').write_text(json.dumps(report,indent=2));np.savez_compressed(BATCH/'component-analysis.npz',vertices=vertices,labels=labels)
# Preserve the source before creating independent review materials/cameras.
bpy.ops.wm.save_as_mainfile(filepath=str(BATCH/'Source-Inspection.blend'))
review=bpy.data.scenes.new('Accessories Source Grid Review');bpy.context.window.scene=review
piece=obj.copy();piece.data=obj.data.copy();review.collection.objects.link(piece)
for index,original in enumerate(piece.data.materials):
    mat=original.copy();nodes=mat.node_tree.nodes;principled=next(n for n in nodes if n.type=='BSDF_PRINCIPLED');output=next(n for n in nodes if n.type=='OUTPUT_MATERIAL');link=next(l for l in mat.node_tree.links if l.to_node==principled and l.to_socket==principled.inputs['Base Color']);emission=nodes.new('ShaderNodeEmission');mat.node_tree.links.new(link.from_socket,emission.inputs['Color']);mat.node_tree.links.new(emission.outputs[0],output.inputs['Surface']);piece.data.materials[index]=mat
review.render.engine='CYCLES';review.cycles.samples=1
review.render.resolution_x=1600;review.render.resolution_y=1600;review.render.resolution_percentage=100
review.render.image_settings.file_format='PNG';review.view_settings.view_transform='Standard'
world=bpy.data.worlds.new('Neutral Review');world.use_nodes=True;next(n for n in world.node_tree.nodes if n.type=='BACKGROUND').inputs['Color'].default_value=(.16,.16,.16,1);review.world=world
data=bpy.data.cameras.new('Grid Camera');data.type='ORTHO';data.ortho_scale=2.15;camera=bpy.data.objects.new(data.name,data);review.collection.objects.link(camera);review.camera=camera
for name,direction in [('front',(0,-1,0)),('back',(0,1,0)),('angled',(1,-3,1))]:
    camera.location=Vector(direction).normalized()*5;camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler();review.render.filepath=str(BATCH/'review'/('source-'+name+'.png'));bpy.ops.render.render(write_still=True)
print(json.dumps(dict(vertices=report['vertices'],triangles=report['triangles'],components=len(components),largest=components[:24]),indent=2))
