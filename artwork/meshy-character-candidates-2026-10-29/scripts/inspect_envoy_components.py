import bpy,numpy as np,json
scene=bpy.data.scenes['Fitted Modular body-09'];obj=next(o for o in scene.objects if o.type=='MESH')
points=np.array([obj.matrix_world@v.co for v in obj.data.vertices]);parents=list(range(len(points)))
def root(i):
    while parents[i]!=i:parents[i]=parents[parents[i]];i=parents[i]
    return i
for e in obj.data.edges:
    a,b=map(root,e.vertices)
    if a!=b:parents[b]=a
groups={}
for i in range(len(points)):groups.setdefault(root(i),[]).append(i)
print(json.dumps([{'root':r,'count':len(ids),'min':points[ids].min(axis=0).tolist(),'max':points[ids].max(axis=0).tolist()} for r,ids in sorted(groups.items(),key=lambda item:len(item[1]),reverse=True)[:20]]))
