using System;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object=UnityEngine.Object;
namespace Orionis.ImportTests.Editor
{
 public static class HeroSaverBaseDiagnostics
 {
  public static string CompareKnees()
  {
   if(!EditorApplication.isPlaying)throw new InvalidOperationException("Play the base review first.");
   var view=Object.FindAnyObjectByType<HeroSaverBaseReview>();var original=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Orionis/Resources/OffworldCharacters/SOLDIER.prefab"));
   var animator=original.GetComponentInChildren<Animator>();if(!animator||!animator.avatar||!animator.avatar.isHuman){Object.DestroyImmediate(original);throw new InvalidOperationException("Missing original Toon crouch avatar.");}
   original.transform.position=Vector3.right*100;animator.runtimeAnimatorController=null;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.Rebind();
   var graph=PlayableGraph.Create("Original Toon crouch comparison");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var clip=AnimationClipPlayable.Create(graph,view.clips[2]);clip.SetApplyFootIK(view.footIK);AnimationPlayableOutput.Create(graph,"Original",animator).SetSourcePlayable(clip);graph.Play();
   var rows=new JArray();bool previous=view.useCorrection;int motion=view.motion;float current=view.Phase;
   try
   {
    foreach(float phase in new[]{0f,.5f})
    {
     clip.SetTime(phase*view.clips[2].length);graph.Evaluate(0);
     rows.Add(Row("Original Toon animation",phase,animator));
     foreach(bool corrected in new[]{false,true}){view.useCorrection=corrected;view.Select(2);view.Sample(phase);for(int i=0;i<2;i++)rows.Add(Row((i==0?"Male ":"Female ")+(corrected?"candidate":"source"),phase,view.Actors[i]));}
    }
    File.WriteAllText(HeroSaverBaseImport.Folder+"/knee-animation-comparison.json",new JObject{["footIK"]=view.footIK,["definition"]="Flexion from straight: 180 minus hip-knee-ankle internal angle.",["samples"]=rows}.ToString());
    return rows.ToString();
   }
   finally{graph.Destroy();Object.DestroyImmediate(original);view.useCorrection=previous;view.Select(motion);if(motion>=0)view.Sample(current);}
  }
  static JObject Row(string label,float phase,Animator animator)=>new JObject{["model"]=label,["phase"]=phase,["leftKneeFlexion"]=HeroSaverBaseReview.Knee(animator,false),["rightKneeFlexion"]=HeroSaverBaseReview.Knee(animator,true)};
 }
}
