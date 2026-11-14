using System;
using UnityEngine;
namespace Orionis.ArtLab
{
    [Serializable] public sealed class PreviewHeadAccessory
    {
        public string id,label,slot,pack;public GameObject prefab;public bool recolorable;
    }
    public sealed class HeadAccessoryCatalog : ScriptableObject
    {
        public PreviewHeadAccessory[] entries=Array.Empty<PreviewHeadAccessory>();public Material hairMaterial;
        public Orionis.CharacterArt.CharacterAccessoryFit[] fits=Array.Empty<Orionis.CharacterArt.CharacterAccessoryFit>();
    }
}
