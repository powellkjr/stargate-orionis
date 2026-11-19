using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
namespace Orionis.ImportTests.Editor
{
 public static class HeroSaverModuleRepairImport
 {
  const string Folder=HeroSaverBatchImport.Folder;
  static string Hash(byte[] data){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data));}
  static string Number(float x)=>Mathf.RoundToInt(x*100000).ToString(CultureInfo.InvariantCulture);
  static string Vec(Vector3 p)=>Number(p.x)+","+Number(p.y)+","+Number(p.z);
  static string HeadAppearance(HeroSaverModuleOption option)
  {
   var text=new StringBuilder(option.label);
   foreach(var part in option.parts.OrderBy(p=>p.name))
   {
    text.Append(part.name);
    foreach(string property in new[]{"_BaseMap","_EmissionMap","_MetallicGlossMap"})
    {
     var source=part.material.GetTexture(property);if(!source)continue;
     var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
     try{ImageConversion.LoadImage(texture,File.ReadAllBytes(AssetDatabase.GetAssetPath(source)));var pixels=texture.GetPixels32();var bytes=new byte[pixels.Length*4];for(int i=0;i<pixels.Length;i++){var p=pixels[i];if(p.a==0&&property=="_BaseMap")continue;bytes[i*4]=p.r;bytes[i*4+1]=p.g;bytes[i*4+2]=p.b;bytes[i*4+3]=p.a;}text.Append(texture.width).Append('x').Append(texture.height).Append(Hash(bytes));}
     finally{UnityEngine.Object.DestroyImmediate(texture);}
    }
   }
   return Hash(Encoding.UTF8.GetBytes(text.ToString()));
  }
  static string PartSignature(HeroSaverModulePart p)
  {
   var renderer=p.model.GetComponentsInChildren<Renderer>(true).Single();var skin=renderer as SkinnedMeshRenderer;var mesh=skin?skin.sharedMesh:renderer.GetComponent<MeshFilter>().sharedMesh;var matrix=p.model.transform.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
   var vertices=mesh.vertices;var normals=mesh.normals;var uv=mesh.uv;var weights=mesh.boneWeights;var keys=new string[vertices.Length];
   for(int i=0;i<keys.Length;i++){string row=Vec(matrix.MultiplyPoint3x4(vertices[i]))+"/"+Vec(matrix.inverse.transpose.MultiplyVector(normals[i]).normalized)+"/"+Number(uv[i].x)+","+Number(uv[i].y);if(skin){var w=weights[i];var channels=new[]{(w.boneIndex0,w.weight0),(w.boneIndex1,w.weight1),(w.boneIndex2,w.weight2),(w.boneIndex3,w.weight3)}.Where(c=>c.Item2>1e-5).Select(c=>skin.bones[c.Item1].name+":"+Number(c.Item2)).OrderBy(s=>s);row+="/"+string.Join(",",channels);}keys[i]=row;}
   var triangles=mesh.triangles;var faces=new string[triangles.Length/3];for(int i=0;i<faces.Length;i++){var t=new[]{keys[triangles[i*3]],keys[triangles[i*3+1]],keys[triangles[i*3+2]]};Array.Sort(t,StringComparer.Ordinal);faces[i]=string.Join("|",t);}Array.Sort(faces,StringComparer.Ordinal);
   var text=new StringBuilder(string.Join("\n",faces));foreach(string property in new[]{"_BaseMap","_EmissionMap","_MetallicGlossMap"}){var texture=p.material.GetTexture(property);if(texture)text.Append(Hash(File.ReadAllBytes(AssetDatabase.GetAssetPath(texture))));}
   text.Append(p.attachmentBone);if(p.grip){foreach(var d in p.grip.deltas)text.Append(Vec(d));for(int i=0;i<16;i++)text.Append(Number(p.grip.wristDeformation[i]));}for(int i=0;i<16;i++)text.Append(Number(p.placement[i]));return Hash(Encoding.UTF8.GetBytes(text.ToString()));
  }
  [MenuItem("Orionis/General Art Lab/Maintenance/Characters/Refresh module bindings and duplicate aliases")]
  public static string Install()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var catalog=AssetDatabase.LoadAssetAtPath<HeroSaverModuleCatalog>(Folder+"/ModuleCatalog.asset");var manifest=JObject.Parse(File.ReadAllText(Folder+"/manifest.json"));string path=Folder+"/hip-placements.json";var placements=File.Exists(path)?JArray.Parse(File.ReadAllText(path)):new JArray();
   foreach(var option in catalog.options)
   {
    var set=manifest["sets"].Single(s=>(string)s["id"]==option.capture);
    foreach(var part in option.parts)
    {
     var source=set["parts"].Single(p=>(string)p["name"]==part.name);part.sourceModel=Folder+"/"+option.capture+"/Source/"+(string)source["file"];part.helper=(string)source["partName"]=="connect";
     part.attachmentBone=option.slot.StartsWith("Belt")?"hips":option.slot=="Back"&&(string)source["weightSource"]=="four-neighbor body weight transfer"?"chest":null;
     part.placement=Matrix4x4.identity;var placement=placements.FirstOrDefault(p=>(string)p["capture"]==option.capture&&(string)p["name"]==part.name);if(placement!=null)for(int r=0;r<4;r++)for(int c=0;c<4;c++)part.placement[r,c]=(float)placement["matrix"][r][c];
    }
    option.label=string.Join(" / ",option.label.Split('/').Select(s=>s.Trim()).Where(s=>s!="connect"));
    string body=option.slot=="Chest"||option.slot=="Gloves"?"bodyUpper":option.slot=="Legs"||option.slot=="Feet"?"bodyLower":null;
    if(body!=null)option.bodyMask=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/"+option.capture+"/Source/"+body+".fbx").GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
   }
   var seen=new Dictionary<string,int>();var duplicates=new JArray();catalog.duplicateOf=new int[catalog.options.Length];int unique=0;
   for(int i=0;i<catalog.options.Length;i++)
   {
    var option=catalog.options[i];string signature=option.slot+":"+(option.head?HeadAppearance(option):string.Join(";",option.parts.Where(p=>!p.helper).Select(PartSignature).OrderBy(s=>s)));
    if(seen.TryGetValue(signature,out int original)){catalog.duplicateOf[i]=original;duplicates.Add(new JObject{["removedChoice"]=i,["keptChoice"]=original,["label"]=option.label,["capture"]=option.capture});}else{seen[signature]=i;catalog.duplicateOf[i]=i;unique++;}
   }
   EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();File.WriteAllText(Folder+"/duplicate-review.json",new JObject{["originalChoices"]=catalog.options.Length,["uniqueChoices"]=unique,["duplicates"]=duplicates,["policy"]="Head: same named style and decoded visible texture data; small capture rig/mesh differences ignored. Other slots: same geometry, UVs, weights, textures and grip. Head styles appear once, with separate captured-look variants. Source files retained and old indices redirected."}.ToString());return $"{unique} unique choices; {duplicates.Count} duplicates hidden. Rigid attachments and source skin references configured.";
  }
 }
}
