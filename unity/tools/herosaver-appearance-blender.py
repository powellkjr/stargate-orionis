import bpy,json
from pathlib import Path
root=Path(__file__).resolve().parents[1]/'StargateOrionis/Assets/ImportTests/HeroSaver/Exports'
for entry in json.loads((root/'appearance-manifest.json').read_text())['sets']:
 bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
 folder=root/entry['name']/'Appearance';parts=json.loads((folder/'Source/heads.json').read_text())
 for part in parts:
  mesh=bpy.data.meshes.new(part['name']);v=[(p[0],-p[2],p[1]) for p in part['pos']];faces=[part['indices'][i:i+3] for i in range(0,len(part['indices']),3)];mesh.from_pydata(v,[],faces);mesh.update()
  layer=mesh.uv_layers.new(name='UVMap')
  for loop in mesh.loops:layer.data[loop.index].uv=part['uv'][loop.vertex_index]
  for poly in mesh.polygons:poly.use_smooth=True
  obj=bpy.data.objects.new(part['name'],mesh);bpy.context.collection.objects.link(obj);obj.select_set(True)
 bpy.ops.export_scene.fbx(filepath=str(folder/'Source/HeadModules.fbx'),use_selection=True,add_leaf_bones=False,bake_anim=False)
 print(entry['name'],len(parts),'head modules exported')
