using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Orionis.ImportTests.Editor
{
    public static class HeroSaverMotionImport
    {
        public const string Folder = "Assets/ImportTests/HeroSaver/Modular";
        public const string Model = Folder + "/Source/HeroSaver-Humanoid.fbx";
        static readonly (string human, string bone)[] Mapping = {
            ("Hips","hips"), ("Spine","spine"), ("Chest","spine.002"), ("UpperChest","chest"),
            ("Neck","neck.002"), ("Head","head"),
            ("LeftShoulder","shoulder.L"), ("LeftUpperArm","upper_arm.L"), ("LeftLowerArm","forearm.L"), ("LeftHand","hand.L"),
            ("RightShoulder","shoulder.R"), ("RightUpperArm","upper_arm.R"), ("RightLowerArm","forearm.R"), ("RightHand","hand.R"),
            ("LeftUpperLeg","thigh.L"), ("LeftLowerLeg","shin.L"), ("LeftFoot","foot.L"),
            ("RightUpperLeg","thigh.R"), ("RightLowerLeg","shin.R"), ("RightFoot","foot.R")
        };

        public static string ProbeHumanoid()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop the HeroSaver preview first.");
            AssetDatabase.Refresh();
            var generic = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ImportTests/HeroSaver/Source/HeroSaver-FULLBODY-COLOR.fbx");
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            importer.isReadable = true;
            importer.importAnimation = false;
            var reference = Object.Instantiate(generic);
            reference.name = "HeroSaver-Humanoid";
            SkeletonBone[] skeleton;
            try
            {
                // The captured equipment pose is not Unity's Humanoid reference
                // pose. Use the same correction as Configure Avatar / Enforce T-Pose.
                var tool = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.AvatarSetupTool");
                var wrapper = tool.GetNestedType("BoneWrapper", BindingFlags.Public | BindingFlags.NonPublic);
                var bones = Array.CreateInstance(wrapper, (int)HumanBodyBones.LastBone);
                var transforms = reference.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < bones.Length; i++)
                {
                    string human = ((HumanBodyBones)i).ToString();
                    var mapping = Mapping.FirstOrDefault(pair => pair.human == human);
                    var bone = mapping.bone == null ? null : transforms.Single(t => t.name == mapping.bone);
                    bones.SetValue(Activator.CreateInstance(wrapper, HumanTrait.BoneName[i], bone), i);
                }
                var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                var errorMethod = tool.GetMethod("GetPoseError", flags);
                float before = (float)errorMethod.Invoke(null, new object[] { bones });
                tool.GetMethod("MakePoseValid", flags).Invoke(null, new object[] { bones });
                float after = (float)errorMethod.Invoke(null, new object[] { bones });
                Debug.Log($"HeroSaver Humanoid reference pose error: {before} -> {after}");
                skeleton = transforms.Select(t => new SkeletonBone {
                    name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale
                }).ToArray();
                File.WriteAllText(Folder + "/reference-pose-validation.json", new JObject {
                    ["before"] = before, ["after"] = after, ["correction"] = "Unity Enforce T-Pose on a temporary reference skeleton."
                }.ToString());
                if (!float.IsFinite(after) || after > .1f) throw new InvalidOperationException("Humanoid reference pose still exceeds Unity's alignment tolerance.");
            }
            finally { Object.DestroyImmediate(reference); }
            importer.humanDescription = new HumanDescription {
                human = Mapping.Select(pair => new HumanBone {
                    humanName = pair.human, boneName = pair.bone, limit = new HumanLimit { useDefaultValues = true }
                }).ToArray(),
                skeleton = skeleton,
                upperArmTwist = .5f, lowerArmTwist = .5f, upperLegTwist = .5f, lowerLegTwist = .5f,
                armStretch = .05f, legStretch = .05f
            };
            var original = (ModelImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(generic));
            foreach (var pair in original.GetExternalObjectMap()) importer.AddRemap(pair.Key, pair.Value);
            importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            var avatar = model.GetComponentInChildren<Animator>().avatar;
            var result = $"HeroSaver Humanoid avatar valid={avatar.isValid}, human={avatar.isHuman}";
            Debug.Log(result);
            if (!avatar.isValid || !avatar.isHuman) throw new InvalidOperationException(result);
            return result;
        }

        [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Install HeroSaver motions and modular parts")]
        static void InstallMenu() => Install();

        public static string Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop the isolated preview first.");
            AssetDatabase.Refresh();
            Directory.CreateDirectory(Folder + "/Materials");
            Directory.CreateDirectory(Folder + "/Meshes");
            var manifest = JObject.Parse(File.ReadAllText(Folder + "/manifest.json"));
            foreach (var entry in manifest["parts"]) PrepareMaterial(entry);
            var humanAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            if (!humanAsset.GetComponentInChildren<Animator>().avatar.isHuman) ProbeHumanoid();
            var crouchImporter = (ModelImporter)AssetImporter.GetAtPath(Folder + "/Source/Crouch.FBX");
            crouchImporter.animationType = ModelImporterAnimationType.Human;
            crouchImporter.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            crouchImporter.sourceAvatar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Orionis/Resources/OffworldCharacters/SOLDIER.prefab").GetComponentInChildren<Animator>().avatar;
            crouchImporter.importAnimation = true;
            crouchImporter.SaveAndReimport();
            var crouch = AssetDatabase.LoadAllAssetsAtPath(Folder + "/Source/Crouch.FBX").OfType<AnimationClip>().Single(c => !c.name.StartsWith("__preview"));
            var clips = new[] {
                AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Orionis/Resources/OffworldCharacters/Idle.anim"),
                AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Orionis/Resources/OffworldCharacters/Walk.anim"),
                crouch,
                AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Orionis/Resources/OffworldCharacters/LowReach.anim")
            };
            if (clips.Any(c => !c || !c.humanMotion)) throw new InvalidOperationException("Expected Humanoid game motion clips.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.path.EndsWith("/HeroSaverDiagnostic.unity") || scene.isDirty)
                throw new InvalidOperationException("Open the saved HeroSaver diagnostic scene before installing.");
            var view = Object.FindFirstObjectByType<HeroSaverDiagnostic>();
            if (view.motionActor) throw new InvalidOperationException("Modular preview already installed.");
            var motion = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            motion.name = "HeroSaver Humanoid motion preview";
            var animator = motion.GetComponentInChildren<Animator>();
            foreach (var skin in motion.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.quality = SkinQuality.Bone4;
                skin.updateWhenOffscreen = true;
                skin.forceMatrixRecalculationPerRender = true;
            }
            var original = view.actor.gameObject;
            // Fit modules while both characters are in the canonical bind frame.
            var localPosition = original.transform.localPosition;
            var localScale = original.transform.localScale;
            var localRotation = original.transform.localRotation;
            original.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            original.transform.localScale = Vector3.one;
            var genericParts = AddParts(original, manifest);
            var motionParts = AddParts(motion, manifest);
            PrefabUtility.SaveAsPrefabAsset(motion, Folder + "/HeroSaverModular-Humanoid.prefab");
            original.transform.localPosition = localPosition;
            original.transform.localScale = localScale;
            original.transform.localRotation = localRotation;
            motion.transform.SetParent(original.transform.parent, false);
            motion.transform.localPosition = localPosition;
            motion.transform.localScale = localScale;
            motion.transform.localRotation = localRotation;
            AlignMotionPreview(view, animator);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            motion.SetActive(false);
            view.motionActor = animator;
            view.motions = clips;
            view.partRigs = new[] { genericParts, motionParts };
            view.selectedMotion = 1;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save modular diagnostic.");
            AssetDatabase.SaveAssets();
            HeroSaverDeformationImport.Upgrade();
            HeroSaverKneeImport.Build();
            return "Installed Idle, Walk, Crouch and LowReach with whole-leg comparison and calibrated hand pivots.";
        }

        public static string RepairPreview()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop the preview before repairing it.");
            ProbeHumanoid();
            var sourceModel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ImportTests/HeroSaver/Source/HeroSaver-FULLBODY-COLOR.fbx"));
            try
            {
                foreach (var skin in sourceModel.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.name.StartsWith("24_feet") || s.name.StartsWith("25_feet")))
                    CorrectBoot(skin);
            }
            finally { Object.DestroyImmediate(sourceModel); }
            var view = Object.FindFirstObjectByType<HeroSaverDiagnostic>();
            if (AssetDatabase.GetAssetPath(view.motionActor.avatar) != Folder + "/KneeAlignedAvatar.asset")
                view.motionActor.avatar = AssetDatabase.LoadAssetAtPath<GameObject>(Model).GetComponentInChildren<Animator>().avatar;
            AlignMotionPreview(view, view.motionActor);
            view.selectedMotion = 1;
            foreach (var rig in view.partRigs)
            {
                rig.Select(2, 1);
                rig.Select(4, 2);
                rig.Select(5, 2);
            }
            foreach (var entry in JObject.Parse(File.ReadAllText(Folder + "/manifest.json"))["parts"]) PrepareMaterial(entry);
            var crouch = Object.Instantiate(view.motions[2]);
            crouch.name = "Crouch";
            string path = Folder + "/Crouch.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing) { EditorUtility.CopySerialized(crouch, existing); Object.DestroyImmediate(crouch); crouch = existing; }
            else AssetDatabase.CreateAsset(crouch, path);
            view.motions[2] = crouch;
            var scene = view.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            HeroSaverDeformationImport.Upgrade();
            HeroSaverKneeImport.Build();
            return "Reference pose, preview facing, leg candidates, hand pivots and motion labels repaired.";
        }

        public static string Review()
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play the HeroSaver diagnostic first.");
            var view = Object.FindFirstObjectByType<HeroSaverDiagnostic>();
            var report = new JObject { ["referencePose"] = JObject.Parse(File.ReadAllText(Folder + "/reference-pose-validation.json")),
                ["motions"] = new JArray(), ["modularSlots"] = new JArray(view.partRigs[0].slots.Select(s => s.label)) };
            for (int motion = 0; motion < view.motions.Length; motion++)
            {
                view.SelectMotion(motion);
                foreach (float phase in new[] { .25f, .75f })
                {
                    view.Sample(phase);
                    var skins = view.ActiveActor.GetComponentsInChildren<SkinnedMeshRenderer>();
                    var mesh = new Mesh();
                    try
                    {
                        foreach (var skin in skins)
                        {
                            skin.BakeMesh(mesh, true);
                            if (mesh.vertexCount == 0 || mesh.vertices.Any(v => !float.IsFinite(v.sqrMagnitude)))
                                throw new InvalidOperationException("Invalid motion skin " + skin.name);
                        }
                    }
                    finally { Object.DestroyImmediate(mesh); }
                    var actor = view.ActiveActor;
                    float Knee(HumanBodyBones hip, HumanBodyBones knee, HumanBodyBones ankle) =>
                        180 - Vector3.Angle(actor.GetBoneTransform(hip).position - actor.GetBoneTransform(knee).position,
                            actor.GetBoneTransform(ankle).position - actor.GetBoneTransform(knee).position);
                    ((JArray)report["motions"]).Add(new JObject {
                        ["clip"] = view.CurrentClip.name, ["phase"] = phase, ["visibleSkins"] = skins.Length,
                        ["leftKneeFlexDegrees"] = Knee(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
                        ["rightKneeFlexDegrees"] = Knee(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot)
                    });
                    HeroSaverImport.Capture(view.previewCamera, skins, Folder + "/motion-" + motion + "-" + phase.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + ".png");
                }
            }
            view.SelectMotion(1);
            view.Sample(.25f);
            foreach (int variant in new[] { 0, 1 })
            {
                foreach (var rig in view.partRigs) rig.Select(2, variant);
                HeroSaverImport.Capture(view.previewCamera, view.ActiveActor.GetComponentsInChildren<SkinnedMeshRenderer>(), Folder + "/shin-weights-" + variant + ".png");
            }
            foreach (var rig in view.partRigs)
            {
                rig.Select(0, 1); rig.Select(1, 1); rig.Select(3, 1);
                rig.Select(4, 1); rig.Select(5, 1);
            }
            HeroSaverImport.Capture(view.previewCamera, view.ActiveActor.GetComponentsInChildren<SkinnedMeshRenderer>(), Folder + "/female-modular-review.png");
            foreach (var rig in view.partRigs)
            {
                rig.Select(0, 0); rig.Select(1, 0); rig.Select(3, 0);
                rig.Select(4, 2); rig.Select(5, 2);
            }
            File.WriteAllText(Folder + "/motion-validation.json", report.ToString());
            view.Play();
            return "Reviewed four retargeted motions, both shin variants and the female modular candidate.";
        }

        static void AlignMotionPreview(HeroSaverDiagnostic view, Animator motion)
        {
            var report = JObject.Parse(File.ReadAllText("Assets/ImportTests/HeroSaver/Evidence/unity-validation.json"));
            var forward = report["sourceForwardInUnity"];
            motion.transform.localRotation = view.actor.transform.localRotation *
                Quaternion.LookRotation(new Vector3((float)forward[0], 0, (float)forward[2]), Vector3.up);
        }

        internal static void PrepareMaterial(JToken entry, string materialFolder = null)
        {
            foreach (var property in ((JObject)entry["textures"]).Properties())
            {
                var texture = (TextureImporter)AssetImporter.GetAtPath((string)property.Value);
                string previous = EditorJsonUtility.ToJson(texture);
                texture.sRGBTexture = property.Name == "colorAtlasMap" || property.Name == "emissiveAtlasMap";
                texture.textureCompression = TextureImporterCompression.Uncompressed;
                texture.wrapMode = TextureWrapMode.Clamp;
                if (EditorJsonUtility.ToJson(texture) != previous) texture.SaveAndReimport();
            }
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = (string)entry["name"] };
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>((string)entry["textures"]["colorAtlasMap"]));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>((string)entry["textures"]["packed"]));
            mat.SetFloat("_Metallic", 1);
            mat.SetFloat("_Smoothness", 1);
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>((string)entry["textures"]["emissiveAtlasMap"]));
            mat.SetColor("_EmissionColor", Color.white);
            mat.EnableKeyword("_EMISSION");
            bool cutout = ((string)entry["name"]).StartsWith("body");
            mat.SetFloat("_AlphaClip", cutout ? 1 : 0);
            mat.SetFloat("_Cutoff", .5f);
            if (cutout)
            {
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.renderQueue = 2450;
            }
            string path = (materialFolder ?? Folder + "/Materials") + "/" + (string)entry["name"] + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing) { EditorUtility.CopySerialized(mat, existing); Object.DestroyImmediate(mat); }
            else AssetDatabase.CreateAsset(mat, path);
        }

        static HeroSaverParts AddParts(GameObject actor, JObject manifest)
        {
            var originalSkins = actor.GetComponentsInChildren<SkinnedMeshRenderer>();
            GameObject[] Original(params string[] prefixes) => originalSkins.Where(s => prefixes.Any(p => s.name.StartsWith(p + "."))).Select(s => s.gameObject).ToArray();
            var variants = new Dictionary<string, GameObject>();
            foreach (var entry in manifest["parts"])
            {
                string name = (string)entry["name"];
                string file = name.StartsWith("item") ? name + "-character-space.fbx" : name + ".fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(Folder + "/Source/" + file);
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.importAnimation = false;
                importer.isReadable = true;
                importer.optimizeGameObjects = false;
                importer.SaveAndReimport();
                var temporary = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Source/" + file));
                temporary.transform.SetParent(actor.transform, false);
                var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/" + name + ".mat");
                var renderer = temporary.GetComponentsInChildren<Renderer>().Single();
                renderer.sharedMaterial = material;
                var part = renderer.gameObject;
                var transforms = actor.GetComponentsInChildren<Transform>(true).Where(t => !t.IsChildOf(temporary.transform)).ToArray();
                if (renderer is SkinnedMeshRenderer skin)
                {
                    var before = new Mesh();
                    skin.BakeMesh(before, true);
                    var reference = before.vertices.Select(v => skin.transform.TransformPoint(v)).ToArray();
                    var targets = skin.bones.Select(b => transforms.Single(t => t.name == b.name)).ToArray();
                    var root = transforms.Single(t => t.name == skin.rootBone.name);
                    part.transform.SetParent(actor.transform, true);
                    skin.bones = targets;
                    skin.rootBone = root;
                    skin.quality = SkinQuality.Bone4;
                    skin.updateWhenOffscreen = true;
                    skin.forceMatrixRecalculationPerRender = true;
                    skin.BakeMesh(before, true);
                    float error = before.vertices.Select((v, i) => Vector3.Distance(skin.transform.TransformPoint(v), reference[i])).Max();
                    Object.DestroyImmediate(before);
                    if (error > .001f) throw new InvalidOperationException("Modular bind frame mismatch " + name + ": " + error);
                }
                else
                {
                    var hand = transforms.Single(t => t.name == (string)entry["socket"]);
                    part.transform.SetParent(hand, true);
                }
                part.name = "Candidate " + name;
                variants[name] = part;
                if (part != temporary) Object.DestroyImmediate(temporary);
            }
            var correctedBoots = originalSkins.Where(s => s.name.StartsWith("24_feet") || s.name.StartsWith("25_feet")).Select(CorrectBoot).ToArray();
            HeroSaverVariant Choice(string label, params GameObject[] objects) => new HeroSaverVariant { label = label, objects = objects };
            HeroSaverSlot Slot(string label, params HeroSaverVariant[] choices) => new HeroSaverSlot { label = label, variants = choices };
            var component = actor.AddComponent<HeroSaverParts>();
            component.slots = new[] {
                Slot("Body reference", Choice("Original body", Original("02_bodyLower","03_unnamed_3","07_bodyUpper")), Choice("Female references (partial)", variants["bodyUpper"],variants["bodyLower"])),
                Slot("Chest", Choice("Original chest", Original("29_chest")), Choice("Female chest candidate", variants["chest"]), Choice("Hidden")),
                Slot("Boots / shin weights", Choice("Original weights", Original("24_feetR","25_feetL")), Choice("Calf correction candidate", correctedBoots), Choice("Hidden")),
                Slot("Leg clothing", Choice("Visible", Original("21_legs")), Choice("Hidden")),
                Slot("Right-hand item", Choice("Original", Original("30_itemR")), Choice("Modular right item", variants["itemR"]), Choice("Empty")),
                Slot("Left-hand item", Choice("Original", Original("31_itemL")), Choice("Modular left item", variants["itemL"]), Choice("Empty")),
                Slot("Backpack", Choice("Visible", Original("32_back")), Choice("Hidden")),
                Slot("Helmet", Choice("Visible", Original("28_helm")), Choice("Hidden")),
                Slot("Belt equipment", Choice("Visible", Original("33_sideItemR","34_sideItemL","35_sideItemBindR","36_sideItemBindL")), Choice("Hidden"))
            };
            if (component.slots.Any(s => s.variants[0].objects.Length == 0)) throw new InvalidOperationException("Missing original modular slot.");
            component.Apply();
            return component;
        }

        static GameObject CorrectBoot(SkinnedMeshRenderer source)
        {
            string side = source.name.StartsWith("24") ? "R" : "L";
            int thigh = Array.FindIndex(source.bones, b => b.name == "thigh." + side);
            int shin = Array.FindIndex(source.bones, b => b.name == "shin." + side);
            var mesh = Object.Instantiate(source.sharedMesh);
            var weights = mesh.boneWeights;
            for (int i = 0; i < weights.Length; i++)
            {
                var old = weights[i];
                var influences = new float[source.bones.Length];
                influences[old.boneIndex0] += old.weight0; influences[old.boneIndex1] += old.weight1;
                influences[old.boneIndex2] += old.weight2; influences[old.boneIndex3] += old.weight3;
                // This boot mesh belongs to calf and foot. The source's
                // thigh channel contains its calf influence, including the
                // ankle blend. Transfer that channel intact to the shin.
                influences[shin] += influences[thigh];
                influences[thigh] = 0;
                var order = Enumerable.Range(0, influences.Length).OrderByDescending(index => influences[index]).Take(4).ToArray();
                weights[i] = new BoneWeight { boneIndex0 = order[0], weight0 = influences[order[0]], boneIndex1 = order[1], weight1 = influences[order[1]],
                    boneIndex2 = order[2], weight2 = influences[order[2]], boneIndex3 = order.Length > 3 ? order[3] : 0,
                    weight3 = order.Length > 3 ? influences[order[3]] : 0 };
            }
            mesh.boneWeights = weights;
            string path = Folder + "/Meshes/Calf-" + side + ".mesh";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; }
            else AssetDatabase.CreateAsset(mesh, path);
            var corrected = Object.Instantiate(source.gameObject, source.transform.parent);
            corrected.name = "Calf correction " + side;
            corrected.GetComponent<SkinnedMeshRenderer>().sharedMesh = mesh;
            return corrected;
        }
    }
}
