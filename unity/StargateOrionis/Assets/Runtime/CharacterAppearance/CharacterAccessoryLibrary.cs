using System;
using System.Linq;
using UnityEngine;
namespace Orionis.CharacterArt
{
    [Serializable] public sealed class CharacterAccessoryPart
    {
        public string id,label,field,pack;public GameObject prefab;public bool recolorable;
    }
    public sealed class CharacterAccessoryLibrary : ScriptableObject
    {
        public CharacterAccessoryPart[] parts=Array.Empty<CharacterAccessoryPart>();public Material hairMaterial;public Matrix4x4 actorToHeadRest;
        public CharacterAccessoryFit[] fits=Array.Empty<CharacterAccessoryFit>();
        public static readonly string[] Fields={"hair","eyewear","facialHair","headgear","comms","faceGear","headband"};
        public static readonly string[] Labels={"Hair","Eyewear","Facial hair","Headgear","Comms","Face gear","Headband"};
        public static string Get(CharacterLook look,string field)=>field switch{"hair"=>look.hair,"eyewear"=>look.eyewear,"facialHair"=>look.facialHair,"headgear"=>look.headgear,"comms"=>look.comms,"faceGear"=>look.faceGear,"headband"=>look.headband,_=>throw new ArgumentException("Unknown accessory slot")};
        public static void Set(CharacterLook look,string field,string id){switch(field){case "hair":look.hair=id;break;case "eyewear":look.eyewear=id;break;case "facialHair":look.facialHair=id;break;case "headgear":look.headgear=id;break;case "comms":look.comms=id;break;case "faceGear":look.faceGear=id;break;case "headband":look.headband=id;break;default:throw new ArgumentException("Unknown accessory slot");}}
        public CharacterAccessoryPart Find(string field,string id)=>parts.FirstOrDefault(p=>p.field==field&&p.id==id);
        public void Apply(GameObject model,CharacterLook look)
        {
            foreach(var old in model.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Configured accessory · ",StringComparison.Ordinal)).ToArray())
            {old.gameObject.SetActive(false);if(Application.isPlaying)Destroy(old.gameObject);else DestroyImmediate(old.gameObject);}
            var head=model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Bip001 Head");if(head==null)return;
            foreach(string field in Fields)
            {
                string id=Get(look,field);if(string.IsNullOrEmpty(id))continue;var part=Find(field,id);if(part?.prefab==null)continue;
                var holder=new GameObject("Configured accessory · "+field);holder.transform.SetParent(head,false);holder.layer=model.layer;
                var m=actorToHeadRest;var scale=new Vector3(m.GetColumn(0).magnitude,m.GetColumn(1).magnitude,m.GetColumn(2).magnitude);if(m.determinant<0)scale.x=-scale.x;
                holder.transform.localPosition=m.GetColumn(3);holder.transform.localRotation=Quaternion.LookRotation(m.GetColumn(2),m.GetColumn(1));holder.transform.localScale=scale;
                var parent=CharacterAccessoryFitting.Parent(holder.transform,fits,id,look.head,field);
                var instance=Instantiate(part.prefab,parent,false);instance.name=id;foreach(var t in instance.GetComponentsInChildren<Transform>(true))t.gameObject.layer=model.layer;
                if(part.recolorable)
                {
                    var block=new MaterialPropertyBlock();bool replace=ColorUtility.TryParseHtmlString(look.hairColor,out var color);block.SetFloat("_ApplyHair",replace?1:0);block.SetColor("_HairColor",QualitySettings.activeColorSpace==ColorSpace.Linear?color.linear:color);
                    var reference=hairMaterial.GetColor("_HairReference");block.SetColor("_HairReference",QualitySettings.activeColorSpace==ColorSpace.Linear?reference.linear:reference);
                    foreach(var renderer in instance.GetComponentsInChildren<Renderer>(true)){renderer.sharedMaterial=hairMaterial;renderer.SetPropertyBlock(block);}
                }
            }
        }
    }
}
