"""Return a tiny misplaced console detail to its terminal; preserve UVs/normals."""
import bpy,json
import numpy as np
from pathlib import Path
B=Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(B/'Meshy-Science-Masters.blend'))
m=json.loads((B/'manifest.json').read_text());groups=json.loads((B/'grouping.json').read_text());groups['24914']=13
(B/'grouping.json').write_text(json.dumps(groups,indent=2))
source=next(o for o in bpy.data.scenes['Meshy Science Source Inspection'].objects if o.type=='MESH');mesh=source.data
a=np.load(B/'component-analysis.npz');v=a['vertices'];vg=np.array([groups[str(r)] for r in a['labels']]);fg=np.array([vg[p.vertices[0]] for p in mesh.polygons])
uv=np.empty((len(mesh.loops),2),np.float32);mesh.uv_layers.active.data.foreach_get('uv',uv.ravel());normals=np.empty((len(mesh.loops),3),np.float32);mesh.corner_normals.foreach_get('vector',normals.ravel())
scene=bpy.data.scenes['Meshy Science Masters'];bpy.context.window.scene=scene
for group in [12,13]:
    e=m['assets'][group];obj=bpy.data.objects[e['id']];indices=np.flatnonzero(vg==group);polys=[p for p,g in zip(mesh.polygons,fg) if g==group];remap=np.full(len(v),-1,np.int32);remap[indices]=np.arange(len(indices))
    points=v[indices];lo=points.min(0);hi=points.max(0);origin=np.array([(lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]]);factor=e['dimensions_blender'][2]/(hi[2]-lo[2]);points=(points-origin)*factor
    geometry=bpy.data.meshes.new(e['id']+' corrected grouping');geometry.from_pydata(points.tolist(),[],[remap[list(p.vertices)].tolist() for p in polys]);geometry.update()
    for mat in mesh.materials:geometry.materials.append(mat)
    for new,old in zip(geometry.polygons,polys):new.use_smooth=old.use_smooth;new.material_index=old.material_index
    loops=np.array([i for p in polys for i in p.loop_indices]);layer=geometry.uv_layers.new(name='UVMap');layer.data.foreach_set('uv',uv[loops].ravel());geometry.update();geometry.normals_split_custom_set(normals[loops].tolist());obj.data=geometry
    lod=bpy.data.objects.get(e['id']+'__LOD1')
    if lod:bpy.data.objects.remove(lod,do_unlink=True)
    dims=np.ptp(points,0);e.update(vertices=len(indices),triangles=len(polys),source_triangles_before_cleanup=len(polys),source_origin=origin.tolist(),scale_factor=float(factor),dimensions_blender=dims.tolist(),dimensions_unity=[float(dims[0]),float(dims[2]),float(dims[1])],component_roots=[int(r) for r,g in groups.items() if g==group],components=sum(g==group for g in groups.values()))
    e['grouping_cleanup']='Misplaced root24914 returned from pedestal to data terminal; no source geometry discarded.'
(B/'manifest.json').write_text(json.dumps(m,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(B/'Meshy-Science-Masters.blend'))
for name in ['optimize_science.py','export_science.py']:
    file=B/'scripts'/name;exec(compile(file.read_text(),str(file),'exec'),{'__file__':str(file),'ASSET_IDS':[m['assets'][i]['id'] for i in [12,13]]})
print('Small floating detail returned to its original terminal.')
