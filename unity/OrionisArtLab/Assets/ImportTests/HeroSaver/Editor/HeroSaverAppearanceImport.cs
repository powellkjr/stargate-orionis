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
 public static class HeroSaverAppearanceImport
 {
  const string Folder=HeroSaverExportImport.Folder;
  [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Install HeroSaver appearance modules")]
  static void InstallMenu(){int count=JObject.Parse(File.ReadAllText(Folder+"/appearance-manifest.json"))["sets"].Count();for(int i=0;i<count;i++)Install(i);}
  public static string SaveReferences()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var view=Object.FindAnyObjectByType<HeroSaverDiagnostic>();var rig=view.partRigs[0];
   var head=rig.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="head");
   for(int i=0;i<rig.exportSets.Length;i++)
   {
    string folder=Folder+"/"+rig.exportSets[i]+"/Appearance/Prefabs";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
    for(int slot=9;slot<12;slot++)
    {
     var group=new GameObject(slot==9?"HeadSkin":slot==10?"Hair":"FaceAccessories");group.transform.SetParent(head,false);
     foreach(var part in rig.slots[slot].variants[i+1].objects){var copy=Object.Instantiate(part,group.transform,false);copy.SetActive(true);}
     PrefabUtility.SaveAsPrefabAsset(group,folder+"/"+group.name+".prefab");Object.DestroyImmediate(group);
    }
   }
   return HeroSaverExportImport.Save();
  }
  static string Group(string name)
  {
   if(name.StartsWith("hair")||name.StartsWith("eyebrow"))return "hair";
   if(name.StartsWith("beard")||name.Contains("faceAccessory"))return "accessories";
   if(name=="face"||name.StartsWith("teeth")||name.StartsWith("humanEar")||name.StartsWith("eye"))return "skin";
   return null;
  }
  public static string Install(int index)
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var view=Object.FindAnyObjectByType<HeroSaverDiagnostic>();
   var sets=JObject.Parse(File.ReadAllText(Folder+"/appearance-manifest.json"))["sets"];
   var entry=sets[index];string name=(string)entry["name"],folder=Folder+"/"+name+"/Appearance";
   bool colored=(bool)entry["colorAvailable"];
   var warnings=sets.Select(s=>(bool)s["colorAvailable"]?"Captured colors available.":"SOURCE COLORS MISSING · neutral preview. New color capture required.").ToArray();
   foreach(var rig in view.partRigs)
   {
    rig.exportWarnings=warnings;
    if(rig.slots.Length<12)
    {
     var originals=new Dictionary<string,List<GameObject>>{{"skin",new List<GameObject>()},{"hair",new List<GameObject>()},{"accessories",new List<GameObject>()}};
     foreach(var r in rig.GetComponentsInChildren<Renderer>(true))
     {
      if(r.name.Length==0||!char.IsDigit(r.name[0]))continue;
      int split=r.name.IndexOf('_');if(split<0)continue;
      string part=r.name.Substring(split+1).Split('.')[0];string group=Group(part);if(group!=null)originals[group].Add(r.gameObject);
     }
     rig.slots=rig.slots.Concat(new[]{"skin","hair","accessories"}.Select(group=>new HeroSaverSlot{label=group=="skin"?"Head / skin appearance":group=="hair"?"Hair / eyebrows":"Face accessories / facial hair",variants=new[]{new HeroSaverVariant{label="Original / none",objects=originals[group].ToArray()}}})).ToArray();
    }
    if(rig.slots[9].variants.Length>index+1)continue;
    if(rig.slots[9].variants.Length!=index+1)throw new InvalidOperationException("Install appearance sets in manifest order.");
    var importer=(ModelImporter)AssetImporter.GetAtPath(folder+"/Source/HeadModules.fbx");
    importer.importAnimation=false;importer.isReadable=true;importer.SaveAndReimport();
    var temporary=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(importer.assetPath));temporary.transform.SetParent(rig.transform,false);
    var objects=new Dictionary<string,List<GameObject>>{{"skin",new List<GameObject>()},{"hair",new List<GameObject>()},{"accessories",new List<GameObject>()}};
    var head=rig.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="head");
    foreach(var part in entry["parts"])
    {
     string label=(string)part["name"];
     var renderer=temporary.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name==label);
     string materialPath=folder+"/Materials/"+label+".mat";
     var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
     if(!material)
     {
      material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name+" "+label};
      material.SetColor("_BaseColor",colored?Color.white:new Color(.55f,.55f,.55f,1));
      foreach(var texture in ((JObject)part["textures"]).Properties())
      {
       var ti=(TextureImporter)AssetImporter.GetAtPath((string)texture.Value);ti.sRGBTexture=texture.Name=="colorAtlasMap"||texture.Name=="emissiveAtlasMap";ti.textureCompression=TextureImporterCompression.Uncompressed;ti.wrapMode=TextureWrapMode.Clamp;ti.SaveAndReimport();
      }
      if(colored)material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>((string)part["textures"]["colorAtlasMap"]));
      material.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>((string)part["textures"]["packed"]));material.EnableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Smoothness",1);
      bool clip=colored && (label.StartsWith("eye")||label.StartsWith("hair")||label.StartsWith("beard"));
      if(clip){material.SetFloat("_AlphaClip",1);material.SetFloat("_Cutoff",.5f);material.EnableKeyword("_ALPHATEST_ON");material.renderQueue=2450;}
      AssetDatabase.CreateAsset(material,materialPath);
     }
     renderer.sharedMaterial=material;renderer.transform.SetParent(head,true);renderer.name="Appearance "+name+" "+label;objects[(string)part["group"]].Add(renderer.gameObject);
    }
    Object.DestroyImmediate(temporary);
    int slot=9;foreach(string group in new[]{"skin","hair","accessories"})
    {
     rig.slots[slot].variants=rig.slots[slot].variants.Concat(new[]{new HeroSaverVariant{label=name+(colored?"":" · colors missing")+(objects[group].Count==0?" · none":""),objects=objects[group].ToArray()}}).ToArray();slot++;
    }
    rig.Apply();
   }
   // Recover maps from a usable capture instead of the earlier empty atlas.
   foreach(string kind in new[]{"bodyUpper","bodyLower","chest","itemR","itemL"})
   {
    var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/"+name+"/Materials/"+kind+".mat");
    if(colored)
    {
     string path=Folder+"/"+name+"/Textures/"+kind+"-recovered-color.png";
     var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.sRGBTexture=true;ti.SaveAndReimport();material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));material.SetColor("_BaseColor",Color.white);
    }
    else
    {
     material.SetTexture("_BaseMap",null);material.SetColor("_BaseColor",new Color(.55f,.55f,.55f,1));material.SetTexture("_MetallicGlossMap",null);material.DisableKeyword("_METALLICSPECGLOSSMAP");material.SetFloat("_Metallic",0);material.SetFloat("_Smoothness",.35f);material.DisableKeyword("_EMISSION");material.SetColor("_EmissionColor",Color.black);
    }
    EditorUtility.SetDirty(material);
   }
   EditorSceneManager.MarkSceneDirty(view.gameObject.scene);EditorSceneManager.SaveScene(view.gameObject.scene);AssetDatabase.SaveAssets();
   return name+": "+entry["parts"].Count()+" head modules; color available="+colored;
  }
 }
}
