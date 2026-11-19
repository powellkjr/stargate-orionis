using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Orionis.ArtLab;
using Orionis.CharacterArt;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Orionis.Editor
{
    public static class CharacterAppearanceBuilder
    {
        public const string Folder="Assets/Orionis/Resources/CharacterAppearances";
        public static readonly string Root=Path.GetFullPath("../..");
        [MenuItem("Orionis/General Art Lab/Maintenance/Characters/Rebuild reusable appearance library")]
        public static void Build(){BuildRegions(false);}
        public static void BuildSkinPilot(){BuildRegions(true);}
        static void BuildRegions(bool pilot)
        {
            if(new DirectoryInfo(Application.dataPath).Parent.Name!="OrionisArtLab")throw new Exception("Use the independent Art Lab.");
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Art Lab Play before preparing the appearance library.");
            if(typeof(CharacterAppearanceLibrary).Assembly.GetName().Name!="Orionis.CharacterArt")throw new Exception("The shared appearance assembly has not reloaded yet.");
            Directory.CreateDirectory(Folder+"/Parts");Directory.CreateDirectory(Folder+"/Palettes");AssetDatabase.Refresh();
            CharacterColorRegionBuilder.Begin(pilot);
            var scene=EditorSceneManager.OpenPreviewScene(GameActionPreviewBuilder.ScenePath);
            try
            {
                var view=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<GameActionPreview>(true)).Single();
                var parts=view.sourceRenderers.OfType<SkinnedMeshRenderer>().Where(r=>r.name.StartsWith("TS_Head_")||r.name.StartsWith("TS_Body_")||r.name.StartsWith("Generated_Head_")||r.name.StartsWith("Generated_Body_")).Select(source=>{
                    var mesh=UnityEngine.Object.Instantiate(source.sharedMesh);mesh.name=source.name;
                    var matrix=view.actor.transform.worldToLocalMatrix*source.transform.localToWorldMatrix;
                    mesh.vertices=mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();var normal=matrix.inverse.transpose;
                    mesh.normals=mesh.normals.Select(n=>normal.MultiplyVector(n).normalized).ToArray();
                    mesh.bindposes=source.bones.Select(b=>b.worldToLocalMatrix*view.actor.transform.localToWorldMatrix).ToArray();mesh.RecalculateBounds();mesh.RecalculateTangents();
                    string path=Folder+"/Parts/"+source.name+".mesh";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(existing==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);mesh=existing;}
                    string kind=source.name.Contains("_Head_")?"head":"body";
                    var bones=source.bones.Select(b=>b.name).ToArray();
                    return new CharacterPart{id=source.name,kind=kind,mesh=mesh,bones=bones,materials=CharacterColorRegionBuilder.Prepare(source.name,kind,mesh,source.sharedMaterials,bones),paletteCompatible=source.name.StartsWith("TS_")};
                }).ToArray();
                var paletteNames=JObject.Parse(File.ReadAllText(Path.Combine(Root,"demos/shared/data/character-appearances.schema.json")))["$defs"]["appearance"]["properties"]["headPalette"]["enum"].Values<string>().Where(s=>s!="");
                var palettes=paletteNames.Select(name=>{
                    string path=Folder+"/Palettes/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(material,path);}
                    material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Toon_Soldiers/ToonSoldiers_2/models/Materials/textures/ToonSoldiers_texture_"+name+".tga"));material.SetColor("_BaseColor",Color.white);EditorUtility.SetDirty(material);
                    return new CharacterPalette{id=name,material=material};
                }).ToArray();
                string libraryPath=Folder+"/library.asset";var library=AssetDatabase.LoadAssetAtPath<CharacterAppearanceLibrary>(libraryPath);
                if(library==null){library=ScriptableObject.CreateInstance<CharacterAppearanceLibrary>();AssetDatabase.CreateAsset(library,libraryPath);}
                library.parts=parts;library.palettes=palettes;PersonnelAccessoryBuilder.Prepare(library,view);EditorUtility.SetDirty(library);AssetDatabase.SaveAssets();
                AssetDatabase.ForceReserializeAssets(new[]{libraryPath},ForceReserializeAssetsOptions.ReserializeAssets);
                var expected=JObject.Parse(File.ReadAllText(Path.Combine(Root,"artwork/toon-soldiers-proof/parts-catalog.json")));
                if(parts.Count(p=>p.kind=="head")!=expected["heads"].Count()||parts.Count(p=>p.kind=="body")!=expected["bodies"].Count())throw new Exception("Appearance parts differ from the current Art Lab catalog.");
                WriteDependencies(library);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        public static void WriteDependencies(CharacterAppearanceLibrary library)
        {
            string libraryPath=AssetDatabase.GetAssetPath(library);
            var runtime=Directory.GetFiles("Assets/Runtime/CharacterAppearance").Where(p=>new[]{".cs",".asmdef",".shader"}.Contains(Path.GetExtension(p))).Select(p=>p.Replace('\\','/'));
            var files=AssetDatabase.GetDependencies(libraryPath,true).Concat(runtime).Where(p=>p.StartsWith("Assets/")).SelectMany(p=>File.Exists(p+".meta")?new[]{p,p+".meta"}:new[]{p}).Distinct().Select(p=>new{path=p,sha256=Hash(p)}).ToArray();
            string output=Path.Combine(Root,"artwork/personnel-configuration");Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output,"dependencies.json"),JsonConvert.SerializeObject(new{parts=library.parts.Select(p=>new{p.id,p.kind,p.paletteCompatible}),accessories=library.accessories.parts.Select(p=>new{p.id,p.field,p.label}),files},Formatting.Indented)+"\n");
        }
        static string Hash(string path){using var sha=SHA256.Create();return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
    }
}
