using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Orionis.ImportTests.Editor {
 public static class HeroSaverKneeImport {
  const string Folder=HeroSaverMotionImport.Folder;
  [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Build HeroSaver knee-aligned candidate")]
  static void BuildMenu()=>Build();
  public static string ValidateRest() {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var view=Object.FindAnyObjectByType<HeroSaverDiagnostic>();
   var source=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ImportTests/HeroSaver/Source/HeroSaver-FULLBODY-COLOR.fbx"));
   var a=new Mesh();var b=new Mesh();float error=0;int count=0;
   try {
    source.transform.SetPositionAndRotation(view.motionActor.transform.position,view.motionActor.transform.rotation);
    source.transform.localScale=view.motionActor.transform.lossyScale;
    var candidates=view.motionActor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    foreach(var skin in source.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
     var target=candidates.Single(s=>s.name==skin.name);
     skin.BakeMesh(a,true);target.BakeMesh(b,true);
     var av=a.vertices;var bv=b.vertices;
     for(int i=0;i<av.Length;i++){error=Mathf.Max(error,Vector3.Distance(skin.transform.TransformPoint(av[i]),target.transform.TransformPoint(bv[i])));count++;}
    }
    var report=new Newtonsoft.Json.Linq.JObject{["comparedVertices"]=count,["maxRestWorldError"]=error,["kneeFractionHipToAnkle"]=.5f,["assumption"]="Provisional knee centered between hip and ankle; original ankle and rest geometry preserved."};
    System.IO.File.WriteAllText(Folder+"/knee-reference-validation.json",report.ToString());
    if(error>.001f)throw new InvalidOperationException(report.ToString());
    return report.ToString();
   }finally{Object.DestroyImmediate(a);Object.DestroyImmediate(b);Object.DestroyImmediate(source);}
  }
  public static string Build() {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop preview first.");
   var view=Object.FindAnyObjectByType<HeroSaverDiagnostic>();
   if(AssetDatabase.GetAssetPath(view.motionActor.avatar)==Folder+"/KneeAlignedAvatar.asset")
    return "Knee-aligned candidate already installed.";
   var rig=view.partRigs[1];
   if(!AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Previous-Humanoid.prefab"))
    PrefabUtility.SaveAsPrefabAsset(rig.gameObject,Folder+"/Previous-Humanoid.prefab");
   var source=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ImportTests/HeroSaver/Source/HeroSaver-FULLBODY-COLOR.fbx"));
   try {
    var targets=rig.GetComponentsInChildren<Transform>(true);
    var original=source.GetComponentsInChildren<SkinnedMeshRenderer>(true)[0].bones;
    foreach(var b in original){var t=targets.Single(x=>x.name==b.name);t.localPosition=b.localPosition;t.localRotation=b.localRotation;t.localScale=b.localScale;}
    var bones=original.Select(b=>targets.Single(x=>x.name==b.name)).ToArray();
    var oldWorld=bones.ToDictionary(b=>b.name,b=>b.localToWorldMatrix);
    foreach(var side in new[]{"L","R"}){
     var thigh=bones.Single(b=>b.name=="thigh."+side);var shin=bones.Single(b=>b.name=="shin."+side);var foot=bones.Single(b=>b.name=="foot."+side);
     var p=foot.position;var q=foot.rotation;
     shin.position=Vector3.Lerp(thigh.position,p,.5f);foot.SetPositionAndRotation(p,q);
    }
    foreach(var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
     int index=Array.IndexOf(rig.legs.renderers,skin);
     var basis=index<0?skin.sharedMesh:rig.legs.original[index];
     var mesh=Object.Instantiate(basis);var bind=mesh.bindposes;
     for(int i=0;i<bind.Length;i++)bind[i]=skin.bones[i].worldToLocalMatrix*oldWorld[skin.bones[i].name]*bind[i];
     mesh.bindposes=bind;mesh.name="Knee reference "+skin.name;
     string path=Folder+"/Meshes/Knee-"+skin.name.Replace(' ','_')+".mesh";
     var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
     if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);mesh=existing;}else AssetDatabase.CreateAsset(mesh,path);
     skin.sharedMesh=mesh;if(index>=0)rig.legs.original[index]=mesh;
    }
    // Reference pose correction must use the revised knee and preserved ankle.
    var reference=Object.Instantiate(rig.gameObject);
    try {
     reference.name=rig.name;reference.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);reference.transform.localScale=Vector3.one;
     var description=((ModelImporter)AssetImporter.GetAtPath(HeroSaverMotionImport.Model)).humanDescription;
     var transforms=reference.GetComponentsInChildren<Transform>(true);
     var tool=typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.AvatarSetupTool");
     var wrapper=tool.GetNestedType("BoneWrapper",BindingFlags.Public|BindingFlags.NonPublic);
     var wrappers=Array.CreateInstance(wrapper,(int)HumanBodyBones.LastBone);
     for(int i=0;i<wrappers.Length;i++){
      var map=description.human.FirstOrDefault(h=>h.humanName==((HumanBodyBones)i).ToString());
      wrappers.SetValue(Activator.CreateInstance(wrapper,HumanTrait.BoneName[i],string.IsNullOrEmpty(map.boneName)?null:transforms.Single(t=>t.name==map.boneName)),i);
     }
     tool.GetMethod("MakePoseValid",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Invoke(null,new object[]{wrappers});
     description.skeleton=transforms.Select(t=>new SkeletonBone{name=t.name,position=t.localPosition,rotation=t.localRotation,scale=t.localScale}).ToArray();
     var avatar=AvatarBuilder.BuildHumanAvatar(reference,description);avatar.name="HeroSaver knee-aligned Humanoid";
     if(!avatar.isValid||!avatar.isHuman)throw new InvalidOperationException("Knee reference avatar failed.");
     string path=Folder+"/KneeAlignedAvatar.asset";var existing=AssetDatabase.LoadAssetAtPath<Avatar>(path);
     if(existing){EditorUtility.CopySerialized(avatar,existing);Object.DestroyImmediate(avatar);avatar=existing;}else AssetDatabase.CreateAsset(avatar,path);
     view.motionActor.avatar=avatar;
    }finally{Object.DestroyImmediate(reference);}
    // UpgradeLegs restores these originals before constructing the new blend.
    rig.legs.Apply(0);
    Object.DestroyImmediate(source);
    return HeroSaverDeformationImport.Upgrade();
   }finally{if(source)Object.DestroyImmediate(source);}
  }
 }
}
