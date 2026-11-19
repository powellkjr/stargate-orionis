using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Orionis.ArtLab;
namespace Orionis.Editor
{
    public static class HeadAccessoryArtLabBuilder
    {
        public const string Folder="Assets/Orionis/Art/HeadAccessoryIntegration";
        public const string CatalogPath=Folder+"/Resources/ArtLabHeadAccessories.asset";
        public static string Evidence=>Path.GetFullPath("../../artwork/head-accessory-art-lab");
        public static void ExportFitData()
        {
            var library=Orionis.CharacterArt.CharacterAppearanceLibrary.Load();var catalog=AssetDatabase.LoadAssetAtPath<HeadAccessoryCatalog>(CatalogPath);
            var view=UnityEngine.Object.FindFirstObjectByType<GameActionPreview>();if(view==null)throw new Exception("Open the character GameActions scene before exporting fit geometry.");
            var heads=new JArray(view.sourceRenderers.OfType<SkinnedMeshRenderer>().Where(p=>p.name=="TS_Head_00_unequipped"||p.name.StartsWith("Generated_Head_")).Select(p=>{
                var matrix=view.actor.transform.worldToLocalMatrix*p.transform.localToWorldMatrix;
                return new JObject{["id"]=p.name,["vertices"]=JArray.FromObject(p.sharedMesh.vertices.Select(v=>{var q=matrix.MultiplyPoint3x4(v);return new[]{q.x,q.y,q.z};})),["triangles"]=JArray.FromObject(p.sharedMesh.triangles)};
            }));
            var items=new JArray(catalog.entries.Select(e=>{
                var filter=e.prefab.GetComponentInChildren<MeshFilter>(true);var matrix=filter.transform.localToWorldMatrix;var normals=matrix.inverse.transpose;
                return new JObject{["id"]=e.id,["slot"]=e.slot,["vertices"]=JArray.FromObject(filter.sharedMesh.vertices.Select(v=>{var q=matrix.MultiplyPoint3x4(v);return new[]{q.x,q.y,q.z};})),["normals"]=JArray.FromObject(filter.sharedMesh.normals.Select(v=>{var q=normals.MultiplyVector(v).normalized;return new[]{q.x,q.y,q.z};})),["triangles"]=JArray.FromObject(filter.sharedMesh.triangles)};
            }));
            Directory.CreateDirectory(Evidence);File.WriteAllText(Path.Combine(Evidence,"fit-source-geometry.json"),new JObject{["heads"]=heads,["items"]=items}.ToString(Newtonsoft.Json.Formatting.None));
        }
        const string SourcePrefab="Assets/Toon_Soldiers/ToonSoldiers_2/prefabs/ToonSoldiers_infantry.prefab";
        static Texture2D Read(Texture source)
        {
            var rt=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);var previous=RenderTexture.active;
            try{Graphics.Blit(source,rt);RenderTexture.active=rt;var image=new Texture2D(source.width,source.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,source.width,source.height),0,0);image.Apply();return image;}
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
        }
        static void Prepare()
        {
            Directory.CreateDirectory(Folder+"/Resources");AssetDatabase.Refresh();
            var source=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Orionis/Art/GeneratedHeadAccessories/Textures/base-color.jpg");if(source==null)throw new Exception("Stage the hair/accessory pack first.");
            var image=Read(source);var pixels=image.GetPixels32();var mask=new Texture2D(image.width,image.height,TextureFormat.RGB24,false,true);var values=new Color32[pixels.Length];var hair=new List<Color>();
            for(int i=0;i<pixels.Length;i++)
            {
                Color color=pixels[i];Color.RGBToHSV(color,out float h,out float s,out float v);
                bool isHair=h>.02f&&h<.115f&&s>.28f&&v<.70f;byte b=(byte)(isHair?255:0);values[i]=new Color32(b,b,b,255);if(isHair)hair.Add(color);
            }
            if(hair.Count==0)throw new Exception("No hair-colored pixels found.");hair.Sort((a,b)=>a.grayscale.CompareTo(b.grayscale));Color reference=hair[(int)(hair.Count*.7f)];
            mask.SetPixels32(values);mask.Apply();string maskPath=Folder+"/hair-only-mask.png";File.WriteAllBytes(maskPath,mask.EncodeToPNG());UnityEngine.Object.DestroyImmediate(mask);UnityEngine.Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(maskPath,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(maskPath);importer.sRGBTexture=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Clamp;importer.SaveAndReimport();
            var shader=Shader.Find("Orionis/Accessory Hair Color");if(shader==null)throw new Exception("Hair shader unavailable.");string matPath=Folder+"/Recolorable-Hair.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,matPath);}material.shader=shader;material.SetTexture("_BaseMap",source);material.SetTexture("_HairMask",AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));material.SetColor("_HairReference",QualitySettings.activeColorSpace==ColorSpace.Linear?reference.linear:reference);material.SetFloat("_ApplyHair",0);EditorUtility.SetDirty(material);AssetDatabase.SaveAssetIfDirty(material);
            var entries=new List<PreviewHeadAccessory>();
            foreach(string pack in new[]{"GeneratedHeadAccessories","GeneratedHeadgear"})
            {
                string folder="Assets/Orionis/Art/"+pack;var manifest=JObject.Parse(File.ReadAllText(folder+"/manifest.json"));
                foreach(var e in (JArray)manifest["assets"])
                {
                    string id=(string)e["id"];int index=((int)e["row"]-1)*4+(int)e["column"]-1;bool first=pack=="GeneratedHeadAccessories";
                    string slot=first?(index<8?"Hair":index<13?"Eyewear":"Facial hair"):(index>=4&&index<=7?"Comms":index==10||index==11?"Headband":index==9||index==13||index==14?"Face gear":"Headgear");
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(folder+"/Prefabs/"+id+".prefab");if(prefab==null)throw new Exception("Missing accessory prefab: "+id);
                    entries.Add(new PreviewHeadAccessory{id=id,label=(string)e["label"],slot=slot,pack=pack,prefab=prefab,recolorable=first&&(index<8||index>=13)});
                }
            }
            var catalog=AssetDatabase.LoadAssetAtPath<HeadAccessoryCatalog>(CatalogPath);if(catalog==null){catalog=ScriptableObject.CreateInstance<HeadAccessoryCatalog>();AssetDatabase.CreateAsset(catalog,CatalogPath);}catalog.entries=entries.ToArray();catalog.hairMaterial=material;
            catalog.fits=AccessoryFitStore.LoadCombined();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssetIfDirty(catalog);
        }
        public static void Attach(GameActionPreview view)
        {
            var catalog=AssetDatabase.LoadAssetAtPath<HeadAccessoryCatalog>(CatalogPath);if(catalog==null)return;
            var temporaryScene=EditorSceneManager.NewPreviewScene();Matrix4x4 offset;
            try
            {
                var source=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SourcePrefab),temporaryScene);
                var head=source.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Bip001 Head");offset=head.worldToLocalMatrix*source.transform.localToWorldMatrix;
            }
            finally{EditorSceneManager.ClosePreviewScene(temporaryScene);}
            var component=view.GetComponent<HeadAccessoryPreview>()??view.gameObject.AddComponent<HeadAccessoryPreview>();component.preview=view;component.catalog=catalog;component.actorToHeadRest=offset;view.parts.headAccessories=component;EditorUtility.SetDirty(component);EditorUtility.SetDirty(view.parts);
        }
        [MenuItem("Orionis/General Art Lab/Maintenance/Characters/Prepare recolorable head accessories")]
        public static void Install()
        {
            if(new DirectoryInfo(Application.dataPath).Parent.Name!="OrionisArtLab"||EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Install in the independent Art Lab with Play stopped.");
            Directory.CreateDirectory(Evidence);string backup=Path.Combine(Evidence,"GameActions-before-accessories.unity");if(!File.Exists(backup))File.Copy(GameActionPreviewBuilder.ScenePath,backup);
            Prepare();var scene=SceneManager.GetSceneByPath(GameActionPreviewBuilder.ScenePath);if(!scene.isLoaded)scene=EditorSceneManager.OpenScene(GameActionPreviewBuilder.ScenePath,OpenSceneMode.Additive);
            var view=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GameActionPreview>(true)).Single();Attach(view);view.parts.open=true;EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save installed Art Lab controls.");
            File.WriteAllText(Path.Combine(Evidence,"installation.json"),new JObject{["installed"]=true,["accessories"]=view.parts.headAccessories.catalog.entries.Length,["newTabs"]=0,["gameAssetsChanged"]=false}.ToString());
        }
    }
}
