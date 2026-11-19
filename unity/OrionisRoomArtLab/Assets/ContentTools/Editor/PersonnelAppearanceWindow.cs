using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orionis.CharacterArt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using Debug=UnityEngine.Debug;
using Object=UnityEngine.Object;

namespace Orionis.Editor
{
    public sealed partial class PersonnelAppearanceWindow : EditorWindow
    {
        [Serializable] public sealed class SourceField{public string key,value;}
        [Serializable] public sealed class OriginalSource{public bool hasRecipe;public string status,file,pointer,portraitId,renderer,rendererFile,json,normalizedJson,nameSource,nameBuilder,browserNote;public SourceField[] fields;}
        [Serializable] public sealed class Person{public string kind,id,key,label,profile,presentation,mission,group;public OriginalSource source;}
        [Serializable] class Index{public Person[] units,npcs;}
        Index index;Person selected;CharacterLook look;JToken expected;CharacterAppearanceLibrary library;
        JObject presets,portraitCatalog,bindings;Texture2D atlas,customPortrait;byte[] pendingPortrait;
        Vector2 recordsScroll,controlsScroll;string search="",status="";int category,portraitMode;bool dirty;
        Vector2 sourceScroll;int detailsTab;bool resolvedSource;string inspectedPortraitId="";
        Scene previewScene;GameObject model;Camera camera;RenderTexture preview;float yaw=20,pitch=8,zoom=1.65f;
        const string Source="Assets/Toon_Soldiers/ToonSoldiers_2/prefabs/ToonSoldiers_infantry.prefab";
        static string Root=>ContentLabPaths.Root;
        [MenuItem("Orionis/Game Content Lab/Personnel/Open Personnel and NPC Appearances")]
        public static void Open(){var window=GetWindow<PersonnelAppearanceWindow>();if(!window.dirty)window.Reload();window.titleContent=new GUIContent("Personnel & NPC Appearances");window.minSize=new Vector2(1000,680);window.Show();}
        public static void RefreshAccessoryFits(){foreach(var window in Resources.FindObjectsOfTypeAll<PersonnelAppearanceWindow>()){window.RebuildPreview();window.Repaint();}}
        public static void OpenOriginalPortrait(string unitId)
        {
            Open();var window=GetWindow<PersonnelAppearanceWindow>();var person=window.index.units.Single(p=>p.id==unitId);
            if(!window.dirty){window.category=0;window.search="";window.selected=person;window.LoadSelected();}
            window.inspectedPortraitId=unitId;window.detailsTab=1;window.Repaint();
        }
        void OnEnable(){try{Reload();}catch(Exception e){status=e.Message;}}
        void OnDisable(){ClosePreview();if(atlas!=null)DestroyImmediate(atlas);if(customPortrait!=null)DestroyImmediate(customPortrait);}
        public static string RunNode(string command)
        {
            var start=new ProcessStartInfo("node","\""+Path.Combine(Root,"unity/tools/character-appearance-data.mjs")+"\" "+command){WorkingDirectory=Root,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardOutput=true,RedirectStandardError=true};
            using var process=Process.Start(start);string output=process.StandardOutput.ReadToEnd(),error=process.StandardError.ReadToEnd();process.WaitForExit();
            if(process.ExitCode!=0)throw new Exception(error.Trim());return output.Trim();
        }
        void Reload()
        {
            RunNode("index");index=JsonUtility.FromJson<Index>(File.ReadAllText(Path.Combine(Root,"artwork/personnel-configuration/records.json")));
            library=CharacterAppearanceLibrary.Load();presets=JObject.Parse(File.ReadAllText(Path.Combine(Root,"artwork/toon-soldiers-proof/profession-picks.json")));
            bindings=JObject.Parse(File.ReadAllText(Path.Combine(Root,"demos/shared/data/character-model-bindings.json")));
            portraitCatalog=JObject.Parse(File.ReadAllText(Path.Combine(Root,"unity/StargateOrionis/Assets/Orionis/Resources/OrionisArt/personnel-catalog.json")));
            if(atlas!=null)DestroyImmediate(atlas);atlas=new Texture2D(2,2);atlas.LoadImage(File.ReadAllBytes(Path.Combine(Root,"unity/StargateOrionis/Assets/Orionis/Resources/OrionisArt/personnel-profiles.png")));
            var key=selected?.key;selected=(category==0?index.units:index.npcs).FirstOrDefault(p=>p.key==key)??(category==0?index.units:index.npcs).FirstOrDefault();
            if(selected!=null)LoadSelected();status="Loaded shared game data.";
        }
        CharacterLook DefaultLook(Person person)
        {
            var binding=bindings[person.kind]?[person.id];string profileId=(string)binding?["profile"]??person.profile;
            var outfit=bindings["outfits"]?[profileId];
            var profile=presets["professions"].FirstOrDefault(p=>((string)p["label"]=="Medical"?"MEDIC":((string)p["label"]).ToUpperInvariant())==profileId);
            var result=new CharacterLook{head=(string)binding?["head"]??(string)profile?["head"]??"TS_Head_00_unequipped",body=(string)outfit?["body"]??(string)profile?["body"]??"TS_Body_07_unequipped",headPalette=(string)outfit?["palette"]??(string)profile?["palette"]??"",bodyPalette=(string)outfit?["palette"]??(string)profile?["palette"]??""};
            if(library?.Find(result.head)?.paletteCompatible==false)result.headPalette="";
            if(library?.Find(result.body)?.paletteCompatible==false)result.bodyPalette="";
            if(person.source?.hasRecipe==true){var original=JObject.Parse(person.source.normalizedJson);result.skinColor=(string)original["skinColor"]??"";result.bodyTint=(string)original["uniformColor"]??"#FFFFFFFF";result.hairColor=(string)original["hairColor"]??"";result.hair=(string)bindings["hairStyles"]?[(string)original["hairStyle"]??""]??"";}result.bareHead=(string)bindings["heads"]?[result.head]?["bareHead"]??"";return result;
        }
        void LoadSelected()
        {
            inspectedPortraitId="";sourceScroll=Vector2.zero;
            expected=CharacterAppearanceStore.Read()[selected.kind]?[selected.key]?.DeepClone();look=expected?.ToObject<CharacterLook>()??DefaultLook(selected);
            dirty=false;pendingPortrait=null;portraitMode=!string.IsNullOrEmpty(look.portraitImage)?2:!string.IsNullOrEmpty(look.portraitId)?1:0;
            if(customPortrait!=null){DestroyImmediate(customPortrait);customPortrait=null;}
            if(!string.IsNullOrEmpty(look.portraitImage)){
                string file=Path.Combine(Root,"artwork/personnel-configuration/portraits",look.portraitImage+".png");
                if(File.Exists(file)){customPortrait=new Texture2D(2,2);customPortrait.LoadImage(File.ReadAllBytes(file));}
            }
            RebuildPreview();
        }
        bool Leave()
        {
            if(!dirty)return true;int result=EditorUtility.DisplayDialogComplex("Unsaved appearance","Save changes before switching characters?","Save","Cancel","Discard");
            return result==0?Save():result==2;
        }
        bool Save()
        {
            try
            {
                CharacterAppearanceStore.Validate(look,library);
                var current=CharacterAppearanceStore.Read();if(!JToken.DeepEquals(current[selected.kind]?[selected.key],expected))throw new Exception("This character changed elsewhere. Reload before saving.");
                if(pendingPortrait!=null){string folder=Path.Combine(Root,"artwork/personnel-configuration/portraits");Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,look.portraitImage+".png"),pendingPortrait);}
                var saved=CharacterAppearanceStore.Save(CharacterAppearanceStore.DataPath,selected.kind,selected.key,expected,look);expected=saved[selected.kind][selected.key].DeepClone();dirty=false;pendingPortrait=null;
                try{RunNode("stage");status="Saved to shared game data. The game reads this appearance on its next launch.";}
                catch(Exception e){status="Shared appearance saved; game projection needs attention: "+e.Message;}
                return true;
            }
            catch(Exception e){status=e.Message;return false;}
        }
        void ResetRecord()
        {
            var saved=CharacterAppearanceStore.Save(CharacterAppearanceStore.DataPath,selected.kind,selected.key,expected,null);expected=null;
            RunNode("stage");LoadSelected();status="Restored the game's default appearance.";
        }
        void OnGUI()
        {
            try{Draw();}
            catch(ExitGUIException){throw;}
            catch(Exception e){status=e.Message;EditorGUILayout.HelpBox(status,MessageType.Error);}
            hasUnsavedChanges=dirty;saveChangesMessage="Save this character's appearance to game data?";
        }
        public override void SaveChanges(){if(Save())base.SaveChanges();}
        public override void DiscardChanges(){dirty=false;base.DiscardChanges();}
        void Draw()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("Personnel & NPC appearance",EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();if(GUILayout.Button("Reload game data",EditorStyles.toolbarButton)&&Leave())Reload();
            using(new EditorGUI.DisabledScope(selected==null||library==null)){if(GUILayout.Button("Save to game data",EditorStyles.toolbarButton))Save();}
            EditorGUILayout.EndHorizontal();
            if(library==null){EditorGUILayout.HelpBox("Prepare the appearance library to use the existing character parts.",MessageType.Info);if(GUILayout.Button("Refresh prepared assets")){RunNode("stage-content");AssetDatabase.Refresh();Reload();}return;}
            if(index==null){if(GUILayout.Button("Load records"))Reload();return;}
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(255));
            int next=GUILayout.Toolbar(category,new[]{"Personnel","NPCs"});if(next!=category&&Leave()){category=next;selected=(category==0?index.units:index.npcs).FirstOrDefault();if(selected!=null)LoadSelected();}
            search=EditorGUILayout.TextField(search,EditorStyles.toolbarSearchField);
            recordsScroll=EditorGUILayout.BeginScrollView(recordsScroll);
            foreach(var person in (category==0?index.units:index.npcs).Where(p=>(p.label+" "+p.group+" "+p.id).IndexOf(search,StringComparison.OrdinalIgnoreCase)>=0))
                if(GUILayout.Toggle(selected?.key==person.key,person.label+"\n"+person.group,"Button",GUILayout.Height(43))&&selected?.key!=person.key&&Leave()){selected=person;LoadSelected();}
            EditorGUILayout.EndScrollView();EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical();
            if(selected!=null)
            {
                GUILayout.Label(selected.label+(dirty?" *":""),EditorStyles.boldLabel);GUILayout.Label(selected.group+" · "+selected.id+(string.IsNullOrEmpty(selected.presentation)?"":" · "+selected.presentation),EditorStyles.miniLabel);
                var rect=GUILayoutUtility.GetRect(250,10000,300,10000,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
                if(Event.current.type==EventType.Repaint&&camera!=null){Render(Mathf.Max(256,(int)rect.width),Mathf.Max(256,(int)rect.height),false);GUI.DrawTexture(rect,preview,ScaleMode.StretchToFill);}
                var e=Event.current;if(rect.Contains(e.mousePosition)){
                    if(e.type==EventType.MouseDrag&&e.button==0){yaw+=e.delta.x*.5f;pitch=Mathf.Clamp(pitch+e.delta.y*.5f,-35,65);e.Use();Repaint();}
                    if(e.type==EventType.ScrollWheel){zoom=Mathf.Clamp(zoom+e.delta.y*.08f,.5f,2.8f);e.Use();Repaint();}
                    if(e.type==EventType.MouseDown&&e.button==0)e.Use();
                }
                GUILayout.Label("Drag to turn · scroll to zoom",EditorStyles.centeredGreyMiniLabel);
                if(GUILayout.Button("Reset view")){yaw=20;pitch=8;zoom=1.65f;Repaint();}
            }
            EditorGUILayout.EndVertical();
            EditorGUILayout.BeginVertical(GUILayout.Width(315));controlsScroll=EditorGUILayout.BeginScrollView(controlsScroll);
            if(look!=null)
            {
                detailsTab=GUILayout.Toolbar(detailsTab,new[]{"Appearance","Original data"});GUILayout.Space(10);
                if(detailsTab==0)
                {
                EditorGUI.BeginChangeCheck();
                GUILayout.Label("Skin",EditorStyles.boldLabel);
                bool useSkin=!string.IsNullOrEmpty(look.skinColor),setSkin=EditorGUILayout.ToggleLeft("Set skin tone",useSkin);
                if(setSkin){ColorUtility.TryParseHtmlString(useSkin?look.skinColor:"#DDA87FFF",out var skin);skin=EditorGUILayout.ColorField(new GUIContent("Skin tone"),skin,true,false,false);look.skinColor="#"+ColorUtility.ToHtmlStringRGBA(skin);}else look.skinColor="";
                if(selected.source?.hasRecipe==true&&GUILayout.Button("Use original skin and uniform colors")){var original=JObject.Parse(selected.source.normalizedJson);look.skinColor=(string)original["skinColor"];look.bodyTint=(string)original["uniformColor"];look.bodyPrimaryColor=look.bodySecondaryColor="";GUI.changed=true;}
                GUILayout.Space(8);
                GUILayout.Label("Head",EditorStyles.boldLabel);PartControls("head");
                GUILayout.Space(10);GUILayout.Label("Body",EditorStyles.boldLabel);PartControls("body");
                AccessoryControls();
                if(EditorGUI.EndChangeCheck()){dirty=true;RebuildPreview();}
                GUILayout.Space(15);GUILayout.Label("Profile picture",EditorStyles.boldLabel);
                int mode=GUILayout.Toolbar(portraitMode,new[]{"Default","Existing","Image"});
                if(mode!=portraitMode){portraitMode=mode;look.portraitId=look.portraitImage="";pendingPortrait=null;dirty=true;}
                if(portraitMode==1){var people=index.units;int choice=Array.FindIndex(people,p=>p.id==look.portraitId);int picked=EditorGUILayout.Popup(Mathf.Max(0,choice),people.Select(p=>p.label).ToArray());if(choice!=picked){look.portraitId=people[picked].id;dirty=true;}}
                if(portraitMode==2){if(GUILayout.Button("Choose PNG or JPEG…"))ImportPortrait();if(GUILayout.Button("Capture standard portrait"))CapturePortrait();}
                DrawPortrait();
                if(!string.IsNullOrEmpty(look.portraitId)&&GUILayout.Button("View this portrait's source")){inspectedPortraitId=look.portraitId;detailsTab=1;}
                }
                else DrawOriginalSource();
                GUILayout.Space(15);using(new EditorGUI.DisabledScope(!dirty)){if(GUILayout.Button("Save to game data",GUILayout.Height(30)))Save();if(GUILayout.Button("Discard changes"))LoadSelected();}
                if(expected!=null&&GUILayout.Button("Restore default appearance"))ResetRecord();
                GUILayout.Space(12);EditorGUILayout.HelpBox("Appearance changes apply to the shared game definitions. Existing gameplay stats and campaign saves are preserved.",MessageType.None);
            }
            EditorGUILayout.EndScrollView();EditorGUILayout.EndVertical();EditorGUILayout.EndHorizontal();
            EditorGUILayout.HelpBox(status,MessageType.None);
        }
        void AccessoryControls()
        {
            GUILayout.Space(10);GUILayout.Label("Head accessories",EditorStyles.boldLabel);
            if(GUILayout.Button("Open General Art Lab for accessory fitting"))ContentLabPaths.OpenGeneral();
            bool helmOn=look.helmetState!="off";
            look.helmetState=EditorGUILayout.Toggle("Helm on",helmOn)?"on":"off";
            var bareHeads=library.parts.Where(p=>p.kind=="head").ToArray();
            var bareIds=new[]{""}.Concat(bareHeads.Select(p=>p.id)).ToArray();
            int bareIndex=Array.IndexOf(bareIds,look.bareHead??"");
            look.bareHead=bareIds[EditorGUILayout.Popup("Head with helm off",Mathf.Max(0,bareIndex),new[]{"Same head"}.Concat(bareHeads.Select(p=>p.id)).ToArray())];
            EditorGUILayout.HelpBox("Portraits use helm off. This state controls appearance only; it does not unequip an item.",MessageType.None);

            if(library.accessories==null){EditorGUILayout.HelpBox("Rebuild the appearance library to enable accessories.",MessageType.Info);return;}
            EditorGUILayout.HelpBox("Candidate fits: scalp, ear, strap and visor clearance still needs review. Choices are saved for this person only.",MessageType.Info);
            if(look.head.StartsWith("TS_",StringComparison.Ordinal)&&look.head!="TS_Head_00_unequipped")
            {
                EditorGUILayout.HelpBox("This original head includes fixed equipment that may overlap added hair. A plain native head is available for hairstyle/portrait work.",MessageType.Info);
                if(GUILayout.Button("Use plain native head")){look.head="TS_Head_00_unequipped";look.bareHead="";GUI.changed=true;}
            }
            for(int i=0;i<CharacterAccessoryLibrary.Fields.Length;i++)
            {
                string field=CharacterAccessoryLibrary.Fields[i],id=CharacterAccessoryLibrary.Get(look,field)??"";var entries=library.accessories.parts.Where(p=>p.field==field).ToArray();
                var ids=new[]{""}.Concat(entries.Select(p=>p.id)).ToList();var labels=new[]{"None"}.Concat(entries.Select(p=>p.label)).ToList();
                if(!ids.Contains(id)){ids.Add(id);labels.Add("Unavailable: "+id);}int selectedIndex=ids.IndexOf(id);int picked=EditorGUILayout.Popup(CharacterAccessoryLibrary.Labels[i],selectedIndex,labels.ToArray());if(picked!=selectedIndex)CharacterAccessoryLibrary.Set(look,field,ids[picked]);
            }
            bool old=!string.IsNullOrEmpty(look.hairColor),enabled=EditorGUILayout.ToggleLeft("Set hair / beard color",old);
            if(enabled){ColorUtility.TryParseHtmlString(old?look.hairColor:"#64412B",out var color);color=EditorGUILayout.ColorField(new GUIContent("Hair / beard"),color,true,false,false);look.hairColor="#"+ColorUtility.ToHtmlStringRGBA(color);}else look.hairColor="";
            if(GUILayout.Button("Remove all head accessories")){foreach(string field in CharacterAccessoryLibrary.Fields)CharacterAccessoryLibrary.Set(look,field,"");GUI.changed=true;}
            if(selected.source?.hasRecipe==true&&GUILayout.Button("Use original hairstyle and hair color")){var original=JObject.Parse(selected.source.normalizedJson);look.hair=(string)bindings["hairStyles"]?[(string)original["hairStyle"]??""]??"";look.hairColor=(string)original["hairColor"]??"";GUI.changed=true;}
        }
        void PartControls(string kind)
        {
            var parts=library.parts.Where(p=>p.kind==kind).ToArray();string id=kind=="head"?look.head:look.body;
            int current=Array.FindIndex(parts,p=>p.id==id);int next=EditorGUILayout.Popup("Part",Mathf.Max(0,current),parts.Select(p=>p.id.Replace("Generated_","New · ").Replace("TS_","").Replace('_',' ')).ToArray());
            if(current!=next){if(kind=="head"){look.head=parts[next].id;look.headPalette="";look.bareHead=(string)bindings["heads"]?[look.head]?["bareHead"]??"";}else{look.body=parts[next].id;look.bodyPalette="";}}
            var part=parts[next];string palette=kind=="head"?look.headPalette:look.bodyPalette;
            var options=new[]{""}.Concat(library.palettes.Select(p=>p.id)).ToArray();
            using(new EditorGUI.DisabledScope(!part.paletteCompatible)){
                int picked=EditorGUILayout.Popup("Colors",Mathf.Max(0,Array.IndexOf(options,palette)),options.Select(s=>s==""?"Original colors":s).ToArray());
                if(kind=="head")look.headPalette=options[picked];else look.bodyPalette=options[picked];
            }
            if(kind=="head"){
                ColorUtility.TryParseHtmlString(look.headTint,out var tint);tint=EditorGUILayout.ColorField(new GUIContent("Headgear tint"),tint,true,false,false);
                look.headTint="#"+ColorUtility.ToHtmlStringRGBA(tint);
            }else{
                ColorUtility.TryParseHtmlString(look.bodyTint,out var primary);
                var secondary=part.materials.First().GetColor("_SecondaryReference");
                look.bodyPrimaryColor=ClothingColor("Primary clothing",look.bodyPrimaryColor,primary);
                look.bodySecondaryColor=ClothingColor("Secondary clothing",look.bodySecondaryColor,secondary);
                EditorGUILayout.HelpBox("Primary changes the main uniform surface. Secondary changes contrasting panels, armor or trim. Unchecked channels keep the existing uniform tint.",MessageType.None);
            }
        }
        static string ClothingColor(string label,string stored,Color fallback)
        {
            bool enabled=EditorGUILayout.ToggleLeft("Set "+label.ToLowerInvariant(),!string.IsNullOrEmpty(stored));
            if(!string.IsNullOrEmpty(stored))ColorUtility.TryParseHtmlString(stored,out fallback);
            using(new EditorGUI.DisabledScope(!enabled))fallback=EditorGUILayout.ColorField(new GUIContent(label),fallback,true,false,false);
            return enabled?"#"+ColorUtility.ToHtmlStringRGBA(fallback):"";
        }
        void DrawOriginalSource()
        {
            var person=string.IsNullOrEmpty(inspectedPortraitId)?selected:index.units.FirstOrDefault(p=>p.id==inspectedPortraitId)??selected;
            var source=person.source;if(source==null){EditorGUILayout.HelpBox("No source metadata is available. Reload game data.",MessageType.Info);return;}
            GUILayout.Label(person.label+" · "+person.id,EditorStyles.boldLabel);
            if(person!=selected&&GUILayout.Button("Show selected character's original data"))inspectedPortraitId="";
            EditorGUILayout.HelpBox(source.status,MessageType.None);
            if(source.hasRecipe)
            {
                DrawAtlasPortrait(source.portraitId);
                EditorGUILayout.HelpBox("These are the simulator's 2D portrait parts and colors. The 3D model parts are assigned separately.",MessageType.None);
                foreach(var field in source.fields??Array.Empty<SourceField>())
                {
                    EditorGUILayout.BeginHorizontal();GUILayout.Label(ObjectNames.NicifyVariableName(field.key),GUILayout.Width(116));
                    if(field.value.StartsWith("#")&&ColorUtility.TryParseHtmlString(field.value,out var color))using(new EditorGUI.DisabledScope(true)){EditorGUILayout.ColorField(GUIContent.none,color,false,false,false,GUILayout.Width(32));}
                    EditorGUILayout.SelectableLabel(field.value,GUILayout.Height(18));EditorGUILayout.EndHorizontal();
                }
            }
            GUILayout.Space(8);GUILayout.Label("Source file",EditorStyles.boldLabel);GUILayout.Label(source.file,EditorStyles.wordWrappedMiniLabel);GUILayout.Label(source.pointer,EditorStyles.wordWrappedMiniLabel);
            GUILayout.Label("Renderer: "+source.renderer,EditorStyles.miniLabel);GUILayout.Label(source.rendererFile,EditorStyles.wordWrappedMiniLabel);
            if(!string.IsNullOrEmpty(source.nameBuilder)){GUILayout.Label("Name source: "+source.nameSource,EditorStyles.wordWrappedMiniLabel);GUILayout.Label(source.nameBuilder,EditorStyles.wordWrappedMiniLabel);}
            if(source.hasRecipe)resolvedSource=EditorGUILayout.ToggleLeft("Resolved values (including defaults)",resolvedSource);
            string json=resolvedSource&&source.hasRecipe?source.normalizedJson:source.json;
            EditorGUILayout.BeginHorizontal();if(GUILayout.Button("Copy JSON"))GUIUtility.systemCopyBuffer=json;if(GUILayout.Button("Show source file"))EditorUtility.RevealInFinder(Path.Combine(Root,source.file));EditorGUILayout.EndHorizontal();
            sourceScroll=EditorGUILayout.BeginScrollView(sourceScroll,GUILayout.Height(220));EditorGUILayout.SelectableLabel(json,EditorStyles.textArea,GUILayout.Height(Mathf.Max(220,EditorStyles.textArea.CalcHeight(new GUIContent(json),270))));EditorGUILayout.EndScrollView();
            EditorGUILayout.HelpBox(source.browserNote,MessageType.None);
        }
        void DrawAtlasPortrait(string id)
        {
            Rect rect=GUILayoutUtility.GetRect(160,160,GUILayout.ExpandWidth(false));var frame=portraitCatalog?["portraits"]?[id??""];
            if(frame==null){GUI.Label(rect,"No exported portrait frame",EditorStyles.centeredGreyMiniLabel);return;}
            float width=rect.height*(float)frame["width"]/(float)frame["height"];rect.x+=(rect.width-width)/2;rect.width=width;
            GUI.DrawTextureWithTexCoords(rect,atlas,new Rect((float)frame["x"]/atlas.width,1-((float)frame["y"]+(float)frame["height"])/atlas.height,(float)frame["width"]/atlas.width,(float)frame["height"]/atlas.height));
        }
        void ImportPortrait()
        {
            string file=EditorUtility.OpenFilePanelWithFilters("Choose profile picture","",new[]{"Images","png,jpg,jpeg"});if(file=="")return;
            var texture=new Texture2D(2,2);if(!texture.LoadImage(File.ReadAllBytes(file))){DestroyImmediate(texture);throw new Exception("Could not load the picture.");}SetPortrait(texture);
        }
        void SetPortrait(Texture2D texture)
        {
            if(customPortrait!=null)DestroyImmediate(customPortrait);customPortrait=texture;pendingPortrait=texture.EncodeToPNG();
            using var sha=SHA256.Create();look.portraitImage="portrait-"+BitConverter.ToString(sha.ComputeHash(pendingPortrait)).Replace("-","").ToLowerInvariant().Substring(0,24);
            look.portraitId="";portraitMode=2;dirty=true;
        }
        void DrawPortrait()
        {
            Rect rect=GUILayoutUtility.GetRect(160,160,GUILayout.ExpandWidth(false));
            if(portraitMode==2&&customPortrait!=null){GUI.DrawTexture(rect,customPortrait,ScaleMode.ScaleToFit);return;}
            string id=portraitMode==1?look.portraitId:selected.kind=="units"?selected.id:null;
            var frame=portraitCatalog?["portraits"]?[id??""];
            if(frame!=null)GUI.DrawTextureWithTexCoords(rect,atlas,new Rect((float)frame["x"]/atlas.width,1-((float)frame["y"]+(float)frame["height"])/atlas.height,(float)frame["width"]/atlas.width,(float)frame["height"]/atlas.height));
            else GUI.Label(rect,"Game-assigned portrait",EditorStyles.centeredGreyMiniLabel);
        }
        void RebuildPreview()
        {
            ClosePreview();if(library==null||look==null)return;
            previewScene=EditorSceneManager.NewPreviewScene();
            model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Source),previewScene);
            model.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);model.transform.localScale*=Orionis.Scale.GameScale.ToonModelScale;var animator=model.GetComponentInChildren<Animator>();animator.runtimeAnimatorController=null;animator.enabled=false;
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))renderer.enabled=false;
            library.Apply(model,look);Orionis.PropArt.PropPaint.Apply(model);foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=28;
            var obj=new GameObject("Personnel preview camera");SceneManager.MoveGameObjectToScene(obj,previewScene);camera=obj.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.075f,.09f,.115f);camera.nearClipPlane=.01f;camera.farClipPlane=30;camera.cullingMask=1<<28;camera.overrideSceneCullingMask=EditorSceneManager.GetSceneCullingMask(previewScene);camera.GetUniversalAdditionalCameraData().renderPostProcessing=false;
            foreach(var angle in new[]{new Vector3(30,-145,0),new Vector3(15,35,0)}){var light=new GameObject("Personnel preview light");SceneManager.MoveGameObjectToScene(light,previewScene);var component=light.AddComponent<Light>();component.type=LightType.Directional;component.intensity=angle.x==30?.9f:.4f;component.cullingMask=1<<28;light.transform.rotation=Quaternion.Euler(angle);}
            Repaint();
        }
        void Render(int width,int height,bool portrait,bool standardPortrait=false)
        {
            if(preview==null||preview.width!=width||preview.height!=height){if(preview!=null){preview.Release();DestroyImmediate(preview);}preview=new RenderTexture(width,height,24);preview.Create();}
            Vector3 center=standardPortrait?new Vector3(0,2.34f,0):portrait?new Vector3(0,2.27f,0):new Vector3(0,1.32f,0);
            center*=Orionis.Scale.GameScale.ToonModelScale;
            var direction=Quaternion.Euler(portrait?0:-pitch,standardPortrait?25:yaw,0)*Vector3.forward;camera.transform.position=center+direction*8;camera.transform.LookAt(center);camera.orthographicSize=(standardPortrait?.55f:portrait?.49f:zoom)*Orionis.Scale.GameScale.ToonModelScale;
            camera.targetTexture=preview;camera.aspect=(float)width/height;camera.Render();camera.targetTexture=null;
        }
        void CapturePortrait()
        {
            var originalLook=look;Texture2D texture=null;
            try
            {
                look=CharacterAppearanceLibrary.WithoutHelmet(originalLook);RebuildPreview();Render(512,512,true,true);
                var active=RenderTexture.active;RenderTexture.active=preview;
                try{texture=new Texture2D(512,512,TextureFormat.RGBA32,false);texture.ReadPixels(new Rect(0,0,512,512),0,0);texture.Apply();}
                finally{RenderTexture.active=active;}
            }
            finally{look=originalLook;RebuildPreview();}
            SetPortrait(texture);Repaint();
        }
        void ClosePreview(){if(preview!=null){preview.Release();DestroyImmediate(preview);preview=null;}if(previewScene.IsValid())EditorSceneManager.ClosePreviewScene(previewScene);camera=null;model=null;}
        public static void CaptureSavedAccessory(CharacterLook value,string filename="saved-personnel-accessories.png",bool standardPortrait=false)
        {
            var window=CreateInstance<PersonnelAppearanceWindow>();
            try
            {
                window.look=standardPortrait?CharacterAppearanceLibrary.WithoutHelmet(value):value;window.yaw=35;window.RebuildPreview();window.Render(640,640,true,standardPortrait);var previous=RenderTexture.active;RenderTexture.active=window.preview;
                try{var image=new Texture2D(640,640,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,640,640),0,0);image.Apply();File.WriteAllBytes(Path.Combine(ContentLabPaths.AccessoryEvidence,filename),image.EncodeToPNG());DestroyImmediate(image);}finally{RenderTexture.active=previous;}
            }
            finally{DestroyImmediate(window);}
        }
        public static void CaptureFitAngles(CharacterLook value,string prefix)
        {
            var window=CreateInstance<PersonnelAppearanceWindow>();
            try
            {
                window.look=value;window.RebuildPreview();foreach(var r in window.model.GetComponentsInChildren<Renderer>(true))if(r.name=="Configured body")r.enabled=false;
                window.Render(512,512,true);var center=new Vector3(0,2.36f,.035f);
                foreach(string view in new[]{"front","side","opposite","top"})
                {
                    var direction=view=="front"?Vector3.forward:view=="side"?Vector3.right:view=="opposite"?Vector3.left:Vector3.up;
                    window.camera.transform.position=center+direction*5;window.camera.transform.LookAt(center,view=="top"?Vector3.forward:Vector3.up);window.camera.orthographicSize=.43f;window.camera.aspect=1;window.camera.targetTexture=window.preview;window.camera.Render();window.camera.targetTexture=null;
                    var previous=RenderTexture.active;RenderTexture.active=window.preview;
                    try{var image=new Texture2D(512,512,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,512,512),0,0);image.Apply();File.WriteAllBytes(Path.Combine(ContentLabPaths.AccessoryEvidence,prefix+"-"+view+".png"),image.EncodeToPNG());DestroyImmediate(image);}finally{RenderTexture.active=previous;}
                }
            }
            finally{DestroyImmediate(window);}
        }
        public static void CaptureNeckAlignment(CharacterLook value,string prefix,bool bent)
        {
            var window=CreateInstance<PersonnelAppearanceWindow>();
            try{
                window.look=value;window.RebuildPreview();
                if(bent){var bone=window.model.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Bip001 Head");bone.rotation=Quaternion.AngleAxis(25,Vector3.right)*bone.rotation;}
                window.Render(512,512,true);var center=new Vector3(0,2.20f,.025f);
                foreach(string view in new[]{"front","side","quarter"}){
                    var direction=view=="front"?Vector3.forward:view=="side"?Vector3.right:new Vector3(.6f,0,.8f);
                    window.camera.transform.position=center+direction*5;window.camera.transform.LookAt(center);window.camera.orthographicSize=.39f;window.camera.aspect=1;window.camera.targetTexture=window.preview;window.camera.Render();window.camera.targetTexture=null;
                    var active=RenderTexture.active;RenderTexture.active=window.preview;
                    try{var png=new Texture2D(512,512,TextureFormat.RGB24,false);png.ReadPixels(new Rect(0,0,512,512),0,0);png.Apply();File.WriteAllBytes(prefix+"-"+view+".png",png.EncodeToPNG());DestroyImmediate(png);}finally{RenderTexture.active=active;}
                }
            }finally{DestroyImmediate(window);}
        }
        public static object VerifyHelmetPortrait()
        {
            var window=CreateInstance<PersonnelAppearanceWindow>();string original=CharacterAppearanceStore.Read().ToString();
            try
            {
                window.look=new CharacterLook{head="TS_Head_09_general",bareHead="TS_Head_00_unequipped",body="TS_Body_01_infantry",hair="accessory-03-bob-hair",hairColor="#b88752",headgear="headgear-01-combat-helmet",helmetState="on"};
                window.RebuildPreview();
                bool HeadIs(string id)=>window.model.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r=>r.enabled&&r.name=="Configured head"&&r.sharedMesh==window.library.Find(id).mesh);
                bool HasHelmet()=>window.model.GetComponentsInChildren<Transform>().Any(t=>t.name=="Configured accessory · headgear");
                if(!HeadIs(window.look.head)||!HasHelmet())throw new Exception("Helm-on preview lost equipped appearance.");
                window.look.helmetState="off";window.RebuildPreview();
                if(!HeadIs(window.look.bareHead)||HasHelmet())throw new Exception("Helm-off preview did not show bare counterpart.");
                window.look.helmetState="on";window.CapturePortrait();
                if(window.look.helmetState!="on"||window.look.head!="TS_Head_09_general"||window.look.headgear!="headgear-01-combat-helmet"||window.look.hair!="accessory-03-bob-hair"||!HeadIs(window.look.head)||!HasHelmet())throw new Exception("Portrait capture changed equipment or preview state.");
                if(window.pendingPortrait==null||window.pendingPortrait.Length<10000||string.IsNullOrEmpty(window.look.portraitImage)||!window.dirty)throw new Exception("Captured portrait did not remain a saveable draft.");
                if(CharacterAppearanceStore.Read().ToString()!=original)throw new Exception("Portrait draft wrote canonical data.");
                return new{passed=true,checks=4,helmetOn=true,helmetOff=true,captureRestoresEquipment=true,portraitDraftRetained=true,canonicalDataUnchanged=true};
            }
            finally{DestroyImmediate(window);}
        }
        public static object VerifyPreview()
        {
            var window=CreateInstance<PersonnelAppearanceWindow>();
            try
            {
                if(window.library==null)throw new Exception("Build the appearance library first.");
                foreach(var person in window.index.units.Concat(window.index.npcs))CharacterAppearanceStore.Validate(window.DefaultLook(person),window.library);
                var tabitha=window.index.units.Single(p=>p.label=="Tabitha Godfrey");
                var authored=JObject.Parse(File.ReadAllText(Path.Combine(Root,tabitha.source.file)))["units"][tabitha.id];
                if(tabitha.id!="unit-30"||!tabitha.source.hasRecipe||!JToken.DeepEquals(JToken.Parse(tabitha.source.json),authored)||tabitha.source.fields.Single(f=>f.key=="skinColor").value!="#8d5b3c")throw new Exception("Original Tabitha portrait provenance was lost.");
                if(window.index.npcs.Any(p=>p.source.hasRecipe))throw new Exception("NPC source recipes were inferred.");
                window.look=new CharacterLook{head="Generated_Head_01_Female",body="Generated_Body_01_Light_Field_Technician",bodyTint="#B3DDFFFF"};window.RebuildPreview();
                window.CapturePortrait();if(window.pendingPortrait.Length<10000||window.customPortrait.GetPixels32().Select(p=>(p.r<<16)|(p.g<<8)|p.b).Distinct().Count()<100)throw new Exception("Portrait capture is blank.");
                string output=Path.Combine(Root,"artwork/personnel-configuration");Directory.CreateDirectory(output);File.WriteAllBytes(Path.Combine(output,"portrait-preview.png"),window.pendingPortrait);
                window.Render(850,850,false);var active=RenderTexture.active;RenderTexture.active=window.preview;
                try{var texture=new Texture2D(850,850,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,850,850),0,0);texture.Apply();File.WriteAllBytes(Path.Combine(output,"character-preview.png"),texture.EncodeToPNG());DestroyImmediate(texture);}finally{RenderTexture.active=active;}
                return new{passed=true,personnel=window.index.units.Length,npcs=window.index.npcs.Length,allDefaultsAvailable=true,portraitCapture=true,originalPortraitSources=window.index.units.Count(p=>p.source.hasRecipe),tabithaSourceVerified=true};
            }
            finally{DestroyImmediate(window);}
        }
        public static object VerifySkinColors(bool allBodies=false,bool allHeads=false)
        {
            var window=CreateInstance<PersonnelAppearanceWindow>();var results=new System.Collections.Generic.List<object>();
            string output=Path.Combine(Root,"artwork/personnel-configuration/skin-color-pass");Directory.CreateDirectory(output);
            Texture2D Snapshot(string file,bool portrait=false)
            {
                int size=portrait?512:900;window.Render(size,size,portrait);var active=RenderTexture.active;RenderTexture.active=window.preview;
                try{var image=new Texture2D(size,size,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,size,size),0,0);image.Apply();if(file!=null)File.WriteAllBytes(Path.Combine(output,file),image.EncodeToPNG());return image;}
                finally{RenderTexture.active=active;}
            }
            try
            {
                var shader=Shader.Find("Orionis/Character Color Regions");
                var errors=ShaderUtil.GetShaderMessages(shader).Where(m=>m.severity.ToString()=="Error").Select(m=>m.message).ToArray();if(errors.Length>0)throw new Exception(string.Join("\n",errors));
                string[] bodies=allBodies?window.library.parts.Where(p=>p.kind=="body").Select(p=>p.id).ToArray():new[]{"TS_Body_01_infantry","TS_Body_07_unequipped","Generated_Body_01_Light_Field_Technician"};
                var pairs=allHeads?window.library.parts.Where(p=>p.kind=="head").Select(p=>new{body="TS_Body_07_unequipped",head=p.id}).ToArray():bodies.Select(b=>new{body=b,head=b.StartsWith("Generated_",StringComparison.Ordinal)?"Generated_Head_01_Female":"TS_Head_00_unequipped"}).ToArray();
                foreach(var pair in pairs)
                {
                    string body=pair.body;bool generated=body.StartsWith("Generated_",StringComparison.Ordinal);string prefix=allHeads?pair.head:body;
                    window.look=new CharacterLook{head=pair.head,body=body,bodyPalette=generated?"":"blue",headPalette=pair.head.StartsWith("TS_",StringComparison.Ordinal)?"blue":"",bodyTint="#3B4C57FF",skinColor="#8D5B3CFF"};window.yaw=0;window.pitch=0;window.zoom=1.65f;window.RebuildPreview();
                    var materials=window.model.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).SelectMany(r=>r.sharedMaterials).ToArray();
                    if(materials.Any(m=>!m.HasProperty("_SkinMask")))throw new Exception("Part has no separated color regions: "+body);
                    foreach(var material in materials)material.SetFloat("_DebugSkin",1);
                    var mask=Snapshot(prefix+"-mask.png");foreach(var material in materials)material.SetFloat("_DebugSkin",0);
                    var original=Snapshot(prefix+"-source-colors.png");
                    if(allHeads){var portrait=Snapshot(prefix+"-portrait.png",true);DestroyImmediate(portrait);}
                    var bodyMaterials=window.model.GetComponentsInChildren<Renderer>().Single(r=>r.name==(allHeads?"Configured head":"Configured body")).sharedMaterials;
                    foreach(var material in bodyMaterials)material.SetColor("_ClothingTint",new Color(.8f,.14f,.12f));
                    var changedClothes=Snapshot(prefix+"-red-clothes.png");
                    foreach(var material in materials){var lightSkin=new Color(240/255f,200/255f,168/255f);material.SetColor("_SkinColor",QualitySettings.activeColorSpace==ColorSpace.Linear?lightSkin.linear:lightSkin);}
                    var changedSkin=Snapshot(prefix+"-light-skin.png");
                    try
                    {
                        var mp=mask.GetPixels32();var a=original.GetPixels32();var b=changedClothes.GetPixels32();var c=changedSkin.GetPixels32();int skin=0,arms=0,clothes=0;float skinFromClothes=0,clothFromSkin=0,skinChange=0,clothChange=0;
                        for(int i=0;i<mp.Length;i++)
                        {
                            float Distance(Color32 p,Color32 q)=>Mathf.Max(Mathf.Abs(p.r-q.r),Mathf.Abs(p.g-q.g),Mathf.Abs(p.b-q.b))/255f;
                            if(mp[i].r>254&&mp[i].g>254&&mp[i].b>254){skin++;if(Mathf.Abs(i%900-450)>160)arms++;skinFromClothes=Mathf.Max(skinFromClothes,Distance(a[i],b[i]));skinChange+=Distance(b[i],c[i]);}
                            if(mp[i].r<1&&mp[i].g<1&&mp[i].b<1){clothes++;clothFromSkin=Mathf.Max(clothFromSkin,Distance(b[i],c[i]));clothChange+=Distance(a[i],b[i]);}
                        }
                        if(skin<100||clothes<100)throw new Exception("Missing skin/clothing pixels: "+body+" skin="+skin+" clothes="+clothes);
                        if(!allBodies&&!allHeads&&arms<100)throw new Exception("Pilot arm skin not covered: "+body);
                        if(skinFromClothes>2/255f||clothFromSkin>2/255f)throw new Exception("Color regions leak: "+body+" skin="+skinFromClothes+" clothes="+clothFromSkin);
                        // Bald heads may contain only skin and a few dark eye pixels;
                        // clothing response is covered by all 18 body checks.
                        if(skinChange/skin<.025f||(!allHeads&&clothChange/clothes<.02f))throw new Exception("Independent controls do not change their regions: "+prefix);
                        results.Add(new{body,head=pair.head,skinPixels=skin,armSkinPixels=arms,clothingPixels=clothes,maxSkinChangeFromClothing=skinFromClothes,maxClothingChangeFromSkin=clothFromSkin,meanSkinResponse=skinChange/skin,meanClothingResponse=clothChange/clothes});
                    }
                    finally{DestroyImmediate(mask);DestroyImmediate(original);DestroyImmediate(changedClothes);DestroyImmediate(changedSkin);}
                }
                var report=new{passed=true,bodies=allHeads?0:pairs.Length,heads=allHeads?pairs.Length:0,results=results.ToArray()};File.WriteAllText(Path.Combine(output,allHeads?"head-color-validation.json":allBodies?"all-body-color-validation.json":"pilot-color-validation.json"),JsonConvert.SerializeObject(report,Formatting.Indented)+"\n");return report;
            }
            finally{DestroyImmediate(window);}
        }
    }
}
