"""Trim the cabinet's generated hanging edge in a derived master, preserving source."""
import bpy,bmesh,json,shutil
import numpy as np
from pathlib import Path
from mathutils import Vector
B=Path(__file__).resolve().parents[1]
backup=B/'Pre-Cleanup-Masters.blend'
if not backup.exists():shutil.copy2(B/'Meshy-Science-Masters.blend',backup)
bpy.ops.wm.open_mainfile(filepath=str(B/'Meshy-Science-Masters.blend'))
m=json.loads((B/'manifest.json').read_text());assert not m.get('cleanup_applied'),'Cleanup already applied; do not repeat'
scene=bpy.data.scenes['Meshy Science Masters'];bpy.context.window.scene=scene
for entry in m['assets']:entry['source_triangles_before_cleanup']=entry['triangles']
entry=m['assets'][10];obj=bpy.data.objects[entry['id']];mesh=obj.data
old_dimensions=entry['dimensions_blender'];old_origin=entry['source_origin'];old_factor=entry['scale_factor']
# The two intact front feet agree at native Z=-0.434; a generated rear tongue
# continues to -0.518. Trim only below that intact contact plane.
native_floor=-.434;cut=(native_floor-old_origin[2])*old_factor
bm=bmesh.new();bm.from_mesh(mesh)
result=bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=1e-6,plane_co=Vector((0,0,cut)),plane_no=Vector((0,0,1)),clear_inner=True,clear_outer=False)
cut_edges=[e for e in result['geom_cut'] if isinstance(e,bmesh.types.BMEdge) and e.is_boundary]
if cut_edges:bmesh.ops.holes_fill(bm,edges=cut_edges,sides=0)
factor=old_dimensions[2]/(old_dimensions[2]-cut)
for v in bm.verts:v.co=Vector((v.co.x,v.co.y,v.co.z-cut))*factor
bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.normal_update();bm.to_mesh(mesh);bm.free();mesh.update()
# Recalculate the derived cut normals; UV layers and material assignments survive.
mesh.calc_loop_triangles();points=np.array([v.co[:] for v in mesh.vertices]);dims=np.ptp(points,0)
entry['vertices']=len(mesh.vertices);entry['triangles']=len(mesh.loop_triangles)
entry['dimensions_blender']=dims.tolist();entry['dimensions_unity']=[float(dims[0]),float(dims[2]),float(dims[1])]
shift=np.array([(points[:,0].min()+points[:,0].max())/2,(points[:,1].min()+points[:,1].max())/2,points[:,2].min()])
for vertex in mesh.vertices:vertex.co-=Vector(shift)
mesh.update()
entry['source_origin']=(np.array([old_origin[0],old_origin[1],native_floor])+shift/(old_factor*factor)).tolist();entry['scale_factor']=old_factor*factor
entry['cleanup']=dict(operation='Trim generated hanging rear edge at intact-foot floor; cap cut, restore bottom pivot and uniform scale to original 2m height.',native_cut_floor=native_floor,working_cut_height_m=cut,uniform_rescale=factor,pre_cleanup_triangles=entry['source_triangles_before_cleanup'],post_cleanup_triangles=entry['triangles'],uvs='Preserved and interpolated on cut faces',source_unchanged=True)
lod=bpy.data.objects.get(entry['id']+'__LOD1')
if lod:bpy.data.objects.remove(lod,do_unlink=True)
m['cleanup_applied']=True;m['source_separated_triangles_before_cleanup']=sum(e['source_triangles_before_cleanup'] for e in m['assets'])
(B/'manifest.json').write_text(json.dumps(m,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(B/'Meshy-Science-Masters.blend'))
for filename in ['optimize_science.py','export_science.py']:
    file=B/'scripts'/filename
    exec(compile(file.read_text(),str(file),'exec'),{'__file__':str(file),'ASSET_IDS':[entry['id']]})
print('Cabinet lower edge cleaned; untouched pre-cleanup master retained.')
