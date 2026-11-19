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
 public static class HeroSaverExportImport
 {
  public const string Folder="Assets/ImportTests/HeroSaver/Exports";
  [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Install HeroSaver export sets")]
  static void InstallMenu(){int count=((JArray)JObject.Parse(File.ReadAllText(Folder+"/manifest.json"))["sets"]).Count;for(int i=0;i<count;i++)Install(i);}
  [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Calibrate HeroSaver export grips (Play mode)")]
  static void CalibrateMenu()=>Calibrate();
  [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Save HeroSaver export library (Edit mode)")]
  static void SaveMenu()=>Save();
  public static string Install(int index)
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var view=Object.FindAnyObjectByType<HeroSaverDiagnostic>();
   var set=JObject.Parse(File.ReadAllText(Folder+"/manifest.json"))["sets"][index];
   string name=(string)set["name"], folder=Folder+"/"+name;
   if(view.partRigs.Any(r=>r.exportSets!=null && r.exportSets.Contains(name)))return name+" already installed.";
   foreach(var entry in set["parts"])
   {
    HeroSaverMotionImport.PrepareMaterial(entry,folder+"/Materials");
    var importer=(ModelImporter)AssetImporter.GetAtPath(folder+"/Source/"+(string)entry["file"]);
    importer.animationType=ModelImporterAnimationType.Generic;importer.importAnimation=false;
    importer.isReadable=true;importer.optimizeGameObjects=false;importer.SaveAndReimport();
    var model=AssetDatabase.LoadAssetAtPath<GameObject>(importer.assetPath);
    var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Materials/"+(string)entry["name"]+".mat");
    foreach(var mat in model.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct())
     importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material),mat.name),material);
    importer.SaveAndReimport();
   }
   float maxError=0;
   foreach(var rig in view.partRigs)
   {
    var variants=new System.Collections.Generic.Dictionary<string,GameObject>();
    foreach(var entry in set["parts"])
    {
     string kind=(string)entry["name"];
     var temporary=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(folder+"/Source/"+(string)entry["file"]));
     temporary.transform.SetParent(rig.transform,false);
     var renderer=temporary.GetComponentsInChildren<Renderer>(true).Single();
     renderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Materials/"+kind+".mat");
     var transforms=rig.GetComponentsInChildren<Transform>(true).Where(t=>!t.IsChildOf(temporary.transform)).ToArray();
     var part=renderer.gameObject;
     if(renderer is SkinnedMeshRenderer skin)
     {
      var sample=new Mesh();skin.BakeMesh(sample,true);
      var rest=sample.vertices.Select(p=>skin.transform.TransformPoint(p)).ToArray();
      var targets=skin.bones.Select(b=>transforms.Single(t=>t.name==b.name)).ToArray();
      var mesh=Object.Instantiate(skin.sharedMesh);var binds=mesh.bindposes;
      for(int i=0;i<binds.Length;i++)binds[i]=targets[i].worldToLocalMatrix*skin.bones[i].localToWorldMatrix*binds[i];
      mesh.bindposes=binds;
      string rigName=rig.GetComponent<Animator>().avatar.isHuman?"Humanoid":"Generic";
      AssetDatabase.CreateAsset(mesh,folder+"/Meshes/"+rigName+"-"+kind+".mesh");
      var root=transforms.Single(t=>t.name==skin.rootBone.name);
      part.transform.SetParent(rig.transform,true);skin.sharedMesh=mesh;skin.bones=targets;skin.rootBone=root;
      skin.quality=SkinQuality.Bone4;skin.updateWhenOffscreen=true;skin.forceMatrixRecalculationPerRender=true;
      skin.BakeMesh(sample,true);float error=sample.vertices.Select((p,i)=>Vector3.Distance(skin.transform.TransformPoint(p),rest[i])).Max();
      maxError=Mathf.Max(maxError,error);Object.DestroyImmediate(sample);
      if(error>.001f)throw new InvalidOperationException(name+" "+kind+" rest mismatch "+error);
     }
     else
     {
      int hand=kind=="itemR"?0:1;
      var old=rig.GetGrip(hand,0).pivot;
      var pivot=new GameObject("Export grip "+name+" "+kind).transform;
      pivot.SetParent(old.parent,false);pivot.localPosition=old.localPosition;
      part.transform.SetParent(pivot,true);
      int variant=rig.slots[hand+4].variants.Length;
      rig.grips=rig.grips.Concat(new[]{new HeroSaverGrip{hand=hand,variant=variant,pivot=pivot}}).ToArray();
     }
     part.name="Export "+name+" "+kind;variants[kind]=part;
     if(part!=temporary)Object.DestroyImmediate(temporary);
    }
    void Add(int slot,string label,params GameObject[] objects)=>rig.slots[slot].variants=rig.slots[slot].variants.Concat(new[]{new HeroSaverVariant{label=label,objects=objects}}).ToArray();
    Add(0,name+" · partial body",variants["bodyUpper"],variants["bodyLower"]);
    Add(1,name+" · chest",variants["chest"]);
    Add(4,name+" · right item",variants["itemR"]);Add(5,name+" · left item",variants["itemL"]);
    rig.exportSets=(rig.exportSets??Array.Empty<string>()).Concat(new[]{name}).ToArray();rig.Apply();
   }
   HeroSaverDeformationImport.Upgrade();
   File.WriteAllText(folder+"/unity-import-validation.json",new JObject{["set"]=name,["partsPerRig"]=5,["maxRestRemapError"]=maxError}.ToString());
   return name+": five parts installed on both rigs; max rest error "+maxError;
  }
  public static string Calibrate()
  {
   if(!EditorApplication.isPlaying)throw new InvalidOperationException("Play preview first.");
   var view=Object.FindAnyObjectByType<HeroSaverDiagnostic>();view.SelectMotion(2);view.Sample(0);
   var offsets=new JArray();
   for(int i=0;i<view.partRigs[0].exportSets.Length;i++){
    foreach(var rig in view.partRigs)rig.SelectExport(i);
    for(int hand=0;hand<2;hand++){view.AlignGrip(hand);var r=view.partRigs[1].GetGrip(hand,i+3).rotation;offsets.Add(new JObject{["set"]=i,["hand"]=hand,["rotation"]=new JArray(r.x,r.y,r.z)});}
    foreach(var rig in view.partRigs)rig.Apply();
    HeroSaverImport.Capture(view.previewCamera,view.ActiveActor.GetComponentsInChildren<SkinnedMeshRenderer>(),Folder+"/"+view.partRigs[0].exportSets[i]+"/crouch-review.png");
   }
   File.WriteAllText(Folder+"/grip-defaults.json",offsets.ToString());
   return "Calibrated and captured "+view.partRigs[0].exportSets.Length+" export sets in crouch.";
  }
  public static string Save()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var view=Object.FindAnyObjectByType<HeroSaverDiagnostic>();
   foreach(var entry in JArray.Parse(File.ReadAllText(Folder+"/grip-defaults.json")))
    foreach(var rig in view.partRigs){var r=entry["rotation"];rig.GetGrip((int)entry["hand"],(int)entry["set"]+3).rotation=new Vector3((float)r[0],(float)r[1],(float)r[2]);}
   foreach(var rig in view.partRigs){rig.SelectExport(Math.Min(1,rig.exportSets.Length-1));rig.Apply();
    var copy=Object.Instantiate(rig.gameObject);copy.transform.SetParent(null,false);copy.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);copy.transform.localScale=Vector3.one;copy.SetActive(true);
    string kind=rig.GetComponent<Animator>().avatar.isHuman?"Humanoid":"Generic";
    PrefabUtility.SaveAsPrefabAsset(copy,Folder+"/HeroSaverExports-"+kind+".prefab");Object.DestroyImmediate(copy);
    if(kind=="Generic")for(int i=0;i<rig.exportSets.Length;i++)for(int hand=0;hand<2;hand++)PrefabUtility.SaveAsPrefabAsset(rig.GetGrip(hand,i+3).pivot.gameObject,Folder+"/"+rig.exportSets[i]+"/Prefabs/"+(hand==0?"Right":"Left")+"Hand.prefab");
   }
   view.selectedMotion=2;EditorSceneManager.MarkSceneDirty(view.gameObject.scene);EditorSceneManager.SaveScene(view.gameObject.scene);AssetDatabase.SaveAssets();return "Saved export library prefabs, attachments and diagnostic defaults.";
  }
 }
}
