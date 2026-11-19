using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Orionis.CharacterArt
{
    [Serializable] public sealed class CharacterPart
    {
        public string id,kind;public Mesh mesh;public Material[] materials;public string[] bones;
        public bool paletteCompatible;
    }
    [Serializable] public sealed class CharacterPalette{public string id;public Material material;}
    [Serializable] public sealed class CharacterLook
    {
        public string head,body,headPalette="",bodyPalette="",headTint="#FFFFFFFF",bodyTint="#FFFFFFFF",skinColor="",portraitId="",portraitImage="";
        public string bareHead="",helmetState="on";
        public string bodyPrimaryColor="",bodySecondaryColor="";
        public string hair="",eyewear="",facialHair="",headgear="",comms="",faceGear="",headband="",hairColor="";
    }
    public sealed class CharacterAppearanceLibrary : ScriptableObject
    {
        public CharacterPart[] parts;public CharacterPalette[] palettes;
        public CharacterAccessoryLibrary accessories;
        public static CharacterAppearanceLibrary Load()=>Resources.Load<CharacterAppearanceLibrary>("CharacterAppearances/library");
        public CharacterPart Find(string id)=>parts.FirstOrDefault(p=>p.id==id);
        public Material[] Materials(CharacterPart part,string palette,string tint,string skinColor="")=>Materials(part,palette,tint,skinColor,"");
        public Material[] Materials(CharacterPart part,string palette,string tint,string skinColor,string hairColor)
            =>Materials(part,palette,tint,skinColor,hairColor,"","");
        public Material[] Materials(CharacterPart part,string palette,string tint,string skinColor,string hairColor,string primaryColor,string secondaryColor)
        {
            var selected=part.paletteCompatible?palettes.FirstOrDefault(p=>p.id==palette)?.material:null;
            ColorUtility.TryParseHtmlString(tint??"#FFFFFFFF",out var color);
            return part.materials.Select(source=>{
                bool regions=source.HasProperty("_SkinMask");var material=new Material(regions?source:selected??source);
                if(regions){if(selected!=null)material.SetTexture("_BaseMap",selected.GetTexture("_BaseMap")??selected.mainTexture);material.SetColor("_ClothingTint",color);bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;material.SetColor("_SkinReference",linear?source.GetColor("_SkinReference").linear:source.GetColor("_SkinReference"));bool replace=ColorUtility.TryParseHtmlString(skinColor,out var skin);material.SetFloat("_ApplySkin",replace?1:0);if(replace)material.SetColor("_SkinColor",linear?skin.linear:skin);}
                else if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",color);else material.color=color;
                if(regions){bool replace=part.kind=="head"&&ColorUtility.TryParseHtmlString(hairColor,out _);material.SetFloat("_ApplyHair",replace?1:0);if(replace){ColorUtility.TryParseHtmlString(hairColor,out var hair);bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;material.SetColor("_HairColor",linear?hair.linear:hair);var reference=source.GetColor("_HairReference");material.SetColor("_HairReference",linear?reference.linear:reference);}}
                if(regions&&part.kind=="body"){
                    bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;
                    void Channel(string property,string value){
                        bool replace=ColorUtility.TryParseHtmlString(value,out var target);
                        material.SetFloat("_Apply"+property,replace?1:0);
                        if(replace)material.SetColor("_"+property+"Color",linear?target.linear:target);
                        var reference=source.GetColor("_"+property+"Reference");
                        material.SetColor("_"+property+"Reference",linear?reference.linear:reference);
                    }
                    Channel("Primary",primaryColor);Channel("Secondary",secondaryColor);
                }
                return material;
            }).ToArray();
        }
        public static CharacterLook WithoutHelmet(CharacterLook source)
        {
            var copy=JsonUtility.FromJson<CharacterLook>(JsonUtility.ToJson(source));
            copy.helmetState="off";return Resolve(copy);
        }
        public static CharacterLook Resolve(CharacterLook source)
        {
            var copy=JsonUtility.FromJson<CharacterLook>(JsonUtility.ToJson(source));
            if(copy.helmetState=="off")
            {
                if(!string.IsNullOrEmpty(copy.bareHead))copy.head=copy.bareHead;
                copy.headgear="";
            }
            return copy;
        }
        public void Apply(GameObject model,CharacterLook look)
        {
            if(look==null)return;look=Resolve(look);
            var transforms=model.GetComponentsInChildren<Transform>(true).GroupBy(t=>t.name).ToDictionary(g=>g.Key,g=>g.First());
            foreach(string kind in new[]{"body","head"})
            {
                var part=Find(kind=="body"?look.body:look.head);if(part==null||part.bones.Any(b=>!transforms.ContainsKey(b)))continue;
                foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
                    if(renderer.name.StartsWith(kind=="body"?"TS_Body_":"TS_Head_",StringComparison.Ordinal)||renderer.name.StartsWith(kind=="body"?"Generated_Body_":"Generated_Head_",StringComparison.Ordinal)||renderer.name=="Configured "+kind)renderer.enabled=false;
                var obj=new GameObject("Configured "+kind);obj.layer=model.layer;obj.transform.SetParent(model.transform,false);
                var skin=obj.AddComponent<SkinnedMeshRenderer>();skin.sharedMesh=part.mesh;skin.bones=part.bones.Select(b=>transforms[b]).ToArray();
                skin.rootBone=transforms["Bip001 Pelvis"];skin.localBounds=part.mesh.bounds;skin.updateWhenOffscreen=true;
                skin.sharedMaterials=Materials(part,kind=="body"?look.bodyPalette:look.headPalette,kind=="body"?look.bodyTint:look.headTint,look.skinColor,look.hairColor,look.bodyPrimaryColor,look.bodySecondaryColor);
                var owned=obj.AddComponent<CharacterAppearanceMaterials>();owned.materials=skin.sharedMaterials;
            }
            if(accessories!=null)accessories.Apply(model,look);
        }
    }
    // Only cloned instance materials are disposed. Shared source materials stay intact.
    public sealed class CharacterAppearanceMaterials : MonoBehaviour
    {
        public Material[] materials;
        void OnDestroy(){if(materials!=null)foreach(var material in materials)if(material!=null){if(UnityEngine.Application.isPlaying)Destroy(material);else DestroyImmediate(material);}}
    }
    public static class CharacterAppearanceSettings
    {
        static string previous;static JObject data;
        static JObject Data
        {
            get{string text=Resources.Load<TextAsset>("CharacterAppearances/settings")?.text??"{}";if(text!=previous){data=JObject.Parse(text);previous=text;}return data;}
        }
        public static CharacterLook Unit(string id)=>Data["units"]?[id]?.ToObject<CharacterLook>();
        public static CharacterLook Npc(string mission,string id)=>Data["npcs"]?[mission+"/"+id]?.ToObject<CharacterLook>();
        static readonly Dictionary<string,Sprite> portraits=new Dictionary<string,Sprite>();
        public static Sprite Portrait(CharacterLook look)
        {
            if(string.IsNullOrEmpty(look?.portraitImage))return null;
            string key=look.portraitImage;if(portraits.TryGetValue(key,out var sprite)&&sprite!=null)return sprite;
            var texture=Resources.Load<Texture2D>("CharacterAppearances/Portraits/"+key);if(texture==null)return null;
            return portraits[key]=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);
        }
    }
}
