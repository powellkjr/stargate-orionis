using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace Orionis.ImportTests
{
 public sealed partial class HeroSaverBaseReview
 {
  public float gloss=.22f;
  Rect modulesPanel;
  bool moduleReportDirty=true;
  float nextModuleReport;
  int reportSex,preset;
  Vector2[] moduleScrolls={Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero};
  static readonly string[][] groups={new[]{"Hair","Eyebrows","Beard upper","Beard lower","Helmet","Mask","Face upper","Face lower"},new[]{"Chest","Outer chest","Neck","Shoulders","Gloves","Legs","Outer legs","Feet"},new[]{"Back","Belt right","Belt left","Right hand","Left hand"}};
  [Serializable] public sealed class EquippedReport {public string animation;public float phase,yaw,pitch,gloss,zoom;public int display;public bool kneeCorrection,surfaceRepair;public EquippedActor[] actors;}
  [Serializable] public sealed class EquippedActor {public string name;public EquippedSlot[] slots;public string[] bodyVisibility;}
  [Serializable] public sealed class EquippedSlot {public string slot,label,capture;public int option;public bool reflected;public EquippedPart[] parts;}
  [Serializable] public sealed class EquippedPart {public string name,sourceModel,attachment,grip;public bool skinned;public int vertices;public Vector3 worldCenter;}
  public string EquippedJson()
  {
   var actors=new List<EquippedActor>();
   for(int sex=0;sex<2;sex++)
   {
    var root=moduleRoots.FirstOrDefault(s=>s.sex==sex&&s.root.activeInHierarchy);var slots=new List<EquippedSlot>();
    foreach(var row in moduleSelections[sex].OrderBy(p=>p.Key))
    {
     if(row.Value<0)continue;var option=moduleCatalog.options[row.Value];var parts=new List<EquippedPart>();
     if(root!=null&&root.slots.TryGetValue(row.Key,out var instances))foreach(var part in instances){var r=part.renderer;var mesh=r is SkinnedMeshRenderer sk?sk.sharedMesh:r.GetComponent<MeshFilter>().sharedMesh;var source=option.parts.FirstOrDefault(p=>r.name.EndsWith("· "+p.name));parts.Add(new EquippedPart{name=source?.name??r.name,sourceModel=source?.sourceModel,attachment=r.transform.parent.name,grip=source?.grip?source.grip.capture+" "+source.grip.socket:"none",skinned=r is SkinnedMeshRenderer,vertices=mesh.vertexCount,worldCenter=r.bounds.center});}
     slots.Add(new EquippedSlot{slot=row.Key,option=row.Value,label=option.label,capture=option.capture,reflected=row.Key!=option.slot,parts=parts.ToArray()});
    }
    actors.Add(new EquippedActor{name=sex==0?"Male":"Female",slots=slots.ToArray(),bodyVisibility=root==null?Array.Empty<string>():root.bodyOriginals.Select(p=>p.Key.name+": "+(p.Value.triangles.Length-p.Key.sharedMesh.triangles.Length)/3+" skin triangles replaced").ToArray()});
   }
   return JsonUtility.ToJson(new EquippedReport{animation=motion<0?"Rest":clips[motion].name,phase=phase,yaw=yaw,pitch=pitch,gloss=gloss,zoom=reviewCamera.orthographicSize,display=displayMode,kneeCorrection=useCorrection,surfaceRepair=useSurfaceRepair,actors=actors.ToArray()},true);
  }
  public void RestoreEquipped(string json)
  {
   var report=JsonUtility.FromJson<EquippedReport>(json);foreach(var state in moduleRoots)BeginDerived(state);moduleBatching=true;
   try{for(int sex=0;sex<2;sex++)foreach(string slot in moduleCatalog.options.Select(o=>o.slot).Distinct()){var saved=report.actors[sex].slots.FirstOrDefault(s=>s.slot==slot);SelectModule(slot,saved==null?-1:saved.option,sex);}}
   finally{moduleBatching=false;foreach(var state in moduleRoots)EndDerived(state);}
   useCorrection=report.kneeCorrection;useSurfaceRepair=report.surfaceRepair;gloss=report.gloss;Select(Array.FindIndex(clips,c=>c.name==report.animation));if(motion>=0)Sample(report.phase);yaw=report.yaw;pitch=report.pitch;if(report.zoom>0)reviewCamera.orthographicSize=report.zoom;ApplyOrbit();SetDisplay(report.display);
  }
  public string WriteEquippedReport()
  {
   string folder=Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,"../Library/HeroSaverReview"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"current-equipment.json");File.WriteAllText(path,EquippedJson());moduleReportDirty=false;nextModuleReport=Time.unscaledTime+2;return path;
  }
  void UpdateEquippedReport(){if(moduleCatalog&&(moduleReportDirty||Time.unscaledTime>=nextModuleReport))WriteEquippedReport();}
  void DrawModuleRow(string slot)
  {
   int sex=moduleTarget==1?1:0;int selected=moduleSelections[sex].TryGetValue(slot,out int choice)?choice:-1;var options=AvailableModules(slot);int at=Array.IndexOf(options,selected);if(at<0)at=0;
   GUILayout.BeginHorizontal();GUILayout.Label(slot,GUILayout.Width(78));if(GUILayout.Button("‹",GUILayout.Width(23)))SelectModule(slot,options[(at+options.Length-1)%options.Length],moduleTarget);
   string label=selected<0?"Empty":moduleCatalog.options[selected].label+(moduleCatalog.options[selected].slot!=slot?" ↔":"");GUILayout.Label(new GUIContent(label,selected<0?"":moduleCatalog.options[selected].capture));
   if(selected>=0){var variants=ModuleVariants(slot,selected);if(variants.Length>1){int variant=Array.IndexOf(variants,selected);if(GUILayout.Button(new GUIContent((variant+1)+"/"+variants.Length,"Cycle captured appearance, grip or attachment for this style"),GUILayout.Width(38)))SelectModule(slot,variants[(variant+1)%variants.Length],moduleTarget);}}
   if(GUILayout.Button("›",GUILayout.Width(23)))SelectModule(slot,options[(at+1)%options.Length],moduleTarget);GUILayout.EndHorizontal();
  }
  void DrawModules(Rect panel)
  {
   if(!moduleCatalog)return;
   GUI.Box(panel,GUIContent.none);GUILayout.BeginArea(new Rect(panel.x+5,panel.y+4,panel.width-10,30));
   var presets=moduleCatalog.outfits.Select((o,i)=>new{index=i,key=string.Join(",",o.options.Select(CanonicalOption).OrderBy(x=>x))}).GroupBy(p=>p.key).Select(g=>g.First().index).ToArray();int presetAt=Array.IndexOf(presets,preset);if(presetAt<0){presetAt=0;preset=presets[0];}
   GUILayout.BeginHorizontal();GUILayout.Label("Modular parts",GUILayout.Width(100));moduleTarget=GUILayout.SelectionGrid(moduleTarget,new[]{"Male","Female","Both"},3,GUILayout.Width(240));if(GUILayout.Button("Empty outfit",GUILayout.Width(95)))SelectOutfit(-1,moduleTarget);
   if(GUILayout.Button("‹ outfit",GUILayout.Width(65)))preset=presets[(presetAt+presets.Length-1)%presets.Length];GUILayout.Label(moduleCatalog.outfits[preset].label);if(GUILayout.Button("outfit ›",GUILayout.Width(65)))preset=presets[(presetAt+1)%presets.Length];if(GUILayout.Button("Apply",GUILayout.Width(60)))SelectOutfit(preset,moduleTarget);GUILayout.EndHorizontal();
   GUILayout.EndArea();
   for(int column=0;column<4;column++)
   {
    float width=(panel.width-25)/4;var area=new Rect(panel.x+5+column*(width+5),panel.y+35,width,panel.height-40);GUILayout.BeginArea(area,GUI.skin.box);GUILayout.Label(new[]{"Head","Body & clothing","Gear & reflected props","Currently equipped"}[column]);moduleScrolls[column]=GUILayout.BeginScrollView(moduleScrolls[column],GUILayout.Height(area.height-30));
    if(column<3){foreach(string slot in groups[column])DrawModuleRow(slot);}
    else
    {
     reportSex=GUILayout.SelectionGrid(reportSex,new[]{"Male","Female"},2);foreach(var pair in moduleSelections[reportSex].Where(p=>p.Value>=0).OrderBy(p=>p.Key)){var o=moduleCatalog.options[pair.Value];GUILayout.Label(pair.Key+": "+o.label+(pair.Key!=o.slot?" ↔":""));}
     if(GUILayout.Button("Copy equipped report"))GUIUtility.systemCopyBuffer=EquippedJson();if(GUILayout.Button("Save equipped report"))WriteEquippedReport();GUILayout.Label("Auto report: Library/HeroSaverReview/current-equipment.json");
    }
    GUILayout.EndScrollView();GUILayout.EndArea();
   }
  }
 }
}
