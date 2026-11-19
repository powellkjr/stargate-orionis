using System;
using System.IO;
using System.Diagnostics;
namespace Orionis.Editor
{
 public static class ContentLabPaths
 {
  public static string Root=>Path.GetFullPath("../..");
  public static string AccessoryEvidence=>Path.Combine(Root,"artwork/head-accessory-art-lab");
  public static string HeadGridEvidence=>Path.Combine(Root,"artwork/meshy-heads-2026-10-30");
  public static void OpenGeneral()
  {
   var start=new ProcessStartInfo("node","\""+Path.Combine(Root,"unity/tools/labs.mjs")+"\" general open"){WorkingDirectory=Root,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
   Process.Start(start);
  }
 }
}
