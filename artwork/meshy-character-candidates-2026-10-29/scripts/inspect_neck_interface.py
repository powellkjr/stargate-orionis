import bpy,json,numpy as np
import colorsys
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];PROJECT=ROOT.parents[1]
scene=bpy.data.scenes.new('Native neck reference inspection');bpy.context.window.scene=scene
bpy.ops.import_scene.fbx(filepath=str(PROJECT/'unity/OrionisArtLab/Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX'),use_anim=False)
bpy.context.view_layer.update()
report={}
def inspect(obj):
    points=np.array([obj.matrix_world@v.co for v in obj.data.vertices])
    result={'bounds':[points.min(axis=0).tolist(),points.max(axis=0).tolist()]}
    if 'Head' in obj.name or 'head' in obj.name:
        front=points[points[:,1]<-.14];result['front_lowest_z']=float(front[:,2].min())
    else:
        ids=np.flatnonzero((points[:,2]>1.97)&(abs(points[:,0])<.19))
        result['neck_vertices']=[{'p':points[i].tolist(),'weights':{obj.vertex_groups[g.group].name:g.weight for g in obj.data.vertices[int(i)].groups}} for i in ids]
    sections=[];obj.data.calc_loop_triangles()
    for height in [2.00,2.04,2.08,2.12]:
        intersections=[]
        for tri in obj.data.loop_triangles:
            p=points[list(tri.vertices)]
            for a,b in [(0,1),(1,2),(2,0)]:
                if (p[a,2]-height)*(p[b,2]-height)<0:
                    t=(height-p[a,2])/(p[b,2]-p[a,2]);q=p[a]*(1-t)+p[b]*t
                    if abs(q[0])<.20 and -.25<q[1]<.35:intersections.append(q)
        if intersections:
            q=np.array(intersections);sections.append({'z':height,'min':q.min(axis=0).tolist(),'max':q.max(axis=0).tolist()})
    result['sections']=sections;return result
for prefix in ['TS_Head_00_unequipped','TS_Body_07_unequipped']:
    obj=next(o for o in scene.objects if o.type=='MESH' and o.name.startswith(prefix));report[prefix]=inspect(obj)
for kind in ['head','body']:
    for index in [1,5,9]:
        fitted=bpy.data.scenes[f'Fitted Modular {kind}-{index:02d}'];bpy.context.window.scene=fitted;bpy.context.view_layer.update()
        obj=next(o for o in fitted.objects if o.type=='MESH');report[f'{kind}-{index:02d}']=inspect(obj)
(ROOT/'rigged-modular/neck-interface-inspection.json').write_text(json.dumps(report,indent=2))
print(json.dumps({k:{key:value for key,value in v.items() if key!='neck_vertices'} for k,v in report.items()}))
print('NATIVE BODY NECK',json.dumps(report['TS_Body_07_unequipped']['neck_vertices']))
def skin_summary(obj):
    image=next((n.image for m in obj.data.materials if m and m.node_tree for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image and n.image.colorspace_settings.name=='sRGB'),None)
    if image is None:return {'error':'No base image'}
    if image.size[0]==0:image=bpy.data.images.load(str(PROJECT/'unity/OrionisArtLab/Assets/Toon_Soldiers/ToonSoldiers_2/models/Materials/textures/ToonSoldiers_texture_blue.tga'),check_existing=False)
    pixels=np.array(image.pixels[:]).reshape((image.size[1],image.size[0],4));uv=obj.data.uv_layers.active.data
    obj.data.calc_loop_triangles();selected=set();colours=[]
    for tri in obj.data.loop_triangles:
        p=np.array([obj.matrix_world@obj.data.vertices[i].co for i in tri.vertices]);center=p.mean(axis=0)
        if center[2]<1.95 or abs(center[0])>.22:continue
        coord=np.mean([uv[i].uv[:] for i in tri.loops],axis=0);r,g,b=pixels[min(int(coord[1]*image.size[1]),image.size[1]-1),min(int(coord[0]*image.size[0]),image.size[0]-1),:3]
        h,s,v=colorsys.rgb_to_hsv(float(r),float(g),float(b))
        if .015<h<.105 and s>.12 and v>.12:selected.update(tri.vertices)
        if len(colours)<12:colours.append({'p':center.tolist(),'rgb':[float(r),float(g),float(b)],'hsv':[h,s,v]})
    p=np.array([obj.matrix_world@obj.data.vertices[i].co for i in selected])
    return {'image':image.name,'skin_vertices':len(p),'bounds':[p.min(axis=0).tolist(),p.max(axis=0).tolist()] if len(p) else [],'samples':colours}
skin={}
bpy.context.window.scene=scene;bpy.context.view_layer.update();skin['native']=skin_summary(next(o for o in scene.objects if o.type=='MESH' and o.name.startswith('TS_Body_07_unequipped')))
for i in range(1,10):
    bpy.context.window.scene=bpy.data.scenes[f'Fitted Modular body-{i:02d}'];bpy.context.view_layer.update();skin[f'body-{i:02d}']=skin_summary(next(o for o in bpy.context.scene.objects if o.type=='MESH'))
(ROOT/'rigged-modular/neck-skin-inspection.json').write_text(json.dumps(skin,indent=2));print('SKIN SUMMARY',json.dumps({k:{a:b for a,b in v.items() if a!='samples'} for k,v in skin.items()}))
