using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
namespace Orionis.ImportTests
{
 public sealed partial class HeroSaverBaseReview
 {
  bool moduleBatching;
  readonly Dictionary<string,HeroSaverCapturedGrip> reflectedGrips=new Dictionary<string,HeroSaverCapturedGrip>();
  static string Opposite(string slot)=>slot=="Right hand"?"Left hand":slot=="Left hand"?"Right hand":slot=="Belt right"?"Belt left":slot=="Belt left"?"Belt right":null;
  bool CompatibleSlot(string target,string source)=>target==source||Opposite(target)==source;
  int CanonicalOption(int index)=>index>=0&&moduleCatalog.duplicateOf!=null&&index<moduleCatalog.duplicateOf.Length&&moduleCatalog.duplicateOf[index]>=0?moduleCatalog.duplicateOf[index]:index;
  int[] ModuleVariants(string slot,int selected)=>selected<0?Array.Empty<int>():Enumerable.Range(0,moduleCatalog.options.Length).Where(i=>CanonicalOption(i)==i&&CompatibleSlot(slot,moduleCatalog.options[i].slot)&&moduleCatalog.options[i].label==moduleCatalog.options[selected].label).ToArray();
  int[] AvailableModules(string slot)
  {
   var choices=Enumerable.Range(0,moduleCatalog.options.Length).Where(i=>CanonicalOption(i)==i&&CompatibleSlot(slot,moduleCatalog.options[i].slot));
   {
    int sex=moduleTarget==1?1:0;int current=moduleSelections[sex].TryGetValue(slot,out int value)?CanonicalOption(value):-1;
    // Opposite-side captures belong to the same style; preserve the selected
    // variant, otherwise prefer a native-side capture before reflecting one.
    choices=choices.GroupBy(i=>moduleCatalog.options[i].label,StringComparer.Ordinal).Select(g=>g.Contains(current)?current:g.Where(i=>moduleCatalog.options[i].slot==slot).DefaultIfEmpty(g.First()).First());
   }
   return new[]{-1}.Concat(choices).ToArray();
  }
  Matrix4x4 Reflection(ModuleRoot state)
  {
   Vector3 l=state.rest["shoulder.L"].GetColumn(3),r=state.rest["shoulder.R"].GetColumn(3);var n=r-l;n.y=0;n.Normalize();var center=(l+r)*.5f;
   var m=Matrix4x4.identity;for(int a=0;a<3;a++)for(int b=0;b<3;b++)m[a,b]-=2*n[a]*n[b];var t=n*(2*Vector3.Dot(n,center));m.SetColumn(3,new Vector4(t.x,t.y,t.z,1));return m;
  }
  HeroSaverCapturedGrip GripFor(int sex,string slot,int index)
  {
   if(index<0)return null;var o=moduleCatalog.options[index];var grip=o.parts.Select(p=>p.grip).FirstOrDefault(g=>g);if(!grip||o.slot==slot)return grip;
   string key=sex+":"+slot+":"+index;if(reflectedGrips.TryGetValue(key,out var cached))return cached;
   var state=moduleRoots.First(s=>s.sex==sex);var m=Reflection(state);var reflected=ScriptableObject.CreateInstance<HeroSaverCapturedGrip>();reflected.name="Reflected "+grip.name;reflected.capture=grip.capture;reflected.socket=slot=="Right hand"?"hand.R":"hand.L";
   reflected.points=grip.points.Select(p=>m.MultiplyPoint3x4(p)).ToArray();reflected.deltas=grip.deltas.Select(m.MultiplyVector).ToArray();reflected.rotations=grip.rotations.Select(q=>(m*Matrix4x4.Rotate(q)*m).rotation).ToArray();reflected.wristDeformation=m*grip.wristDeformation*m;reflected.propCorrection=m*grip.propCorrection*m;reflectedGrips[key]=reflected;return reflected;
  }
  void CorrectModuleKnees(ModuleRoot state,Mesh mesh,Transform[] bones,Matrix4x4 toRoot)
  {
   if(!state.corrected)return;var rows=mesh.boneWeights;var vertices=mesh.vertices;
   for(int i=0;i<rows.Length;i++)
   {
    var old=rows[i];var weights=new float[bones.Length];weights[old.boneIndex0]+=old.weight0;weights[old.boneIndex1]+=old.weight1;weights[old.boneIndex2]+=old.weight2;weights[old.boneIndex3]+=old.weight3;var p=toRoot.MultiplyPoint3x4(vertices[i]);
    foreach(string side in new[]{"L","R"})
    {
     int t=Array.FindIndex(bones,b=>b.name=="thigh."+side),s=Array.FindIndex(bones,b=>b.name=="shin."+side);if(t<0||s<0)continue;float total=weights[t]+weights[s];if(total<1e-5f)continue;
     Vector3 knee=state.rest["shin."+side].GetColumn(3),hip=state.rest["thigh."+side].GetColumn(3);var axis=hip-knee;float station=Vector3.Dot(p-knee,axis)/axis.sqrMagnitude;
     float lower=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.12f,.12f,station));weights[t]=total*(1-lower);weights[s]=total*lower;
    }
    var ids=Enumerable.Range(0,weights.Length).OrderByDescending(j=>weights[j]).Take(4).ToArray();float sum=ids.Sum(j=>weights[j]);rows[i]=new BoneWeight{boneIndex0=ids[0],weight0=weights[ids[0]]/sum,boneIndex1=ids[1],weight1=weights[ids[1]]/sum,boneIndex2=ids[2],weight2=weights[ids[2]]/sum,boneIndex3=ids[3],weight3=weights[ids[3]]/sum};
   }
   mesh.boneWeights=rows;
  }
  static bool IsBeltSlot(string slot)=>slot=="Belt left"||slot=="Belt right";
  ModuleInstance SpawnRigid(ModuleRoot state,HeroSaverModuleOption option,HeroSaverModulePart entry,string targetSlot,GameObject temporary,Renderer source,Matrix4x4 toRoot)
  {
   var mesh=Instantiate(source is SkinnedMeshRenderer sk?sk.sharedMesh:source.GetComponent<MeshFilter>().sharedMesh);var placement=entry.grip?entry.grip.propCorrection:entry.placement;bool mirror=targetSlot!=option.slot;if(mirror)placement=Reflection(state)*placement;
   var transform=toRoot.inverse*placement*toRoot;mesh.vertices=mesh.vertices.Select(transform.MultiplyPoint3x4).ToArray();mesh.normals=mesh.normals.Select(n=>transform.inverse.transpose.MultiplyVector(n).normalized).ToArray();
   if(mirror){var triangles=mesh.triangles;for(int i=0;i<triangles.Length;i+=3){int x=triangles[i+1];triangles[i+1]=triangles[i+2];triangles[i+2]=x;}mesh.triangles=triangles;}mesh.RecalculateBounds();
   string socket=entry.socket;if(targetSlot=="Left hand")socket="hand.L";if(targetSlot=="Right hand")socket="hand.R";if(IsBeltSlot(targetSlot))socket="hips";else if(string.IsNullOrEmpty(socket))socket=entry.attachmentBone;
   var local=state.rest[socket].inverse*toRoot;var obj=new GameObject("Module "+targetSlot+" · "+entry.name,typeof(MeshFilter),typeof(MeshRenderer));obj.transform.SetParent(state.bones[socket],false);obj.transform.localPosition=local.GetColumn(3);obj.transform.localRotation=local.rotation;obj.transform.localScale=local.lossyScale;obj.layer=state.root.layer;
   obj.GetComponent<MeshFilter>().sharedMesh=mesh;var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=entry.material;materials[renderer]=renderer.sharedMaterials;temporary.SetActive(false);Destroy(temporary);return new ModuleInstance{obj=obj,mesh=mesh,renderer=renderer};
  }
  sealed class GarmentCoverage
  {
   const float Cell=.12f;
   struct Face {public Vector3 a,b,c;}
   readonly List<Face> faces=new List<Face>();
   readonly Dictionary<Vector3Int,List<int>> grid=new Dictionary<Vector3Int,List<int>>();
   readonly HashSet<int> tested=new HashSet<int>();
   Bounds bounds;bool initialized;
   static Vector3Int Key(Vector3 p)=>new Vector3Int(Mathf.FloorToInt(p.x/Cell),Mathf.FloorToInt(p.y/Cell),Mathf.FloorToInt(p.z/Cell));
   public GarmentCoverage(HeroSaverModuleOption option)
   {
    foreach(var part in option.parts.Where(p=>!p.helper))
    {
     var renderer=part.model.GetComponentInChildren<SkinnedMeshRenderer>();if(!renderer)continue;var matrix=part.model.transform.worldToLocalMatrix*renderer.transform.localToWorldMatrix;
     var vertices=renderer.sharedMesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();var triangles=renderer.sharedMesh.triangles;
     for(int i=0;i<triangles.Length;i+=3)
     {
      var f=new Face{a=vertices[triangles[i]],b=vertices[triangles[i+1]],c=vertices[triangles[i+2]]};int index=faces.Count;faces.Add(f);var box=new Bounds(f.a,Vector3.zero);box.Encapsulate(f.b);box.Encapsulate(f.c);if(!initialized){bounds=box;initialized=true;}else bounds.Encapsulate(box);
      var min=Key(box.min);var max=Key(box.max);for(int x=min.x;x<=max.x;x++)for(int y=min.y;y<=max.y;y++)for(int z=min.z;z<=max.z;z++){var k=new Vector3Int(x,y,z);if(!grid.TryGetValue(k,out var ids))grid[k]=ids=new List<int>();ids.Add(index);}
     }
    }
    bounds.Expand(Cell*2);
   }
   static bool Hit(Face f,Vector3 origin,Vector3 direction)
   {
    var e1=f.b-f.a;var e2=f.c-f.a;var h=Vector3.Cross(direction,e2);float det=Vector3.Dot(e1,h);if(Mathf.Abs(det)<1e-9f)return false;float inverse=1/det;var s=origin-f.a;float u=inverse*Vector3.Dot(s,h);if(u<-.0001f||u>1.0001f)return false;var q=Vector3.Cross(s,e1);float v=inverse*Vector3.Dot(direction,q);if(v<-.0001f||u+v>1.0001f)return false;float t=inverse*Vector3.Dot(e2,q);return t>=0&&t<=Cell*2;
   }
   public bool Covers(Vector3 p,Vector3 normal)
   {
    if(!initialized||!bounds.Contains(p)||normal.sqrMagnitude<.1f)return false;normal.Normalize();var from=p-normal*Cell;var to=p+normal*Cell;var min=Key(Vector3.Min(from,to));var max=Key(Vector3.Max(from,to));tested.Clear();
    for(int x=min.x;x<=max.x;x++)for(int y=min.y;y<=max.y;y++)for(int z=min.z;z<=max.z;z++)if(grid.TryGetValue(new Vector3Int(x,y,z),out var ids))foreach(int i in ids)if(tested.Add(i)&&Hit(faces[i],from,normal))return true;
    return false;
   }
   public bool CoversWaist(Vector3 p)
   {
    // Use the waistband's top edge where surface-normal rays can miss the seam.
    return initialized && p.y <= bounds.max.y - Cell + .08f &&
     p.y >= bounds.max.y - Cell - .30f &&
     p.x >= bounds.min.x && p.x <= bounds.max.x &&
     p.z >= bounds.min.z && p.z <= bounds.max.z;
   }
  }
  readonly Dictionary<int,GarmentCoverage> garmentCoverage=new Dictionary<int,GarmentCoverage>();
  readonly Dictionary<(Mesh,int,bool),HashSet<int>> garmentHidden=new Dictionary<(Mesh,int,bool),HashSet<int>>();
  void RestoreBodyMasks(ModuleRoot state)
  {
   foreach(var pair in state.bodyOriginals)if(pair.Key){if(weightMeshes.TryGetValue(pair.Key,out var weights)){weightMeshes.Remove(pair.Key);Destroy(weights);}originalMeshes[pair.Key]=pair.Value;pair.Key.sharedMesh=pair.Value;}
   foreach(var mesh in state.bodyMasked)Destroy(mesh);state.bodyOriginals.Clear();state.bodyMasked.Clear();
  }
  void ApplyBodyMasks(ModuleRoot state)
  {
   foreach(var skin in state.root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s=>s.name=="bodyUpper"||s.name=="bodyLower"||s.name.Contains("unnamed")))
   {
    var original=originalMeshes[skin];var indices=original.triangles;var hidden=new HashSet<int>();bool upper=skin.name=="bodyUpper";var toRoot=state.root.transform.worldToLocalMatrix*skin.transform.localToWorldMatrix;
    // Pants and their waistband can overlap the bottom of the upper-body mesh.
    foreach(string slot in upper?new[]{"Chest","Gloves","Legs"}:new[]{"Legs","Feet"})
    {
     if(!moduleSelections[state.sex].TryGetValue(slot,out int selected)||selected<0)continue;
     // This shirt is meant to meet the Arcane Machinist waistband. Allow
     // a small overlap where the two separately captured garments meet.
     bool closeWaist = slot == "Legs" &&
      moduleCatalog.options[selected].label == "pantsArcaneMachinist" &&
      moduleSelections[state.sex].TryGetValue("Chest", out int shirt) && shirt >= 0 &&
      moduleCatalog.options[shirt].label == "shirtArcaneMachinist";
     if(!garmentHidden.TryGetValue((original,selected,closeWaist),out var covered))
     {
      if(!garmentCoverage.TryGetValue(selected,out var cloth))garmentCoverage[selected]=cloth=new GarmentCoverage(moduleCatalog.options[selected]);covered=new HashSet<int>();var points=original.vertices;var normals=original.normals;
      for(int i=0;i<indices.Length;i+=3){int a=indices[i],b=indices[i+1],c=indices[i+2];var p=toRoot.MultiplyPoint3x4((points[a]+points[b]+points[c])/3);var n=toRoot.inverse.transpose.MultiplyVector((normals[a]+normals[b]+normals[c])/3).normalized;if(cloth.Covers(p,n)||(closeWaist&&cloth.CoversWaist(p)))covered.Add(i/3);}
      garmentHidden[(original,selected,closeWaist)]=covered;
     }
     hidden.UnionWith(covered);
    }
    if(hidden.Count==0)continue;var kept=new List<int>();for(int i=0;i<indices.Length;i+=3)if(!hidden.Contains(i/3)){kept.Add(indices[i]);kept.Add(indices[i+1]);kept.Add(indices[i+2]);}
    var mesh=Instantiate(original);mesh.triangles=kept.ToArray();mesh.name="Garment replacement coverage";state.bodyOriginals[skin]=original;state.bodyMasked.Add(mesh);if(weightMeshes.TryGetValue(skin,out var weights)){weightMeshes.Remove(skin);Destroy(weights);}originalMeshes[skin]=mesh;skin.sharedMesh=mesh;
   }
  }
  void BeginDerived(ModuleRoot state){RestoreCapturedHands(state);RestoreBodyMasks(state);}
  void EndDerived(ModuleRoot state){ApplyBodyMasks(state);RefreshCapturedHands(state);}
 }
}
