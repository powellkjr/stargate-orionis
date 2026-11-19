using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Orionis.PropArt.Editor
{
    public sealed class PropColorWindow : EditorWindow
    {
        PropPaintEntry[] entries; int selected; bool usePaint,useAccent; Color paint=new Color(.95f,.36f,.08f),accent=new Color(.1f,.45f,.95f);
        Scene scene;GameObject model;Camera camera;RenderTexture texture;float yaw=35;string status;JToken expected;
        [MenuItem("Orionis/General Art Lab/Props/Open Recoloring")]
        public static void Open(){GetWindow<PropColorWindow>("General Prop Recoloring").Show();}
        void OnEnable(){minSize=new Vector2(620,600);PropPaint.Reload();entries=PropPaint.Entries;Load();}
        void OnDisable(){ClosePreview();}
        void ClosePreview(){if(texture){texture.Release();DestroyImmediate(texture);texture=null;}if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);model=null;camera=null;}
        void Load()
        {
            if(entries==null||entries.Length==0)return;selected=Mathf.Clamp(selected,0,entries.Length-1);
            var data=Read();expected=data["assets"]?[entries[selected].id]?.DeepClone();
            usePaint=ColorUtility.TryParseHtmlString((string)expected?["paint"],out var first);if(usePaint)paint=first;
            useAccent=ColorUtility.TryParseHtmlString((string)expected?["accent"],out var second);if(useAccent)accent=second;
            Rebuild();
        }
        static string DataPath=>Path.Combine(PropColorBuilder.Root,"demos/shared/data/prop-colors.json");
        static JObject Read()=>File.Exists(DataPath)?JObject.Parse(File.ReadAllText(DataPath)):new JObject{["version"]=1,["revision"]=0,["assets"]=new JObject()};
        void Rebuild()
        {
            ClosePreview();if(entries==null||entries.Length==0)return;
            scene=EditorSceneManager.NewPreviewScene();model=(GameObject)PrefabUtility.InstantiatePrefab(entries[selected].prefab,scene);
            string sourcePath=AssetDatabase.GetAssetPath(entries[selected].prefab);
            model.transform.localScale*=sourcePath.StartsWith("Assets/RoomArtLab/Art/",StringComparison.Ordinal)?Orionis.Scale.GameScale.FurnitureScale:Orionis.Scale.GameScale.ToonModelScale;
            foreach(var behavior in model.GetComponentsInChildren<Behaviour>(true))behavior.enabled=false;
            var renderers=model.GetComponentsInChildren<Renderer>(true);var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
            model.transform.position-=bounds.center;
            var go=new GameObject("Prop color preview camera");SceneManager.MoveGameObjectToScene(go,scene);camera=go.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;
            camera.orthographicSize=Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z)*.75f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.075f,.09f,.115f);camera.nearClipPlane=.01f;camera.farClipPlane=100;
            camera.overrideSceneCullingMask=EditorSceneManager.GetSceneCullingMask(scene);camera.cullingMask=1<<29;
            foreach(var node in model.GetComponentsInChildren<Transform>(true))node.gameObject.layer=29;
            foreach(var angle in new[]{new Vector3(35,-30,0),new Vector3(20,145,0)}){var lightObject=new GameObject("Prop preview light");SceneManager.MoveGameObjectToScene(lightObject,scene);var light=lightObject.AddComponent<Light>();light.type=LightType.Directional;light.intensity=.8f;light.cullingMask=1<<29;lightObject.transform.rotation=Quaternion.Euler(angle);}
            Apply();
        }
        void Apply(){if(model)PropPaint.Apply(model,entries[selected].id,usePaint?"#"+ColorUtility.ToHtmlStringRGB(paint):"",useAccent?"#"+ColorUtility.ToHtmlStringRGB(accent):"");Repaint();}
        void Save()
        {
            try{
                using var lease=new FileStream(DataPath+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None,1,FileOptions.DeleteOnClose);
                var data=Read();string id=entries[selected].id;if(!JToken.DeepEquals(data["assets"]?[id],expected))throw new Exception("This prop was changed elsewhere. Reload before saving.");
                data["assets"][id]=new JObject{["paint"]=usePaint?"#"+ColorUtility.ToHtmlStringRGB(paint):"",["accent"]=useAccent?"#"+ColorUtility.ToHtmlStringRGB(accent):""};data["revision"]=(int)data["revision"]+1;
                File.WriteAllText(DataPath+".tmp",data.ToString()+"\n");File.Replace(DataPath+".tmp",DataPath,null);expected=data["assets"][id].DeepClone();
                var start=new System.Diagnostics.ProcessStartInfo("node","\""+Path.Combine(PropColorBuilder.Root,"unity/tools/prop-colors-stage.mjs")+"\" settings"){WorkingDirectory=PropColorBuilder.Root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
                using var process=System.Diagnostics.Process.Start(start);string output=process.StandardOutput.ReadToEnd(),error=process.StandardError.ReadToEnd();process.WaitForExit();if(process.ExitCode!=0)throw new Exception(error);AssetDatabase.Refresh();status="Saved color choices. "+output;
            }catch(Exception e){status=e.Message;}
        }
        void OnGUI()
        {
            if(entries==null||entries.Length==0){EditorGUILayout.HelpBox("Build this lab's prop color catalog first.",MessageType.Info);return;}
            int next=EditorGUILayout.Popup("Prop",selected,entries.Select(e=>e.id.Replace('_',' ').Replace('-',' ')).ToArray());if(next!=selected){selected=next;Load();}
            EditorGUI.BeginChangeCheck();usePaint=EditorGUILayout.Toggle("Replace paint / reservoir",usePaint);using(new EditorGUI.DisabledScope(!usePaint))paint=EditorGUILayout.ColorField("Paint color",paint);
            if(entries[selected].accent){useAccent=EditorGUILayout.Toggle("Replace accent trim",useAccent);using(new EditorGUI.DisabledScope(!useAccent))accent=EditorGUILayout.ColorField("Accent color",accent);}
            EditorGUILayout.BeginHorizontal();foreach(var preset in new[]{("Orange","#F25C14"),("Blue","#287BDA"),("Green","#36895B"),("White","#D5D9DC")})if(GUILayout.Button(preset.Item1)){ColorUtility.TryParseHtmlString(preset.Item2,out paint);usePaint=true;Apply();}EditorGUILayout.EndHorizontal();
            if(EditorGUI.EndChangeCheck())Apply();yaw=EditorGUILayout.Slider("View rotation",yaw,-180,180);
            EditorGUILayout.BeginHorizontal();if(GUILayout.Button("Save color choices"))Save();if(GUILayout.Button("Original colors")){usePaint=useAccent=false;Apply();}if(GUILayout.Button("Reload saved"))Load();EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox("Only masked regions change. Original colors restores the preview; Save persists the choice. Equipment identity and other instances' explicit overrides stay separate.",MessageType.None);
            if(!string.IsNullOrEmpty(status))EditorGUILayout.LabelField(status,EditorStyles.wordWrappedLabel);
            var rect=GUILayoutUtility.GetRect(300,300,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
            if(Event.current.type==EventType.Repaint&&camera){int w=Mathf.Max(1,(int)rect.width),h=Mathf.Max(1,(int)rect.height);if(!texture||texture.width!=w||texture.height!=h){if(texture){texture.Release();DestroyImmediate(texture);}texture=new RenderTexture(w,h,24);texture.Create();}
                camera.transform.position=Quaternion.Euler(20,yaw,0)*Vector3.forward*(camera.orthographicSize*5+1);camera.transform.LookAt(Vector3.zero);camera.targetTexture=texture;camera.aspect=(float)w/h;camera.Render();camera.targetTexture=null;GUI.DrawTexture(rect,texture,ScaleMode.ScaleToFit,false);}
        }
    }
}
