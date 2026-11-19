using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Orionis.RoomArtLab
{
    // Builds one prepared textured batch. Ordinary scenes and project settings stay intact.
    public sealed class MeshyTexturedBatchBuild
    {
        private readonly string Folder, Evidence, ComparisonName, MaterialName, Title, ScaleWarning;
        private readonly float Spacing;
        private readonly int ExpectedCount, Columns;
        private readonly bool FrontComparison;
        private float ViewScale => Spacing / 3.4f * Mathf.Max(Columns, Mathf.CeilToInt((float)ExpectedCount / Columns)) / 3f;
        private string ScenePath => Folder + "/Scenes/" + ComparisonName + ".unity";
        public MeshyTexturedBatchBuild(string folder, string evidence, string comparison, string material, string title, string scaleWarning, float spacing = 3.4f, int expectedCount = 9, int columns = 3, bool frontComparison = false)
        {
            Folder = folder; Evidence = Path.GetFullPath(evidence); ComparisonName = comparison;
            MaterialName = material; Title = title; ScaleWarning = scaleWarning; Spacing = spacing; ExpectedCount = expectedCount; Columns = columns; FrontComparison = frontComparison;
            if (expectedCount < 1 || columns < 1) throw new ArgumentOutOfRangeException("Expected positive batch count and columns.");
        }
        [Serializable] private sealed class Lod { public int triangles; }
        [Serializable] private sealed class Entry { public string id, category, family; public int triangles; public float[] dimensions_unity; public Lod lod1; }
        [Serializable] private sealed class Manifest { public Entry[] assets; }
        [Serializable] public sealed class Check { public string id; public int lod0Triangles, lod1Triangles; public Vector3 dimensions; public bool passed; }
        [Serializable] public sealed class Report { public bool passed; public string unity, scene; public int prefabCount, materialCount; public Check[] assets; public string[] warnings; }
        private Manifest Source() => JsonUtility.FromJson<Manifest>(File.ReadAllText(Folder + "/Data/manifest.json"));
        private void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

        public void BuildAndValidate()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop this art Editor's Play mode before building furniture.");
            var manifest = Source(); Require(manifest.assets.Length == ExpectedCount, "Unexpected separated source asset count.");
            foreach (string directory in new[] { "Materials", "Prefabs", "Scenes" }) Directory.CreateDirectory(Folder + "/" + directory);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (string file in new[] { "base-color.jpg", "normal.jpg", "metallic-roughness.jpg", "metallic-smoothness.png" }) {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Folder + "/Textures/" + file);
                importer.textureType = file == "normal.jpg" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = file == "base-color.jpg"; importer.alphaIsTransparency = false;
                importer.maxTextureSize = 2048; importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.isReadable = false; importer.mipmapEnabled = true;
                if (file == "normal.jpg") { importer.convertToNormalmap = false; importer.flipGreenChannel = false; }
                importer.SaveAndReimport();
            }
            var shader = Shader.Find("Orionis/Art/Meshy Furniture PBR"); Require(shader && shader.isSupported, "Furniture PBR shader unavailable.");
            string materialPath = Folder + "/Materials/" + MaterialName + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
            material.shader = shader; material.color = Color.white;
            material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/base-color.jpg"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/normal.jpg"));
            material.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/Textures/metallic-smoothness.png"));
            material.SetFloat("_Metallic", 1); material.SetFloat("_GlossMapScale", 1); material.SetFloat("_BumpScale", 1);
            EditorUtility.SetDirty(material);
            foreach (var entry in manifest.assets) {
                foreach (string quality in new[] { "LOD0", "LOD1" }) {
                    var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath(entry.id, quality));
                    Require(importer != null, "Missing FBX: " + entry.id + " " + quality);
                    importer.globalScale = 1; importer.useFileScale = true;
                    importer.importAnimation = false; importer.animationType = ModelImporterAnimationType.None;
                    importer.importCameras = false; importer.importLights = false;
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    importer.importNormals = ModelImporterNormals.Import; importer.importTangents = ModelImporterTangents.CalculateMikk;
                    importer.isReadable = false; importer.addCollider = false; importer.meshCompression = ModelImporterMeshCompression.Off;
                    importer.SaveAndReimport();
                }
                var previewScene = EditorSceneManager.NewPreviewScene();
                try {
                    var root = new GameObject(entry.id); SceneManager.MoveGameObjectToScene(root, previewScene);
                    var renderers = new Renderer[2][];
                    for (int i = 0; i < 2; i++) {
                        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(entry.id, "LOD" + i)), previewScene);
                        model.name = "LOD" + i; model.transform.SetParent(root.transform, false);
                        renderers[i] = model.GetComponentsInChildren<Renderer>();
                        foreach (var renderer in renderers[i]) { renderer.sharedMaterials = new[] { material }; GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, StaticEditorFlags.BatchingStatic); }
                    }
                    var bounds = BoundsOf(renderers[0]);
                    PropPlacementAnchors.AddAnchors(root, bounds);
                    var collider = root.AddComponent<BoxCollider>(); collider.center = bounds.center; collider.size = bounds.size;
                    var group = root.AddComponent<LODGroup>();
                    group.SetLODs(new[] { new LOD(.15f, renderers[0]), new LOD(.025f, renderers[1]) }); group.RecalculateBounds();
                    PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Prefabs/" + entry.id + ".prefab");
                } finally { EditorSceneManager.ClosePreviewScene(previewScene); }
            }
            AssetDatabase.SaveAssets();
            BuildComparison(manifest);
            Validate();
        }
        private string ModelPath(string id, string quality) => Folder + "/Models/" + id + "__" + quality + ".fbx";
        private Bounds BoundsOf(Renderer[] renderers) { Require(renderers.Length > 0, "Missing renderers"); var bounds = renderers[0].bounds; foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds); return bounds; }
        private int Triangles(GameObject root)
        {
            return root.GetComponentsInChildren<MeshFilter>().Sum(filter => {
                var mesh = filter.sharedMesh; Require(mesh && mesh.vertexCount > 0 && mesh.HasVertexAttribute(VertexAttribute.Normal) && mesh.HasVertexAttribute(VertexAttribute.TexCoord0), "Invalid geometry or missing normals/UVs");
                int total = 0; for (int i = 0; i < mesh.subMeshCount; i++) { Require(mesh.GetTopology(i) == MeshTopology.Triangles, "Nontriangle mesh"); total += (int)mesh.GetIndexCount(i) / 3; } return total;
            });
        }

        public Report Validate()
        {
            var manifest = Source(); var checks = new System.Collections.Generic.List<Check>();
            var active = SceneManager.GetActiveScene(); bool dirty = active.isDirty; int roots = active.GetRootGameObjects().Length;
            var scene = EditorSceneManager.NewPreviewScene();
            try {
                foreach (var entry in manifest.assets) {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Prefabs/" + entry.id + ".prefab"); Require(prefab, "Missing prefab: " + entry.id);
                    var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    var a = root.transform.Find("LOD0").gameObject; var b = root.transform.Find("LOD1").gameObject;
                    int full = Triangles(a), optimized = Triangles(b);
                    Require(full == entry.triangles && optimized == entry.lod1.triangles, "Geometry count changed: " + entry.id);
                    var bounds = BoundsOf(a.GetComponentsInChildren<Renderer>());
                    var expected = new Vector3(entry.dimensions_unity[0], entry.dimensions_unity[1], entry.dimensions_unity[2]);
                    Require(Vector3.Distance(bounds.size, expected) < .002f, "Incorrect orientation/scale: " + entry.id + " actual=" + bounds.size + " expected=" + expected);
                    Require(Mathf.Abs(bounds.min.y) < .001f && Mathf.Abs(bounds.center.x) < .001f && Mathf.Abs(bounds.center.z) < .001f, "Pivot not bottom center: " + entry.id);
                    Require(root.GetComponentsInChildren<Rigidbody>().Length == 0 && root.GetComponentsInChildren<MeshCollider>().Length == 0 && root.GetComponent<BoxCollider>(), "Collider setup invalid");
                    Require(root.GetComponent<LODGroup>().GetLODs().Length == 2, "Missing LODGroup");
                    foreach (var renderer in root.GetComponentsInChildren<Renderer>()) foreach (var mat in renderer.sharedMaterials)
                        Require(mat && mat.shader && mat.shader.isSupported && mat.GetTexture("_MainTex") && mat.GetTexture("_BumpMap") && mat.GetTexture("_MetallicGlossMap"), "Missing texture/material");
                    foreach (var transform in root.GetComponentsInChildren<Transform>()) Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) == 0, "Missing script");
                    checks.Add(new Check { id = entry.id, lod0Triangles = full, lod1Triangles = optimized, dimensions = bounds.size, passed = true });
                    UnityEngine.Object.DestroyImmediate(root);
                }
            } finally { EditorSceneManager.ClosePreviewScene(scene); }
            Require(SceneManager.GetActiveScene() == active && active.isDirty == dirty && active.GetRootGameObjects().Length == roots, "Ordinary active scene changed");
            var report = new Report { passed = true, unity = Application.unityVersion, scene = ScenePath, prefabCount = checks.Count, materialCount = 1, assets = checks.ToArray(), warnings = new[] { "Source is generated geometry; original disconnected shells and open/nonmanifold surfaces are preserved.", "Collider is a simple visual selection envelope; gameplay collision/service use is not authored.", ScaleWarning } };
            Directory.CreateDirectory(Evidence); File.WriteAllText(Path.Combine(Evidence, "unity-validation.json"), JsonUtility.ToJson(report, true) + "\n"); return report;
        }
        private void BuildComparison(Manifest manifest)
        {
            // Author a comparison rig in a PreviewScene, then reference that rig
            // from a minimal scene asset. The user's untitled scene stays intact.
            var scene = EditorSceneManager.NewPreviewScene();
            try {
                var owner = new GameObject(Title + " Comparison"); SceneManager.MoveGameObjectToScene(owner, scene);
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "Neutral comparison floor"; floor.transform.position = new Vector3(0, -.08f, 0); floor.transform.localScale = new Vector3(12 * ViewScale, .12f, 12 * ViewScale);
                floor.transform.SetParent(owner.transform, true);
                string floorPath = Folder + "/Materials/ComparisonFloor.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(floorPath);
                if (!mat) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, floorPath); }
                mat.color = new Color(.16f, .18f, .20f); mat.SetFloat("_Glossiness", 0); floor.GetComponent<Renderer>().sharedMaterial = mat;
                for (int i = 0; i < manifest.assets.Length; i++) {
                    var entry = manifest.assets[i];
                    var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Prefabs/" + entry.id + ".prefab"), scene);
                    root.transform.SetParent(owner.transform, false);
                    root.AddComponent<Orionis.Scale.GameScaleReference>();
                    root.transform.position = new Vector3((i % Columns - (Columns - 1) / 2f) * Spacing, 0, ((Mathf.CeilToInt((float)ExpectedCount / Columns) - 1) / 2f - i / Columns) * Spacing);
                    var label = new GameObject(entry.id + " label").AddComponent<TextMesh>(); label.text = entry.category.Replace("cargo-container", "Cargo container").Replace("storage-rack", "Storage rack").Replace("cargo-scanner", "Cargo scanner").Replace("medical-bed", "Medical bed").Replace("inspection-table", "Inspection table").Replace("fabrication-workbench", "Fabrication bench") + "\n" + entry.family; label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); label.GetComponent<Renderer>().sharedMaterial = label.font.material;
                    if (Columns > 3) label.text = (i + 1).ToString("00") + " · " + entry.category.Replace("-", " ");
                    label.transform.SetParent(owner.transform, false);
                    label.characterSize = (Columns > 3 ? .035f : .08f) * ViewScale; label.fontSize = 40; label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center; label.color = Color.white;
                    label.transform.position = root.transform.position + new Vector3(0, .025f, -1.1f * ViewScale); label.transform.rotation = Quaternion.Euler(90, 0, 0);
                }
                var light = new GameObject("Neutral key light").AddComponent<Light>(); light.type = LightType.Directional; light.intensity = .75f; light.transform.rotation = Quaternion.Euler(45, -25, 0);
                var fill = new GameObject("Neutral fill light").AddComponent<Light>(); fill.type = LightType.Directional; fill.intensity = .2f; fill.transform.rotation = Quaternion.Euler(35, 145, 0);
                light.transform.SetParent(owner.transform, true); fill.transform.SetParent(owner.transform, true);
                var overhead = Camera("Strict overhead", new Vector3(0, 15 * ViewScale, 0), new Vector3(90, 0, 0), 6.0f * ViewScale);
                var quarter = Camera("Three-quarter", new Vector3(FrontComparison ? -10 : 10, 12, FrontComparison ? 14 : -14) * ViewScale, Vector3.zero, Mathf.Max(6.4f, Spacing * 1.65f) * ViewScale); quarter.transform.LookAt(new Vector3(0, .4f, 0)); quarter.enabled = false;
                overhead.transform.SetParent(owner.transform, true); quarter.transform.SetParent(owner.transform, true);
                var occupied = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Where(s => s != scene)
                    .SelectMany(s => s.GetRootGameObjects()).SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject.layer).ToArray();
                int layer = Enumerable.Range(8, 24).Reverse().First(l => !occupied.Contains(l));
                foreach (var root in scene.GetRootGameObjects()) foreach (var transform in root.GetComponentsInChildren<Transform>(true)) transform.gameObject.layer = layer;
                foreach (var camera in new[] { overhead, quarter }) camera.cullingMask = 1 << layer;
                light.cullingMask = fill.cullingMask = 1 << layer;
                WriteComparisonScene(owner);
                Capture(scene, overhead, "unity-overhead.png"); Capture(scene, quarter, "unity-three-quarter.png");
                AssetDatabase.SaveAssets();
            } finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        private void WriteComparisonScene(GameObject owner)
        {
            string rigPath = Folder + "/Scenes/" + ComparisonName + "Rig.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(owner, rigPath);
            Require(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab.transform, out string guid, out long transformId), "Cannot resolve comparison rig");
            string yaml = "%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!1001 &100100000\nPrefabInstance:\n  m_ObjectHideFlags: 0\n  serializedVersion: 2\n  m_Modification:\n    serializedVersion: 3\n    m_TransformParent: {fileID: 0}\n    m_Modifications: []\n    m_RemovedComponents: []\n    m_RemovedGameObjects: []\n    m_AddedGameObjects: []\n    m_AddedComponents: []\n  m_SourcePrefab: {fileID: 100100000, guid: " + guid + ", type: 3}\n" +
                "--- !u!4 &100100001 stripped\nTransform:\n  m_CorrespondingSourceObject: {fileID: " + transformId + ", guid: " + guid + ", type: 3}\n  m_PrefabInstance: {fileID: 100100000}\n  m_PrefabAsset: {fileID: 0}\n" +
                "--- !u!1660057539 &9223372036854775807\nSceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n  - {fileID: 100100001}\n";
            File.WriteAllText(ScenePath, yaml); AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceSynchronousImport);
            var check = EditorSceneManager.OpenPreviewScene(ScenePath);
            try {
                Require(check.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<LODGroup>()).Count() == ExpectedCount, "Comparison scene must resolve all batch prefabs");
                Require(check.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).Count() == 2, "Comparison cameras missing");
            } finally { EditorSceneManager.ClosePreviewScene(check); }
        }
        private Camera Camera(string name, Vector3 position, Vector3 rotation, float size)
        {
            var camera = new GameObject(name).AddComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = size; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.08f, .09f, .11f); camera.nearClipPlane = .05f; camera.farClipPlane = 100;
            camera.transform.position = position; camera.transform.rotation = Quaternion.Euler(rotation); return camera;
        }
        private void Capture(Scene scene, Camera camera, string filename)
        {
            var target = RenderTexture.GetTemporary(1400, 1400, 24); var previous = RenderTexture.active; var texture = new Texture2D(1400, 1400, TextureFormat.RGB24, false);
            try {
                camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
                foreach (var root in scene.GetRootGameObjects()) foreach (var group in root.GetComponentsInChildren<LODGroup>()) group.ForceLOD(0);
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target; texture.ReadPixels(new Rect(0, 0, 1400, 1400), 0, 0); texture.Apply();
                File.WriteAllBytes(Path.Combine(Evidence, filename), texture.EncodeToPNG());
                Require(texture.GetPixels32().Count(p => p.r > 220 && p.b > 220 && p.g < 40) < 200, "Magenta material failure in comparison capture");
            } finally { camera.targetTexture = null; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); UnityEngine.Object.DestroyImmediate(texture); }
        }

        public void Open() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath); }
    }
}
