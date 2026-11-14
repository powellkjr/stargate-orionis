using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Orionis.ArtLab;
using Orionis.CharacterArt;
namespace Orionis.Editor
{
    public static class PersonnelAccessoryBuilder
    {
        public static void Prepare(CharacterAppearanceLibrary library,GameActionPreview view)
        {
            var source=AssetDatabase.LoadAssetAtPath<HeadAccessoryCatalog>(HeadAccessoryArtLabBuilder.CatalogPath);
            if(source==null||source.entries.Length!=32||view.parts.headAccessories==null)throw new Exception("Install the32 Art Lab accessories before building saved appearances.");
            string folder=CharacterAppearanceBuilder.Folder+"/Accessories";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            string materialPath=folder+"/Hair.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null){material=new Material(source.hairMaterial);AssetDatabase.CreateAsset(material,materialPath);}else EditorUtility.CopySerialized(source.hairMaterial,material);
            material.name="Saved character hair";EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);
            string path=folder+"/library.asset";var catalog=AssetDatabase.LoadAssetAtPath<CharacterAccessoryLibrary>(path);
            if(catalog==null){catalog=ScriptableObject.CreateInstance<CharacterAccessoryLibrary>();AssetDatabase.CreateAsset(catalog,path);}
            catalog.parts=source.entries.Select(e=>{
                int slot=Array.IndexOf(CharacterAccessoryLibrary.Labels,e.slot);if(slot<0)throw new Exception("Unknown accessory slot: "+e.slot);
                return new CharacterAccessoryPart{id=e.id,label=e.label,field=CharacterAccessoryLibrary.Fields[slot],pack=e.pack,prefab=e.prefab,recolorable=e.recolorable};
            }).ToArray();
            catalog.actorToHeadRest=view.parts.headAccessories.actorToHeadRest;catalog.hairMaterial=material;catalog.fits=AccessoryFitStore.LoadCombined();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);library.accessories=catalog;
        }
    }
}
