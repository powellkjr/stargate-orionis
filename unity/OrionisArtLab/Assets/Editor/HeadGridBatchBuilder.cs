using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Orionis.ArtLab;

namespace Orionis.Editor
{
    public static class HeadGridBatchBuilder
    {
        public const string Folder="Assets/Orionis/Art/GeneratedHeads20261030";
        public static string Evidence=>Path.GetFullPath("../../artwork/meshy-heads-2026-10-30");
        [Serializable] class Manifest{public RiggedCharacterCandidateBuilder.ModularEntry[] assets;}
        public static void Build(GameActionPreview view)
        {
            if(!File.Exists(Folder+"/manifest.json"))return;
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(Folder+"/manifest.json"));
            if(manifest.assets.Length!=16)throw new Exception("Expected sixteen head-grid parts.");
            foreach(string file in new[]{"base-color-matched.png","normal.jpg"}){
                var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/Textures/"+file);
                importer.textureType=file=="normal.jpg"?TextureImporterType.NormalMap:TextureImporterType.Default;
                importer.sRGBTexture=file!="normal.jpg";importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            }
            string materialPath=Folder+"/Skin.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,materialPath);}
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/base-color-matched.png"));
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/normal.jpg"));material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Metallic",0);material.SetFloat("_Smoothness",.15f);material.SetFloat("_BumpScale",.35f);material.SetColor("_BaseColor",Color.white);EditorUtility.SetDirty(material);
            var ids=manifest.assets.Select(e=>e.name).ToArray();
            foreach(var renderer in view.sourceRenderers.Where(r=>r!=null&&ids.Contains(r.name)).ToArray())UnityEngine.Object.DestroyImmediate(renderer.gameObject);
            view.sourceRenderers=view.sourceRenderers.Where(r=>r!=null).ToArray();
            foreach(var entry in manifest.assets){entry.fbx="Models/"+entry.fbx;RiggedCharacterCandidateBuilder.BuildPart(view,entry,Folder,material);}
        }
        public static object Install()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Art Lab Play first.");
            if(new DirectoryInfo(Application.dataPath).Parent.Name!="OrionisArtLab")throw new Exception("Wrong project.");
            string backup=Path.Combine(Evidence,"GameActions-before-head-grid.unity");if(!File.Exists(backup))File.Copy(GameActionPreviewBuilder.ScenePath,backup);
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path!=GameActionPreviewBuilder.ScenePath){if(scene.isDirty)throw new Exception("Preserve the current unsaved scene first.");scene=EditorSceneManager.OpenScene(GameActionPreviewBuilder.ScenePath);}
            var view=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GameActionPreview>(true)).Single();Build(view);
            view.parts.heads=view.sourceRenderers.Where(r=>r.name.StartsWith("TS_Head_")||r.name.StartsWith("Generated_Head_")).Select(r=>r.name).OrderBy(n=>n).ToArray();
            EditorUtility.SetDirty(view);EditorUtility.SetDirty(view.parts);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            string catalog=Path.GetFullPath("../../artwork/toon-soldiers-proof/parts-catalog.json");var data=JObject.Parse(File.ReadAllText(catalog));data["heads"]=JArray.FromObject(view.parts.heads);File.WriteAllText(catalog,data.ToString());
            return new{added=16,heads=view.parts.heads.Length,bodies=view.parts.bodies.Length,sharedSkeleton=true};
        }
    }
}
