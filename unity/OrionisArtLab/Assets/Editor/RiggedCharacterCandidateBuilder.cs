using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Orionis.ArtLab;

namespace Orionis.Editor
{
    public static class RiggedCharacterCandidateBuilder
    {
        public const string BodyName="Generated_Body_01_Light_Field_Technician";
        public const string Folder=GeneratedCharacterCandidateBuilder.Output+"/RiggedModular";
        static string Evidence=>Path.GetFullPath("../../artwork/meshy-character-candidates-2026-10-29/rigged-pilot");
        public static void Build(GameActionPreview view)
        {
            var manifest=JsonUtility.FromJson<ModularManifest>(File.ReadAllText(Folder+"/manifest.json"));
            Require(manifest.assets.Length==18,"Expected nine fitted bodies and nine fitted heads.");
            foreach(var entry in manifest.assets)BuildPart(view,entry);
        }
        internal static void BuildPart(GameActionPreview view,ModularEntry entry,string targetFolder=null,Material targetMaterial=null,Material[] targetMaterials=null)
        {
            string partFolder=targetFolder??Folder;
            string path=partFolder+"/"+entry.fbx;
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType=ModelImporterAnimationType.Generic;importer.importAnimation=false;
            importer.optimizeGameObjects=false;importer.materialImportMode=ModelImporterMaterialImportMode.None;
            importer.isReadable=true;importer.SaveAndReimport();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var temporary=(GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                var imported=temporary.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
                var source=imported.sharedMesh;
                Require(source.triangles.Length/3==entry.triangles,"Unexpected fitted topology: "+entry.name);
                var bones=view.actor.GetComponentsInChildren<Transform>(true);
                var targets=imported.bones.Select(b=>bones.Single(t=>t.name==b.name)).ToArray();
                var mesh=UnityEngine.Object.Instantiate(source);mesh.name=entry.name;
                // Bake only imported mesh-object transform into actor space. Native bones
                // remain unchanged; bind poses are built against their actual rest matrices.
                var matrix=view.actor.transform.worldToLocalMatrix*imported.transform.localToWorldMatrix;
                mesh.vertices=source.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
                var normalMatrix=matrix.inverse.transpose;
                mesh.normals=source.normals.Select(n=>normalMatrix.MultiplyVector(n).normalized).ToArray();
                mesh.bindposes=targets.Select(t=>t.worldToLocalMatrix*view.actor.transform.localToWorldMatrix).ToArray();
                mesh.RecalculateBounds();mesh.RecalculateTangents();
                Require(mesh.boneWeights.All(w=>Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)<.0001f),"Invalid pilot weights.");
                string meshPath=partFolder+"/"+entry.name+".mesh";
                var existing=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if(existing==null)AssetDatabase.CreateAsset(mesh,meshPath);
                else{EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}
                var obj=new GameObject(entry.name);obj.transform.SetParent(view.actor.transform,false);
                var skin=obj.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=mesh;skin.bones=targets;
                skin.rootBone=bones.Single(t=>t.name=="Bip001 Pelvis");skin.localBounds=mesh.bounds;
                if(targetMaterials!=null)
                {
                    Require(targetMaterials.Length==mesh.subMeshCount,"Material slot mismatch: "+entry.name);
                    skin.sharedMaterials=targetMaterials;
                }
                else skin.sharedMaterial=targetMaterial??AssetDatabase.LoadAssetAtPath<Material>(GeneratedCharacterCandidateBuilder.Output+(entry.kind=="body"?"/outfits/Candidate.mat":"/heads/Candidate.mat"));
                Require(skin.sharedMaterial!=null,"Missing outfit material.");
                if(targetMaterials==null&&entry.kind=="body"&&mesh.subMeshCount==2)
                {
                    string materialPath=Folder+"/NeckSkin.mat";
                    var neck=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                    if(neck==null){neck=new Material(skin.sharedMaterial);AssetDatabase.CreateAsset(neck,materialPath);}
                    neck.SetTexture("_MetallicGlossMap",null);neck.DisableKeyword("_METALLICGLOSSMAP");neck.DisableKeyword("_METALLICSPECGLOSSMAP");
                    neck.SetFloat("_Metallic",0);neck.SetFloat("_Smoothness",.15f);neck.SetFloat("_BumpScale",.35f);
                    EditorUtility.SetDirty(neck);skin.sharedMaterials=new[]{skin.sharedMaterial,neck};
                }
                skin.updateWhenOffscreen=true;skin.forceMatrixRecalculationPerRender=true;skin.enabled=false;
                view.sourceRenderers=view.sourceRenderers.Concat(new Renderer[]{skin}).ToArray();
                var baked=new Mesh();try
                {
                    skin.BakeMesh(baked);
                    Require(baked.vertexCount==mesh.vertexCount,"Pilot bake lost vertices.");
                    Require(baked.vertices.Zip(mesh.vertices,(a,b)=>Vector3.Distance(a,b)).Max()<.001f,"Pilot rest pose changed during rebind.");
                    var lo=entry.fitted_minimum_blender;var hi=entry.fitted_maximum_blender;
                    var expected=new Vector3(hi[0]-lo[0],hi[2]-lo[2],hi[1]-lo[1]);
                    Require(Vector3.Distance(mesh.bounds.size,expected)<.001f,"Fitted scale/orientation mismatch: "+entry.name);
                }finally{UnityEngine.Object.DestroyImmediate(baked);}
                AssetDatabase.SaveAssets();
            }
            finally{UnityEngine.Object.DestroyImmediate(temporary);}
        }
        public static void VerifyModular()
        {
            Require(EditorApplication.isPlaying,"Play the character lab first.");
            string output=Path.GetFullPath("../../artwork/meshy-character-candidates-2026-10-29/rigged-modular");
            var view=UnityEngine.Object.FindFirstObjectByType<GameActionPreview>();var panel=view.parts;
            int profession=view.ProfessionIndex;int combinations=0;var poses=new System.Collections.Generic.List<ModularPose>();
            var issues=new System.Collections.Generic.List<string>();
            var packNames=JsonUtility.FromJson<ModularManifest>(File.ReadAllText(Folder+"/manifest.json")).assets.Select(e=>e.name).ToArray();
            var generated=view.sourceRenderers.OfType<SkinnedMeshRenderer>().Where(r=>packNames.Contains(r.name)).ToArray();
            Require(generated.Count(r=>r.name.StartsWith("Generated_Body_",StringComparison.Ordinal))==9&&generated.Count(r=>r.name.StartsWith("Generated_Head_",StringComparison.Ordinal))==9,"Missing fitted parts.");
            var bones=view.actor.GetComponentsInChildren<Transform>(true);
            Require(generated.All(r=>r.bones.All(b=>bones.Contains(b))),"Independent fitted skeleton found.");
            var equipment=view.equipment.Select(o=>new SocketState{obj=o.transform,parent=o.transform.parent,position=o.transform.localPosition,rotation=o.transform.localRotation}).ToArray();
            try
            {
                view.SelectProfession(1);view.SelectAction(0);
                for(int b=0;b<panel.bodies.Length;b++)for(int h=0;h<panel.heads.Length;h++)
                {
                    panel.SelectHead(h);panel.SelectBody(b);Require(view.headName==panel.heads[h],"Body selection cleared head.");
                    view.Sample(.35f);Require(view.bodyName==panel.bodies[b]&&view.sourceRenderers.Count(r=>r.enabled&&r.gameObject.activeInHierarchy)==2,"Mixed selection stacked/missing parts.");
                    panel.SelectBody(b);panel.SelectHead(h);Require(view.bodyName==panel.bodies[b],"Head selection cleared body.");
                    view.Sample(.4f);Require(view.headName==panel.heads[h]&&view.sourceRenderers.Count(r=>r.enabled&&r.gameObject.activeInHierarchy)==2,"Reverse selection failed.");combinations+=2;
                }
                foreach(var skin in generated)
                {
                    bool isBody=skin.name.StartsWith("Generated_Body_",StringComparison.Ordinal);
                    var seamFirst=new System.Collections.Generic.Dictionary<Vector3Int,int>();
                    var seamPairs=new System.Collections.Generic.List<Vector2Int>();
                    var restVertices=skin.sharedMesh.vertices;
                    for(int i=0;i<restVertices.Length;i++)
                    {
                        var v=restVertices[i];var key=new Vector3Int(Mathf.RoundToInt(v.x*100000),Mathf.RoundToInt(v.y*100000),Mathf.RoundToInt(v.z*100000));
                        if(seamFirst.TryGetValue(key,out int first))seamPairs.Add(new Vector2Int(first,i));else seamFirst[key]=i;
                    }
                    if(!isBody)
                    {
                        int headBone=Array.FindIndex(skin.bones,b=>b.name=="Bip001 Head");
                        var vertices=skin.sharedMesh.vertices;var weights=skin.sharedMesh.boneWeights;
                        // The nape extends above2.14 and must retain native Spine/Head
                        // blending. Protect the actual face/jaw and upper skull.
                        for(int i=0;i<vertices.Length;i++)if(vertices[i].y>2.30f||vertices[i].z>.14f)
                        {
                            var w=weights[i];float headWeight=(w.boneIndex0==headBone?w.weight0:0)+(w.boneIndex1==headBone?w.weight1:0)+(w.boneIndex2==headBone?w.weight2:0)+(w.boneIndex3==headBone?w.weight3:0);
                            Require(headWeight>.999f,"Face/chin incorrectly follows neck: "+skin.name);
                        }
                        Require(skin.sharedMesh.bounds.min.y>1.99f,"Unexpected low neck/chin geometry: "+skin.name);
                    }
                    foreach(string action in new[]{"Walk · unarmed","Crouch · ready","Hammer · work","Conversation"})
                    {
                        view.SelectAction(Array.FindIndex(view.actions,a=>a.label==action));
                        view.bodyName=isBody?skin.name:panel.bodies.First(n=>n.StartsWith("TS_Body_07_",StringComparison.Ordinal));
                        view.headName=isBody?"TS_Head_00_unequipped":skin.name;
                        var rest=skin.sharedMesh.vertices;var triangles=skin.sharedMesh.triangles;Vector3[] previous=null;
                        float motion=0,maxStretch=0;var ratios=new System.Collections.Generic.List<float>();
                        foreach(float time in new[]{0f,.2f,.4f,.6f,.8f})
                        {
                            view.Sample(time);var mesh=new Mesh();
                            try
                            {
                                skin.BakeMesh(mesh);var vertices=mesh.vertices;
                                Require(vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z)),"Invalid fitted pose: "+skin.name);
                                Require(seamPairs.All(pair=>Vector3.Distance(vertices[pair.x],vertices[pair.y])<.001f),"UV seam opened during animation: "+skin.name);
                                if(previous!=null)motion=Mathf.Max(motion,vertices.Zip(previous,Vector3.Distance).Max());previous=vertices;
                                for(int t=0;t<triangles.Length;t+=3)for(int e=0;e<3;e++)
                                {
                                    int a=triangles[t+e],b=triangles[t+(e+1)%3];float distance=Vector3.Distance(rest[a],rest[b]);
                                    if(distance>.003f){float ratio=Vector3.Distance(vertices[a],vertices[b])/distance;ratios.Add(ratio);maxStretch=Mathf.Max(maxStretch,ratio);}
                                }
                                mesh.RecalculateBounds();Require(mesh.bounds.size.magnitude<5,"Exploded fitted pose: "+skin.name);
                            }finally{UnityEngine.Object.DestroyImmediate(mesh);}
                        }
                        ratios.Sort();float percentile=ratios[(int)((ratios.Count-1)*.999f)];
                        Require(motion>.001f,"Part not following animation: "+skin.name);
                        if(maxStretch>=8||percentile>=3)issues.Add("Sharp weight deformation: "+skin.name+" / "+action+" max="+maxStretch+" p99.9="+percentile);
                        poses.Add(new ModularPose{part=skin.name,action=action,motion=motion,maxEdgeStretch=maxStretch,edgeStretchP999=percentile});
                    }
                }
                for(int i=1;i<=9;i++)
                {
                    view.SelectAction(0);panel.SelectCandidateBody(i);panel.SelectCandidateHead(i);view.SetView(12,15);view.Sample(.35f);
                    Capture(view,Path.Combine(output,"pair-"+i.ToString("00")+".png"));
                    if(i<=3)CaptureNeck(view,Path.Combine(output,"neck-"+i.ToString("00")+".png"));
                }
                panel.SelectHead(Array.IndexOf(panel.heads,"TS_Head_00_unequipped"));view.Sample(.35f);Capture(view,Path.Combine(output,"old-head-new-body.png"));CaptureNeck(view,Path.Combine(output,"old-head-new-body-neck.png"));
                panel.SelectBody(Array.IndexOf(panel.bodies,"TS_Body_07_unequipped"));panel.SelectCandidateHead(1);view.Sample(.35f);Capture(view,Path.Combine(output,"new-head-old-body.png"));CaptureNeck(view,Path.Combine(output,"new-head-old-body-neck.png"));
                view.SelectAction(Array.FindIndex(view.actions,a=>a.label=="Rifle ready"));panel.SelectBody(Array.IndexOf(panel.bodies,"TS_Body_01_infantry"));
                view.SetView(15,346);
                for(int i=1;i<=9;i++)
                {
                    panel.SelectCandidateHead(i);view.Sample(.35f);
                    CaptureNeck(view,Path.Combine(output,"rifle-ready-head-"+i.ToString("00")+".png"));
                }
                Require(equipment.All(s=>s.obj.parent==s.parent&&Vector3.Distance(s.obj.localPosition,s.position)<.00001f&&Quaternion.Angle(s.obj.localRotation,s.rotation)<.001f),"Equipment sockets changed.");
                File.WriteAllText(Path.Combine(output,"unity-validation.json"),JsonUtility.ToJson(new ModularResult{passed=issues.Count==0,heads=9,bodies=9,selectionChecks=combinations,poses=poses.ToArray(),sameLiveSkeleton=true,attachmentsPreserved=true,issues=issues.ToArray()},true));
                Require(issues.Count==0,string.Join("\n",issues));
            }
            finally{panel.RestoreProfession();view.SelectProfession(profession);view.SetView(45,0);}
        }
        public static void ReviewNeckInterfaces()
        {
            Require(EditorApplication.isPlaying,"Play the character lab first.");
            string output=Path.GetFullPath("../../artwork/meshy-character-candidates-2026-10-29/rigged-modular/neck-interface-v2");
            var view=UnityEngine.Object.FindFirstObjectByType<GameActionPreview>();var panel=view.parts;
            int profession=view.ProfessionIndex;
            var native=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Toon_Soldiers/ToonSoldiers_2/prefabs/ToonSoldiers_infantry.prefab");
            var reference=native.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            try
            {
                view.SelectProfession(1);
                foreach(int body in Enumerable.Range(0,10))foreach(int head in Enumerable.Range(0,10).Where(h=>body==0||h==0||h==body))foreach(string pose in new[]{"rest","Rifle ready"})
                {
                    view.SelectAction(pose=="rest"?0:Array.FindIndex(view.actions,a=>a.label==pose));view.SetEquipment(0);panel.SelectBackpack(0);panel.SetColors(0,0);
                    view.bodyName=body==0?"TS_Body_07_unequipped":panel.bodies.Single(n=>n.StartsWith("Generated_Body_"+body.ToString("00")+"_",StringComparison.Ordinal));
                    view.headName=head==0?"TS_Head_00_unequipped":"Generated_Head_"+head.ToString("00")+"_Female";
                    view.SetView(5,90);view.Sample(.35f);
                    if(pose=="rest")foreach(var bone in view.actor.GetComponentsInChildren<Transform>(true))
                        if(bone.name.StartsWith("Bip001",StringComparison.Ordinal)&&reference.TryGetValue(bone.name,out var source))
                        {bone.localPosition=source.localPosition;bone.localRotation=source.localRotation;bone.localScale=source.localScale;}
                    foreach(var renderer in view.sourceRenderers)if(renderer.name!=view.bodyName&&renderer.name!=view.headName)renderer.enabled=false;
                    var camera=view.previewCamera;var focus=view.actor.GetBoneTransform(HumanBodyBones.Head).position;
                    camera.transform.position=focus+Vector3.forward*10;camera.transform.LookAt(focus);camera.orthographicSize=.55f;
                    Capture(view,Path.Combine(output,$"side-body-{body:00}-head-{head:00}-{(pose=="rest"?"rest":"rifle")}.png"));
                }
            }
            finally{panel.RestoreProfession();view.SelectProfession(profession);view.SetView(15,0);view.Sample(.35f);}
        }
        static void CaptureNeck(GameActionPreview view,string path)
        {
            var camera=view.previewCamera;var position=camera.transform.position;var rotation=camera.transform.rotation;var zoom=camera.orthographicSize;
            var focus=view.actor.GetBoneTransform(HumanBodyBones.Neck).position+Vector3.up*.12f;
            camera.transform.position=focus+new Vector3(0,Mathf.Sin(12*Mathf.Deg2Rad),Mathf.Cos(12*Mathf.Deg2Rad))*10;camera.transform.LookAt(focus);camera.orthographicSize=.55f;
            try{Capture(view,path);}finally{camera.transform.SetPositionAndRotation(position,rotation);camera.orthographicSize=zoom;}
        }
        public static void Verify()
        {
            Require(EditorApplication.isPlaying,"Play the character lab first.");
            var view=UnityEngine.Object.FindFirstObjectByType<GameActionPreview>();
            var skin=view.sourceRenderers.OfType<SkinnedMeshRenderer>().Single(r=>r.name==BodyName);
            var head=view.sourceRenderers.Single(r=>r.name=="TS_Head_00_unequipped");
            var stock=view.sourceRenderers.OfType<SkinnedMeshRenderer>().Single(r=>r.name=="TS_Body_07_unequipped");
            int originalProfession=view.ProfessionIndex;var results=new System.Collections.Generic.List<PoseResult>();
            var nativeBones=view.actor.GetComponentsInChildren<Transform>(true);
            Require(skin.bones.All(b=>nativeBones.Contains(b)),"Pilot uses an independent skeleton.");
            var equipment=view.equipment.Select(o=>new SocketState{obj=o.transform,parent=o.transform.parent,position=o.transform.localPosition,rotation=o.transform.localRotation}).ToArray();
            try
            {
                view.SelectProfession(1);
                foreach(string key in new[]{"Walk · unarmed","Crouch · ready","Hammer · work","Talk"})
                {
                    int index=Array.FindIndex(view.actions,a=>a.label==key);
                    if(index<0)index=Array.FindIndex(view.actions,a=>a.label.IndexOf(key=="Talk"?"Conversation":key=="Hammer · loop"?"Hammer":key,StringComparison.OrdinalIgnoreCase)>=0);
                    Require(index>=0,"Missing proof action: "+key);
                    view.SelectAction(index);view.bodyName=BodyName;view.headName=head.name;view.SetView(15,15);
                    Vector3[] previous=null;float motion=0,maxEdgeRatio=0;float maxBounds=0;
                    foreach(float time in new[]{0f,.2f,.4f,.6f,.8f})
                    {
                        view.Sample(time);var mesh=new Mesh();var stockMesh=new Mesh();
                        try
                        {
                            skin.BakeMesh(mesh);stock.BakeMesh(stockMesh);var vertices=mesh.vertices;
                            Require(vertices.All(v=>float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z)),"Nonfinite deformation.");
                            if(previous!=null)motion=Mathf.Max(motion,vertices.Zip(previous,Vector3.Distance).Max());previous=vertices;
                            var rest=skin.sharedMesh.vertices;var triangles=skin.sharedMesh.triangles;
                            for(int t=0;t<triangles.Length;t+=3)for(int e=0;e<3;e++)
                            {
                                int a=triangles[t+e],b=triangles[t+(e+1)%3];float length=Vector3.Distance(rest[a],rest[b]);
                                if(length>.003f)maxEdgeRatio=Mathf.Max(maxEdgeRatio,Vector3.Distance(vertices[a],vertices[b])/length);
                            }
                            mesh.RecalculateBounds();maxBounds=Mathf.Max(maxBounds,mesh.bounds.size.magnitude);
                            Require(mesh.bounds.size.magnitude<5,"Exploded pilot bounds.");
                            Require(view.sourceRenderers.Count(r=>r.enabled&&r.gameObject.activeInHierarchy)==2,"Pilot stacked with original bodies.");
                        }finally{UnityEngine.Object.DestroyImmediate(mesh);UnityEngine.Object.DestroyImmediate(stockMesh);}
                    }
                    Require(motion>.005f,"Pilot does not follow animation.");
                    Require(maxEdgeRatio<5,"Sharp pilot weight discontinuity: "+maxEdgeRatio);
                    view.Sample(.4f);Capture(view,Path.Combine(Evidence,"unity-"+results.Count+".png"));
                    results.Add(new PoseResult{action=view.actions[index].label,maxMotion=motion,maxEdgeStretch=maxEdgeRatio,maxBoundsDiagonal=maxBounds});
                }
                Require(equipment.All(s=>s.obj.parent==s.parent&&Vector3.Distance(s.obj.localPosition,s.position)<.00001f&&Quaternion.Angle(s.obj.localRotation,s.rotation)<.001f),"Equipment attachment transforms changed.");
                File.WriteAllText(Path.Combine(Evidence,"unity-rig-validation.json"),JsonUtility.ToJson(new Result{passed=true,sameLiveSkeleton=true,attachmentTransformsPreserved=true,poses=results.ToArray(),bones=skin.bones.Length,vertices=skin.sharedMesh.vertexCount,triangles=skin.sharedMesh.triangles.Length/3},true));
            }
            finally{view.SelectProfession(originalProfession);view.SetView(45,0);}
        }
        static void Capture(GameActionPreview view,string path)
        {
            var camera=view.previewCamera;var previous=RenderTexture.active;var target=camera.targetTexture;var rect=camera.rect;
            var texture=RenderTexture.GetTemporary(1100,1100,24);var image=new Texture2D(1100,1100,TextureFormat.RGB24,false);
            try{camera.targetTexture=texture;camera.rect=new Rect(0,0,1,1);camera.Render();RenderTexture.active=texture;image.ReadPixels(new Rect(0,0,1100,1100),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
            finally{camera.targetTexture=target;camera.rect=rect;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(texture);UnityEngine.Object.DestroyImmediate(image);}
        }
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        class SocketState{public Transform obj,parent;public Vector3 position;public Quaternion rotation;}
        [Serializable] class PoseResult{public string action;public float maxMotion,maxEdgeStretch,maxBoundsDiagonal;}
        [Serializable] class Result{public bool passed,sameLiveSkeleton,attachmentTransformsPreserved;public int bones,vertices,triangles;public PoseResult[] poses;}
        [Serializable] class ModularManifest{public ModularEntry[] assets;}
        [Serializable] public class ModularEntry{public string kind,name,fbx;public int triangles;public float[] fitted_minimum_blender,fitted_maximum_blender;}
        [Serializable] class ModularPose{public string part,action;public float motion,maxEdgeStretch,edgeStretchP999;}
        [Serializable] class ModularResult{public bool passed,sameLiveSkeleton,attachmentsPreserved;public int bodies,heads,selectionChecks;public ModularPose[] poses;public string[] issues;}
    }
}
