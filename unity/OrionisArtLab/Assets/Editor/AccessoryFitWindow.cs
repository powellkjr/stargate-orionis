using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.CharacterArt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Orionis.Editor
{
    public sealed class AccessoryFitWindow : EditorWindow
    {
        [SerializeField] string headId="Generated_Head_01_Female",partId="accessory-06-bun-hair";
        [SerializeField] int scope,tool;
        [SerializeField] CharacterAccessoryFit draft;
        [SerializeField] string loadedSignature,expectedJson="null";
        [SerializeField] bool loaded,showBody,showHead=true,wireframe;
        [SerializeField] float yaw=20,pitch=8,zoom=.43f,nudgeMillimeters=2;
        CharacterAppearanceLibrary library;
        CharacterAccessoryPart part;
        Scene scene;
        GameObject model;
        Transform manualTransform;
        Camera camera;
        RenderTexture texture;
        Vector3 pan;
        Vector2 controlsScroll;
        string status="";
        Rect lastViewport;
        bool Dirty => draft!=null&&JsonUtility.ToJson(draft)!=loadedSignature;
        const string Source="Assets/Toon_Soldiers/ToonSoldiers_2/prefabs/ToonSoldiers_infantry.prefab";

        [MenuItem("Orionis/General Art Lab/Characters/Open Accessory Fitting")]
        public static void Open()
        {
            var window=GetWindow<AccessoryFitWindow>();window.titleContent=new GUIContent("Accessory Fit Lab");
            window.minSize=new Vector2(1000,650);window.Show();
        }
        public static void OpenFor(string head,string accessory)
        {
            Open();var window=GetWindow<AccessoryFitWindow>();if(!window.Leave())return;
            if(window.library.parts.Any(part=>part.kind=="head"&&part.id==head))window.headId=head;
            if(window.library.accessories.parts.Any(part=>part.id==accessory))window.partId=accessory;
            window.scope=0;window.LoadDraft();window.Focus();
        }

        void OnEnable()
        {
            Undo.undoRedoPerformed+=UndoChanged;
            library=CharacterAppearanceLibrary.Load();
            if(library?.accessories==null)return;
            part=library.accessories.parts.FirstOrDefault(value=>value.id==partId)??library.accessories.parts.First();
            partId=part.id;
            if(!loaded)LoadDraft();else Rebuild();
        }
        void OnDisable(){Undo.undoRedoPerformed-=UndoChanged;ClosePreview();}
        void UndoChanged()
        {
            if(library?.accessories==null)return;
            part=library.accessories.parts.First(value=>value.id==partId);Rebuild();Repaint();
        }
        public override void SaveChanges(){if(SaveFit())base.SaveChanges();}
        public override void DiscardChanges(){LoadDraft();base.DiscardChanges();}

        void LoadDraft()
        {
            part=library.accessories.parts.First(value=>value.id==partId);
            string keyHead=scope==0?headId:"";
            var record=AccessoryFitStore.Record(partId,keyHead);
            var starting=record??(scope==0?AccessoryFitStore.Record(partId,""):null);
            draft=starting?.ToObject<CharacterAccessoryFit>()??new CharacterAccessoryFit{pivot=new Vector3(0,2.4f,.03f)};
            draft.id=partId;draft.head=keyHead;draft.field=part.field;draft.manual=true;
            expectedJson=record?.ToString(Newtonsoft.Json.Formatting.None)??"null";
            loadedSignature=JsonUtility.ToJson(draft);loaded=true;
            Rebuild();Repaint();
        }

        bool Leave()
        {
            if(!Dirty)return true;
            int answer=EditorUtility.DisplayDialogComplex("Unsaved accessory fit","Save this fit before switching?","Save","Cancel","Discard");
            return answer==0?SaveFit():answer==2;
        }

        bool SaveFit()
        {
            try{
                AccessoryFitStore.Save(draft,JToken.Parse(expectedJson));
                expectedJson=AccessoryFitStore.Record(partId,draft.head).ToString(Newtonsoft.Json.Formatting.None);
                loadedSignature=JsonUtility.ToJson(draft);
                AccessoryFitStore.ApplyToCatalogs();
                status="Saved fit. Personnel and GameActions now use this adjustment.";return true;
            }catch(Exception exception){status=exception.Message;return false;}
        }

        void Rebuild()
        {
            ClosePreview();if(library==null||draft==null)return;
            scene=EditorSceneManager.NewPreviewScene();
            model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Source),scene);
            foreach(var behaviour in model.GetComponentsInChildren<Behaviour>(true))behaviour.enabled=false;
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
            var previewLibrary=Instantiate(library);var accessories=Instantiate(library.accessories);
            try{
                // Preview the selected scope directly, including an unsaved draft.
                accessories.fits=AccessoryFitStore.LoadCombined().Where(fit=>!fit.manual||fit.id!=partId).Concat(new[]{draft}).ToArray();
                previewLibrary.accessories=accessories;
                var look=new CharacterLook{head=headId,body="TS_Body_01_infantry"};
                CharacterAccessoryLibrary.Set(look,part.field,partId);previewLibrary.Apply(model,look);
            }finally{DestroyImmediate(previewLibrary);DestroyImmediate(accessories);}
            foreach(var transform in model.GetComponentsInChildren<Transform>(true))transform.gameObject.layer=28;
            manualTransform=model.GetComponentsInChildren<Transform>(true).Single(transform=>transform.name=="Manual fit");
            var go=new GameObject("Accessory fit camera");SceneManager.MoveGameObjectToScene(go,scene);
            camera=go.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.nearClipPlane=.01f;camera.farClipPlane=20;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.075f,.09f,.115f);camera.cullingMask=1<<28;
            camera.overrideSceneCullingMask=EditorSceneManager.GetSceneCullingMask(scene);
            foreach(var angle in new[]{new Vector3(30,-145,0),new Vector3(15,35,0)}){
                var lightObject=new GameObject("Accessory fit light");SceneManager.MoveGameObjectToScene(lightObject,scene);
                var light=lightObject.AddComponent<Light>();light.type=LightType.Directional;light.intensity=angle.x==30?.9f:.4f;
                light.cullingMask=1<<28;lightObject.transform.rotation=Quaternion.Euler(angle);
            }
            ApplyVisibility();
        }

        void ApplyDraft(){if(manualTransform)CharacterAccessoryFitting.Place(manualTransform,draft);}
        void ApplyVisibility()
        {
            if(!model)return;
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true)){
                if(renderer.name=="Configured head")renderer.enabled=showHead;
                if(renderer.name=="Configured body")renderer.enabled=showBody;
            }
        }
        void ClosePreview()
        {
            if(texture){texture.Release();DestroyImmediate(texture);texture=null;}
            if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
            model=null;camera=null;manualTransform=null;
        }

        void OnGUI()
        {
            try{Draw();}
            catch(ExitGUIException){throw;}
            catch(Exception exception){status=exception.Message;EditorGUILayout.HelpBox(status,MessageType.Error);}
            hasUnsavedChanges=Dirty;saveChangesMessage="Save the manual accessory fit?";
        }

        void Draw()
        {
            if(library?.accessories==null){EditorGUILayout.HelpBox("Build the character appearance library first.",MessageType.Info);return;}
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("ACCESSORY FIT LAB",EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();
            if(GUILayout.Button("Save fit",EditorStyles.toolbarButton))SaveFit();
            if(GUILayout.Button("Reload saved",EditorStyles.toolbarButton)&&Leave())LoadDraft();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            var rect=GUILayoutUtility.GetRect(300,10000,500,10000,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
            if(Event.current.type==EventType.Layout&&lastViewport.width>0)rect=lastViewport;
            if(Event.current.type==EventType.Repaint)lastViewport=rect;
            DrawControls();EditorGUILayout.EndHorizontal();
            DrawViewport(rect);
        }

        void DrawControls()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(350));controlsScroll=EditorGUILayout.BeginScrollView(controlsScroll);
            var heads=library.parts.Where(value=>value.kind=="head").ToArray();
            int headIndex=Array.FindIndex(heads,value=>value.id==headId);
            int nextHead=EditorGUILayout.Popup("Reference head",Mathf.Max(0,headIndex),heads.Select(value=>value.id.Replace('_',' ')).ToArray());
            if(nextHead!=headIndex&&Leave()){headId=heads[nextHead].id;LoadDraft();}
            var parts=library.accessories.parts;
            int partIndex=Array.FindIndex(parts,value=>value.id==partId);
            int nextPart=EditorGUILayout.Popup("Accessory",partIndex,parts.Select(value=>value.label).ToArray());
            if(nextPart!=partIndex&&Leave()){partId=parts[nextPart].id;LoadDraft();}
            int nextScope=EditorGUILayout.Popup("Save for",scope,new[]{"This head + accessory","Accessory on all heads"});
            if(nextScope!=scope&&Leave()){scope=nextScope;LoadDraft();}
            if(scope==1&&AccessoryFitStore.Record(partId,headId)!=null)
                EditorGUILayout.HelpBox("This head has its own saved fit. Shared edits apply to heads without an individual fit.",MessageType.Info);
            EditorGUILayout.Space(8);
            tool=GUILayout.Toolbar(tool,new[]{"Move (W)","Rotate (E)","Scale (R)"});
            EditorGUI.BeginChangeCheck();
            bool automatic=EditorGUILayout.Toggle("Use automatic starting fit",!draft.replaceAutomatic);
            if(EditorGUI.EndChangeCheck()){
                Undo.RecordObject(this,"Change fitting baseline");draft.replaceAutomatic=!automatic;Rebuild();
            }
            var position=EditorGUILayout.Vector3Field("Offset in meters",draft.position);
            var rotation=EditorGUILayout.Vector3Field("Rotation in degrees",draft.rotation);
            var scale=EditorGUILayout.Vector3Field("Scale XYZ",draft.scale);
            float average=(scale.x+scale.y+scale.z)/3;
            float uniform=EditorGUILayout.FloatField("Uniform size",average);
            if(uniform>0&&Mathf.Abs(uniform-average)>.00001f)scale=average>.00001f?scale*(uniform/average):Vector3.one*uniform;
            var pivot=EditorGUILayout.Vector3Field("Adjustment pivot",draft.pivot);
            if(position!=draft.position||rotation!=draft.rotation||scale!=draft.scale||pivot!=draft.pivot){
                Undo.RecordObject(this,"Adjust accessory fit");draft.position=position;draft.rotation=rotation;
                draft.scale=Vector3.Max(scale,Vector3.one*.01f);draft.pivot=pivot;ApplyDraft();
            }
            nudgeMillimeters=EditorGUILayout.FloatField("Move step in mm",nudgeMillimeters);
            EditorGUILayout.BeginHorizontal();
            foreach(var axis in new[]{Vector3.right,Vector3.up,Vector3.forward}){
                string label=axis==Vector3.right?"X":axis==Vector3.up?"Y":"Z";
                if(GUILayout.Button(label+" −"))Nudge(-axis);
                if(GUILayout.Button(label+" +"))Nudge(axis);
            }
            EditorGUILayout.EndHorizontal();
            if(GUILayout.Button("Reset adjustment")){
                Undo.RecordObject(this,"Reset accessory fit");draft.position=draft.rotation=Vector3.zero;
                draft.scale=Vector3.one;ApplyDraft();
            }
            EditorGUILayout.HelpBox("X moves left/right, Y up/down, Z forward/back. Drag the gizmo axes. Right-drag or Alt-drag orbits; middle-drag pans; scroll zooms. Ctrl+Z undoes edits.",MessageType.None);
            EditorGUILayout.Space(8);GUILayout.Label("Views",EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Front"))Preset(0,0);
            if(GUILayout.Button("Back"))Preset(180,0);
            if(GUILayout.Button("¾"))Preset(25,8);
            EditorGUILayout.EndHorizontal();EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Left"))Preset(-90,0);
            if(GUILayout.Button("Right"))Preset(90,0);
            if(GUILayout.Button("Top"))Preset(0,90);
            EditorGUILayout.EndHorizontal();
            EditorGUI.BeginChangeCheck();showHead=EditorGUILayout.Toggle("Show head",showHead);
            showBody=EditorGUILayout.Toggle("Show body",showBody);
            if(EditorGUI.EndChangeCheck())ApplyVisibility();
            wireframe=EditorGUILayout.Toggle("Wireframe",wireframe);
            if(GUILayout.Button("Reset camera")){pan=Vector3.zero;zoom=.43f;Preset(20,8);}
            EditorGUILayout.HelpBox(Dirty?"Unsaved fit changes":"Ready to adjust",Dirty?MessageType.Warning:MessageType.None);
            if(!string.IsNullOrEmpty(status))EditorGUILayout.HelpBox(status,MessageType.Info);
            EditorGUILayout.EndScrollView();EditorGUILayout.EndVertical();
        }

        void Nudge(Vector3 axis){Undo.RecordObject(this,"Nudge accessory");draft.position+=axis*Mathf.Max(0,nudgeMillimeters)*.001f;ApplyDraft();}
        void Preset(float rotation,float elevation){yaw=rotation;pitch=elevation;Repaint();}

        void DrawViewport(Rect rect)
        {
            if(!camera)return;
            var center=(new Vector3(0,2.36f,.03f)+pan);
            var direction=Quaternion.Euler(-pitch,yaw,0)*Vector3.forward;
            camera.transform.position=center+direction*5;
            camera.transform.LookAt(center,Mathf.Abs(pitch)>89?Vector3.forward:Vector3.up);
            camera.orthographicSize=zoom;camera.aspect=rect.width/Mathf.Max(1,rect.height);
            if(Event.current.type==EventType.Repaint){
                int width=Mathf.Max(1,(int)rect.width),height=Mathf.Max(1,(int)rect.height);
                if(!texture||texture.width!=width||texture.height!=height){if(texture){texture.Release();DestroyImmediate(texture);}texture=new RenderTexture(width,height,24);texture.Create();}
                bool previousWireframe=GL.wireframe;camera.rect=new Rect(0,0,1,1);camera.targetTexture=texture;
                try{GL.wireframe=wireframe;camera.Render();}finally{GL.wireframe=previousWireframe;camera.targetTexture=null;}
                GUI.DrawTexture(rect,texture,ScaleMode.StretchToFill,false);
            }
            GUI.BeginGroup(rect);
            Handles.SetCamera(new Rect(0,0,rect.width,rect.height),camera);
            var anchor=draft.pivot+draft.position;var orientation=Quaternion.Euler(draft.rotation);
            EditorGUI.BeginChangeCheck();
            Vector3 position=draft.position,rotation=draft.rotation,scale=draft.scale;
            if(tool==0)position=Handles.PositionHandle(anchor,Quaternion.identity)-draft.pivot;
            if(tool==1)rotation=Handles.RotationHandle(orientation,anchor).eulerAngles;
            if(tool==2)scale=Handles.ScaleHandle(scale,anchor,orientation,HandleUtility.GetHandleSize(anchor)*.8f);
            if(EditorGUI.EndChangeCheck()){
                Undo.RecordObject(this,"Drag accessory gizmo");draft.position=position;draft.rotation=rotation;
                draft.scale=Vector3.Max(scale,Vector3.one*.01f);ApplyDraft();Repaint();
            }
            GUI.EndGroup();
            var input=Event.current;
            if(rect.Contains(input.mousePosition)){
                if(input.type==EventType.KeyDown){if(input.keyCode==KeyCode.W)tool=0;if(input.keyCode==KeyCode.E)tool=1;if(input.keyCode==KeyCode.R)tool=2;Repaint();}
                if(input.type==EventType.MouseDrag&&(input.button==1||input.alt)){
                    yaw+=input.delta.x*.4f;pitch=Mathf.Clamp(pitch+input.delta.y*.4f,-89.9f,89.9f);input.Use();Repaint();
                }
                if(input.type==EventType.MouseDrag&&input.button==2){pan+=(-camera.transform.right*input.delta.x+camera.transform.up*input.delta.y)*(zoom*2/Mathf.Max(1,rect.height));input.Use();Repaint();}
                if(input.type==EventType.ScrollWheel){zoom=Mathf.Clamp(zoom*Mathf.Exp(input.delta.y*.08f),.08f,2);input.Use();Repaint();}
            }
        }
    }
}
