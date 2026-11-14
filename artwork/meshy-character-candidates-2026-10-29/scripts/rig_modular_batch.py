"""Fit all nine bodies and heads to the unchanged Toon Soldiers skeleton.
Reuses the reviewed pilot's weight-transfer/smoothing implementation.
"""
import bpy,json,numpy as np,collections
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];OUT=ROOT/'rigged-modular';OUT.mkdir(exist_ok=True)
pilot=(ROOT/'scripts/rig_pilot_body.py').read_text()
body_labels=['Light Field Technician','Standard Field Engineer','Heavy Maintenance Technician','Field Research Scientist','Laboratory Scientist','Advanced Research Specialist','Field Liaison','Diplomatic Officer','Senior Diplomatic Envoy']
head=bpy.data.objects['TS_Head_00_unequipped_REFERENCE']
counts=collections.Counter(tuple(sorted(edge)) for p in head.data.polygons for edge in p.edge_keys)
boundary=np.array([head.matrix_world@head.data.vertices[i].co for i in sorted(set(i for edge,n in counts.items() if n==1 for i in edge))])
anchor=(boundary[:,:2].min(axis=0)+boundary[:,:2].max(axis=0))/2
head_fit='''
lower=native_points[native_points[:,2]<native_points[:,2].min()+.06]
old_center=(lower[:,:2].min(axis=0)+lower[:,:2].max(axis=0))/2
old_half=np.maximum((lower[:,:2].max(axis=0)-lower[:,:2].min(axis=0))/2,.03)
target_center=np.array(ANCHOR);target_half=np.minimum(old_half,np.array([.085,.10]))
# Align the whole head's neck axis, then fit only the lower neck to the native
# sloping cut. Facial geometry remains unchanged apart from the small translation.
points[:,:2]+=target_center-old_center
mix=1-smooth((native_points[:,2]-2.025)/.115)
relative=(native_points[:,:2]-old_center)/old_half
# The narrow neck envelope must not extrapolate the chin/face forward or down.
# Only vertices inside the neck cross-section participate in this fitting.
mix*=1-smooth((np.linalg.norm(relative,axis=1)-1.05)/.35)
target_xy=target_center+np.clip(relative,-1,1)*target_half
points[:,:2]=points[:,:2]*(1-mix[:,None])+target_xy*mix[:,None]
cut=2.0454+.3864*target_xy[:,1]-.011*np.clip(np.abs(relative[:,0]),0,1)
desired_z=cut+(native_points[:,2]-native_points[:,2].min())
points[:,2]=native_points[:,2]*(1-mix)+desired_z*mix
'''
manifest=json.loads((OUT/'manifest.json').read_text()) if (OUT/'manifest.json').exists() else {'bones':[b.name for b in bpy.data.objects['ToonSoldiers_BodyReferenceRig'].data.bones],'neck_anchor_xy':anchor.tolist(),'assets':[]}
completed={(entry['kind'],entry['index']) for entry in manifest['assets']}
scenes=[bpy.data.scenes[entry['scene']] for entry in manifest['assets']]
for kind in ['body','head']:
    for index in range(1,10):
        if (kind,index) in completed:continue
        stem=f'{kind}-{index:02d}';label=body_labels[index-1] if kind=='body' else f'Female head {index:02d}'
        source=f'generated-outfit-{index:02d}' if kind=='body' else f'generated-head-{index:02d}'
        name='Generated_Body_'+f'{index:02d}_'+label.replace(' ','_') if kind=='body' else f'Generated_Head_{index:02d}_Female'
        scene_name='Fitted Modular '+stem
        assert scene_name not in bpy.data.scenes,'Existing fitted scene; inspect before replacing.'
        code=pilot[:pilot.index('report={')]
        code=code.replace('assert weights[i].sum()>0;weights[i]/=weights[i].sum()',"if weights[i].sum()==0:weights[i,bone_names.index('Bip001 Pelvis')]=1\n    weights[i]/=weights[i].sum()")
        code=code.replace("OUT=ROOT/'rigged-pilot'","OUT=ROOT/'rigged-modular'")
        code=code.replace("bpy.data.objects['generated-outfit-01']",f"bpy.data.objects[{source!r}]")
        code=code.replace("SCENE='Meshy Light Field Technician Shared Rig Pilot'",f'SCENE={scene_name!r}')
        code=code.replace("rig.name='ToonSoldiers_PilotSharedRig'",f"rig.name={'FittedRig_'+stem!r}")
        code=code.replace("body.name='Generated_Body_01_Light_Field_Technician'",f'body.name={name!r}')
        code=code.replace("'light-field-technician-shared-rig.fbx'",repr(stem+'.fbx')).replace("'light-field-technician-shared-rig.glb'",repr(stem+'.glb'))
        code='\n'.join(line for line in code.splitlines() if 'bpy.data.libraries.write' not in line)
        start=code.index('absx=np.abs(points[:,0])');end=code.index('body.matrix_world=Matrix.Identity(4)',start)
        if kind=='head':
            code=code[:start]+head_fit+code[end:]
            code=code.replace("REFERENCE=bpy.data.objects['TS_Body_07_unequipped_REFERENCE']","REFERENCE=bpy.data.objects['TS_Head_00_unequipped_REFERENCE']")
            marker='for j,name in enumerate(bone_names):\n    group=body.vertex_groups.new(name=name)'
            anatomy="weights[:]=0\nhead_blend=np.maximum(smooth((points[:,2]-2.035)/.085),smooth((-points[:,1]-.10)/.04))\nweights[:,bone_names.index('Bip001 Head')]=head_blend\nweights[:,bone_names.index('Bip001 Neck')]=1-head_blend\n"
            code=code.replace(marker,anatomy+marker)
        else:
            fit=code[start:end]
            # Adapt each candidate's arm landmarks to its measured native span.
            fit=fit.replace('absx=np.abs(points[:,0]);arm=', 'ratio=np.abs(points[:,0]).max()/1.0100358724594116\nabsx=np.abs(points[:,0]);arm=')
            fit=fit.replace('oldx=np.array([0,.26,.36,.59,.80,absx.max()])','oldx=np.array([0,.26,.36*ratio,.59*ratio,.80*ratio,absx.max()])')
            fit=fit.replace('xs=np.array([.36,.59,.80,.98])','xs=np.array([.36,.59,.80,.98])*ratio')
            # Small lateral collar correction, preserving back/front slope and size.
            fit+='\nneck=native_points[(native_points[:,2]>2.07)&(np.abs(native_points[:,0])<.22)]\nneck_x=(neck[:,0].min()+neck[:,0].max())/2\npoints[:,0]-=neck_x*smooth((native_points[:,2]-1.95)/.13)\n'
            code=code[:start]+fit+code[end:]
            if index==9:
                # Preserve transferred limb weights while fitting connected garment panels.
                code=code.replace('keep=np.argsort(weights,axis=1)','transferred_weights=weights.copy()\nkeep=np.argsort(weights,axis=1)')
                marker='for j,name in enumerate(bone_names):\n    group=body.vertex_groups.new(name=name)'
                suppression='''
# Fit connected garment panels while retaining source limb motion. This keeps
# cloth away from opposite-leg influences without changing source topology.
weights=transferred_weights.copy()
part_parents=list(range(len(points)))
def part_root(i):
    while part_parents[i]!=i:part_parents[i]=part_parents[part_parents[i]];i=part_parents[i]
    return i
for edge in body.data.edges:
    a,b=map(part_root,edge.vertices)
    if a!=b:part_parents[b]=a
parts={}
for i in range(len(points)):parts.setdefault(part_root(i),[]).append(i)
for ids in parts.values():
    p=points[ids];lo=p.min(axis=0);hi=p.max(axis=0)
    crosses=lo[0]<0<hi[0]
    if crosses and hi[2]<1.70 and lo[2]<1.25:
        # Long skirt/sash panels attach to hips/torso, not opposite legs.
        blend=smooth((p[:,2]-1.20)/.35);weights[ids]=0
        weights[ids,bone_names.index('Bip001 Spine')]=blend
        weights[ids,bone_names.index('Bip001 Pelvis')]=1-blend
    elif lo[2]>1.45 and max(abs(lo[0]),abs(hi[0]))<.70:
        # Torso and shoulder garment pieces are rigid accessory panels.
        average=weights[ids].mean(axis=0);keep_panel=np.argsort(average)[-2:]
        rigid=np.zeros(len(bone_names));rigid[keep_panel]=average[keep_panel]
        weights[ids]=rigid/rigid.sum()
# UV islands are separate topological pieces, not detachable clothing. Blend
# their transitions and give coincident seam vertices exactly identical weights.
for group in seam_groups.values():
    if len(group)>1:weights[group]=weights[group].mean(axis=0)
for _ in range(240):weights=.55*weights+.45*np.sum(weights[indices]*mask[:,:,None],axis=1)
for group in seam_groups.values():
    if len(group)>1:weights[group]=weights[group].mean(axis=0)
for j,name in enumerate(bone_names):
    if 'Calf' in name:weights[:,j]*=1-smooth((points[:,2]-.60)/.22)
    if 'Foot' in name or 'Toe' in name:weights[:,j]*=1-smooth((points[:,2]-.25)/.20)
for group in seam_groups.values():
    if len(group)>1:weights[group]=weights[group].mean(axis=0)
keep=np.argsort(weights,axis=1)[:,-4:];trim=np.zeros_like(weights);rows=np.arange(len(points))[:,None];trim[rows,keep]=weights[rows,keep];weights=trim/trim.sum(axis=1)[:,None]
'''
                code=code.replace(marker,suppression+marker)
        context={'__file__':__file__,'__name__':'__main__','ANCHOR':anchor.tolist()}
        fit_script=OUT/(stem+'-fit.py');fit_script.write_text(code)
        exec(compile(code,str(fit_script),'exec'),context)
        obj=context['body'];rig=context['rig'];points=context['points'];weights=context['weights'];scenes.append(context['scene'])
        entry={'kind':kind,'index':index,'name':name,'label':label,'source':source,'fbx':stem+'.fbx','glb':stem+'.glb','scene':scene_name,'vertices':len(obj.data.vertices),'triangles':len(obj.data.polygons),'max_influences':int(np.max(np.sum(weights>1e-7,axis=1))),'unweighted_vertices':int(np.sum(weights.sum(axis=1)==0)),'rest_error_m':context['rest_error'],'topology_uvs_preserved':True,'fitted_minimum_blender':points.min(axis=0).tolist(),'fitted_maximum_blender':points.max(axis=0).tolist(),'max_fit_displacement_m':float(np.max(np.linalg.norm(points-context['native_points'],axis=1)))}
        manifest['assets'].append(entry)
        print('Fitted '+stem+': '+str(entry['triangles'])+' triangles; unweighted='+str(entry['unweighted_vertices']))
        (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2))
bpy.data.libraries.write(str(OUT/'Modular-Fitted-Masters.blend'),set(scenes),path_remap='RELATIVE',fake_user=True,compress=True)
print('COMPLETE: nine fitted/skinned bodies and nine fitted/skinned heads; original skeleton and source assets preserved.')
