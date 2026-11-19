using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;
namespace Orionis.ImportTests.Editor
{
 public static class HeroSaverBaseImport
 {
  public const string Folder="Assets/ImportTests/HeroSaver/BaseReview";
  public const string Scene=Folder+"/HeroSaverBaseReview.unity";
  [MenuItem("Orionis/General Art Lab/Maintenance/Characters/Rebuild Modular Builder scene")]
  static void BuildMenu()=>Build();
  [MenuItem("Orionis/General Art Lab/Characters/Open Modular Builder")]
  public static void Open(){if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene(Scene);}
  public static string Build()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var manifest=JObject.Parse(File.ReadAllText(Folder+"/manifest.json"));
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   var view=new GameObject("Fixed base comparison",typeof(HeroSaverBaseReview)).GetComponent<HeroSaverBaseReview>();
   view.rest=new GameObject[2];view.source=new Animator[2];view.corrected=new Animator[2];view.pivots=new Transform[2];
   view.clips=new[]{"Idle","Walk","Crouch"}.Select(n=>AssetDatabase.LoadAssetAtPath<AnimationClip>((n=="Crouch"?HeroSaverMotionImport.Folder:"Assets/Orionis/Resources/OffworldCharacters")+"/"+n+".anim")).ToArray();
   if(view.clips.Any(c=>!c))throw new InvalidOperationException("Missing existing motion clip.");
   var report=new JObject{["bases"]=new JArray(),["correctionAssumption"]="Candidate places knee halfway hip-to-ankle and reassigns thigh/shin influence near knee; source preserved."};
   float maxHeight=0;Vector3 forward=Vector3.forward;
   for(int sex=0;sex<2;sex++)
   {
    var entry=manifest["bases"][sex];string label=(string)entry["label"],folder=Folder+"/"+label;
    foreach(var part in entry["parts"])
    {
     HeroSaverMotionImport.PrepareMaterial(part,folder+"/Materials");
     var mat=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Materials/"+(string)part["name"]+".mat");
     string n=(string)part["name"];
     if(n.StartsWith("eye")||n.Contains("unnamed")){mat.SetFloat("_AlphaClip",1);mat.EnableKeyword("_ALPHATEST_ON");mat.SetFloat("_Cutoff",.5f);mat.renderQueue=2450;EditorUtility.SetDirty(mat);}
    }
    string fbx=folder+"/Source/Character.fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(fbx);
    importer.animationType=ModelImporterAnimationType.Generic;importer.importAnimation=false;importer.isReadable=true;importer.optimizeGameObjects=false;importer.skinWeights=ModelImporterSkinWeights.Custom;importer.maxBonesPerVertex=4;importer.SaveAndReimport();
    var root=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(fbx));root.name=label+" captured rest";
    foreach(var animator in root.GetComponentsInChildren<Animator>(true))Object.DestroyImmediate(animator);
    root.AddComponent<Animator>().cullingMode=AnimatorCullingMode.AlwaysAnimate;
    var skins=root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    foreach(var skin in skins){skin.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Materials/"+skin.name.Split('.')[0]+".mat");if(!skin.sharedMaterial)throw new InvalidOperationException("Missing material "+skin.name);skin.quality=SkinQuality.Bone4;skin.updateWhenOffscreen=true;skin.forceMatrixRecalculationPerRender=true;}
    if(skins.Length!=10)throw new InvalidOperationException("Expected ten delivered base parts.");
    var bounds=Bounds(skins);maxHeight=Mathf.Max(maxHeight,bounds.size.y);
    var head=skins[0].bones.Single(b=>b.name=="head");var face=skins.Single(s=>s.name.Split('.')[0]=="face");
    var faceBounds=Bounds(new[]{face});var facing=faceBounds.center-head.position;facing.y=0;forward=facing.normalized;
    PrefabUtility.SaveAsPrefabAsset(root,folder+"/CapturedBase.prefab");
    var source=Object.Instantiate(root);source.name=label+" source motion";source.GetComponent<Animator>().avatar=Avatar(source,folder+"/SourceAvatar.asset");
    var corrected=Object.Instantiate(root);corrected.name=label+" knee-aligned motion";float restError=Correct(corrected,folder);corrected.GetComponent<Animator>().avatar=Avatar(corrected,folder+"/KneeAlignedAvatar.asset");
    PrefabUtility.SaveAsPrefabAsset(source,folder+"/SourceMotion.prefab");PrefabUtility.SaveAsPrefabAsset(corrected,folder+"/KneeAlignedMotion.prefab");
    var pivot=new GameObject(label+" view pivot").transform;
    foreach(var obj in new[]{root,source,corrected}){obj.transform.SetParent(pivot,false);obj.SetActive(false);}
    view.rest[sex]=root;view.source[sex]=source.GetComponent<Animator>();view.corrected[sex]=corrected.GetComponent<Animator>();view.pivots[sex]=pivot;
    ((JArray)report["bases"]).Add(new JObject{["label"]=label,["parts"]=skins.Length,["rawHeight"]=bounds.size.y,["maxCorrectionRestError"]=restError,["sourceAvatarValid"]=view.source[sex].avatar.isValid,["correctedAvatarValid"]=view.corrected[sex].avatar.isValid});
   }
   view.AuthoredPreviewHeight=Orionis.Scale.GameScale.ReferenceHeight;
   float scale=view.AuthoredPreviewHeight/maxHeight;
   for(int i=0;i<2;i++){
    foreach(var obj in new[]{view.rest[i],view.source[i].gameObject,view.corrected[i].gameObject})obj.transform.localScale=Vector3.one*scale;
    view.rest[i].transform.localRotation=Quaternion.Inverse(Quaternion.LookRotation(forward));
    // Humanoid retargeting already produces Unity-forward poses.
    view.source[i].transform.localRotation=Quaternion.identity;view.corrected[i].transform.localRotation=Quaternion.identity;
    view.pivots[i].position=new Vector3(i==0?-.65f:.65f,0,0);view.rest[i].SetActive(true);
   }
   RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.212f,.227f,.259f);
   var light=new GameObject("Game light",typeof(Light)).GetComponent<Light>();light.type=LightType.Directional;light.intensity=1.15f;light.transform.rotation=Quaternion.Euler(55,-35,0);
   var camera=new GameObject("Base review camera",typeof(Camera)).GetComponent<Camera>();camera.tag="MainCamera";camera.orthographic=true;camera.orthographicSize=1.3f;camera.nearClipPlane=.01f;camera.farClipPlane=100;camera.backgroundColor=new Color(.035f,.055f,.07f);camera.clearFlags=CameraClearFlags.SolidColor;camera.allowHDR=false;camera.GetUniversalAdditionalCameraData().SetRenderer(-1);camera.transform.position=new Vector3(0,.95f,6);camera.transform.LookAt(new Vector3(0,.95f,0));view.reviewCamera=camera;
   var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Floor reference";floor.transform.position=new Vector3(0,-.09f,0);floor.transform.localScale=new Vector3(5,.1f,4);floor.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/ImportTests/HeroSaver/Materials/ReviewFloor.mat");
   report["sharedPreviewScale"]=scale;File.WriteAllText(Folder+"/import-validation.json",report.ToString());EditorSceneManager.SaveScene(scene,Scene);AssetDatabase.SaveAssets();return report.ToString();
  }
  static UnityEngine.Bounds Bounds(SkinnedMeshRenderer[] skins)
  {
   var result=new UnityEngine.Bounds();bool first=true;var mesh=new Mesh();foreach(var skin in skins){skin.BakeMesh(mesh,true);foreach(var point in mesh.vertices){var p=skin.transform.TransformPoint(point);if(first){result=new UnityEngine.Bounds(p,Vector3.zero);first=false;}else result.Encapsulate(p);}}Object.DestroyImmediate(mesh);return result;
  }
  static Avatar Avatar(GameObject root,string path)
  {
   var reference=Object.Instantiate(root);reference.name=root.name;
   try{
    var description=((ModelImporter)AssetImporter.GetAtPath(HeroSaverMotionImport.Model)).humanDescription;
    var transforms=reference.GetComponentsInChildren<Transform>(true);var tool=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.AvatarSetupTool");var wrapper=tool.GetNestedType("BoneWrapper",BindingFlags.Public|BindingFlags.NonPublic);var bones=Array.CreateInstance(wrapper,(int)HumanBodyBones.LastBone);
    for(int i=0;i<bones.Length;i++){var map=description.human.FirstOrDefault(m=>m.humanName==((HumanBodyBones)i).ToString());bones.SetValue(Activator.CreateInstance(wrapper,HumanTrait.BoneName[i],string.IsNullOrEmpty(map.boneName)?null:transforms.Single(t=>t.name==map.boneName)),i);}
    tool.GetMethod("MakePoseValid",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{bones});
    description.skeleton=transforms.Select(t=>new SkeletonBone{name=t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray();
    var avatar=AvatarBuilder.BuildHumanAvatar(reference,description);avatar.name=Path.GetFileNameWithoutExtension(path);if(!avatar.isValid||!avatar.isHuman)throw new InvalidOperationException("Invalid base avatar.");
    var existing=AssetDatabase.LoadAssetAtPath<Avatar>(path);if(existing){EditorUtility.CopySerialized(avatar,existing);Object.DestroyImmediate(avatar);return existing;}AssetDatabase.CreateAsset(avatar,path);return avatar;
   }finally{Object.DestroyImmediate(reference);}
  }
  static float Correct(GameObject root,string folder)
  {
   var skins=root.GetComponentsInChildren<SkinnedMeshRenderer>(true);var bones=root.GetComponentsInChildren<Transform>(true);var worlds=skins.SelectMany(s=>s.bones).Distinct().ToDictionary(b=>b.name,b=>b.localToWorldMatrix);var rest=new System.Collections.Generic.Dictionary<string,Vector3[]>();var sample=new Mesh();
   foreach(var skin in skins){skin.BakeMesh(sample,true);rest[skin.name]=sample.vertices.Select(p=>skin.transform.TransformPoint(p)).ToArray();}
   foreach(string side in new[]{"L","R"}){var thigh=bones.Single(b=>b.name=="thigh."+side);var knee=bones.Single(b=>b.name=="shin."+side);var foot=bones.Single(b=>b.name=="foot."+side);var p=foot.position;var q=foot.rotation;knee.position=Vector3.Lerp(thigh.position,p,.5f);foot.SetPositionAndRotation(p,q);}
   float error=0;
   foreach(var skin in skins)
   {
    var mesh=Object.Instantiate(skin.sharedMesh);var bind=mesh.bindposes;for(int i=0;i<bind.Length;i++)bind[i]=skin.bones[i].worldToLocalMatrix*worlds[skin.bones[i].name]*bind[i];mesh.bindposes=bind;
    var weights=mesh.boneWeights;var points=mesh.vertices;
    for(int i=0;i<weights.Length;i++){
     var w=weights[i];var channels=new float[skin.bones.Length];channels[w.boneIndex0]+=w.weight0;channels[w.boneIndex1]+=w.weight1;channels[w.boneIndex2]+=w.weight2;channels[w.boneIndex3]+=w.weight3;
     foreach(string side in new[]{"L","R"}){int t=Array.FindIndex(skin.bones,b=>b.name=="thigh."+side),s=Array.FindIndex(skin.bones,b=>b.name=="shin."+side);if(t<0||s<0)continue;float total=channels[t]+channels[s];if(total==0)continue;var knee=bind[s].inverse.MultiplyPoint3x4(Vector3.zero);var axis=bind[t].inverse.MultiplyPoint3x4(Vector3.zero)-knee;float station=Vector3.Dot(points[i]-knee,axis)/axis.sqrMagnitude;float lower=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.12f,.12f,station));channels[t]=total*(1-lower);channels[s]=total*lower;}
     var order=Enumerable.Range(0,channels.Length).OrderByDescending(j=>channels[j]).Take(4).ToArray();float sum=order.Sum(j=>channels[j]);weights[i]=new BoneWeight{boneIndex0=order[0],weight0=channels[order[0]]/sum,boneIndex1=order[1],weight1=channels[order[1]]/sum,boneIndex2=order[2],weight2=channels[order[2]]/sum,boneIndex3=order[3],weight3=channels[order[3]]/sum};
    }
    mesh.boneWeights=weights;string path=folder+"/Meshes/Knee-"+skin.name+".mesh";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,path);skin.sharedMesh=mesh;skin.BakeMesh(sample,true);error=Mathf.Max(error,sample.vertices.Select((p,i)=>Vector3.Distance(skin.transform.TransformPoint(p),rest[skin.name][i])).Max());
   }
   Object.DestroyImmediate(sample);if(error>.001f)throw new InvalidOperationException("Correction changed rest geometry "+error);return error;
  }
  public static string Review()
  {
   if(!EditorApplication.isPlaying)throw new InvalidOperationException("Play base review first.");
   var view=Object.FindAnyObjectByType<HeroSaverBaseReview>();var rows=new JArray();
   view.Select(-1);foreach(float angle in new[]{0f,90f,180f}){view.yaw=angle;foreach(var p in view.pivots)p.localRotation=Quaternion.Euler(0,angle,0);Capture(view,"rest-"+angle);}
   foreach(bool correction in new[]{false,true}){view.useCorrection=correction;for(int clip=0;clip<3;clip++){view.Select(clip);foreach(float phase in new[]{0f,.5f}){view.Sample(phase);int invalid=0,missing=0;var mesh=new Mesh();foreach(var actor in view.Actors)foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>()){skin.BakeMesh(mesh,true);invalid+=mesh.vertices.Count(p=>!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(p.z));missing+=skin.sharedMaterials.Count(m=>!m||m.shader.name!="Universal Render Pipeline/Lit");}Object.DestroyImmediate(mesh);rows.Add(new JObject{["corrected"]=correction,["motion"]=view.clips[clip].name,["phase"]=phase,["invalidVertices"]=invalid,["badMaterials"]=missing});if(phase==0){view.yaw=0;foreach(var p in view.pivots)p.localRotation=Quaternion.identity;Capture(view,(correction?"candidate-":"source-")+view.clips[clip].name);}}}}
   File.WriteAllText(Folder+"/motion-validation.json",rows.ToString());view.useCorrection=true;view.Select(2);view.Sample(0);view.yaw=0;return rows.ToString();
  }
  static void Capture(HeroSaverBaseReview view,string name)=>HeroSaverImport.Capture(view.reviewCamera,Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Where(s=>s.gameObject.activeInHierarchy).ToArray(),Folder+"/"+name+".png");
 }
}
