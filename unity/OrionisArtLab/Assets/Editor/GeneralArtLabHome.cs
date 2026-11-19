using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Orionis.Labs
{
 public sealed class GeneralArtLabHome:EditorWindow
 {
  string status="";
  [MenuItem("Orionis/General Art Lab/Home",false,0)]
  public static void Open(){var w=GetWindow<GeneralArtLabHome>("General Art Lab");w.minSize=new Vector2(500,560);w.Show();}
  [InitializeOnLoadMethod] static void Register()
  {
   EditorApplication.updateMainWindowTitle+=d=>d.title="General Art Lab";
   EditorApplication.UpdateMainWindowTitle();
  }
  [MenuItem("Orionis/General Art Lab/Start Preview",false,30)]
  public static void StartPreview(){EditorApplication.isPlaying=true;}
  [MenuItem("Orionis/General Art Lab/Start Preview",true)]
  static bool CanStart()=>!EditorApplication.isPlayingOrWillChangePlaymode&&IsViewerScene();
  static bool IsViewerScene()
  {
   var p=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
   return p==Orionis.ImportTests.Editor.HeroSaverBaseImport.Scene||p==Orionis.Editor.GameActionPreviewBuilder.ScenePath||p=="Assets/ImportTests/HeroSaver/HeroSaverDiagnostic.unity";
  }
  [MenuItem("Orionis/General Art Lab/Stop Preview",false,31)]
  public static void StopPreview(){EditorApplication.isPlaying=false;}
  [MenuItem("Orionis/General Art Lab/Stop Preview",true)]static bool CanStop()=>EditorApplication.isPlaying;
  void OnGUI()
  {
   GUILayout.Label("General Art Lab",EditorStyles.boldLabel);
   EditorGUILayout.HelpBox("Prepare reusable models, character parts, animations, materials and colors. Personnel assignments and mission editing live in Game Content Lab.",MessageType.Info);
   GUILayout.Label("Characters",EditorStyles.boldLabel);
   using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
   {
    if(GUILayout.Button("Open Modular Builder — Male / Female"))Run(()=>Orionis.ImportTests.Editor.HeroSaverBaseImport.Open());
    if(GUILayout.Button("Open Animation Viewer — Toon / Meshy"))Run(()=>Orionis.Editor.GameActionPreviewBuilder.Open());
   }
   GUILayout.Label("Open selects the scene. Start Preview runs its animation controls.",EditorStyles.wordWrappedMiniLabel);
   using(new EditorGUI.DisabledScope(!CanStart()))if(GUILayout.Button("Start Preview"))StartPreview();
   using(new EditorGUI.DisabledScope(!CanStop()))if(GUILayout.Button("Stop Preview"))StopPreview();
   if(GUILayout.Button("Open Accessory Fitting"))Orionis.Editor.AccessoryFitWindow.Open();
   if(GUILayout.Button("Import HeroSaver Captures…"))GeneralCaptureImportWindow.Open();
   GUILayout.Label("Props & Materials",EditorStyles.boldLabel);
   if(GUILayout.Button("Open Prop Recoloring"))Orionis.PropArt.Editor.PropColorWindow.Open();
   using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
   {
    if(GUILayout.Button("Open Furniture Comparison"))Run(()=>Orionis.RoomArtLab.MeshyFurnitureBuild.Open());
    if(GUILayout.Button("Open Science Props Comparison"))Run(()=>Orionis.RoomArtLab.MeshyScienceBuild.Open());
    if(GUILayout.Button("Open Warehouse Props Comparison"))Run(()=>Orionis.RoomArtLab.MeshyWarehouseBuild.Open());
   }
   GUILayout.Space(8);GUILayout.Label("Generated asset preparation is under Maintenance. Superseded proofs and repair experiments are under Legacy Experiments.",EditorStyles.wordWrappedMiniLabel);
   if(GUILayout.Button("Open Game Content Lab"))OpenContent();
   if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Info);
  }
  void Run(Action action){try{action();status="Opened. Existing assets were not rebuilt.";}catch(Exception e){status=e.Message;}}
  static void OpenContent()
  {
   var root=System.IO.Path.GetFullPath("../..");
   System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("node","\""+System.IO.Path.Combine(root,"unity/tools/labs.mjs")+"\" content open"){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden});
  }
 }
}
