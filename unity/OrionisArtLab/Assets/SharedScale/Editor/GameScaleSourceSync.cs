// Shared editor helper; staged into each project by game-scale.mjs.
using System;
using System.IO;
using System.Diagnostics;
using UnityEditor;
namespace Orionis.Scale.Editor
{
 [InitializeOnLoad] public static class GameScaleSourceSync
 {
  static long stamp;static double next;
  static GameScaleSourceSync(){EditorApplication.update+=Tick;}
  static void Tick()
  {
   if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.timeSinceStartup<next)return;
   next=EditorApplication.timeSinceStartup+1;
   string root=Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,"../../.."));
   string source=Path.Combine(root,"demos/shared/data/game-scale.json");if(!File.Exists(source))return;
   long current=File.GetLastWriteTimeUtc(source).Ticks;if(current==stamp)return;stamp=current;
   string generated=Path.Combine(UnityEngine.Application.dataPath,"SharedScale/GameScale.cs");
   if(File.Exists(generated)&&File.GetLastWriteTimeUtc(generated).Ticks>=current)return;
   try
   {
    var info=new ProcessStartInfo("node","\""+Path.Combine(root,"unity/tools/game-scale.mjs")+"\""){WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardOutput=true,RedirectStandardError=true};
    using(var process=Process.Start(info)){string output=process.StandardOutput.ReadToEnd(),error=process.StandardError.ReadToEnd();process.WaitForExit();if(process.ExitCode!=0)throw new Exception(error);}
    AssetDatabase.Refresh();
   }catch(Exception e){UnityEngine.Debug.LogError("Game scale sync failed: "+e.Message);}
  }
 }
}
