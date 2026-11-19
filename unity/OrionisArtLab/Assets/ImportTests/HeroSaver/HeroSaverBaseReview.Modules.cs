using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace Orionis.ImportTests
{
 public sealed partial class HeroSaverBaseReview
 {
  public HeroSaverModuleCatalog moduleCatalog;
  int moduleTarget=2;
  readonly Dictionary<string,int>[] moduleSelections={new Dictionary<string,int>(),new Dictionary<string,int>()};
  readonly List<ModuleRoot> moduleRoots=new List<ModuleRoot>();
  sealed class ModuleRoot
  {
   public GameObject root;public int sex;public bool repaired,corrected;
   public Dictionary<string,Transform> bones;
   public Dictionary<string,Matrix4x4> rest;
   public readonly Dictionary<string,List<ModuleInstance>> slots=new Dictionary<string,List<ModuleInstance>>();
   public readonly Dictionary<SkinnedMeshRenderer,Mesh> handOriginals=new Dictionary<SkinnedMeshRenderer,Mesh>();
   public readonly Dictionary<SkinnedMeshRenderer,Mesh> handPosed=new Dictionary<SkinnedMeshRenderer,Mesh>();
   public readonly Dictionary<SkinnedMeshRenderer,Mesh> bodyOriginals=new Dictionary<SkinnedMeshRenderer,Mesh>();
   public readonly List<Mesh> bodyMasked=new List<Mesh>();
  }
  sealed class ModuleInstance {public GameObject obj;public Mesh mesh;public Renderer renderer;}
  void InitModules()
  {
   moduleRoots.Clear();foreach(var selected in moduleSelections)selected.Clear();
   if(!moduleCatalog)return;
   for(int sex=0;sex<2;sex++)
   {
    var roots=new List<GameObject>{rest[sex],source[sex].gameObject,corrected[sex].gameObject};
    if(repaired!=null&&repaired.Length>sex&&repaired[sex])roots.Add(repaired[sex].gameObject);
    if(repairedRest!=null&&repairedRest.Length>sex&&repairedRest[sex])roots.Add(repairedRest[sex]);
    foreach(var root in roots)
    {
     var bones=root.GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s=>s.bones).Distinct().ToDictionary(t=>t.name);
     moduleRoots.Add(new ModuleRoot{root=root,sex=sex,repaired=roots.IndexOf(root)>=3,corrected=roots.IndexOf(root)>=2,bones=bones,rest=bones.ToDictionary(p=>p.Key,p=>root.transform.worldToLocalMatrix*p.Value.localToWorldMatrix)});
    }
   }
  }
  void ForgetModule(ModuleInstance instance)
  {
   var r=instance.renderer;materials.Remove(r);
   if(r is SkinnedMeshRenderer skin){originalMeshes.Remove(skin);if(weightMeshes.TryGetValue(skin,out var weights)){weightMeshes.Remove(skin);Destroy(weights);}}
   if(instance.obj){instance.obj.SetActive(false);Destroy(instance.obj);}if(instance.mesh)Destroy(instance.mesh);
  }
  void ClearModuleSlot(ModuleRoot state,string slot)
  {
   if(!state.slots.TryGetValue(slot,out var current))return;
   foreach(var instance in current)ForgetModule(instance);state.slots.Remove(slot);
  }
  void DisposeModules()
  {
   foreach(var state in moduleRoots)foreach(var current in state.slots.Values)foreach(var instance in current)ForgetModule(instance);
   foreach(var grip in reflectedGrips.Values)Destroy(grip);reflectedGrips.Clear();
   moduleRoots.Clear();
  }
  ModuleInstance SpawnModule(ModuleRoot state,HeroSaverModuleOption option,HeroSaverModulePart entry,string targetSlot)
  {
   var temporary=Instantiate(entry.model,state.root.transform,false);temporary.name="Module source "+entry.name;
   Mesh owned=null;GameObject part=null;
   try
   {
    var renderer=temporary.GetComponentsInChildren<Renderer>(true).Single();part=renderer.gameObject;
    var toRoot=state.root.transform.worldToLocalMatrix*part.transform.localToWorldMatrix;
    if(IsBeltSlot(targetSlot)||!string.IsNullOrEmpty(entry.socket)||!string.IsNullOrEmpty(entry.attachmentBone))return SpawnRigid(state,option,entry,targetSlot,temporary,renderer,toRoot);
    if(renderer is SkinnedMeshRenderer skin)
    {
     owned=Instantiate(skin.sharedMesh);owned.name="Runtime module "+option.capture+" "+entry.name;
     var binds=owned.bindposes;
     for(int i=0;i<binds.Length;i++)binds[i]=state.rest[skin.bones[i].name].inverse*(state.root.transform.worldToLocalMatrix*skin.bones[i].localToWorldMatrix)*binds[i];
     owned.bindposes=binds;
     if(option.slot=="Legs"||option.slot=="Feet"||option.slot=="Outer legs")CorrectModuleKnees(state,owned,skin.bones,toRoot);
     if(state.repaired&&option.head)
     {
      var fit=moduleCatalog.headFits[state.sex];var vertices=owned.vertices;var normals=owned.normals;
      for(int i=0;i<vertices.Length;i++)vertices[i]=toRoot.inverse.MultiplyPoint3x4(fit.MultiplyPoint3x4(toRoot.MultiplyPoint3x4(vertices[i])));
      for(int i=0;i<normals.Length;i++)normals[i]=toRoot.transpose.MultiplyVector(fit.MultiplyVector(toRoot.inverse.transpose.MultiplyVector(normals[i]))).normalized;
      owned.vertices=vertices;owned.normals=normals;owned.RecalculateBounds();
     }
     skin.bones=skin.bones.Select(b=>state.bones[b.name]).ToArray();skin.rootBone=state.bones[skin.rootBone.name];
     part.transform.SetParent(state.root.transform,true);skin.sharedMesh=owned;skin.quality=SkinQuality.Bone4;skin.updateWhenOffscreen=true;skin.forceMatrixRecalculationPerRender=true;skin.localBounds=owned.bounds;
    }
    else
    {
     if(string.IsNullOrEmpty(entry.socket))throw new InvalidOperationException("Unspecified rigid socket "+entry.name);
     // Equivalent to parenting with worldPositionStays in bind pose; works while paused mid-animation.
     var local=state.rest[entry.socket].inverse*(entry.grip?entry.grip.propCorrection:Matrix4x4.identity)*toRoot;part.transform.SetParent(state.bones[entry.socket],false);part.transform.localPosition=local.GetColumn(3);part.transform.localRotation=local.rotation;part.transform.localScale=local.lossyScale;
    }
    renderer.sharedMaterial=entry.material;part.name="Module "+targetSlot+" · "+entry.name;
    foreach(var t in part.GetComponentsInChildren<Transform>(true))t.gameObject.layer=state.root.layer;
    materials[renderer]=renderer.sharedMaterials;if(renderer is SkinnedMeshRenderer sk)originalMeshes[sk]=sk.sharedMesh;
    if(part!=temporary)Destroy(temporary);return new ModuleInstance{obj=part,mesh=owned,renderer=renderer};
   }
   catch{if(part&&part!=temporary)Destroy(part);Destroy(temporary);if(owned)Destroy(owned);throw;}
  }
  public void SelectModule(string slot,int option,int target=2)
  {
   if(!moduleCatalog)throw new InvalidOperationException("No module catalog installed.");
   option=CanonicalOption(option);if(option>=0&&(option>=moduleCatalog.options.Length||!CompatibleSlot(slot,moduleCatalog.options[option].slot)))throw new ArgumentException("Wrong module slot.");
   for(int sex=0;sex<2;sex++)if(target==2||target==sex)moduleSelections[sex][slot]=option;
   foreach(var state in moduleRoots.Where(r=>target==2||target==r.sex))
   {
    bool derived=new[]{"Chest","Gloves","Legs","Feet","Right hand","Left hand"}.Contains(slot);if(!moduleBatching&&derived)BeginDerived(state);ClearModuleSlot(state,slot);
    if(option>=0){var choice=moduleCatalog.options[option];var instances=new List<ModuleInstance>();state.slots[slot]=instances;foreach(var part in choice.parts.Where(p=>!p.helper))instances.Add(SpawnModule(state,choice,part,slot));}
    if(!moduleBatching&&derived)EndDerived(state);
   }
   if(!moduleBatching)SetDisplay(displayMode);moduleReportDirty=true;
  }
  public void SelectOutfit(int index,int target=2)
  {
   if(!moduleCatalog)return;
   foreach(var state in moduleRoots.Where(r=>target==2||target==r.sex))BeginDerived(state);moduleBatching=true;
   try{foreach(string slot in moduleCatalog.options.Select(o=>o.slot).Distinct())
   {
    int selected=index<0?-1:moduleCatalog.outfits[index].options.Where(i=>moduleCatalog.options[i].slot==slot).DefaultIfEmpty(-1).First();
    SelectModule(slot,selected,target);
   }}finally{moduleBatching=false;foreach(var state in moduleRoots.Where(r=>target==2||target==r.sex))EndDerived(state);SetDisplay(displayMode);}
  }
 }
}
