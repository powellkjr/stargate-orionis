using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Orionis.ImportTests.Editor
{
 public sealed class HeroSaverBatchPreprocess : AssetPostprocessor
 {
  const string Prefix="Assets/ImportTests/HeroSaver/Batch20261114/";
  void OnPreprocessTexture()
  {
   if(!assetPath.StartsWith(Prefix))return;
   var t=(TextureImporter)assetImporter;t.sRGBTexture=assetPath.EndsWith("-colorAtlasMap.png")||assetPath.EndsWith("-emissiveAtlasMap.png");
   t.textureCompression=TextureImporterCompression.Uncompressed;t.wrapMode=TextureWrapMode.Clamp;
  }
  void OnPreprocessModel()
  {
   if(!assetPath.StartsWith(Prefix))return;
   var m=(ModelImporter)assetImporter;m.animationType=ModelImporterAnimationType.Generic;m.importAnimation=false;m.optimizeGameObjects=false;m.isReadable=true;
   m.skinWeights=ModelImporterSkinWeights.Custom;m.maxBonesPerVertex=4;m.materialImportMode=ModelImporterMaterialImportMode.None;
  }
 }
 public static class HeroSaverBatchImport
 {
  public const string Folder="Assets/ImportTests/HeroSaver/Batch20261114";
  static string Slot(string n)
  {
   switch(n){case "feetL":case "feetR":return "Feet";case "glovesL":case "glovesR":return "Gloves";case "eyebrowL":case "eyebrowR":return "Eyebrows";case "shouldersL":case "shouldersR":return "Shoulders";case "sideItemR":case "sideItemBindR":return "Belt right";case "sideItemL":case "sideItemBindL":return "Belt left";case "hairZ":return "Hair";case "helm":return "Helmet";case "mask":return "Mask";case "faceUpper":return "Face upper";case "faceLower":return "Face lower";case "beardUpper":return "Beard upper";case "beardLower":return "Beard lower";case "chest":return "Chest";case "chestOuter":return "Outer chest";case "legs":return "Legs";case "legsOuter":return "Outer legs";case "back":return "Back";case "itemR":return "Right hand";case "itemL":return "Left hand";default:return null;}
  }
  static bool Head(string slot)=>new[]{"Hair","Helmet","Mask","Face upper","Face lower","Beard upper","Beard lower","Eyebrows"}.Contains(slot);
  [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Install November14 modular batch")]
  public static string Install()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var view=Object.FindAnyObjectByType<HeroSaverBaseReview>();if(!view)throw new InvalidOperationException("Open fixed-base review first.");
   var manifest=JObject.Parse(File.ReadAllText(Folder+"/manifest.json"));var options=new List<HeroSaverModuleOption>();var outfits=new List<HeroSaverModuleOutfit>();var reports=new JArray();
   foreach(var set in manifest["sets"])
   {
    string id=(string)set["id"],folder=Folder+"/"+id;var mats=new Dictionary<string,Material>();
    foreach(var part in set["parts"])
    {
     string modelPath=folder+"/Source/"+(string)part["file"];var importer=(ModelImporter)AssetImporter.GetAtPath(modelPath);
     if(importer.animationType!=ModelImporterAnimationType.Generic||importer.importAnimation||!importer.isReadable){importer.animationType=ModelImporterAnimationType.Generic;importer.importAnimation=false;importer.isReadable=true;importer.optimizeGameObjects=false;importer.SaveAndReimport();}
     var model=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);var moduleRenderers=model.GetComponentsInChildren<Renderer>(true);if(moduleRenderers.Length!=1)throw new InvalidOperationException("Expected one module mesh "+modelPath);
     var known=view.source[0].GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(sk=>sk.bones).Select(b=>b.name).ToHashSet();
     foreach(var sk in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(sk.bones.Any(b=>!b||!known.Contains(b.name)))throw new InvalidOperationException("Unknown module bone "+modelPath);
     HeroSaverMotionImport.PrepareMaterial(part,folder+"/Materials");string n=(string)part["name"];var mat=AssetDatabase.LoadAssetAtPath<Material>(folder+"/Materials/"+n+".mat");
     bool cut=(bool)part["cutout"];mat.SetFloat("_AlphaClip",cut?1:0);mat.SetFloat("_Cutoff",.5f);if(cut){mat.EnableKeyword("_ALPHATEST_ON");mat.SetOverrideTag("RenderType","TransparentCutout");mat.renderQueue=2450;}else{mat.DisableKeyword("_ALPHATEST_ON");mat.SetOverrideTag("RenderType","Opaque");mat.renderQueue=2000;}
     EditorUtility.SetDirty(mat);mats[n]=mat;
    }
    var reference=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(folder+"/Source/Character.fbx"));reference.name=id+" assembled Generic reference";
    try
    {
     var renderers=reference.GetComponentsInChildren<Renderer>();foreach(var r in renderers){string n=r.name.Split('.')[0];if(!mats.TryGetValue(n,out var mat))throw new InvalidOperationException("Unmapped assembled part "+r.name);r.sharedMaterial=mat;if(r is SkinnedMeshRenderer sk){sk.quality=SkinQuality.Bone4;sk.updateWhenOffscreen=true;}}
     if(renderers.Length!=set["parts"].Count())throw new InvalidOperationException("Assembled mesh count mismatch "+id);
     var prefab=PrefabUtility.SaveAsPrefabAsset(reference,folder+"/Prefabs/AssembledGeneric.prefab");var indexes=new List<int>();
     foreach(var group in set["parts"].Where(p=>Slot((string)p["name"])!=null).GroupBy(p=>Slot((string)p["name"])))
     {
      var parts=group.Select(p=>new HeroSaverModulePart{name=(string)p["name"],socket=(string)p["socket"],model=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"/Source/"+(string)p["file"]),material=mats[(string)p["name"]]}).ToArray();
      if(parts.Any(p=>!p.model||!p.material))throw new InvalidOperationException("Missing module input "+id);
      indexes.Add(options.Count);options.Add(new HeroSaverModuleOption{slot=group.Key,label=string.Join(" / ",group.Select(p=>(string)p["partName"]).Distinct()),capture=id,head=Head(group.Key),parts=parts});
     }
     string label=(string)set["parts"].First(p=>(string)p["name"]=="chest")["partName"]+" · "+id.Substring(11,8);
     outfits.Add(new HeroSaverModuleOutfit{label=label,options=indexes.ToArray(),assembledReference=prefab});
     reports.Add(new JObject{["capture"]=id,["assembledMeshes"]=renderers.Length,["bones"]=reference.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(s=>s.bones).Distinct().Count(),["outlierJoints"]=set["outlierJoints"].DeepClone(),["genericReference"]=AssetDatabase.GetAssetPath(prefab)});
    }finally{Object.DestroyImmediate(reference);}
   }
   var catalog=AssetDatabase.LoadAssetAtPath<HeroSaverModuleCatalog>(Folder+"/ModuleCatalog.asset");if(!catalog){catalog=ScriptableObject.CreateInstance<HeroSaverModuleCatalog>();AssetDatabase.CreateAsset(catalog,Folder+"/ModuleCatalog.asset");}
   catalog.options=options.ToArray();catalog.outfits=outfits.ToArray();var repairs=JObject.Parse(File.ReadAllText(HeroSaverBaseImport.Folder+"/Repairs/surface-repairs.json"))["bases"];
   catalog.headFits=repairs.Select(b=>{var m=Matrix4x4.identity;for(int r=0;r<3;r++){for(int c=0;c<3;c++)m[r,c]=(float)b["headRigidMatrix"][r][c];m[r,3]=(float)b["headRigidTranslation"][r];}return m;}).ToArray();EditorUtility.SetDirty(catalog);
   view.moduleCatalog=catalog;EditorSceneManager.MarkSceneDirty(view.gameObject.scene);EditorSceneManager.SaveScene(view.gameObject.scene);AssetDatabase.SaveAssets();File.WriteAllText(Folder+"/unity-import-validation.json",reports.ToString());
   return $"Installed {outfits.Count} captures, {options.Count} grouped module choices; Generic references preserved.";
  }
 }
}
