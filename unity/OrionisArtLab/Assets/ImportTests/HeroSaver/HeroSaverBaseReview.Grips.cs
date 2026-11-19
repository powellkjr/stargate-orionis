using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace Orionis.ImportTests
{
 public sealed partial class HeroSaverBaseReview
 {
  HeroSaverCapturedGrip SelectedGrip(int sex,string slot)
  {
   if(!moduleSelections[sex].TryGetValue(slot,out int index)||index<0)return null;
   return GripFor(sex,slot,index);
  }
  void RestoreCapturedHands(ModuleRoot state)
  {
   foreach(var pair in state.handOriginals)
   {
    var skin=pair.Key;if(!skin||!materials.ContainsKey(skin))continue;
    if(weightMeshes.TryGetValue(skin,out var weights)){weightMeshes.Remove(skin);Destroy(weights);}
    originalMeshes[skin]=pair.Value;skin.sharedMesh=pair.Value;
   }
   foreach(var mesh in state.handPosed.Values)if(mesh)Destroy(mesh);
   state.handOriginals.Clear();state.handPosed.Clear();
  }
  void RefreshCapturedHands(ModuleRoot state)
  {
   RestoreCapturedHands(state);
   var grips=new[]{SelectedGrip(state.sex,"Right hand"),SelectedGrip(state.sex,"Left hand")};if(grips.All(g=>!g))return;
   foreach(var skin in state.root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
   {
    if(!originalMeshes.TryGetValue(skin,out var original))continue;
    var vertices=original.vertices;var normals=original.normals;var rows=original.boneWeights;bool changed=false;
    var toRoot=state.root.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;
    foreach(var grip in grips)
    {
     if(!grip)continue;int bone=System.Array.FindIndex(skin.bones,b=>b.name==grip.socket);if(bone<0)continue;
     for(int i=0;i<vertices.Length;i++)
     {
      var w=rows[i];float amount=(w.boneIndex0==bone?w.weight0:0)+(w.boneIndex1==bone?w.weight1:0)+(w.boneIndex2==bone?w.weight2:0)+(w.boneIndex3==bone?w.weight3:0);
      if(amount<.02f)continue;var p=toRoot.MultiplyPoint3x4(vertices[i]);if(!grip.Sample(p,out var delta,out var rotation))continue;
      vertices[i]=toRoot.inverse.MultiplyPoint3x4(p+delta*amount);
      var normal=toRoot.inverse.transpose.MultiplyVector(normals[i]);normal=Quaternion.Slerp(Quaternion.identity,rotation,amount)*normal;normals[i]=toRoot.transpose.MultiplyVector(normal).normalized;changed=true;
     }
    }
    if(!changed)continue;
    var posed=Instantiate(original);posed.name="Captured grip · "+original.name;posed.vertices=vertices;posed.normals=normals;posed.RecalculateBounds();state.handOriginals[skin]=original;state.handPosed[skin]=posed;
    if(weightMeshes.TryGetValue(skin,out var previous)){weightMeshes.Remove(skin);Destroy(previous);}
    originalMeshes[skin]=posed;skin.sharedMesh=posed;
   }
  }
  void DisposeCapturedHands(){foreach(var state in moduleRoots)RestoreCapturedHands(state);}
  void ApplyCapturedWrists()
  {
   foreach(var state in moduleRoots.Where(s=>s.root.activeInHierarchy))foreach(string slot in new[]{"Right hand","Left hand"})
   {
    var grip=SelectedGrip(state.sex,slot);string socket=slot=="Right hand"?"hand.R":"hand.L";
    string forearm=socket=="hand.R"?"forearm.R":"forearm.L";
    if(!grip){if(motion<0)state.bones[socket].localRotation=(state.rest[forearm].inverse*state.rest[socket]).rotation;continue;}
    // The pose is relative to its forearm, so locomotion/arm motion remains animated.
    state.bones[grip.socket].localRotation=(state.rest[forearm].inverse*grip.wristDeformation*state.rest[grip.socket]).rotation;
   }
  }
 }
}
