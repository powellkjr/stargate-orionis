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
        public static object ReviewPersonnel()
        {
            var library=CharacterAppearanceLibrary.Load();string original=CharacterAppearanceStore.Read().ToString();var rows=new JArray();
            string temp=Path.Combine(Path.GetTempPath(),"orionis-head-grid-"+Guid.NewGuid().ToString("N")+".json");File.WriteAllText(temp,original);
            string[] hair={"accessory-01-short-crop-hair","accessory-03-bob-hair","accessory-02-swept-hair","accessory-07-ponytail-hair"};
            string[] skin={"#8D5B3C","#DDA87F","#C9976D","#B58E71"};
            try{
                for(int i=0;i<4;i++){
                    var look=new CharacterLook{head=Heads[i],body=Bodies[i],bodyPalette=Bodies[i].StartsWith("TS_")?"blue":"",skinColor=skin[i],bodyTint="#3B4C57",hair=hair[i],hairColor="#64412B",helmetState="off"};
                    if(i==0)look.eyewear="accessory-09-rectangular-glasses";if(i==2)look.facialHair="accessory-15-short-beard";
                    CharacterAppearanceStore.Validate(look,library);
                    string bucket=i%2==0?"units":"npcs";var data=CharacterAppearanceStore.Read(temp);string key=((JObject)data[bucket]).Properties().First().Name;
                    var saved=CharacterAppearanceStore.Save(temp,bucket,key,data[bucket][key],look);var restored=saved[bucket][key].ToObject<CharacterLook>();
                    if(restored.head!=Heads[i]||restored.hair!=hair[i]||restored.skinColor!=skin[i])throw new Exception("Head-grid save/reload lost appearance fields.");
                    string prefix=Path.Combine(HeadGridBatchBuilder.Evidence,"review/personnel-"+(i+1).ToString("00"));
                    PersonnelAppearanceWindow.CaptureSavedAccessory(restored,prefix+".png",true);PersonnelAppearanceWindow.CaptureFitAngles(restored,prefix);
                    rows.Add(new JObject{["head"]=Heads[i],["body"]=Bodies[i],["hair"]=hair[i],["skin"]=skin[i],["bucket"]=bucket,["prefix"]=prefix});
                }
                if(CharacterAppearanceStore.Read().ToString()!=original)throw new Exception("Head-grid review changed canonical appearances.");
                var report=new JObject{["passed"]=true,["detailedHeads"]=4,["allAvailableHeads"]=library.parts.Count(p=>p.kind=="head"),["allAvailableBodies"]=library.parts.Count(p=>p.kind=="body"),["canonicalChoicesUnchanged"]=true,["personnelAndNpcRoundtrip"]=true,["cases"]=rows};
                File.WriteAllText(Path.Combine(HeadGridBatchBuilder.Evidence,"personnel-validation.json"),report.ToString());return report;
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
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
