using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace Orionis.ImportTests
{
 public sealed partial class HeroSaverBaseReview
 {
  readonly Dictionary<Renderer,Material[]> materials=new Dictionary<Renderer,Material[]>();
  readonly Dictionary<SkinnedMeshRenderer,Mesh> originalMeshes=new Dictionary<SkinnedMeshRenderer,Mesh>();
  readonly Dictionary<SkinnedMeshRenderer,Mesh> weightMeshes=new Dictionary<SkinnedMeshRenderer,Mesh>();
  readonly Dictionary<GameObject,int> originalLayers=new Dictionary<GameObject,int>();
  Material gray,checker,weights;
  string[] boneNames;
  Camera[] thumbnailCameras;
  Camera backgroundCamera;
  RenderTexture[,] thumbnails;
  float nextThumbnailTime;
  Rect originalCameraRect;
  readonly string[] viewLabels={"Left","Right","Front","Back","Top","3/4"};
  readonly Vector3[] viewDirections={Vector3.left,Vector3.right,Vector3.forward,Vector3.back,Vector3.up,new Vector3(.55f,.27f,.79f).normalized};
  IEnumerable<GameObject> Roots()=>rest.Concat(source.Select(a=>a.gameObject)).Concat(corrected.Select(a=>a.gameObject)).Concat((repaired??Array.Empty<Animator>()).Where(a=>a).Select(a=>a.gameObject)).Concat((repairedRest??Array.Empty<GameObject>()).Where(g=>g));
  void InitInspection()
  {
   materials.Clear();originalMeshes.Clear();weightMeshes.Clear();
   foreach(var root in Roots())foreach(var r in root.GetComponentsInChildren<Renderer>(true))materials[r]=r.sharedMaterials;
   foreach(var root in Roots())foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))originalMeshes[skin]=skin.sharedMesh;
   boneNames=source[0].GetComponentsInChildren<SkinnedMeshRenderer>(true).SelectMany(s=>s.bones).Where(b=>b).Select(b=>b.name).Distinct().OrderBy(n=>n).ToArray();
   gray=new Material(Shader.Find("Universal Render Pipeline/Lit"));gray.SetColor("_BaseColor",new Color(.65f,.65f,.65f));gray.SetFloat("_Smoothness",.25f);
   checker=new Material(Shader.Find("Orionis/ImportTests/BaseInspection"));checker.SetFloat("_Mode",0);
   weights=new Material(Shader.Find("Orionis/ImportTests/BaseInspection"));weights.SetFloat("_Mode",1);UpdateChecker();
  }
  public void SetDisplay(int mode)
  {
   displayMode=mode;
   if(mode==3)UpdateWeights();
   foreach(var pair in originalMeshes)if(pair.Key)pair.Key.sharedMesh=mode==3?weightMeshes[pair.Key]:pair.Value;
   foreach(var pair in materials)if(pair.Key){pair.Key.sharedMaterials=mode==0?pair.Value:new[]{mode==1?gray:mode==2?checker:pair.Key is SkinnedMeshRenderer?weights:gray};var block=new UnityEngine.MaterialPropertyBlock();block.SetFloat("_Smoothness",gloss);pair.Key.SetPropertyBlock(block);
    for(int i=0;i<pair.Key.sharedMaterials.Length;i++)pair.Key.SetPropertyBlock(null,i);
    ApplyRecolorPilot(pair.Key,pair.Value,block);
   }
   nextThumbnailTime=0;
  }
  void UpdateChecker(){if(checker)checker.SetFloat("_Cells",checkerCells);nextThumbnailTime=0;}
  static Color WeightColor(float value)
  {
   if(value<.25f)return Color.Lerp(Color.blue,Color.cyan,value*4);
   if(value<.5f)return Color.Lerp(Color.cyan,Color.green,(value-.25f)*4);
   if(value<.75f)return Color.Lerp(Color.green,Color.yellow,(value-.5f)*4);
   return Color.Lerp(Color.yellow,Color.red,(value-.75f)*4);
  }
  public void UpdateWeights()
  {
   foreach(var pair in originalMeshes)
   {
    var skin=pair.Key;if(!skin)continue;
    if(!weightMeshes.TryGetValue(skin,out var mesh)){mesh=Instantiate(pair.Value);mesh.name="Inspection weights · "+pair.Value.name;weightMeshes[skin]=mesh;}
    int bone=Array.FindIndex(skin.bones,b=>b&&b.name==weightBone);var rows=pair.Value.boneWeights;var colors=new Color32[rows.Length];
    for(int i=0;i<rows.Length;i++){var w=rows[i];float value=bone<0?0:(w.boneIndex0==bone?w.weight0:0)+(w.boneIndex1==bone?w.weight1:0)+(w.boneIndex2==bone?w.weight2:0)+(w.boneIndex3==bone?w.weight3:0);colors[i]=WeightColor(value);}
    mesh.colors32=colors;if(displayMode==3)skin.sharedMesh=mesh;
   }
   nextThumbnailTime=0;
  }
  void DisposeInspection()
  {
   foreach(var pair in materials)if(pair.Key)pair.Key.sharedMaterials=pair.Value;
   foreach(var pair in originalMeshes)if(pair.Key)pair.Key.sharedMesh=pair.Value;
   foreach(var mesh in weightMeshes.Values)if(mesh)Destroy(mesh);
   ClearRecolorAtlases();if(recolorBlit)Destroy(recolorBlit);
   materials.Clear();originalMeshes.Clear();weightMeshes.Clear();
   if(gray)Destroy(gray);if(checker)Destroy(checker);if(weights)Destroy(weights);
  }
  void InitThumbnails()
  {
   originalCameraRect=reviewCamera.rect;
   reviewCamera.GetUniversalAdditionalCameraData().SetRenderer(-1);
   // A partial main viewport must not leave pixels from earlier full views.
   backgroundCamera=new GameObject("Inspection background",typeof(Camera)).GetComponent<Camera>();backgroundCamera.gameObject.hideFlags=HideFlags.DontSave;backgroundCamera.depth=reviewCamera.depth-1;backgroundCamera.clearFlags=CameraClearFlags.SolidColor;backgroundCamera.backgroundColor=reviewCamera.backgroundColor;backgroundCamera.cullingMask=0;backgroundCamera.GetUniversalAdditionalCameraData().SetRenderer(-1);
   int[] layers=Enumerable.Range(8,24).Reverse().Where(i=>string.IsNullOrEmpty(LayerMask.LayerToName(i))).Take(2).ToArray();
   if(layers.Length!=2)throw new InvalidOperationException("Two unused review layers are required for isolated thumbnails.");
   thumbnailCameras=new Camera[2];thumbnails=new RenderTexture[2,6];originalLayers.Clear();
   for(int i=0;i<2;i++)
   {
    var roots=new List<GameObject>{rest[i],source[i].gameObject,corrected[i].gameObject};if(repaired!=null&&repaired.Length>i&&repaired[i])roots.Add(repaired[i].gameObject);if(repairedRest!=null&&repairedRest.Length>i&&repairedRest[i])roots.Add(repairedRest[i]);
    foreach(var root in roots)foreach(var t in root.GetComponentsInChildren<Transform>(true)){originalLayers[t.gameObject]=t.gameObject.layer;t.gameObject.layer=layers[i];}
    var camera=new GameObject("Fixed base thumbnails "+i,typeof(Camera)).GetComponent<Camera>();camera.gameObject.hideFlags=HideFlags.DontSave;camera.enabled=false;camera.cullingMask=1<<layers[i];camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=reviewCamera.backgroundColor;camera.orthographic=true;camera.orthographicSize=1.2f;camera.nearClipPlane=.01f;camera.farClipPlane=20;camera.allowHDR=false;camera.allowMSAA=false;camera.GetUniversalAdditionalCameraData().SetRenderer(-1);camera.GetUniversalAdditionalCameraData().renderShadows=false;thumbnailCameras[i]=camera;
    for(int j=0;j<6;j++){var rt=new RenderTexture(192,256,16){name="Base view "+i+" "+j};rt.Create();thumbnails[i,j]=rt;}
   }
  }
  public void RenderThumbnails(bool force=false)
  {
   if(thumbnailCameras==null||(!force&&Time.unscaledTime<nextThumbnailTime))return;
   nextThumbnailTime=Time.unscaledTime+.1f;
   for(int i=0;i<2;i++)
   {
    var camera=thumbnailCameras[i];var center=anchors[i]+Vector3.up*(Orionis.Scale.GameScale.ReferenceHeight/2);var rotation=pivots[i].rotation;
    for(int j=0;j<6;j++)
    {
     var direction=rotation*viewDirections[j];var up=rotation*(j==4?Vector3.forward:Vector3.up);camera.transform.SetPositionAndRotation(center+direction*5,Quaternion.LookRotation(-direction,up));camera.targetTexture=thumbnails[i,j];camera.Render();
    }
    camera.targetTexture=null;
   }
  }
  void DrawThumbnails(Rect panel,int actor,string label)
  {
   GUI.Box(panel,GUIContent.none);GUI.Label(new Rect(panel.x+5,panel.y+4,panel.width-10,22),label);
   float width=(panel.width-15)/2,height=Mathf.Min(width*4/3,Mathf.Max(35,(panel.height-90)/3-24));
   for(int i=0;i<6;i++)
   {
    var rect=new Rect(panel.x+5+(i%2)*(width+5),panel.y+30+(i/2)*(height+24),width,height);
    if(thumbnails!=null)GUI.DrawTexture(rect,thumbnails[actor,i],ScaleMode.ScaleToFit,false);
    if(GUI.Button(new Rect(rect.x,rect.yMax,width,21),viewLabels[i]))SetView(i);
    if(GUI.Button(rect,GUIContent.none,GUIStyle.none))SetView(i);
   }
   GUI.Label(new Rect(panel.x+5,panel.y+35+3*(height+24),panel.width-10,50),"Live fixed angles\nClick to jump main view");
  }
  void DisposeThumbnails()
  {
   if(reviewCamera)reviewCamera.rect=originalCameraRect;
   foreach(var pair in originalLayers)if(pair.Key)pair.Key.layer=pair.Value;originalLayers.Clear();
   if(thumbnailCameras!=null)foreach(var camera in thumbnailCameras)if(camera)Destroy(camera.gameObject);
   if(backgroundCamera)Destroy(backgroundCamera.gameObject);
   if(thumbnails!=null)foreach(var rt in thumbnails)if(rt){rt.Release();Destroy(rt);}
   thumbnailCameras=null;thumbnails=null;
  }
 }
}
