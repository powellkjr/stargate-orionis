using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Orionis.ArtLab;
using Orionis.CharacterArt;
namespace Orionis.Editor
{
    public static class HeadGridBatchChecks
    {
        static readonly string[] Heads={"Generated_Head_10_Variant","Generated_Head_13_Variant","Generated_Head_18_Variant","Generated_Head_25_Variant"};
        static readonly string[] Bodies={"TS_Body_01_infantry","Generated_Body_01_Light_Field_Technician","TS_Body_07_unequipped","Generated_Body_05_Laboratory_Scientist"};
        public static object VerifyAnimation()
        {
            if(!EditorApplication.isPlaying)throw new Exception("Play the Art Lab first.");
            var view=UnityEngine.Object.FindFirstObjectByType<GameActionPreview>();int profession=view.ProfessionIndex;var results=new JArray();
            var actorBones=view.actor.GetComponentsInChildren<Transform>(true);
            try{
                for(int i=0;i<4;i++){
                    view.parts.headAccessories.Clear();view.parts.SelectHead(Array.IndexOf(view.parts.heads,Heads[i]));view.parts.SelectBody(Array.IndexOf(view.parts.bodies,Bodies[i]));
                    var skin=view.sourceRenderers.OfType<SkinnedMeshRenderer>().Single(r=>r.name==Heads[i]);
                    if(skin.bones.Any(b=>!actorBones.Contains(b)))throw new Exception("Independent skeleton found.");
                    int head=Array.FindIndex(skin.bones,b=>b.name=="Bip001 Head");var weights=skin.sharedMesh.boneWeights;var vertices=skin.sharedMesh.vertices;
                    for(int v=0;v<vertices.Length;v++)if(vertices[v].y>2.30f||vertices[v].z>.14f){var w=weights[v];float h=(w.boneIndex0==head?w.weight0:0)+(w.boneIndex1==head?w.weight1:0)+(w.boneIndex2==head?w.weight2:0)+(w.boneIndex3==head?w.weight3:0);if(h<.999f)throw new Exception("Jaw/face follows neck instead of head.");}
                    float motion=0;
                    foreach(string label in new[]{"Walk · unarmed","Rifle ready","Conversation"}){
                        int action=Array.FindIndex(view.actions,a=>a.label==label);if(action<0)throw new Exception("Missing existing animation: "+label);view.SelectAction(action);
                        Vector3[] before=null;
                        foreach(float t in new[]{.15f,.65f}){
                            view.Sample(t);var baked=new Mesh();
                            try{skin.BakeMesh(baked);var points=baked.vertices;if(points.Any(p=>!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(p.z))||baked.bounds.size.magnitude>2)throw new Exception("Invalid head deformation.");if(before!=null)motion=Mathf.Max(motion,points.Zip(before,Vector3.Distance).Max());before=points;}
                            finally{UnityEngine.Object.DestroyImmediate(baked);}
                            if(view.sourceRenderers.Count(r=>r.enabled&&r.gameObject.activeInHierarchy)!=2)throw new Exception("Head/body selection stacked parts.");
                        }
                    }
                    if(motion<.001f)throw new Exception("Head did not follow animation.");results.Add(new JObject{["head"]=Heads[i],["body"]=Bodies[i],["motionMeters"]=motion,["sharedSkeleton"]=true,["rigidFace"]=true});
                }
                var report=new JObject{["passed"]=true,["detailedHeads"]=4,["animationsPerHead"]=3,["posesPerAnimation"]=2,["results"]=results};File.WriteAllText(Path.Combine(HeadGridBatchBuilder.Evidence,"unity-animation-validation.json"),report.ToString());return report;
            }finally{view.SelectProfession(profession);view.SetView(15,0);view.Sample(.35f);}
        }
    }
}
