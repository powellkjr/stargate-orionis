using System;
using System.Linq;
using UnityEngine;
namespace Orionis.CharacterArt
{
    [Serializable] public sealed class CharacterAccessoryFit
    {
        public string id="",head="",field="";
        public Vector3 position,rotation,pivot;
        public Vector3 scale=Vector3.one;
    }
    public static class CharacterAccessoryFitting
    {
        public static CharacterAccessoryFit Item(CharacterAccessoryFit[] fits,string id)=>fits?.FirstOrDefault(f=>f.id==id);
        public static CharacterAccessoryFit Head(CharacterAccessoryFit[] fits,string head,string field)=>fits?.FirstOrDefault(f=>f.head==head&&f.field==field&&string.IsNullOrEmpty(f.id));
        public static void Place(Transform transform,CharacterAccessoryFit fit)
        {
            var rotation=Quaternion.Euler(fit?.rotation??Vector3.zero);var scale=fit?.scale??Vector3.one;var pivot=fit?.pivot??Vector3.zero;
            transform.localPosition=(fit?.position??Vector3.zero)+pivot-rotation*Vector3.Scale(scale,pivot);transform.localRotation=rotation;transform.localScale=scale;
        }
        public static Transform Parent(Transform holder,CharacterAccessoryFit[] fits,string id,string head,string field)
        {
            var adapted=new GameObject("Head fit").transform;adapted.SetParent(holder,false);Place(adapted,Head(fits,head,field));
            var adjusted=new GameObject("Accessory fit").transform;adjusted.SetParent(adapted,false);Place(adjusted,Item(fits,id));return adjusted;
        }
    }
}
