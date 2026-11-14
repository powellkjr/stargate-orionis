using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace Orionis.ArtLab
{
    // Art Lab session choices only. MaterialPropertyBlocks never edit shared assets.
    public sealed class HeadAccessoryPreview : MonoBehaviour
    {
        public HeadAccessoryCatalog catalog;public GameActionPreview preview;public Matrix4x4 actorToHeadRest;
        public bool recolorHair;public Color hairColor=new Color(.23f,.12f,.065f);
        public readonly Dictionary<string,GameObject> instances=new Dictionary<string,GameObject>();
        readonly Dictionary<string,string> choices=new Dictionary<string,string>();
        public static readonly string[] Slots={"Hair","Eyewear","Facial hair","Headgear","Comms","Face gear","Headband"};
        int slotTab;MaterialPropertyBlock block;
        string fittedHead;
        public string Selected(string slot)=>choices.TryGetValue(slot,out var id)?id:"";
        public Transform Head=>preview.actor.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Bip001 Head");
        public void Select(string slot,string id)
        {
            var entry=string.IsNullOrEmpty(id)?null:catalog.entries.Single(e=>e.id==id&&e.slot==slot);
            if(instances.TryGetValue(slot,out var old)){old.SetActive(false);if(Application.isPlaying)Destroy(old);else DestroyImmediate(old);instances.Remove(slot);}
            choices.Remove(slot);if(entry==null)return;
            var holder=new GameObject("Accessory · "+entry.label);holder.transform.SetParent(Head,false);Place(holder.transform);
            string field=Orionis.CharacterArt.CharacterAccessoryLibrary.Fields[Array.IndexOf(Slots,slot)];
            var parent=Orionis.CharacterArt.CharacterAccessoryFitting.Parent(holder.transform,catalog.fits,id,preview.headName,field);
            var item=Instantiate(entry.prefab,parent,false);item.name=entry.id;
            foreach(var renderer in item.GetComponentsInChildren<Renderer>(true))if(entry.recolorable)renderer.sharedMaterial=catalog.hairMaterial;
            Orionis.PropArt.PropPaint.Apply(item,id);
            instances[slot]=holder;choices[slot]=id;ApplyHairColor();
            fittedHead=preview.headName;
        }
        void Place(Transform holder)
        {
            var m=actorToHeadRest;var scale=new Vector3(m.GetColumn(0).magnitude,m.GetColumn(1).magnitude,m.GetColumn(2).magnitude);if(m.determinant<0)scale.x=-scale.x;
            holder.localPosition=m.GetColumn(3);holder.localRotation=Quaternion.LookRotation(m.GetColumn(2),m.GetColumn(1));holder.localScale=scale;
        }
        public void ApplyPlacement()
        {
            if(fittedHead!=preview.headName){foreach(var slot in Slots){string id=Selected(slot);if(!string.IsNullOrEmpty(id))Select(slot,id);}fittedHead=preview.headName;}
            foreach(var pair in instances)if(pair.Value!=null){Place(pair.Value.transform);string field=Orionis.CharacterArt.CharacterAccessoryLibrary.Fields[Array.IndexOf(Slots,pair.Key)];var adapted=pair.Value.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Head fit");if(adapted!=null)Orionis.CharacterArt.CharacterAccessoryFitting.Place(adapted,Orionis.CharacterArt.CharacterAccessoryFitting.Head(catalog.fits,preview.headName,field));}
        }
        public void SetHairColor(Color color,bool enabled=true){hairColor=color;recolorHair=enabled;ApplyHairColor();}
        void ApplyHairColor()
        {
            if(block==null)block=new MaterialPropertyBlock();block.Clear();block.SetFloat("_ApplyHair",recolorHair?1:0);block.SetColor("_HairColor",QualitySettings.activeColorSpace==ColorSpace.Linear?hairColor.linear:hairColor);
            foreach(var pair in instances)if(pair.Key=="Hair"||pair.Key=="Facial hair")foreach(var renderer in pair.Value.GetComponentsInChildren<Renderer>(true))renderer.SetPropertyBlock(block);
        }
        public void Clear(){foreach(var slot in choices.Keys.ToArray())Select(slot,"");recolorHair=false;hairColor=new Color(.23f,.12f,.065f);}
        public void DrawChoices()
        {
            GUILayout.Label("Head accessories · fitting candidates",GUI.skin.box);slotTab=GUILayout.SelectionGrid(slotTab,Slots,2);string slot=Slots[slotTab];
            if(GUILayout.Toggle(Selected(slot)=="","None · "+slot,GUI.skin.button)&&Selected(slot)!="")Select(slot,"");
            foreach(var entry in catalog.entries.Where(e=>e.slot==slot))if(GUILayout.Toggle(Selected(slot)==entry.id,entry.label,GUI.skin.button)&&Selected(slot)!=entry.id)Select(slot,entry.id);
            if(GUILayout.Button("Remove all head accessories"))Clear();
            GUILayout.Label("Candidate fit: shells, straps and lenses may overlap. Select a plain head for the clearest comparison.",new GUIStyle(GUI.skin.label){wordWrap=true});
        }
        public void DrawColors()
        {
            GUILayout.Label("Hair and facial-hair color",GUI.skin.box);bool enabled=GUILayout.Toggle(recolorHair,"Use custom hair / beard color");
            string[] labels={"Black","Brown","Auburn","Blond","Silver","White"},hex={"#211D1B","#64412B","#A74E2D","#E2BC70","#92979D","#E5E0D5"};
            for(int i=0;i<labels.Length;i+=2){GUILayout.BeginHorizontal();for(int j=i;j<Math.Min(i+2,labels.Length);j++)if(GUILayout.Button(labels[j])){ColorUtility.TryParseHtmlString(hex[j],out var preset);SetHairColor(preset);enabled=true;}GUILayout.EndHorizontal();}
            var color=hairColor;GUILayout.Label("Red");color.r=GUILayout.HorizontalSlider(color.r,0,1);GUILayout.Label("Green");color.g=GUILayout.HorizontalSlider(color.g,0,1);GUILayout.Label("Blue");color.b=GUILayout.HorizontalSlider(color.b,0,1);
            if(color!=hairColor)enabled=true;if(color!=hairColor||enabled!=recolorHair)SetHairColor(color,enabled);
            var old=GUI.color;GUI.color=hairColor;GUILayout.Box(ColorUtility.ToHtmlStringRGB(hairColor));GUI.color=old;
            if(GUILayout.Button("Original hair texture colors"))SetHairColor(hairColor,false);
            GUILayout.Label("Bands, ties, eyewear and clothing retain their own colors.",new GUIStyle(GUI.skin.label){wordWrap=true});
        }
    }
}
