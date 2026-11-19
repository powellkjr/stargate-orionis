using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Orionis.ImportTests.Editor
{
 public static class HeroSaverSurfaceRepair
 {
  const string Folder=HeroSaverBaseImport.Folder;
  [MenuItem("Orionis/General Art Lab/Maintenance/Characters/Export base geometry for repair")]
  public static void Export()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var bases=new JArray();
   foreach(string sex in new[]{"Male","Female"})
   {
    var root=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+sex+"/KneeAlignedMotion.prefab"));
    try{var parts=new JArray();foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>()){
     var mesh=skin.sharedMesh;var points=mesh.vertices.Select(p=>root.transform.InverseTransformPoint(skin.transform.TransformPoint(p)));var normals=mesh.normals.Select(n=>root.transform.InverseTransformDirection(skin.transform.TransformDirection(n)));
     parts.Add(new JObject{["name"]=skin.name,["vertices"]=new JArray(points.Select(p=>new JArray(p.x,p.y,p.z))),["normals"]=new JArray(normals.Select(p=>new JArray(p.x,p.y,p.z))),["triangles"]=new JArray(mesh.triangles),["bones"]=new JArray(skin.bones.Select(b=>b.name)),["weights"]=JArray.FromObject(mesh.boneWeights),["bonePositions"]=new JArray(skin.bones.Select(b=>{var p=root.transform.InverseTransformPoint(b.position);return new JArray(p.x,p.y,p.z);}))});
    }bases.Add(new JObject{["base"]=sex,["parts"]=parts});}finally{Object.DestroyImmediate(root);}
   }
   File.WriteAllText("Library/base-surface-source.json",bases.ToString(Newtonsoft.Json.Formatting.None));
  }
  [MenuItem("Orionis/General Art Lab/Maintenance/Characters/Apply prepared base surface repairs")]
  public static string Install()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var view=Object.FindAnyObjectByType<HeroSaverBaseReview>();var bases=JObject.Parse(File.ReadAllText(Folder+"/Repairs/surface-repairs.json"))["bases"];
   if(view.repaired!=null)foreach(var actor in view.repaired)if(actor)Object.DestroyImmediate(actor.gameObject);
   if(view.repairedRest!=null)foreach(var actor in view.repairedRest)if(actor)Object.DestroyImmediate(actor);
   view.repaired=new Animator[2];view.repairedRest=new GameObject[2];
   for(int i=0;i<2;i++)
   {
    string sex=(string)bases[i]["base"],folder=Folder+"/"+sex+"/Meshes";
    var root=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+sex+"/KneeAlignedMotion.prefab"));root.name=sex+" surface repaired";
    foreach(var entry in bases[i]["parts"])
    {
     var skin=root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s=>s.name==(string)entry["name"]);var mesh=Object.Instantiate(skin.sharedMesh);var positions=entry["vertices"];var normals=entry["normals"];
     if(mesh.vertexCount!=positions.Count())throw new InvalidOperationException("Repair topology differs.");
     mesh.vertices=positions.Select(p=>skin.transform.InverseTransformPoint(root.transform.TransformPoint(new Vector3((float)p[0],(float)p[1],(float)p[2])))).ToArray();
     mesh.normals=normals.Select(n=>skin.transform.InverseTransformDirection(root.transform.TransformDirection(new Vector3((float)n[0],(float)n[1],(float)n[2]))).normalized).ToArray();
     mesh.boneWeights=entry["weights"].Select(row=>{var w=row.Select(p=>(int)p[0]).ToArray();var v=row.Select(p=>(float)p[1]).ToArray();return new BoneWeight{boneIndex0=w[0],weight0=v[0],boneIndex1=w.Length>1?w[1]:0,weight1=v.Length>1?v[1]:0,boneIndex2=w.Length>2?w[2]:0,weight2=v.Length>2?v[2]:0,boneIndex3=w.Length>3?w[3]:0,weight3=v.Length>3?v[3]:0};}).ToArray();
     mesh.RecalculateBounds();mesh.name="Surface repair "+skin.name;string path=folder+"/Surface-"+skin.name+".mesh";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
     if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,path);skin.sharedMesh=mesh;
    }
    PrefabUtility.SaveAsPrefabAsset(root,Folder+"/"+sex+"/SurfaceRepairedMotion.prefab");
    var rest=Object.Instantiate(root);rest.name=sex+" repaired rest";rest.GetComponent<Animator>().enabled=false;PrefabUtility.SaveAsPrefabAsset(rest,Folder+"/"+sex+"/SurfaceRepairedBase.prefab");
    foreach(var obj in new[]{root,rest}){obj.transform.SetParent(view.pivots[i],false);obj.transform.localPosition=view.corrected[i].transform.localPosition;obj.transform.localRotation=view.corrected[i].transform.localRotation;obj.transform.localScale=view.corrected[i].transform.localScale;obj.SetActive(false);}
    rest.transform.localRotation=view.rest[i].transform.localRotation;
    view.repaired[i]=root.GetComponent<Animator>();view.repairedRest[i]=rest;
   }
   view.useSurfaceRepair=true;view.useCorrection=true;view.displayMode=1;
   EditorSceneManager.MarkSceneDirty(view.gameObject.scene);EditorSceneManager.SaveScene(view.gameObject.scene);AssetDatabase.SaveAssets();
   return "Separate neck and normal-continuity repairs installed for both bases.";
  }
 }
}
