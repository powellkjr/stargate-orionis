using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Orionis.Editor
{
    // Source assets and ordinary scenes remain untouched. No animation sampling.
    public static class HeadVariantReferenceExporter
    {
        const string Pack = "Assets/Toon_Soldiers/ToonSoldiers_2";
        const string Model = Pack + "/models/ToonSoldiers_customizable.FBX";
        const string Prefab = Pack + "/prefabs/ToonSoldiers_infantry.prefab";
        const string Head = "TS_Head_00_unequipped", Body = "TS_Body_07_unequipped";
        static readonly string[] Parts = { Head, Body, "TS_Head_08_beret", "TS_Head_01_infantry" };
        static readonly string[] Angles = { "front", "side", "three-quarter" };
        static readonly Vector3[] Directions = { Vector3.forward, Vector3.right, new Vector3(1, 0, 1).normalized };
        static string Output => Path.GetFullPath("../../artwork/toon-soldiers-generated-reference");
        [Serializable] public sealed class FileHash { public string path, sha256; }
        [Serializable] public sealed class Part
        {
            public string name, sourceModel, transformPath, rootBone;
            public string[] bones, materials;
            public Vector3 localPosition, localScale;
            public Quaternion localRotation;
            public Bounds characterBounds;
            public int vertices, triangles;
        }
        [Serializable] public sealed class Capture
        {
            public string file, category, angle;
            public string[] visibleParts;
            public Vector3 cameraPosition, target, directionFromTarget;
            public Quaternion cameraRotation;
            public float orthographicSize, foregroundFraction;
            public int width = 2048, height = 2048;
            public bool orthographic = true, passed;
        }
        [Serializable] public sealed class Bone { public string path; public Vector3 position; public Quaternion rotation; }
        [Serializable] public sealed class Report
        {
            public bool passed, sourceFilesUnchanged, sourceMaterialsUnchanged, ordinarySceneUnchanged;
            public string unity, sourcePrefab, sourceModel, pose, coordinateConvention, appearance, cameraPolicy;
            public string colorSpace, renderPipeline;
            public Vector3 keyEuler = new Vector3(35, -145, 0), fillEuler = new Vector3(15, 35, 0);
            public float keyIntensity = .8f, fillIntensity = .35f;
            public Part[] parts;
            public Bone[] attachmentBones;
            public FileHash[] sourceFiles;
            public Capture[] captures;
            public string[] limitations;
        }
        static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }
        static string Hash(string file) { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(file))).Replace("-", "").ToLowerInvariant(); }
        static string TransformPath(Transform t, Transform root) => AnimationUtility.CalculateTransformPath(t, root);
        static Bounds BoundsOf(SkinnedMeshRenderer skin)
        {
            var mesh = new Mesh();
            try {
                skin.BakeMesh(mesh, false);
                var points = mesh.vertices.Select(skin.transform.TransformPoint).ToArray(); Require(points.Length > 0, "Empty source mesh");
                var bounds = new Bounds(points[0], Vector3.zero); foreach (var p in points.Skip(1)) bounds.Encapsulate(p); return bounds;
            } finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }
        [MenuItem("Orionis/General Art Lab/Legacy Experiments/Export plain head variant references")]
        public static Report Export()
        {
            Require(new DirectoryInfo(Application.dataPath).Parent.Name == "OrionisArtLab", "Run only in the independent character Art Lab.");
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop Art Lab Play mode before reference capture.");
            var active = SceneManager.GetActiveScene(); bool dirty = active.isDirty; int rootCount = active.rootCount;
            string[] dependencies = AssetDatabase.GetDependencies(Prefab, true).Where(File.Exists)
                .SelectMany(p => File.Exists(p + ".meta") ? new[] { p, p + ".meta" } : new[] { p }).Distinct().OrderBy(p => p).ToArray();
            var hashes = dependencies.Select(p => new FileHash { path = p, sha256 = Hash(p) }).ToArray();
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab); Require(source, "Missing full-pack infantry prefab");
            var materials = source.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m).Distinct().ToArray();
            var materialStates = materials.Select(m => EditorJsonUtility.ToJson(m)).ToArray();
            var scene = EditorSceneManager.NewPreviewScene(); var captures = new List<Capture>(); Report report;
            try {
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(source, scene);
                Require(actor.transform.position == Vector3.zero && actor.transform.rotation == Quaternion.identity && actor.transform.localScale == Vector3.one, "Unexpected source root transform; inspect before export.");
                foreach (var animator in actor.GetComponentsInChildren<Animator>(true)) { animator.enabled = false; animator.fireEvents = false; animator.applyRootMotion = false; animator.runtimeAnimatorController = null; }
                foreach (var behaviour in actor.GetComponentsInChildren<MonoBehaviour>(true)) behaviour.enabled = false;
                var skins = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var selected = Parts.Select(n => skins.Single(s => s.name == n)).ToArray();
                foreach (var skin in selected) {
                    for (var t = skin.transform; t != null && t != actor.transform.parent; t = t.parent) t.gameObject.SetActive(true);
                    skin.updateWhenOffscreen = true; skin.forceMatrixRecalculationPerRender = true;
                }
                var partRecords = selected.Select(s => new Part {
                    name = s.name, sourceModel = AssetDatabase.GetAssetPath(s.sharedMesh), transformPath = TransformPath(s.transform, actor.transform),
                    rootBone = TransformPath(s.rootBone, actor.transform), bones = s.bones.Select(b => TransformPath(b, actor.transform)).ToArray(),
                    materials = s.sharedMaterials.Select(AssetDatabase.GetAssetPath).ToArray(), localPosition = s.transform.localPosition,
                    localRotation = s.transform.localRotation, localScale = s.transform.localScale, characterBounds = BoundsOf(s),
                    vertices = s.sharedMesh.vertexCount, triangles = Enumerable.Range(0, s.sharedMesh.subMeshCount).Sum(i => (int)s.sharedMesh.GetIndexCount(i) / 3)
                }).ToArray();
                Require(partRecords.All(p => p.sourceModel == Model), "Unexpected model reference");
                var head = partRecords.Single(p => p.name == Head); var body = partRecords.Single(p => p.name == Body);
                Require(Mathf.Abs(head.characterBounds.size.y - .54156f) < .02f, "Unexpected rest head height");
                Require(Mathf.Abs(body.characterBounds.size.x - 2.75352f) < .03f, "Unexpected rest arm span");
                foreach (var s in selected.Where(s => s.name != Body))
                    Require(s.bones.Select(b => b.name).OrderBy(n => n).SequenceEqual(new[] { "Bip001 Head", "Bip001 Spine" }), "Head skin binding changed");
                var headBounds = head.characterBounds; foreach (var p in partRecords.Where(p => p.name != Body)) headBounds.Encapsulate(p.characterBounds);
                var fullBounds = body.characterBounds; fullBounds.Encapsulate(head.characterBounds);
                var camera = new GameObject("Temporary reference camera").AddComponent<Camera>(); SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                camera.enabled = false; camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.18f, .18f, .18f, 1); camera.allowHDR = false; camera.allowMSAA = false; camera.nearClipPlane = .01f; camera.farClipPlane = 30;
                var cameraData = camera.GetUniversalAdditionalCameraData(); cameraData.renderPostProcessing = false; cameraData.antialiasing = AntialiasingMode.None;
                camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
                var occupied = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Where(s => s != scene).SelectMany(s => s.GetRootGameObjects()).SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject.layer).ToArray();
                int layer = Enumerable.Range(8, 24).Reverse().First(l => !occupied.Contains(l)); camera.cullingMask = 1 << layer;
                void Light(string name, Vector3 euler, float intensity) {
                    var light = new GameObject(name).AddComponent<Light>(); SceneManager.MoveGameObjectToScene(light.gameObject, scene);
                    light.type = LightType.Directional; light.color = Color.white; light.intensity = intensity; light.shadows = LightShadows.None;
                    light.cullingMask = 1 << layer; light.transform.rotation = Quaternion.Euler(euler);
                }
                Light("Neutral key", new Vector3(35, -145, 0), .8f); Light("Neutral fill", new Vector3(15, 35, 0), .35f);
                foreach (var t in actor.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
                void Capture(string file, string category, string angle, string[] visible, Vector3 target, float size, Vector3 direction) {
                    foreach (var renderer in actor.GetComponentsInChildren<Renderer>(true)) renderer.enabled = visible.Contains(renderer.name);
                    camera.orthographicSize = size; camera.transform.SetPositionAndRotation(target + direction * 8, Quaternion.LookRotation(-direction, Vector3.up));
                    var record = new Capture { file = file, category = category, angle = angle, visibleParts = visible, target = target, directionFromTarget = direction,
                        cameraPosition = camera.transform.position, cameraRotation = camera.transform.rotation, orthographicSize = size };
                    Render(camera, Path.Combine(Output, file), record); captures.Add(record);
                }
                float headScale = .5f, bodyScale = 1.65f;
                for (int i = 0; i < Angles.Length; i++) {
                    Capture("heads/" + Head + "_" + Angles[i] + ".png", "head", Angles[i], new[] { Head }, headBounds.center, headScale, Directions[i]);
                    Capture("bodies/" + Body + "_" + Angles[i] + ".png", "body", Angles[i], new[] { Body }, fullBounds.center, bodyScale, Directions[i]);
                    Capture("assembled/plain-body_plain-head_" + Angles[i] + ".png", "assembled", Angles[i], new[] { Body, Head }, fullBounds.center, bodyScale, Directions[i]);
                }
                var neck = actor.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Bip001 Neck").position;
                var neckTarget = new Vector3(0, neck.y + .025f, neck.z);
                for (int i = 0; i < Angles.Length; i++) Capture("fit/plain-body_plain-head_neck-interface_" + Angles[i] + ".png", "neck interface", Angles[i], new[] { Body, Head }, neckTarget, .26f, Directions[i]);
                Capture("fit/plain-body_plain-head_collar.png", "collar context", "front", new[] { Body, Head }, new Vector3(0, neck.y - .08f, neck.z), .62f, Directions[0]);
                foreach (string name in new[] { "TS_Head_08_beret", "TS_Head_01_infantry" }) Capture("fit/headwear-clearance_" + (name.Contains("beret") ? "beret" : "infantry") + ".png", "headwear clearance", "three-quarter", new[] { Body, name }, headBounds.center, headScale, Directions[2]);
                var boneNames = new[] { "Bip001 Head", "Bip001 Neck", "Bip001 Spine", "Backpack_container", "WeaponContainer", "WeaponContainer_L" };
                report = new Report {
                    unity = Application.unityVersion, sourceModel = Model, sourcePrefab = Prefab, parts = partRecords, captures = captures.ToArray(), sourceFiles = hashes,
                    colorSpace = QualitySettings.activeColorSpace.ToString(), renderPipeline = GraphicsSettings.currentRenderPipeline ? AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline) : "Built-in",
                    attachmentBones = actor.GetComponentsInChildren<Transform>(true).Where(t => boneNames.Contains(t.name)).Select(t => new Bone { path = TransformPath(t, actor.transform), position = actor.transform.InverseTransformPoint(t.position), rotation = Quaternion.Inverse(actor.transform.rotation) * t.rotation }).ToArray(),
                    pose = "Serialized vendor prefab rest pose; Animator disabled before capture. No Rebind, clip sampling or playback.",
                    coordinateConvention = "Unity character-space X right/Y up/Z front. Front camera +Z, right-side camera +X, three-quarter camera normalized(+X,+Z). No pitch.",
                    appearance = "Existing shared source materials/textures, no tint or atlas replacement; neutral white directional key/fill; opaque neutral gray background; no postprocessing.",
                    cameraPolicy = "2048px square orthographic. All head/clearance views size0.5 with shared head-envelope center; body/assembled size1.65 with shared assembly center; neck size0.26; collar context size0.62. Only camera framing changes.",
                    limitations = new[] { "Reference-only package, not generated geometry or a fitted replacement head.", "Skin/neck topology and weights still require Blender fit review before accepting a generated mesh.", "No separate hair/accessory category is added; optional headwear views are clearance context only.", "Materials/scale/proportions preserve imported source; images do not define new physical game dimensions." }
                };
            } finally { EditorSceneManager.ClosePreviewScene(scene); }
            report.sourceFilesUnchanged = hashes.All(h => File.Exists(h.path) && Hash(h.path) == h.sha256);
            report.sourceMaterialsUnchanged = materials.Select(m => EditorJsonUtility.ToJson(m)).SequenceEqual(materialStates);
            report.ordinarySceneUnchanged = SceneManager.GetActiveScene() == active && active.isDirty == dirty && active.rootCount == rootCount;
            Require(report.sourceFilesUnchanged && report.sourceMaterialsUnchanged && report.ordinarySceneUnchanged, "Source/ordinary-scene preservation check failed");
            report.passed = report.captures.Length == 15 && report.captures.All(c => c.passed);
            Require(report.passed, "Incomplete reference captures");
            Directory.CreateDirectory(Path.Combine(Output, "manifest"));
            File.WriteAllText(Path.Combine(Output, "manifest/reference-manifest.json"), JsonUtility.ToJson(report, true) + "\n"); return report;
        }
        static void Render(Camera camera, string file, Capture record)
        {
            var target = RenderTexture.GetTemporary(2048, 2048, 24, RenderTextureFormat.ARGB32); var previous = RenderTexture.active;
            var image = new Texture2D(2048, 2048, TextureFormat.RGB24, false);
            try {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 2048, 2048), 0, 0); image.Apply(); var pixels = image.GetPixels32();
                var background = pixels[0]; int foreground = 0, magenta = 0;
                for (int i = 0; i < pixels.Length; i++) { var p = pixels[i]; if (Math.Abs(p.r - background.r) + Math.Abs(p.g - background.g) + Math.Abs(p.b - background.b) > 25) foreground++; if (p.r > 220 && p.b > 220 && p.g < 40) magenta++; }
                record.foregroundFraction = (float)foreground / pixels.Length;
                Require(record.foregroundFraction > .008f && magenta < 50, "Empty/magenta reference: " + file);
                record.passed = true; Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllBytes(file, image.EncodeToPNG());
            } finally { camera.targetTexture = null; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); UnityEngine.Object.DestroyImmediate(image); }
        }
    }
}
