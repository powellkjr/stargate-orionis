using System;
using System.Linq;
using System.Collections.Generic;
using Orionis.PropArt;
using UnityEngine;

namespace Orionis.ArtLab
{
    [Serializable] public sealed class PreviewReferenceProp
    {
        public string label,path;
        public GameObject instance;
        public int reviewedEquipment;
        public Quaternion stageRotation;
    }
    // Local visual experiments only; never changes vendor materials or game equipment.
    public sealed class CharacterPartsPanel : MonoBehaviour
    {
        public GameActionPreview preview;
        public HeadAccessoryPreview headAccessories;
        public string[] bodies,heads;
        public GameObject[] backpacks,weapons;
        public Material[] colors;
        public PreviewReferenceProp[] referenceProps=Array.Empty<PreviewReferenceProp>();
        public GameObject candidateRoot;
        public GameObject[] candidateHeads=Array.Empty<GameObject>(),candidateBodies=Array.Empty<GameObject>();
        public string[] candidateBodyLabels=Array.Empty<string>();
        public int ReferenceIndex {get;private set;}
        public bool StagedPropVisible=>ReferenceIndex>0&&referenceProps[ReferenceIndex-1].reviewedEquipment==0;
        public bool open;
        public int BackpackIndex {get;private set;}
        public int WeaponIndex {get;private set;}
        public int BodyColor {get;private set;}
        public int HeadColor {get;private set;}
        Material[][] originals;
        Vector2 scroll;
        int tab;
        string referenceSearch="";
        float propYaw;
        readonly Dictionary<string,string> propPaint=new Dictionary<string,string>();
        readonly Dictionary<string,string> propAccent=new Dictionary<string,string>();
        string colorProp="";
        string editingProp="",paintInput="",accentInput="";
        readonly string[] tabs={"Body","Head","Backpack","Hand prop","Colors","Other props"};
        void Initialize()
        {
            if(originals==null)originals=preview.sourceRenderers.Select(r=>r.sharedMaterials).ToArray();
        }
        public void SelectBody(int index){preview.bodyName=bodies[index];ApplyColors();}
        public void SelectHead(int index){preview.headName=heads[index];ApplyColors();}
        public void SelectBackpack(int index){BackpackIndex=index;ApplyAttachments();}
        public void SelectWeapon(int index)
        {
            preview.SetEquipment(0);WeaponIndex=index;ApplyAttachments();
        }
        public void ClearWeapon(){WeaponIndex=ReferenceIndex=0;ApplyAttachments();}
        public void ClearCandidates()
        {
            foreach(var obj in candidateHeads.Concat(candidateBodies))obj.SetActive(false);
        }
        public void SelectCandidateHead(int index)
        {
            string name=index==0?"TS_Head_00_unequipped":heads.Single(n=>n.StartsWith("Generated_Head_"+index.ToString("00")+"_",StringComparison.Ordinal));
            SelectHead(Array.IndexOf(heads,name));
        }
        public void SelectCandidateBody(int index)
        {
            string name=index==0?"TS_Body_07_unequipped":bodies.Single(n=>n.StartsWith("Generated_Body_"+index.ToString("00")+"_",StringComparison.Ordinal));
            SelectBody(Array.IndexOf(bodies,name));
        }
        public void SelectReferenceProp(int index)
        {
            preview.SetEquipment(index==0?0:referenceProps[index-1].reviewedEquipment);
            ReferenceIndex=index;ApplyAttachments();SetPropRotation(0);
        }
        public void SetPropRotation(float yaw)
        {
            propYaw=yaw;if(!StagedPropVisible)return;
            var prop=referenceProps[ReferenceIndex-1];prop.instance.transform.rotation=Quaternion.Euler(0,yaw,0)*prop.stageRotation;
            var renderers=prop.instance.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;
            foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
            prop.instance.transform.position+=new Vector3(.85f-bounds.center.x,-bounds.min.y,-bounds.center.z);
        }
        public void SetColors(int body,int head){BodyColor=body;HeadColor=head;ApplyColors();}
        void ApplyColors()
        {
            Initialize();
            for(int i=0;i<preview.sourceRenderers.Length;i++)
            {
                var r=preview.sourceRenderers[i];
                int color=r.name.StartsWith("TS_Body_",StringComparison.Ordinal)?BodyColor:
                    r.name.StartsWith("TS_Head_",StringComparison.Ordinal)?HeadColor:0;
                r.sharedMaterials=color==0?originals[i]:originals[i].Select(_=>colors[color-1]).ToArray();
            }
        }
        public void ResetParts()
        {
            propPaint.Clear();propAccent.Clear();editingProp="";
            if(headAccessories!=null)headAccessories.Clear();
            ClearCandidates();BackpackIndex=WeaponIndex=BodyColor=HeadColor=ReferenceIndex=0;ApplyColors();ApplyAttachments();
        }
        public void ApplyProfession(PreviewProfession profile)
        {
            SelectBackpack(Array.FindIndex(backpacks,o=>o.name==profile.backpack)+1);
            int color=Array.FindIndex(colors,m=>m.name=="ToonSoldiers_"+profile.palette)+1;
            SetColors(color,color);
        }
        public void ApplyAttachments()
        {
            for(int i=0;i<backpacks.Length;i++)backpacks[i].SetActive(i+1==BackpackIndex);
            for(int i=0;i<weapons.Length;i++)weapons[i].SetActive(i+1==WeaponIndex);
            for(int i=0;i<referenceProps.Length;i++)
                if(referenceProps[i].reviewedEquipment==0)referenceProps[i].instance.SetActive(i+1==ReferenceIndex);
        }
        public void RestoreProfession(){preview.SelectProfession(preview.ProfessionIndex);}
        public void ApplyPropColors(GameObject root)
        {
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var entry=PaintEntry(renderer);
                if(entry==null)continue;
                propPaint.TryGetValue(entry.id,out var paint);
                propAccent.TryGetValue(entry.id,out var accent);
                PropPaint.Apply(renderer.gameObject,entry.id,paint,accent);
            }
        }
        static PropPaintEntry PaintEntry(Renderer renderer)
        {
            var filter=renderer.GetComponent<MeshFilter>();
            var mesh=filter?filter.sharedMesh:renderer is SkinnedMeshRenderer skin?skin.sharedMesh:null;
            return PropPaint.Entries.FirstOrDefault(entry=>entry.meshes!=null&&entry.meshes.Contains(mesh));
        }
        public void SetPropColor(string id,string paint,string accent)
        {
            propPaint[id]=paint;propAccent[id]=accent;
            ApplyPropColors(preview.actor.gameObject);
            foreach(var equipment in preview.equipment)if(equipment.activeSelf)ApplyPropColors(equipment);
            if(StagedPropVisible)ApplyPropColors(referenceProps[ReferenceIndex-1].instance);
        }
        void DrawPropColors()
        {
            var roots=new List<GameObject>{preview.actor.gameObject};
            roots.AddRange(preview.equipment.Where(item=>item.activeSelf));
            if(StagedPropVisible)roots.Add(referenceProps[ReferenceIndex-1].instance);
            var entries=roots.SelectMany(root=>root.GetComponentsInChildren<Renderer>())
                .Where(renderer=>renderer.enabled&&renderer.gameObject.activeInHierarchy)
                .Select(PaintEntry).Where(entry=>entry!=null).Distinct().ToArray();
            GUILayout.Label("Equipment and headwear paint",GUI.skin.box);
            if(entries.Length==0)GUILayout.Label("Select a recolorable backpack, tool or headwear item.");
            else
            {
                if(!entries.Any(entry=>entry.id==colorProp))colorProp=entries[0].id;
                foreach(var entry in entries)
                    if(GUILayout.Toggle(colorProp==entry.id,entry.id.Replace('_',' ').Replace('-',' '),GUI.skin.button))colorProp=entry.id;
                var selected=entries.First(entry=>entry.id==colorProp);
                var saved=PropPaint.Saved(colorProp);
                string paint=propPaint.TryGetValue(colorProp,out var local)?local:saved.paint;
                string accent=propAccent.TryGetValue(colorProp,out local)?local:saved.accent;
                if(editingProp!=colorProp){editingProp=colorProp;paintInput=paint;accentInput=accent;}
                string nextPaint=DrawPaintChannel("Paint / reservoir",paint,ref paintInput);
                string nextAccent=selected.accent?DrawPaintChannel("Accent trim",accent,ref accentInput):accent;
                if(nextPaint!=paint||nextAccent!=accent)SetPropColor(colorProp,nextPaint,nextAccent);
                if(GUILayout.Button("Original prop colors")){SetPropColor(colorProp,"","");paintInput=accentInput="";}
            }
#if UNITY_EDITOR
            if(GUILayout.Button("Open saved prop colors"))UnityEditor.EditorApplication.ExecuteMenuItem("Orionis/Art/Prop Color Lab");
#endif
        }
        static string DrawPaintChannel(string label,string current,ref string input)
        {
            GUILayout.Label(label+" hex");
            input=GUILayout.TextField(input??"");
            string result=string.IsNullOrEmpty(input)||ColorUtility.TryParseHtmlString(input,out _)?input:current;
            GUILayout.BeginHorizontal();
            string[] labels={"Orange","Blue","Green","White"},values={"#F25C14","#287BDA","#36895B","#D5D9DC"};
            for(int i=0;i<labels.Length;i++)if(GUILayout.Button(labels[i]))result=input=values[i];
            GUILayout.EndHorizontal();
            return result;
        }
        void OnGUI()
        {
            if(!open)return;
            float width=Mathf.Min(300,Screen.width*.3f);
            var rect=new Rect(Screen.width-width,0,width,Screen.height);
            GUI.DrawTexture(rect,Texture2D.blackTexture);
            GUILayout.BeginArea(new Rect(rect.x+8,8,width-16,Screen.height-16),GUI.skin.box);
            GUILayout.Label("CHARACTER PARTS",GUI.skin.box);
            if(GUILayout.Button("Close parts panel"))open=false;
            if(GUILayout.Button("Restore profession appearance"))RestoreProfession();
            tab=GUILayout.SelectionGrid(tab,tabs,2);
            var wrap=new GUIStyle(GUI.skin.label){wordWrap=true};
            if(tab==3)GUILayout.Label("Visual fit only. Current animation may not grip this prop correctly.",wrap);
            if(tab==4)GUILayout.Label("Supplied atlas variants. Body and head can use different colors.",wrap);
            if(tab==5)
            {
                GUILayout.Label("Reviewed tools attach to the hand; other props are scaled reference displays beside the actor.",wrap);
                GUILayout.Label("Find prop");referenceSearch=GUILayout.TextField(referenceSearch);
                if(StagedPropVisible){GUILayout.Label("Prop rotation");float rotation=GUILayout.HorizontalSlider(propYaw,0,360);if(rotation!=propYaw)SetPropRotation(rotation);}
            }
            if(tab==0||tab==1)GUILayout.Label("Heads and bodies mix independently. Generated parts use the shared rig and their own textures; close-up joint/grip polish remains under review.",wrap);
            scroll=GUILayout.BeginScrollView(scroll);
            if(tab==0)
            {
                GUILayout.Label("Rigged bodies",GUI.skin.box);
                Choose(bodies,preview.bodyName,SelectBody);
            }
            if(tab==1)
            {
                if(headAccessories!=null)headAccessories.DrawChoices();
                GUILayout.Label("Rigged heads",GUI.skin.box);
                Choose(heads,preview.headName,SelectHead);
            }
            if(tab==2)ChooseObjects(backpacks,BackpackIndex,SelectBackpack);
            if(tab==3)ChooseObjects(weapons,WeaponIndex,SelectWeapon);
            if(tab==4)
            {
                if(headAccessories!=null)headAccessories.DrawColors();
                DrawPropColors();
                var names=new[]{"Original"}.Concat(colors.Select(m=>m.name.Replace("ToonSoldiers_",""))).ToArray();
                GUILayout.Label("Body color");int b=GUILayout.SelectionGrid(BodyColor,names,2);
                GUILayout.Label("Head color");int h=GUILayout.SelectionGrid(HeadColor,names,2);
                if(b!=BodyColor||h!=HeadColor)SetColors(b,h);
            }
            if(tab==5)
            {
                if(GUILayout.Toggle(ReferenceIndex==0,"None",GUI.skin.button)&&ReferenceIndex!=0)SelectReferenceProp(0);
                for(int i=0;i<referenceProps.Length;i++)
                {
                    var prop=referenceProps[i];if(prop.label.IndexOf(referenceSearch,StringComparison.OrdinalIgnoreCase)<0)continue;
                    if(GUILayout.Toggle(ReferenceIndex==i+1,prop.label+(prop.reviewedEquipment>0?" · fitted":" · staged"),GUI.skin.button)&&ReferenceIndex!=i+1)SelectReferenceProp(i+1);
                }
            }
            GUILayout.EndScrollView();
            GUILayout.Label("Parts and colors are session experiments. Restore resets to the selected profession.",wrap);
            GUILayout.EndArea();
        }
        void Choose(string[] names,string selected,Action<int> select)
        {
            for(int i=0;i<names.Length;i++)
                if(GUILayout.Toggle(names[i]==selected,names[i].Replace("TS_Body_","").Replace("TS_Head_","").Replace("Generated_Body_","New body · ").Replace("Reweighted_Body_","Reweighted · ").Replace("Generated_Head_","New head · ").Replace('_',' '),GUI.skin.button)&&names[i]!=selected)select(i);
        }
        void ChooseObjects(GameObject[] objects,int selected,Action<int> select)
        {
            if(GUILayout.Toggle(selected==0,"None",GUI.skin.button)&&selected!=0)select(0);
            for(int i=0;i<objects.Length;i++)
                if(GUILayout.Toggle(selected==i+1,objects[i].name,GUI.skin.button)&&selected!=i+1)select(i+1);
        }
    }
}
