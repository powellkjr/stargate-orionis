using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
namespace Orionis.ImportTests
{
 public sealed partial class HeroSaverBaseReview : MonoBehaviour
 {
  public GameObject[] rest;
  public Animator[] source,corrected;
  public Animator[] repaired;
  public GameObject[] repairedRest;
  public Transform[] pivots;
  public AnimationClip[] clips;
  public Camera reviewCamera;
  public int motion=-1;
  public bool useCorrection=true,footIK=true;
  public bool useSurfaceRepair=true;
  public float yaw,pitch;
  public int displayMode=1;
  public string weightBone="shin.R";
  public float checkerCells=12;
  PlayableGraph graph;
  AnimationClipPlayable[] players;
  bool playing=true,showBones;
  float phase;
  int dragControl;
  SkinWeights savedSkinWeights;
  bool qualityOverridden;
  Vector3[] anchors;
  Rect controls,leftPanel,rightPanel;
  bool Surface=>useCorrection&&useSurfaceRepair&&repaired!=null&&repaired.Length==2&&repaired.All(a=>a);
  public Animator[] Actors=>Surface?repaired:useCorrection?corrected:source;
  public float Phase=>phase;
  void OnEnable()
  {
   if(rest==null||clips==null)return;
   savedSkinWeights=QualitySettings.skinWeights;QualitySettings.skinWeights=SkinWeights.FourBones;qualityOverridden=true;
   ApplyGameScale();
   anchors=pivots.Select(p=>p.position).ToArray();
   InitModules();InitInspection();InitThumbnails();Select(motion);SetDisplay(displayMode);
  }
  void OnDisable()
  {
   try
   {
   if(graph.IsValid())graph.Destroy();
   DisposeThumbnails();DisposeCapturedHands();foreach(var state in moduleRoots)RestoreBodyMasks(state);DisposeInspection();DisposeModules();
   if(anchors!=null&&pivots!=null)for(int i=0;i<Mathf.Min(pivots.Length,anchors.Length);i++)if(pivots[i]){pivots[i].position=anchors[i];pivots[i].localRotation=Quaternion.identity;}
   if(GUIUtility.hotControl==dragControl)GUIUtility.hotControl=0;
   }
   finally{RestoreGameScale();if(qualityOverridden){QualitySettings.skinWeights=savedSkinWeights;qualityOverridden=false;}}
  }
  void Geometry(bool enabled)=>SetDisplay(enabled?1:0);
  public void Select(int index)
  {
   if(graph.IsValid())graph.Destroy();motion=index;phase=0;
   for(int i=0;i<rest.Length;i++){rest[i].SetActive(index<0&&!Surface);if(repairedRest!=null&&repairedRest.Length>i&&repairedRest[i])repairedRest[i].SetActive(index<0&&Surface);source[i].gameObject.SetActive(index>=0&&!useCorrection);corrected[i].gameObject.SetActive(index>=0&&useCorrection&&!Surface);if(repaired!=null&&repaired.Length>i&&repaired[i])repaired[i].gameObject.SetActive(index>=0&&Surface);}
   if(index<0)return;
   graph=PlayableGraph.Create("Fixed HeroSaver base comparison");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);players=new AnimationClipPlayable[Actors.Length];
   for(int i=0;i<Actors.Length;i++){var actor=Actors[i];actor.runtimeAnimatorController=null;actor.applyRootMotion=false;actor.Rebind();players[i]=AnimationClipPlayable.Create(graph,clips[index]);players[i].SetApplyFootIK(footIK);AnimationPlayableOutput.Create(graph,"Base "+i,actor).SetSourcePlayable(players[i]);}
   graph.Play();Evaluate();
  }
  public void Sample(float value){playing=false;phase=Mathf.Clamp01(value);Evaluate();}
  void Evaluate(){if(graph.IsValid()){foreach(var p in players)p.SetTime(phase*clips[motion].length);graph.Evaluate(0);}ApplyCapturedWrists();}
  void LateUpdate()
  {
   if(anchors==null)return;
   if(motion>=0&&playing)phase=(phase+Time.unscaledDeltaTime/clips[motion].length)%1;
   Evaluate();ApplyOrbit();RenderThumbnails();UpdateEquippedReport();
  }
  public void ApplyOrbit()
  {
   if(anchors==null)return;
   var rotation=Quaternion.Euler(pitch,yaw,0);var center=Vector3.up*.9f;
   for(int i=0;i<pivots.Length;i++){pivots[i].localRotation=rotation;pivots[i].position=anchors[i]+center-rotation*center;}
   float focus=Orionis.Scale.GameScale.ReferenceHeight/2;if(motion>=0){float low=float.PositiveInfinity,high=float.NegativeInfinity;foreach(var actor in Actors){low=Mathf.Min(low,actor.GetBoneTransform(HumanBodyBones.LeftFoot).position.y-.05f,actor.GetBoneTransform(HumanBodyBones.RightFoot).position.y-.05f);high=Mathf.Max(high,actor.GetBoneTransform(HumanBodyBones.Head).position.y+.2f);}focus=(low+high)*.5f;}
   var cameraPosition=reviewCamera.transform.position;cameraPosition.y=focus;reviewCamera.transform.position=cameraPosition;
  }
  public void SetView(int index)
  {
   yaw=new[]{90f,-90f,0f,180f,0f,-35f}[index];pitch=index==4?90:index==5?15:0;ApplyOrbit();
  }
  public static float Knee(Animator actor,bool right)
  {
   var hip=actor.GetBoneTransform(right?HumanBodyBones.RightUpperLeg:HumanBodyBones.LeftUpperLeg);
   var knee=actor.GetBoneTransform(right?HumanBodyBones.RightLowerLeg:HumanBodyBones.LeftLowerLeg);
   var foot=actor.GetBoneTransform(right?HumanBodyBones.RightFoot:HumanBodyBones.LeftFoot);
   return 180-Vector3.Angle(hip.position-knee.position,foot.position-knee.position);
  }
  void OnGUI()
  {
   if(rest==null||anchors==null)return;
   float side=Mathf.Clamp(Screen.width*.18f,140,240);float width=Screen.width-side*2-32;
   float bottom=Mathf.Clamp(Screen.height*.34f,230,335);modulesPanel=new Rect(8,Screen.height-bottom-8,Screen.width-16,bottom);
   controls=new Rect(side+16,10,width,200);leftPanel=new Rect(8,10,side-16,Screen.height-bottom-28);rightPanel=new Rect(Screen.width-side+8,10,side-16,Screen.height-bottom-28);
   reviewCamera.rect=new Rect(side/Screen.width,(bottom+18)/Screen.height,1-side*2/Screen.width,Mathf.Max(.1f,(Screen.height-bottom-227)/Screen.height));
   GUILayout.BeginArea(controls,GUI.skin.box);
   GUILayout.Label("Male left / Female right · linked orbit and animation phase");
   GUILayout.BeginHorizontal();if(GUILayout.Button("Rest"))Select(-1);for(int i=0;i<clips.Length;i++)if(GUILayout.Button(clips[i].name))Select(i);if(GUILayout.Button(playing?"Pause":"Play"))playing=!playing;GUILayout.EndHorizontal();
   GUILayout.BeginHorizontal();bool correction=GUILayout.Toggle(useCorrection,"Knee/leg candidate");bool repair=GUILayout.Toggle(useSurfaceRepair,"Surface repair");bool ik=GUILayout.Toggle(footIK,"Foot IK");if(correction!=useCorrection||repair!=useSurfaceRepair||ik!=footIK){useCorrection=correction;useSurfaceRepair=repair;footIK=ik;Select(motion);}GUILayout.EndHorizontal();
   if(motion>=0){float next=GUILayout.HorizontalSlider(phase,0,1);if(Mathf.Abs(next-phase)>.001f)Sample(next);}
   int mode=GUILayout.SelectionGrid(displayMode,new[]{"Paint","Gray","Checker","Weights"},4);if(mode!=displayMode)SetDisplay(mode);
   if(displayMode==2){GUILayout.BeginHorizontal();GUILayout.Label("Checker cells",GUILayout.Width(90));float value=GUILayout.HorizontalSlider(checkerCells,4,40);if(value!=checkerCells){checkerCells=value;UpdateChecker();}GUILayout.EndHorizontal();}
   else if(displayMode==3){GUILayout.BeginHorizontal();if(GUILayout.Button("Bone: "+weightBone))showBones=!showBones;GUILayout.Label("Blue 0 · Green 0.5 · Red 1");GUILayout.EndHorizontal();}

   GUILayout.BeginHorizontal();GUILayout.Label("Zoom",GUILayout.Width(45));reviewCamera.orthographicSize=GUILayout.HorizontalSlider(reviewCamera.orthographicSize,.38f,2.5f);GUILayout.Label("Gloss",GUILayout.Width(40));float nextGloss=GUILayout.HorizontalSlider(gloss,0,.6f,GUILayout.Width(100));if(nextGloss!=gloss){gloss=nextGloss;SetDisplay(displayMode);}if(GUILayout.Button("Reset view",GUILayout.Width(85)))SetView(2);GUILayout.EndHorizontal();
   if(motion>=0)GUILayout.Label($"Knee flexion L/R · male {Knee(Actors[0],false):F0}°/{Knee(Actors[0],true):F0}° · female {Knee(Actors[1],false):F0}°/{Knee(Actors[1],true):F0}°");
   else GUILayout.Label(Surface?"Rest view shows repaired surfaces/weights.":"Rest view shows captured meshes/weights.");
   DrawRecolorPilot();
   GUILayout.EndArea();
   DrawThumbnails(leftPanel,0,"Male · fixed views");DrawThumbnails(rightPanel,1,"Female · fixed views");
   Rect popup=new Rect(controls.x,controls.yMax+4,controls.width,205);
   if(showBones){GUILayout.BeginArea(popup,GUI.skin.box);GUILayout.Label("Actual skin influence · select a bone");int current=Array.IndexOf(boneNames,weightBone);int selected=GUILayout.SelectionGrid(current,boneNames,4);if(selected>=0&&selected!=current){weightBone=boneNames[selected];UpdateWeights();showBones=false;}if(GUILayout.Button("Close"))showBones=false;GUILayout.EndArea();}
   DrawModules(modulesPanel);
   Drag(showBones?popup:new Rect());
  }
  void Drag(Rect popup)
  {
   var e=Event.current;dragControl=GUIUtility.GetControlID(913751,FocusType.Passive);
   bool overUI=controls.Contains(e.mousePosition)||leftPanel.Contains(e.mousePosition)||rightPanel.Contains(e.mousePosition)||modulesPanel.Contains(e.mousePosition)||(showBones&&popup.Contains(e.mousePosition));
   if(e.type==EventType.MouseDown&&e.button==0&&!overUI&&GUIUtility.hotControl==0){GUIUtility.hotControl=dragControl;e.Use();}
   else if(e.type==EventType.MouseDrag&&GUIUtility.hotControl==dragControl){yaw=Mathf.Repeat(yaw+e.delta.x*.4f+180,360)-180;pitch=Mathf.Clamp(pitch+e.delta.y*.35f,-90,90);ApplyOrbit();e.Use();}
   else if(e.type==EventType.MouseUp&&e.button==0&&GUIUtility.hotControl==dragControl){GUIUtility.hotControl=0;e.Use();}
  }
 }
}
