using UnityEditor;
using UnityEngine;
namespace Orionis.Labs
{
 public sealed class GameContentLabHome:EditorWindow
 {
  [MenuItem("Orionis/Game Content Lab/Home",false,0)]
  public static void Open(){var w=GetWindow<GameContentLabHome>("Game Content Lab");w.minSize=new Vector2(470,430);w.Show();}
  [InitializeOnLoadMethod] static void Register()
  {
   EditorApplication.updateMainWindowTitle+=d=>d.title="Game Content Lab";
   EditorApplication.UpdateMainWindowTitle();
  }
  void OnGUI()
  {
   GUILayout.Label("Game Content Lab",EditorStyles.boldLabel);
   EditorGUILayout.HelpBox("Assign prepared art to personnel, NPCs, rooms and authored missions. Saved appearances and mission locations stay in the shared game data.",MessageType.Info);
   GUILayout.Label("Personnel",EditorStyles.boldLabel);
   if(GUILayout.Button("Open Personnel & NPC Appearances"))Orionis.Editor.PersonnelAppearanceWindow.Open();
   GUILayout.Label("Rooms & Missions",EditorStyles.boldLabel);
   if(GUILayout.Button("Open Room Layout & Asset Assignments"))Orionis.RoomArtLab.RoomArtLabWindow.Open();
   if(GUILayout.Button("Open Mission Map Editor"))Orionis.RoomArtLab.MissionMapEditorWindow.Open();
   if(GUILayout.Button("Open Mission Map Generator"))Orionis.RoomArtLab.OffworldMapGeneratorWindow.Open();
   if(GUILayout.Button("Open Mission Movement Sandbox"))Orionis.RoomArtLab.DestinationMovementWindow.Open();
   GUILayout.Space(12);
   GUILayout.Label("Reusable models, rigs, animations and recoloring belong in General Art Lab.",EditorStyles.wordWrappedLabel);
   if(GUILayout.Button("Open General Art Lab"))Orionis.Editor.ContentLabPaths.OpenGeneral();
   if(GUILayout.Button("Show Authored Mission Files"))EditorUtility.RevealInFinder(System.IO.Path.Combine(Orionis.Editor.ContentLabPaths.Root,"demos/shared/data/offworld"));
   if(GUILayout.Button("Show Saved Room Assignments"))EditorUtility.RevealInFinder(System.IO.Path.GetFullPath("ProjectSettings/RoomArtAssignments.json"));
  }
 }
}
