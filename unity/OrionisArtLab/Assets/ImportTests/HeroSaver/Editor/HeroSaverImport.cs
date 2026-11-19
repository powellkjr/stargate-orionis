using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Orionis.ImportTests.Editor
{
    public static class HeroSaverImport
    {
        const string Folder = "Assets/ImportTests/HeroSaver";
        const string Fbx = Folder + "/Source/HeroSaver-FULLBODY-COLOR.fbx";
        const string Prefab = Folder + "/HeroSaver.prefab";
        const string Scene = Folder + "/HeroSaverDiagnostic.unity";

        [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Import and validate HeroSaver")]
        public static void Import()
        {
            try { Build(); }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (UnityEngine.Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        static string Part(string name) => name.Split('.')[0];
        static float[] V(Vector3 value) => new[] { value.x, value.y, value.z };
        static JObject BoundsJson(Bounds bounds) => new JObject { ["center"] = new JArray(V(bounds.center)), ["size"] = new JArray(V(bounds.size)) };

        static void Build()
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Stop playback before importing.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                Require(!SceneManager.GetSceneAt(i).isDirty, "Save existing scene edits before importing.");
            Require(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset, "Expected the existing URP quality pipeline.");
            Directory.CreateDirectory(Folder + "/Materials");
            Directory.CreateDirectory(Folder + "/Evidence");
            AssetDatabase.Refresh();
            var manifest = JObject.Parse(File.ReadAllText(Folder + "/import-manifest.json"));
            var parts = ((JArray)manifest["parts"]).ToDictionary(row => (string)row["mesh"]);
            var source = JObject.Parse(File.ReadAllText(Folder + "/Source/blender-inspection.json"));
            var importer = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            importer.isReadable = true;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.importBlendShapes = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.skinWeights = ModelImporterSkinWeights.Custom;
            importer.maxBonesPerVertex = 4;
            importer.minBoneWeight = .00001f;
            importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            var initial = Object.Instantiate(model);
            var materials = new Dictionary<string, Material>();
            var remaps = new Dictionary<AssetImporter.SourceAssetIdentifier, Material>();
            var previousRemaps = importer.GetExternalObjectMap();
            try
            {
                foreach (var skin in initial.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var id = Part(skin.name);
                    Require(parts.ContainsKey(id), "Unmapped part " + skin.name);
                    var row = parts[id];
                    var files = (JObject)row["files"];
                    foreach (var property in files.Properties())
                    {
                        var texture = (TextureImporter)AssetImporter.GetAtPath((string)property.Value);
                        string previousSettings = EditorJsonUtility.ToJson(texture);
                        texture.textureType = TextureImporterType.Default;
                        texture.sRGBTexture = property.Name == "colorAtlasMap" || property.Name == "emissiveAtlasMap";
                        texture.alphaSource = TextureImporterAlphaSource.FromInput;
                        texture.alphaIsTransparency = property.Name == "colorAtlasMap" && (string)row["alphaMode"] == "cutout";
                        texture.textureCompression = TextureImporterCompression.Uncompressed;
                        texture.mipmapEnabled = true;
                        texture.wrapMode = TextureWrapMode.Clamp;
                        texture.maxTextureSize = 4096;
                        if (EditorJsonUtility.ToJson(texture) != previousSettings) texture.SaveAndReimport();
                    }
                    var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = id };
                    mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>((string)files["colorAtlasMap"]));
                    mat.SetColor("_BaseColor", Color.white);
                    mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>((string)files["packed"]));
                    mat.SetFloat("_Metallic", 1);
                    mat.SetFloat("_Smoothness", 1);
                    mat.SetFloat("_SmoothnessTextureChannel", 0);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>((string)files["emissiveAtlasMap"]));
                    mat.SetColor("_EmissionColor", Color.white);
                    mat.EnableKeyword("_EMISSION");
                    mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                    bool cutout = (string)row["alphaMode"] == "cutout";
                    mat.SetFloat("_Surface", 0);
                    mat.SetFloat("_AlphaClip", cutout ? 1 : 0);
                    mat.SetFloat("_Cutoff", .5f);
                    if (cutout) mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", cutout ? "TransparentCutout" : "Opaque");
                    mat.renderQueue = cutout ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry;
                    string path = Folder + "/Materials/" + id + ".mat";
                    var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (existing) { EditorUtility.CopySerialized(mat, existing); Object.DestroyImmediate(mat); mat = existing; }
                    else AssetDatabase.CreateAsset(mat, path);
                    materials[id] = mat;
                    foreach (var original in skin.sharedMaterials)
                    {
                        var previous = previousRemaps.Where(pair => pair.Value == original).ToArray();
                        var identifier = previous.Length == 1 ? previous[0].Key :
                            new AssetImporter.SourceAssetIdentifier(typeof(Material), original.name);
                        remaps[identifier] = mat;
                    }
                }
            }
            finally { Object.DestroyImmediate(initial); }
            AssetDatabase.SaveAssets();
            importer = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            foreach (var pair in remaps) importer.AddRemap(pair.Key, pair.Value);
            importer.SaveAndReimport();

            var clips = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(clip => !clip.name.StartsWith("__preview")).ToArray();
            Require(clips.Length == 1, "Expected exactly one imported joint-test animation.");
            var clip = clips.Single();
            var prefab = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx));
            prefab.name = "HeroSaver";
            var actor = prefab.GetComponentInChildren<Animator>();
            Require(actor && actor.avatar && actor.avatar.isValid && !actor.avatar.isHuman, "Generic avatar is invalid.");
            actor.applyRootMotion = false;
            actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var skins = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Require(skins.Length == 24 && skins.Select(s => Part(s.name)).Distinct().Count() == 24, "Expected 24 separate weighted parts.");
            var skeleton = ((JArray)source["bones"]).Values<string>().ToArray();
            Require(skeleton.Length == 22 && skeleton.All(name => prefab.GetComponentsInChildren<Transform>(true).Count(t => t.name == name) == 1), "Skeleton does not match the 22 source bones.");
            var report = new JObject {
                ["pipeline"] = AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline),
                ["genericAvatarValid"] = true, ["humanoid"] = "Not required for the supplied Generic diagnostic. Existing game clips use a different skeleton and cannot be assigned directly.",
                ["clip"] = clip.name, ["clipSeconds"] = clip.length, ["clipFps"] = clip.frameRate,
                ["bones"] = new JArray(skeleton), ["parts"] = new JArray(), ["joints"] = new JArray(),
                ["emission"] = "All 24 supplied emission maps contain black RGB. Connected with sRGB import and unit emission.",
                ["alpha"] = "UV-covered alpha selects cutout for eyes and 03_unnamed_3. Other parts are opaque. Custom HeroForge alpha and sheen remain approximate."
            };
            var bounds = skins.Select(s => new Bounds()).ToArray();
            var rigidErrors = new float[skins.Length];
            var rigidRest = new Vector3[skins.Length][];
            var rigidBones = skins.Select(s => {
                var weights = s.sharedMesh.boneWeights;
                return weights.All(w => w.weight0 > .99999f && w.boneIndex0 == weights[0].boneIndex0)
                    ? s.bones[weights[0].boneIndex0] : null;
            }).ToArray();
            var moved = skeleton.ToDictionary(name => name, name => 0f);
            clip.SampleAnimation(prefab, 0);
            var restRotations = skeleton.ToDictionary(name => name, name => prefab.GetComponentsInChildren<Transform>(true).Single(t => t.name == name).localRotation);
            var baked = new Mesh();
            try
            {
                for (int frame = 0; frame <= Mathf.CeilToInt(clip.length * clip.frameRate); frame++)
                {
                    float time = Mathf.Min(frame / clip.frameRate, clip.length);
                    clip.SampleAnimation(prefab, time);
                    foreach (var bone in prefab.GetComponentsInChildren<Transform>(true).Where(t => moved.ContainsKey(t.name)))
                        moved[bone.name] = Mathf.Max(moved[bone.name], Quaternion.Angle(restRotations[bone.name], bone.localRotation));
                    for (int i = 0; i < skins.Length; i++)
                    {
                        skins[i].BakeMesh(baked, true);
                        Require(baked.vertexCount == skins[i].sharedMesh.vertexCount && baked.vertices.All(v => float.IsFinite(v.sqrMagnitude)), "Nonfinite skin " + skins[i].name);
                        var boundsTransform = skins[i].rootBone ? skins[i].rootBone : skins[i].transform;
                        var boundsMatrix = boundsTransform.worldToLocalMatrix * skins[i].transform.localToWorldMatrix;
                        var vertices = baked.vertices;
                        for (int vertex = 0; vertex < vertices.Length; vertex++)
                        {
                            var point = boundsMatrix.MultiplyPoint3x4(vertices[vertex]);
                            if (frame == 0 && vertex == 0) bounds[i] = new Bounds(point, Vector3.zero);
                            else bounds[i].Encapsulate(point);
                        }
                        if (rigidBones[i])
                        {
                            var points = baked.vertices;
                            var samples = new[] { 0, points.Length / 2, points.Length - 1 }.Select(index =>
                                rigidBones[i].InverseTransformPoint(skins[i].transform.TransformPoint(points[index]))).ToArray();
                            if (frame == 0) rigidRest[i] = samples;
                            else for (int sample = 0; sample < samples.Length; sample++)
                                rigidErrors[i] = Mathf.Max(rigidErrors[i], Vector3.Distance(samples[sample], rigidRest[i][sample]));
                        }
                    }
                }
                clip.SampleAnimation(prefab, 0);
                var global = skins[0].bounds;
                foreach (var skin in skins) global.Encapsulate(skin.bounds);
                report["sourceRestWorldBounds"] = BoundsJson(global);
                for (int i = 0; i < skins.Length; i++)
                {
                    var skin = skins[i];
                    string id = Part(skin.name);
                    Require(skin.sharedMaterials.Length == 1 && skin.sharedMaterial == materials[id] && skin.sharedMaterial.shader.isSupported, "Missing/unsupported material " + id);
                    Require(skin.sharedMesh.uv.Length == skin.sharedMesh.vertexCount, "Missing UVs " + id);
                    var expected = ((JArray)source["parts"]).Single(p => (string)p["name"] == id);
                    Require(skin.sharedMesh.triangles.Length / 3 == (int)expected["triangles"], "Topology changed for " + id);
                    Require(skin.bones.All(b => b && skeleton.Contains(b.name)), "Invalid bone binding " + id);
                    var weights = skin.sharedMesh.boneWeights;
                    Require(weights.All(w => Mathf.Abs(w.weight0 + w.weight1 + w.weight2 + w.weight3 - 1) < .0001f), "Unnormalized weights " + id);
                    var boundScale = skin.rootBone ? skin.rootBone.lossyScale : skin.transform.lossyScale;
                    var padding = new Vector3(.01f / Mathf.Abs(boundScale.x), .01f / Mathf.Abs(boundScale.y), .01f / Mathf.Abs(boundScale.z));
                    bounds[i].Expand(bounds[i].size * .06f + padding);
                    skin.localBounds = bounds[i];
                    skin.quality = SkinQuality.Bone4;
                    skin.updateWhenOffscreen = true;
                    skin.forceMatrixRecalculationPerRender = true;
                    ((JArray)report["parts"]).Add(new JObject {
                        ["part"] = id, ["vertices"] = skin.sharedMesh.vertexCount, ["triangles"] = skin.sharedMesh.triangles.Length / 3,
                        ["material"] = AssetDatabase.GetAssetPath(skin.sharedMaterial), ["alphaMode"] = (string)parts[id]["alphaMode"],
                        ["rigidAttachmentBone"] = rigidBones[i] ? rigidBones[i].name : null,
                        ["rigidAttachmentMaxError"] = rigidErrors[i],
                        ["sampledBounds"] = BoundsJson(bounds[i]), ["boundInfluences"] = new JArray(skin.bones.Where((b, index) => weights.Any(w => w.boneIndex0 == index && w.weight0 > 0 || w.boneIndex1 == index && w.weight1 > 0 || w.boneIndex2 == index && w.weight2 > 0 || w.boneIndex3 == index && w.weight3 > 0)).Select(b => b.name))
                    });
                    Require(rigidErrors[i] < .001f, "Rigid attachment drift " + id);
                }
                foreach (var pair in moved) ((JArray)report["joints"]).Add(new JObject { ["bone"] = pair.Key, ["maxLocalRotationDegrees"] = pair.Value });
                Require(moved.Where(p => p.Key != "root").All(p => p.Value > 1), "A diagnostic joint did not animate.");
            }
            finally { Object.DestroyImmediate(baked); }

            string controllerPath = Folder + "/HeroSaverDiagnostic.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                controller.AddMotion(clip);
            }
            actor.runtimeAnimatorController = controller;
            Require(PrefabUtility.SaveAsPrefabAsset(prefab, Prefab), "Could not save prefab.");
            Object.DestroyImmediate(prefab);
            AssetDatabase.SaveAssets();
            BuildScene(clip, manifest, report);
            File.WriteAllText(Folder + "/Evidence/unity-validation.json", report.ToString() + "\n");
            AssetDatabase.Refresh();
            Debug.Log("HEROSAVER_IMPORT_COMPLETE: 24 parts, 22 Generic bones, all diagnostic frames checked.");
        }

        static void BuildScene(AnimationClip clip, JObject manifest, JObject report)
        {
            // Bootstrap's ambient settings and the live map's key light are
            // copied into a separate diagnostic scene, alongside real room art.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.212f, .227f, .259f);
            RenderSettings.ambientIntensity = 1;
            var pivot = new GameObject("HeroSaver review pivot");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
            instance.transform.SetParent(pivot.transform, false);
            var skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
            // Preserve the source model units in the reusable prefab.
            var body = skins.Where(s => !Part(s.name).Contains("item") && !Part(s.name).Contains("Item")).ToArray();
            var bodyBounds = RestBounds(body);
            float scale = Orionis.Scale.GameScale.ReferenceHeight / bodyBounds.size.y;
            instance.transform.localScale = Vector3.one * scale;
            instance.transform.localPosition = Vector3.up * (-bodyBounds.min.y * scale);
            var positioned = RestBounds(skins);
            report["previewScale"] = scale;
            report["previewScaleReason"] = "Review instance body height normalized to 1.8m. Reusable prefab preserves source units.";
            var light = new GameObject("Map key light", typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.transform.rotation = Quaternion.Euler(55, -35, 0);
            var camera = new GameObject("HeroSaver diagnostic camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.035f, .055f, .07f);
            camera.orthographic = true;
            camera.orthographicSize = 1.65f;
            camera.nearClipPlane = .01f;
            camera.farClipPlane = 100;
            camera.allowHDR = false;
            camera.GetUniversalAdditionalCameraData().SetRenderer(1);
            var face = skins.Single(s => Part(s.name) == "16_face").bounds.center;
            var head = instance.GetComponentsInChildren<Transform>().Single(t => t.name == "head");
            var forward = face - head.position;
            forward.y = 0;
            Require(forward.sqrMagnitude > .00001f, "Cannot identify the facial forward direction.");
            forward.Normalize();
            report["sourceForwardInUnity"] = new JArray(V(forward));
            camera.transform.position = positioned.center + forward * 5 + Vector3.up * .7f;
            camera.transform.LookAt(positioned.center);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Room-scale floor reference";
            floor.transform.position = new Vector3(0, -.075f, 0);
            floor.transform.localScale = new Vector3(6, .1f, 6);
            var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            floorMat.SetColor("_BaseColor", new Color(.15f, .18f, .21f));
            floorMat.SetFloat("_Smoothness", .15f);
            string floorPath = Folder + "/Materials/ReviewFloor.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(floorPath);
            if (!existing) AssetDatabase.CreateAsset(floorMat, floorPath);
            else { Object.DestroyImmediate(floorMat); floorMat = existing; }
            floor.GetComponent<Renderer>().sharedMaterial = floorMat;
            var diagnostic = new GameObject("Joint test playback").AddComponent<HeroSaverDiagnostic>();
            diagnostic.actor = instance.GetComponentInChildren<Animator>();
            diagnostic.clip = clip;
            diagnostic.previewCamera = camera;
            diagnostic.pivot = pivot.transform;
            diagnostic.joints = ((JArray)manifest["joints"]).Select(row => (string)row["bone"]).ToArray();
            Capture(camera, skins, Folder + "/Evidence/front.png");
            pivot.transform.rotation = Quaternion.Euler(0, 180, 0);
            Capture(camera, skins, Folder + "/Evidence/back.png");
            pivot.transform.rotation = Quaternion.identity;
            CaptureParts(camera, skins, floor);
            var joints = (JArray)manifest["joints"];
            for (int i = 0; i < joints.Count; i++)
            {
                clip.SampleAnimation(instance, (i + 1) * 10f / clip.frameRate);
                Capture(camera, skins, Folder + "/Evidence/joint-" + (string)joints[i]["bone"] + ".png");
            }
            clip.SampleAnimation(instance, 0);
            Require(EditorSceneManager.SaveScene(scene, Scene), "Could not save diagnostic scene.");
            report["lighting"] = "Existing URP forward renderer, Bootstrap flat ambient RGB .212/.227/.259, map directional intensity 1.15 at Euler 55/-35/0.";
        }

        static void CaptureParts(Camera camera, SkinnedMeshRenderer[] skins, GameObject floor)
        {
            const int cell = 320;
            var atlas = new Texture2D(cell * 6, cell * 4, TextureFormat.RGB24, false);
            var render = new RenderTexture(cell, cell, 24);
            var previous = RenderTexture.active;
            var position = camera.transform.position;
            var rotation = camera.transform.rotation;
            float zoom = camera.orthographicSize;
            var facing = -camera.transform.forward;
            try
            {
                floor.SetActive(false);
                camera.targetTexture = render;
                var ordered = skins.OrderBy(s => Part(s.name), StringComparer.Ordinal).ToArray();
                for (int i = 0; i < ordered.Length; i++)
                {
                    foreach (var skin in skins) skin.enabled = skin == ordered[i];
                    var bounds = RestBounds(new[] { ordered[i] });
                    camera.orthographicSize = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)) * .65f;
                    camera.transform.position = bounds.center + facing * 5;
                    camera.transform.LookAt(bounds.center);
                    using (new BakedPose(new[] { ordered[i] })) camera.Render();
                    RenderTexture.active = render;
                    atlas.ReadPixels(new Rect(0, 0, cell, cell), (i % 6) * cell, (3 - i / 6) * cell);
                }
                atlas.Apply();
                File.WriteAllBytes(Folder + "/Evidence/parts.png", atlas.EncodeToPNG());
            }
            finally
            {
                foreach (var skin in skins) skin.enabled = true;
                floor.SetActive(true);
                camera.transform.SetPositionAndRotation(position, rotation);
                camera.orthographicSize = zoom;
                camera.targetTexture = null;
                RenderTexture.active = previous;
                render.Release();
                Object.DestroyImmediate(render);
                Object.DestroyImmediate(atlas);
            }
        }

        static Bounds RestBounds(IEnumerable<SkinnedMeshRenderer> skins)
        {
            var result = new Bounds();
            bool first = true;
            var mesh = new Mesh();
            try
            {
                foreach (var skin in skins)
                {
                    skin.BakeMesh(mesh, true);
                    foreach (var point in mesh.vertices)
                    {
                        var world = skin.transform.TransformPoint(point);
                        if (first) { result = new Bounds(world, Vector3.zero); first = false; }
                        else result.Encapsulate(world);
                    }
                }
            }
            finally { Object.DestroyImmediate(mesh); }
            return result;
        }

        // Editor captures share one frame, so render fresh CPU-baked geometry
        // for each pose instead of reusing Unity's per-frame GPU skin cache.
        sealed class BakedPose : IDisposable
        {
            readonly List<(SkinnedMeshRenderer skin, GameObject snapshot, Mesh mesh)> entries =
                new List<(SkinnedMeshRenderer, GameObject, Mesh)>();

            public BakedPose(IEnumerable<SkinnedMeshRenderer> skins)
            {
                foreach (var skin in skins.Where(s => s.enabled))
                {
                    var mesh = new Mesh();
                    skin.BakeMesh(mesh, true);
                    var snapshot = new GameObject("Pose render snapshot", typeof(MeshFilter), typeof(MeshRenderer));
                    snapshot.transform.SetParent(skin.transform, false);
                    snapshot.layer = skin.gameObject.layer;
                    snapshot.GetComponent<MeshFilter>().sharedMesh = mesh;
                    snapshot.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                    skin.enabled = false;
                    entries.Add((skin, snapshot, mesh));
                }
            }

            public void Dispose()
            {
                foreach (var entry in entries)
                {
                    entry.skin.enabled = true;
                    Object.DestroyImmediate(entry.snapshot);
                    Object.DestroyImmediate(entry.mesh);
                }
            }
        }

        internal static void Capture(Camera camera, SkinnedMeshRenderer[] skins, string path)
        {
            var render = new RenderTexture(1200, 1200, 24);
            var previous = RenderTexture.active;
            var texture = new Texture2D(1200, 1200, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = render;
                using (new BakedPose(skins)) camera.Render();
                RenderTexture.active = render;
                texture.ReadPixels(new Rect(0, 0, 1200, 1200), 0, 0);
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                render.Release();
                Object.DestroyImmediate(render);
                Object.DestroyImmediate(texture);
            }
        }

        [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Open HeroSaver diagnostic")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Scene);

        }
    }
}
