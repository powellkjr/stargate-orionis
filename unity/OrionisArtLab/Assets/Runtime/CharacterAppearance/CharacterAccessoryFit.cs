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
        public bool manual,replaceAutomatic;
    }
    public static class CharacterAccessoryFitting
    {
        public static CharacterAccessoryFit Item(CharacterAccessoryFit[] fits,string id)=>fits?.FirstOrDefault(f=>f.id==id&&!f.manual);
        public static CharacterAccessoryFit Manual(CharacterAccessoryFit[] fits,string id,string head)
        {
            return fits?.FirstOrDefault(f=>f.manual&&f.id==id&&f.head==head)
                ??fits?.FirstOrDefault(f=>f.manual&&f.id==id&&string.IsNullOrEmpty(f.head));
        }
        public static CharacterAccessoryFit Head(CharacterAccessoryFit[] fits,string head,string field)=>fits?.FirstOrDefault(f=>f.head==head&&f.field==field&&string.IsNullOrEmpty(f.id));
        public static CharacterAccessoryFit Slot(CharacterAccessoryFit[] fits,string field)=>fits?.FirstOrDefault(f=>f.field==field&&string.IsNullOrEmpty(f.id)&&string.IsNullOrEmpty(f.head));
        public static void Place(Transform transform,CharacterAccessoryFit fit)
        {
            var rotation=Quaternion.Euler(fit?.rotation??Vector3.zero);var scale=fit?.scale??Vector3.one;var pivot=fit?.pivot??Vector3.zero;
            transform.localPosition=(fit?.position??Vector3.zero)+pivot-rotation*Vector3.Scale(scale,pivot);transform.localRotation=rotation;transform.localScale=scale;
        }
        public static Transform Parent(Transform holder,CharacterAccessoryFit[] fits,string id,string head,string field)
        {
            var manual=Manual(fits,id,head);
            var root=new GameObject("Manual fit").transform;root.SetParent(holder,false);Place(root,manual);
            if(manual!=null&&manual.replaceAutomatic)return root;
            var adapted=new GameObject("Head fit").transform;adapted.SetParent(root,false);Place(adapted,Head(fits,head,field));
            var slot=new GameObject("Slot fit").transform;slot.SetParent(adapted,false);Place(slot,Slot(fits,field));
            var adjusted=new GameObject("Accessory fit").transform;adjusted.SetParent(slot,false);Place(adjusted,Item(fits,id));return adjusted;
        }
    }
}
