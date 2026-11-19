using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Orionis.Editor
{
    // Static fitting candidates only. No ordinary character or game data changes.
    public static class HeadAccessoryCandidateBuilder
    {
        const string Folder="Assets/Orionis/Art/GeneratedHeadAccessories";
        [MenuItem("Orionis/General Art Lab/Maintenance/Characters/Generate modular accessory candidates")]
        public static void Build()=>BuildPack(Folder,"../../artwork/meshy-head-accessories-2026-10-30");
        [MenuItem("Orionis/General Art Lab/Maintenance/Characters/Generate modular headgear candidates")]
        public static void BuildHeadgear()=>BuildPack("Assets/Orionis/Art/GeneratedHeadgear","../../artwork/meshy-headgear-2026-10-30");
        static void BuildPack(string Folder,string evidence)
        {
            if(new DirectoryInfo(Application.dataPath).Parent.Name!="OrionisArtLab"||EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Build only in the independent Art Lab with Play stopped.");
            var manifest=JObject.Parse(File.ReadAllText(Folder+"/manifest.json"));var entries=(JArray)manifest["assets"];
            if(entries.Count!=16)throw new Exception("Expected16 accessories.");
            foreach(string filename in new[]{"base-color.jpg","normal.jpg","metallic-roughness.jpg"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(Folder+"/Textures/"+filename);if(importer==null)throw new Exception("Missing texture "+filename);
                importer.textureType=filename=="normal.jpg"?TextureImporterType.NormalMap:TextureImporterType.Default;importer.sRGBTexture=filename=="base-color.jpg";importer.convertToNormalmap=false;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            }
            var shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)throw new Exception("URP/Lit unavailable.");
            string materialPath=Folder+"/Accessory-Matte-Candidate.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,materialPath);}material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/base-color.jpg"));material.SetColor("_BaseColor",Color.white);material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/normal.jpg"));material.EnableKeyword("_NORMALMAP");material.SetFloat("_BumpScale",.35f);material.SetFloat("_Metallic",0);material.SetFloat("_Smoothness",.08f);material.SetFloat("_Cull",0);EditorUtility.SetDirty(material);
            Directory.CreateDirectory(Folder+"/Prefabs");AssetDatabase.Refresh();int triangles=0;
            var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();bool dirty=active.isDirty;int roots=active.rootCount;
            var preview=EditorSceneManager.NewPreviewScene();
            try{foreach(var entry in entries)
            {
                string id=(string)entry["id"],path=Folder+"/Models/"+id+".fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                if(importer==null)throw new Exception("Missing "+id);importer.animationType=ModelImporterAnimationType.None;importer.importAnimation=false;importer.materialImportMode=ModelImporterMaterialImportMode.None;importer.isReadable=true;importer.globalScale=1;importer.SaveAndReimport();
                var instance=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),preview);instance.name=id+" (fit study)";
                try
                {
                    var renderers=instance.GetComponentsInChildren<MeshRenderer>();var meshes=instance.GetComponentsInChildren<MeshFilter>();
                    if(renderers.Length!=1||meshes.Length!=1||instance.GetComponentsInChildren<Animator>().Length!=0)throw new Exception("Unexpected accessory hierarchy: "+id);
                    int count=meshes[0].sharedMesh.triangles.Length/3;if(count!=(int)entry["triangles"])throw new Exception("Triangle count differs: "+id);triangles+=count;
                    var d=entry["fit_dimensions_unity"].Values<float>().ToArray();if(Vector3.Distance(renderers[0].bounds.size,new Vector3(d[0],d[1],d[2]))>.0001f)throw new Exception("Scale/orientation bounds differ: "+id);
                    renderers[0].sharedMaterials=new[]{material};if(PrefabUtility.SaveAsPrefabAsset(instance,Folder+"/Prefabs/"+id+".prefab")==null)throw new Exception("Prefab creation failed.");
                }
                finally{UnityEngine.Object.DestroyImmediate(instance);}
            }}finally{EditorSceneManager.ClosePreviewScene(preview);}
            if(triangles!=(int)manifest["source_triangles"])throw new Exception("Source triangles were lost.");AssetDatabase.SaveAssetIfDirty(material);
            bool sceneUnchanged=active==UnityEngine.SceneManagement.SceneManager.GetActiveScene()&&active.isDirty==dirty&&active.rootCount==roots;if(!sceneUnchanged)throw new Exception("Ordinary scene changed during candidate build.");
            File.WriteAllText(Path.GetFullPath(Path.Combine(evidence,"unity-validation.json")),new JObject{["passed"]=true,["accessories"]=entries.Count,["triangles"]=triangles,["sourceSceneUnchanged"]=sceneUnchanged,["productionReady"]=false,["gameAssetsChanged"]=false}.ToString());
        }
    }
}
