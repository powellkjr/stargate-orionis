using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Orionis.CharacterArt;
using UnityEditor;
using UnityEngine;

namespace Orionis.Editor
{
    public static class BodyClothingBuilder
    {
        const string Destination=CharacterAppearanceBuilder.Folder+"/ColorRegions/ClothingChannels";
        static string Source=>Path.Combine(CharacterAppearanceBuilder.Root,"artwork/personnel-configuration/clothing-channels");
        static JArray manifest;

        static Texture2D Texture(string relative)
        {
            string source=Path.Combine(Source,relative),target=Destination+"/"+Path.GetFileName(relative);
            Directory.CreateDirectory(Destination);
            bool changed=!File.Exists(target)||!File.ReadAllBytes(target).SequenceEqual(File.ReadAllBytes(source));
            if(changed)File.Copy(source,target,true);
            AssetDatabase.ImportAsset(target,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(target);
            if(changed||importer.sRGBTexture||importer.textureCompression!=TextureImporterCompression.Uncompressed){
                importer.sRGBTexture=false;importer.mipmapEnabled=true;importer.maxTextureSize=2048;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(target);
        }

        public static void Apply(string id,Material[] materials)
        {
            string file=Path.Combine(Source,"manifest.json");if(!File.Exists(file))return;
            manifest??=JArray.Parse(File.ReadAllText(file));
            foreach(var row in manifest.Where(row=>(string)row["id"]==id)){
                var material=materials[(int)row["index"]];
                material.SetTexture("_SkinMask",Texture((string)row["skin"]));
                material.SetTexture("_ClothingMask",Texture((string)row["cloth"]));
                material.SetTexture("_ClothingShadeMap",material.GetTexture("_BaseMap"));
                material.SetFloat("_HasClothingMask",1);material.SetFloat("_ApplyPrimary",0);material.SetFloat("_ApplySecondary",0);
                foreach(var channel in new[]{"skin","primary","secondary"}){
                    var values=row[channel+"Reference"].Values<float>().ToArray();
                    string property="_"+char.ToUpperInvariant(channel[0])+channel.Substring(1)+"Reference";
                    material.SetColor(property,new Color(values[0],values[1],values[2],1));
                }
                EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);
            }
        }

        public static object ApplyAll()
        {
            manifest=null;var library=CharacterAppearanceLibrary.Load();
            var bodies=library.parts.Where(part=>part.kind=="body").ToArray();
            foreach(var part in bodies){
                CharacterColorRegionBuilder.ApplyVertexRegions(part.id,part.kind,part.mesh,part.bones);
                AssetDatabase.SaveAssetIfDirty(part.mesh);Apply(part.id,part.materials);
            }
            CharacterAppearanceBuilder.WriteDependencies(library);
            // Game Content Lab reloads the shared prepared library independently.
            return new{bodies=bodies.Length,materials=bodies.Sum(part=>part.materials.Length)};
        }
    }
}
