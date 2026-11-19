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
 // Append-only counterpart of the original batch installer. Never rebuild existing option IDs.
 public static class HeroSaverAppendImport
 {
  public const string Folder="Assets/ImportTests/HeroSaver/Batch20261114";
  static string Slot(string n)
  {
   switch(n){case "feetL":case "feetR":return "Feet";case "glovesL":case "glovesR":return "Gloves";case "eyebrowL":case "eyebrowR":return "Eyebrows";case "shouldersL":case "shouldersR":return "Shoulders";case "sideItemR":case "sideItemBindR":return "Belt right";case "sideItemL":case "sideItemBindL":return "Belt left";case "hairZ":return "Hair";case "helm":return "Helmet";case "mask":return "Mask";case "faceUpper":return "Face upper";case "faceLower":return "Face lower";case "beardUpper":return "Beard upper";case "beardLower":return "Beard lower";case "neck":return "Neck";case "chest":return "Chest";case "chestOuter":return "Outer chest";case "legs":return "Legs";case "legsOuter":return "Outer legs";case "back":return "Back";case "itemR":return "Right hand";case "itemL":return "Left hand";default:return null;}
  }
  static bool Head(string slot)=>new[]{"Hair","Helmet","Mask","Face upper","Face lower","Beard upper","Beard lower","Eyebrows"}.Contains(slot);
  static GameObject ModuleModel(string folder,string name,string file)
  {
   var model=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"/Source/"+file);
   string path=folder+"/Source/neutral-hands.json";if(!File.Exists(path))return model;
   var row=JArray.Parse(File.ReadAllText(path)).FirstOrDefault(p=>(string)p["name"]==name);if(row==null)return model;
   Vector3 V(JToken a)=>new Vector3((float)a[0],(float)a[1],(float)a[2]);
   var baked=row["baked"].Select(V).ToArray();var rest=row["rest"].Select(V).ToArray();var normals=row["normals"].Select(V).ToArray();
   Vector3Int Key(Vector3 p)=>new Vector3Int(Mathf.RoundToInt(p.x*10000),Mathf.RoundToInt(p.y*10000),Mathf.RoundToInt(p.z*10000));
   var lookup=new Dictionary<Vector3Int,List<int>>();for(int i=0;i<baked.Length;i++){var key=Key(baked[i]);if(!lookup.TryGetValue(key,out var list))lookup[key]=list=new List<int>();list.Add(i);}
   var copy=Object.Instantiate(model);
   try
   {
    var skin=copy.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=Object.Instantiate(skin.sharedMesh);var vertices=mesh.vertices;var ns=mesh.normals;
    var m=copy.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;
    for(int i=0;i<vertices.Length;i++)
    {
     var p=m.MultiplyPoint3x4(vertices[i]);var key=Key(p);int match=-1;float distance=1e-6f;
     for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++)for(int z=-1;z<=1;z++)if(lookup.TryGetValue(key+new Vector3Int(x,y,z),out var ids))foreach(int id in ids){float d=(baked[id]-p).sqrMagnitude;if(d<distance){distance=d;match=id;}}
     if(match<0)throw new InvalidOperationException("Neutral hand vertex mismatch: "+file+" vertex "+i+" at "+p);
     vertices[i]=m.inverse.MultiplyPoint3x4(rest[match]);ns[i]=m.transpose.MultiplyVector(normals[match]).normalized;
    }
    mesh.name=name+" neutral hands";mesh.vertices=vertices;mesh.normals=ns;mesh.RecalculateBounds();string asset=folder+"/Prefabs/"+name+"-neutral.asset";
    var existing=AssetDatabase.LoadAssetAtPath<Mesh>(asset);if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,asset);
    skin.sharedMesh=mesh;return PrefabUtility.SaveAsPrefabAsset(copy,folder+"/Prefabs/"+name+"-neutral.prefab");
   }finally{Object.DestroyImmediate(copy);}
  }
  [MenuItem("Orionis/General Art Lab/Maintenance/Characters/Add staged captures to modular library")]
  public static string Install()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var view=Object.FindAnyObjectByType<HeroSaverBaseReview>();if(!view)throw new InvalidOperationException("Open fixed-base review first.");
   var catalog=AssetDatabase.LoadAssetAtPath<HeroSaverModuleCatalog>(Folder+"/ModuleCatalog.asset");if(!catalog)throw new InvalidOperationException("Install the original library first.");
   var manifest=JObject.Parse(File.ReadAllText(Folder+"/manifest.json"));var options=catalog.options.ToList();var outfits=catalog.outfits.ToList();var reports=new JArray();var installed=options.Select(o=>o.capture).ToHashSet();
   foreach(var set in manifest["sets"])
   {
    string id=(string)set["id"],folder=Folder+"/"+id;if(installed.Contains(id))continue;var mats=new Dictionary<string,Material>();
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
      var parts=group.Select(p=>new HeroSaverModulePart{name=(string)p["name"],socket=(string)p["socket"],model=ModuleModel(folder,(string)p["name"],(string)p["file"]),material=mats[(string)p["name"]]}).ToArray();
      if(parts.Any(p=>!p.model||!p.material))throw new InvalidOperationException("Missing module input "+id);
      indexes.Add(options.Count);options.Add(new HeroSaverModuleOption{slot=group.Key,label=string.Join(" / ",group.Select(p=>(string)p["partName"]).Distinct()),capture=id,head=Head(group.Key),parts=parts});
     }
     string label=(string)(set["parts"].FirstOrDefault(p=>(string)p["name"]=="chest")??set["parts"].First())["partName"]+" · "+(id.Length>=19?id.Substring(11,8):id);
     outfits.Add(new HeroSaverModuleOutfit{label=label,options=indexes.ToArray(),assembledReference=prefab});
     reports.Add(new JObject{["capture"]=id,["assembledMeshes"]=renderers.Length,["bones"]=reference.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(s=>s.bones).Distinct().Count(),["outlierJoints"]=set["outlierJoints"].DeepClone(),["genericReference"]=AssetDatabase.GetAssetPath(prefab)});
    }finally{Object.DestroyImmediate(reference);}
   }
   catalog.options=options.ToArray();catalog.outfits=outfits.ToArray();var repairs=JObject.Parse(File.ReadAllText(HeroSaverBaseImport.Folder+"/Repairs/surface-repairs.json"))["bases"];
   catalog.headFits=repairs.Select(b=>{var m=Matrix4x4.identity;for(int r=0;r<3;r++){for(int c=0;c<3;c++)m[r,c]=(float)b["headRigidMatrix"][r][c];m[r,3]=(float)b["headRigidTranslation"][r];}return m;}).ToArray();EditorUtility.SetDirty(catalog);
   view.moduleCatalog=catalog;EditorSceneManager.MarkSceneDirty(view.gameObject.scene);EditorSceneManager.SaveScene(view.gameObject.scene);AssetDatabase.SaveAssets();File.WriteAllText(Folder+"/downloads-import-validation.json",reports.ToString());
   return $"Library now has {outfits.Count} captures, {options.Count} grouped module choices; existing IDs preserved.";
  }
 }
}
