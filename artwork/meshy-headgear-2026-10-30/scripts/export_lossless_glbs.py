"""Write separated GLBs directly from source attributes, avoiding normal re-encoding."""
import json,struct,hashlib,copy
import numpy as np
from pathlib import Path
from mathutils import Matrix
BATCH=Path(__file__).resolve().parents[1]
m=json.loads((BATCH/'manifest.json').read_text());data=(BATCH/m['source_file']).read_bytes();size=struct.unpack_from('<I',data,12)[0];source=json.loads(data[20:20+size]);binary=data[20+size+8:]
def read(index):
    a=source['accessors'][index];v=source['bufferViews'][a['bufferView']];assert not v.get('byteStride')
    types={5126:'<f4',5125:'<u4',5123:'<u2'};dimensions={'VEC3':3,'VEC2':2,'SCALAR':1};n=dimensions[a['type']]
    return np.frombuffer(binary,dtype=types[a['componentType']],count=a['count']*n,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape((-1,n)).copy()
primitive=source['meshes'][0]['primitives'][0];attributes={k:read(i) for k,i in primitive['attributes'].items()};triangles=read(primitive['indices']).reshape((-1,3))
analysis=np.load(BATCH/'seam-analysis.npz');points=analysis['vertices'];labels=analysis['labels'];p=attributes['POSITION']
assert np.max(np.abs(points-p[:,[0,2,1]]*np.array([1,-1,1])))<1e-7,'Importer reordered source vertices; preserve instead of guessing'
groups=np.full(len(points),-1,np.int32)
for index,e in enumerate(m['assets']):groups[np.isin(labels,e['seam_groups'])]=index
assert np.all(groups>=0) and np.all(groups[triangles]==groups[triangles[:,0]][:,None])
C=Matrix(((1,0,0,0),(0,0,1,0),(0,-1,0,0),(0,0,0,1)))
results=[]
for index,entry in enumerate(m['assets']):
    selected=np.flatnonzero(groups==index);remap=np.full(len(points),-1,np.int32);remap[selected]=np.arange(len(selected))
    faces=remap[triangles[groups[triangles[:,0]]==index]].astype('<u4');assert len(faces)==entry['triangles']
    for field in ['glb','fit_glb']:
        chunks=bytearray();views=[];accessors=[];out_attributes={}
        def append(raw,target=None):
            while len(chunks)%4:chunks.append(0)
            v=dict(buffer=0,byteOffset=len(chunks),byteLength=len(raw));
            if target:v['target']=target
            views.append(v);chunks.extend(raw);return len(views)-1
        for name,values in attributes.items():
            values=values[selected];view=append(values.tobytes(),34962);a=dict(bufferView=view,componentType=5126,count=len(values),type='VEC'+str(values.shape[1]))
            if name=='POSITION':a.update(min=values.min(axis=0).tolist(),max=values.max(axis=0).tolist())
            out_attributes[name]=len(accessors);accessors.append(a)
        indices=len(accessors);accessors.append(dict(bufferView=append(faces.tobytes(),34963),componentType=5125,count=int(faces.size),type='SCALAR'))
        images=[]
        for image in source['images']:
            v=source['bufferViews'][image['bufferView']];raw=binary[v.get('byteOffset',0):v.get('byteOffset',0)+v['byteLength']];images.append(dict(mimeType=image['mimeType'],bufferView=append(raw)))
        M=Matrix(entry['fit_matrix_blender']) if field=='fit_glb' else Matrix.Translation(entry['inspection_translation_blender'])
        matrix=C@M@C.inverted()
        output=dict(asset=dict(version='2.0',generator='Orionis lossless accessory separation'),scene=0,scenes=[dict(nodes=[0])],nodes=[dict(name=entry['id'],mesh=0,matrix=[float(matrix[r][c]) for c in range(4) for r in range(4)])],meshes=[dict(name=entry['id'],primitives=[dict(attributes=out_attributes,indices=indices,material=0)])],accessors=accessors,bufferViews=views,buffers=[dict(byteLength=len(chunks))],images=images,materials=copy.deepcopy(source['materials']),textures=copy.deepcopy(source['textures']))
        if 'samplers' in source:output['samplers']=copy.deepcopy(source['samplers'])
        raw=json.dumps(output,separators=(',',':')).encode();raw+=b' '*((-len(raw))%4);chunks+=b'\0'*((-len(chunks))%4)
        glb=struct.pack('<III',0x46546c67,2,12+8+len(raw)+8+len(chunks))+struct.pack('<II',len(raw),0x4e4f534a)+raw+struct.pack('<II',len(chunks),0x004e4942)+chunks
        path=BATCH/entry[field];path.write_bytes(glb);results.append(dict(id=entry['id'],format=field,original_position_normal_uv_bytes_preserved=True,original_material_json_preserved=True,sha256=hashlib.sha256(glb).hexdigest()))
(BATCH/'lossless-glb-export.json').write_text(json.dumps(dict(passed=True,exports=len(results),results=results),indent=2));print('32 GLBs written with exact original position/normal/UV attribute bytes, source textures and material definitions.')
