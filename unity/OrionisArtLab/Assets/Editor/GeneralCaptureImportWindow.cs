using System;
using System.IO;
using System.Diagnostics;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
namespace Orionis.Labs
{
 public sealed class GeneralCaptureImportWindow:EditorWindow
 {
  Process process;bool holdingRefresh;string status="Choose raw capture ZIPs or processed deliveries containing the original source.";
  [SerializeField]string source="";
  const string Pending="GeneralArtLab.CaptureImportPending";
  [MenuItem("Orionis/General Art Lab/Characters/Import HeroSaver Captures")]
  public static void Open(){var w=GetWindow<GeneralCaptureImportWindow>("Import Character Captures");w.minSize=new Vector2(520,260);w.Show();}
  void OnGUI()
  {
   EditorGUILayout.HelpBox("Runs the existing HeroSaver parser first, skips previously imported sources, then adds new parts, materials, grips and duplicate aliases. Existing bases and option IDs are preserved.",MessageType.Info);
   using(new EditorGUI.DisabledScope(process!=null))
   {
    GUILayout.BeginHorizontal();if(GUILayout.Button("Choose ZIP"))source=EditorUtility.OpenFilePanel("HeroSaver capture or delivery","","zip");if(GUILayout.Button("Choose Folder"))source=EditorUtility.OpenFolderPanel("Folder containing capture ZIPs","","");GUILayout.EndHorizontal();
    GUILayout.Label(source,EditorStyles.wordWrappedLabel);
    using(new EditorGUI.DisabledScope(string.IsNullOrEmpty(source)||EditorApplication.isPlayingOrWillChangePlaymode))if(GUILayout.Button("Parse and Import Captures"))StartImport();
   }
   EditorGUILayout.HelpBox(status,MessageType.None);
   if(GUILayout.Button("Show Import Output"))EditorUtility.RevealInFinder(Path.GetFullPath("../../artwork/herosaver-imports"));
  }
  void StartImport()
  {
   try
   {
    var root=Path.GetFullPath("../..");var output=Path.Combine(root,"artwork/herosaver-imports");Directory.CreateDirectory(output);
    var info=new ProcessStartInfo("python","\""+Path.Combine(root,"unity/tools/herosaver-captures.py")+"\" --input \""+source+"\""){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardOutput=true,RedirectStandardError=true};
    AssetDatabase.DisallowAutoRefresh();holdingRefresh=true;
    process=Process.Start(info);process.OutputDataReceived+=(s,e)=>{if(e.Data!=null)File.AppendAllText(Path.Combine(output,"import-status.log"),e.Data+"\n");};process.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)File.AppendAllText(Path.Combine(output,"import-errors.log"),e.Data+"\n");};process.BeginOutputReadLine();process.BeginErrorReadLine();status="Parsing/staging in the background. Detailed output is in the import folder.";EditorApplication.update+=Poll;
   }catch(Exception e){ReleaseRefresh();status=e.Message;process=null;}
  }
  void Poll()
  {
   if(process==null||!process.HasExited)return;EditorApplication.update-=Poll;int exit=process.ExitCode;process.Dispose();process=null;ReleaseRefresh();
   if(exit!=0){status="Parser failed; check import-errors.log and the capture log. Existing Unity library is retained.";Repaint();return;}
   var result=JObject.Parse(File.ReadAllText(Path.GetFullPath("../../artwork/herosaver-imports/last-import.json")));
   if((int)result["newCaptures"]==0){status="No new captures; these sources are already imported.";Repaint();return;}
   SessionState.SetBool(Pending,true);status="Adding prepared assets to the modular library…";AssetDatabase.Refresh();FinishWhenReady();
  }
  void ReleaseRefresh(){if(holdingRefresh){holdingRefresh=false;AssetDatabase.AllowAutoRefresh();}}
  [InitializeOnLoadMethod]static void Resume(){EditorApplication.delayCall+=FinishWhenReady;}
  static void FinishWhenReady()
  {
   if(!SessionState.GetBool(Pending,false))return;
   if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=FinishWhenReady;return;}
   SessionState.SetBool(Pending,false);
   try
   {
    Orionis.ImportTests.Editor.HeroSaverBaseImport.Open();
    string result=Orionis.ImportTests.Editor.HeroSaverAppendImport.Install()+"\n"+Orionis.ImportTests.Editor.HeroSaverCapturedGripImport.Install()+"\n"+Orionis.ImportTests.Editor.HeroSaverModuleRepairImport.Install();
    var w=GetWindow<GeneralCaptureImportWindow>();w.status=result;w.Repaint();
   }catch(Exception e){UnityEngine.Debug.LogException(e);GetWindow<GeneralCaptureImportWindow>().status=e.Message;}
  }
 }
}
