using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
namespace Orionis.ImportTests.Editor
{
 public static class HeroSaverCapturedGripImport
 {
  [MenuItem("Orionis/General Art Lab/Maintenance/Characters/Refresh captured hand grips")]
  public static string Install()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   const string folder=HeroSaverBatchImport.Folder+"/Grips";
   var catalog=AssetDatabase.LoadAssetAtPath<HeroSaverModuleCatalog>(HeroSaverBatchImport.Folder+"/ModuleCatalog.asset");int count=0;
   Vector3 Vector(JToken p)=>new Vector3((float)p[0],(float)p[1],(float)p[2]);
   Matrix4x4 Matrix(JToken rows){var m=Matrix4x4.identity;for(int r=0;r<rows.Count();r++)for(int c=0;c<rows[r].Count();c++)m[r,c]=(float)rows[r][c];return m;}
   foreach(var pose in JObject.Parse(File.ReadAllText(folder+"/captured-grips.json"))["poses"])
   {
    string capture=(string)pose["capture"],socket=(string)pose["socket"],path=folder+"/"+capture+"-"+socket+".asset";
    var grip=AssetDatabase.LoadAssetAtPath<HeroSaverCapturedGrip>(path);if(!grip){grip=ScriptableObject.CreateInstance<HeroSaverCapturedGrip>();AssetDatabase.CreateAsset(grip,path);}
    grip.capture=capture;grip.socket=socket;grip.points=pose["points"].Select(Vector).ToArray();grip.deltas=pose["deltas"].Select(Vector).ToArray();grip.rotations=pose["rotations"].Select(p=>Matrix(p).rotation).ToArray();grip.propCorrection=Matrix(pose["propCorrection"]);grip.wristDeformation=Matrix(pose["wristDeformation"]);EditorUtility.SetDirty(grip);
    foreach(var option in catalog.options.Where(o=>o.capture==capture))foreach(var part in option.parts.Where(p=>p.socket==socket))part.grip=grip;
    count++;
   }
   EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();return $"Installed {count} original hand poses and wrist-relative prop corrections.";
  }
 }
}
