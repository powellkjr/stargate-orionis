import bpy,bmesh,json,hashlib
import numpy as np
from pathlib import Path
B=Path(__file__).resolve().parents[1];ROOT=B.parents[1];manifest=json.loads((B/'manifest.json').read_text())
with bpy.data.libraries.load(str(B/'Sixteen-Head-Masters.blend'),link=False) as (src,dst):dst.scenes=[a['scene'] for a in manifest['assets']]
checks=[]
for entry in manifest['assets']:
 scene=next(s for s in dst.scenes if s.name==entry['scene']);obj=next(o for o in scene.objects if o.type=='MESH');bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=1e-5)
 boundary=[v.co[:] for v in bm.verts if any(len(e.link_faces)==1 for e in v.link_edges)];bm.free();assert boundary and max(p[2] for p in boundary)<2.20
 sums=np.array([sum(g.weight for g in v.groups) for v in obj.data.vertices]);error=float(np.max(np.abs(sums-1)));influences=max(len(v.groups) for v in obj.data.vertices);assert min(sums)>0 and error<1e-6 and influences<=2
 entry['weight_sum_error']=error;entry['max_influences']=influences;entry['unweighted_vertices']=int(np.sum(sums==0));entry['neck_boundary_vertices']=len(boundary)
 checks.append(dict(head=entry['name'],openNeckVertices=len(boundary),weightError=error,influences=influences))
vendor=ROOT/'unity/OrionisArtLab/Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX'
assert hashlib.sha256(vendor.read_bytes()).hexdigest()=='2e9f4785f2988f1a3abc6640767e393057f5d91eb4df4b126cbe23273ab0cef1'
source=next((B/'source').glob('*.glb'));download=Path('C:/Users/Powel/Downloads')/source.name;assert hashlib.sha256(source.read_bytes()).digest()==hashlib.sha256(download.read_bytes()).digest()
(B/'manifest.json').write_text(json.dumps(manifest,indent=2));(B/'integrity-validation.json').write_text(json.dumps(dict(passed=True,parts=16,purchasedSourceUnchanged=True,downloadSourceUnchanged=True,checks=checks),indent=2));print('Sixteen open-neck/normalized-weight checks pass; source hashes unchanged.')
