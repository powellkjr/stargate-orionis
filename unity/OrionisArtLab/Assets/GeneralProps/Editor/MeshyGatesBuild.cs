using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Orionis.RoomArtLab
{
    // Untextured source batch. Materials are explicitly neutral art placeholders.
    public static class MeshyGatesBuild
    {
        public const string Folder = "Assets/RoomArtLab/Art/MeshyGates";
        private static string Evidence => Path.GetFullPath("../../artwork/meshy-concept-2026-10-28");
        [Serializable] private sealed class Lod { public int triangles; }
        [Serializable] private sealed class Entry { public string id; public int triangles; public float[] dimensions_unity; public Lod lod1; }
        [Serializable] private sealed class Manifest { public Entry[] assets; }
        [Serializable] public sealed class Check { public string id; public int triangles, lod1Triangles; public bool passed; }
        [Serializable] public sealed class Report { public bool passed; public Check[] assets; public string appearance; }
        private static Manifest Source() => JsonUtility.FromJson<Manifest>(File.ReadAllText(Folder + "/Data/manifest.json"));
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static string Model(string id, int quality) => Folder + "/Models/" + id + "__LOD" + quality + ".fbx";
        private static Bounds BoundsOf(GameObject root) { var r = root.GetComponentsInChildren<Renderer>(); Require(r.Length > 0, "Missing renderer"); var b = r[0].bounds; foreach (var renderer in r.Skip(1)) b.Encapsulate(renderer.bounds); return b; }
        private static int Triangles(GameObject root) => root.GetComponentsInChildren<MeshFilter>().Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (int)f.sharedMesh.GetIndexCount(i) / 3));
        [MenuItem("Orionis/General Art Lab/Maintenance/Props/Gates/Rebuild generated assets and check")]
        public static void BuildAndValidate()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Room Art Lab Play mode first.");
            var manifest = Source(); Require(manifest.assets.Length == 9, "Expected nine gate concepts");
            Directory.CreateDirectory(Folder + "/Materials"); Directory.CreateDirectory(Folder + "/Prefabs");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var path = Folder + "/Materials/NeutralSourcePreview.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
            material.color = new Color(.5f, .5f, .5f); material.SetFloat("_Metallic", 0); material.SetFloat("_Glossiness", .25f); EditorUtility.SetDirty(material);
            foreach (var entry in manifest.assets) {
                for (int i = 0; i < 2; i++) {
                    var importer = (ModelImporter)AssetImporter.GetAtPath(Model(entry.id, i)); Require(importer != null, "Missing FBX: " + entry.id);
                    importer.globalScale = 1; importer.useFileScale = true; importer.importAnimation = false;
                    importer.animationType = ModelImporterAnimationType.None; importer.importCameras = false; importer.importLights = false;
                    importer.materialImportMode = ModelImporterMaterialImportMode.None; importer.importNormals = ModelImporterNormals.Import;
                    importer.isReadable = false; importer.addCollider = false; importer.meshCompression = ModelImporterMeshCompression.Off; importer.SaveAndReimport();
                }
                var scene = EditorSceneManager.NewPreviewScene();
                try {
                    var root = new GameObject(entry.id); SceneManager.MoveGameObjectToScene(root, scene); var renderers = new Renderer[2][];
                    for (int i = 0; i < 2; i++) {
                        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model(entry.id, i)), scene);
                        model.name = "LOD" + i; model.transform.SetParent(root.transform, false); renderers[i] = model.GetComponentsInChildren<Renderer>();
                        foreach (var r in renderers[i]) r.sharedMaterials = new[] { material };
                    }
                    var bounds = BoundsOf(root.transform.Find("LOD0").gameObject); var collider = root.AddComponent<BoxCollider>(); collider.center = bounds.center; collider.size = bounds.size;
                    var group = root.AddComponent<LODGroup>(); group.SetLODs(new[] { new LOD(.15f, renderers[0]), new LOD(.025f, renderers[1]) }); group.RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Prefabs/" + entry.id + ".prefab");
                } finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
            AssetDatabase.SaveAssets(); Validate(); Capture();
        }
        [MenuItem("Orionis/General Art Lab/Maintenance/Props/Gates/Check generated prefabs")]
        public static Report Validate()
        {
            var active = SceneManager.GetActiveScene(); bool dirty = active.isDirty; int roots = active.rootCount;
            var scene = EditorSceneManager.NewPreviewScene(); var checks = new System.Collections.Generic.List<Check>();
            try {
                foreach (var entry in Source().assets) {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Prefabs/" + entry.id + ".prefab"); Require(prefab, "Missing gate prefab");
                    var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene); var lod0 = root.transform.Find("LOD0").gameObject; var lod1 = root.transform.Find("LOD1").gameObject;
                    Require(Triangles(lod0) == entry.triangles && Triangles(lod1) == entry.lod1.triangles, "Gate triangle count changed: " + entry.id);
                    var bounds = BoundsOf(lod0); var expected = new Vector3(entry.dimensions_unity[0], entry.dimensions_unity[1], entry.dimensions_unity[2]);
                    Require(Vector3.Distance(bounds.size, expected) < .002f, "Gate scale/orientation changed");
                    Require(Mathf.Abs(bounds.min.y) < .001f && Mathf.Abs(bounds.center.x) < .001f && Mathf.Abs(bounds.center.z) < .001f, "Gate pivot changed");
                    Require(root.GetComponent<BoxCollider>() && root.GetComponent<LODGroup>().GetLODs().Length == 2, "Missing collider/LODs");
                    Require(root.GetComponentsInChildren<Rigidbody>().Length == 0 && root.GetComponentsInChildren<MeshCollider>().Length == 0, "Unexpected physics");
                    foreach (var renderer in root.GetComponentsInChildren<Renderer>()) foreach (var mat in renderer.sharedMaterials) Require(mat && mat.shader && mat.shader.isSupported, "Invalid gate material");
                    foreach (var t in root.GetComponentsInChildren<Transform>()) Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0, "Missing script");
                    checks.Add(new Check { id = entry.id, triangles = entry.triangles, lod1Triangles = entry.lod1.triangles, passed = true }); UnityEngine.Object.DestroyImmediate(root);
                }
            } finally { EditorSceneManager.ClosePreviewScene(scene); }
            Require(SceneManager.GetActiveScene() == active && active.isDirty == dirty && active.rootCount == roots, "Ordinary scene changed");
            var report = new Report { passed = true, assets = checks.ToArray(), appearance = "Source has no textures/UVs/materials; neutral gray is provisional. Width6m is an art assumption." };
            File.WriteAllText(Path.Combine(Evidence, "unity-validation.json"), JsonUtility.ToJson(report, true)); return report;
        }
        private static void Capture()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try {
                var owner = new GameObject("Gate concept comparison"); SceneManager.MoveGameObjectToScene(owner, scene);
                int i = 0; foreach (var entry in Source().assets) {
                    var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Prefabs/" + entry.id + ".prefab"), scene);
                    root.transform.SetParent(owner.transform, false); root.transform.localPosition = new Vector3((i % 3 - 1) * 10, 0, (1 - i / 3) * 11); root.GetComponent<LODGroup>().ForceLOD(0); i++;
                }
                var light = new GameObject("Key").AddComponent<Light>(); light.transform.SetParent(owner.transform, false); light.type = LightType.Directional; light.intensity = 1; light.transform.rotation = Quaternion.Euler(40, -25, 0);
                var camera = new GameObject("Comparison camera").AddComponent<Camera>(); camera.transform.SetParent(owner.transform, false); camera.orthographic = true; camera.orthographicSize = 22; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.12f, .14f, .16f);
                camera.transform.position = new Vector3(28, 36, 40); camera.transform.LookAt(new Vector3(0, 2, 0)); camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
                var occupied = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Where(s => s != scene).SelectMany(s => s.GetRootGameObjects()).SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject.layer).ToArray();
                int layer = Enumerable.Range(8, 24).Reverse().First(l => !occupied.Contains(l)); foreach (var t in owner.GetComponentsInChildren<Transform>()) t.gameObject.layer = layer; camera.cullingMask = light.cullingMask = 1 << layer;
                Directory.CreateDirectory(Folder + "/Scenes"); PrefabUtility.SaveAsPrefabAsset(owner, Folder + "/Scenes/GateComparisonRig.prefab"); AssetDatabase.SaveAssets();
                var target = RenderTexture.GetTemporary(1400, 1400, 24); var previous = RenderTexture.active; var image = new Texture2D(1400, 1400, TextureFormat.RGB24, false);
                try { camera.targetTexture = target; camera.Render(); RenderTexture.active = target; image.ReadPixels(new Rect(0, 0, 1400, 1400), 0, 0); image.Apply(); File.WriteAllBytes(Path.Combine(Evidence, "unity-comparison.png"), image.EncodeToPNG()); }
                finally { camera.targetTexture = null; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); UnityEngine.Object.DestroyImmediate(image); }
            } finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
