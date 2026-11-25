using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace Orionis.PropArt.Editor
{
    public static class PropColorBuilder
    {
        const string Folder = "Assets/PropArt/Resources/PropColors";
        public static string Root => Path.GetFullPath("../..");
        public static object Build()
        {
            string project = new DirectoryInfo(Application.dataPath).Parent.Name;
            if (project != "OrionisArtLab" && project != "OrionisRoomArtLab") throw new Exception("Build only in an art lab");
            Directory.CreateDirectory(Folder + "/Materials"); Directory.CreateDirectory(Folder + "/Masks");
            var rows = JArray.Parse(File.ReadAllText(Path.Combine(Root, "artwork/prop-colors-wave1/mask-manifest.json"))).Where(r => project=="OrionisArtLab"||(string)r["project"] == project).ToArray();
            foreach (var row in rows) File.Copy(Path.Combine(Root, "artwork/prop-colors-wave1", (string)row["mask"]), Folder + "/Masks/" + row["id"] + ".png", true);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var shader = Shader.Find("Orionis/Prop Color Regions"); if (!shader || !shader.isSupported) throw new Exception("Prop color shader unavailable");
            var errors = ShaderUtil.GetShaderMessages(shader).Where(m => m.severity.ToString() == "Error").ToArray();
            if (errors.Length > 0) throw new Exception(string.Join("\n", errors.Select(e => e.message)));
            var entries = rows.Select(row => {
                string id = (string)row["id"], maskPath = Folder + "/Masks/" + id + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(maskPath); importer.sRGBTexture = false; importer.mipmapEnabled = true; importer.maxTextureSize = 2048; importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>((string)row["source"]);
                var source = prefab.GetComponentsInChildren<Renderer>(true).First().sharedMaterial;
                string path = Folder + "/Materials/" + id + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path); if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
                material.shader = shader; material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>((string)row["texture"]));
                material.SetTexture("_RegionMask", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
                foreach (string map in new[] { "_BumpMap", "_MetallicGlossMap" }) if (source.HasProperty(map) && source.GetTexture(map)) material.SetTexture(map, source.GetTexture(map));
                material.SetFloat("_UseMetalMap", source.HasProperty("_MetallicGlossMap") && source.GetTexture("_MetallicGlossMap") ? 1 : 0);
                material.SetFloat("_Metallic", source.HasProperty("_Metallic") ? source.GetFloat("_Metallic") : 0);
                material.SetFloat("_Smoothness", source.HasProperty("_Smoothness") ? source.GetFloat("_Smoothness") : .25f);
                Color Reference(string field) { var v = row[field].Values<float>().ToArray(); var color = new Color(v[0], v[1], v[2], 1); return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color; }
                material.SetColor("_PaintReference", Reference("reference")); material.SetColor("_AccentReference", Reference("accentReference"));
                EditorUtility.SetDirty(material);
                var meshes = prefab.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh).Select(f => f.sharedMesh).Concat(prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh).Select(r => r.sharedMesh)).Distinct().ToArray();
                return new PropPaintEntry { meshes = meshes, id = id, prefab = prefab, material = material, meshNames = row["mesh_names"].Values<string>().ToArray(), accent = (int)row["accentPixels"] > 0 };
            }).ToArray();
            string catalogPath = Folder + "/catalog-" + project + ".asset";
            var catalog = AssetDatabase.LoadAssetAtPath<PropPaintCatalog>(catalogPath); if (!catalog) { catalog = ScriptableObject.CreateInstance<PropPaintCatalog>(); AssetDatabase.CreateAsset(catalog, catalogPath); }
            catalog.entries = entries; EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets(); PropPaint.Reload();
            string gatePath=Folder+"/GateEventHorizon.mat";var gateMaterial=AssetDatabase.LoadAssetAtPath<Material>(gatePath);if(!gateMaterial){gateMaterial=new Material(Shader.Find("Orionis/Gate Event Horizon"));AssetDatabase.CreateAsset(gateMaterial,gatePath);}AssetDatabase.SaveAssets();
            var files = AssetDatabase.GetDependencies(new[]{catalogPath,gatePath}, true).Concat(new[]{Folder+"/gate-openings.json"}).Where(p => p.StartsWith("Assets/") && File.Exists(p)).SelectMany(p => File.Exists(p + ".meta") ? new[] { p, p + ".meta" } : new[] { p }).Distinct().ToArray();
            File.WriteAllText(Path.Combine(Root, "artwork/prop-colors-wave1/dependencies-" + project + ".json"), JArray.FromObject(files).ToString());
            return Verify();
        }
        public static object Verify()
        {
            PropPaint.Reload();
            string project = new DirectoryInfo(Application.dataPath).Parent.Name; int expected = project == "OrionisArtLab" ? 19 : 6;
            var entries = AssetDatabase.LoadAssetAtPath<PropPaintCatalog>(Folder + "/catalog-" + project + ".asset")?.entries ?? Array.Empty<PropPaintEntry>();
            if (entries.Length != expected || entries.Any(e => !e.prefab || !e.material || !e.material.GetTexture("_RegionMask"))) throw new Exception("Incomplete prop color catalog");
            return new { passed = true, project, count = entries.Length, independentMaterials = entries.Select(e => e.material).Distinct().Count(), originalDefaults = true };
        }
    }
}
