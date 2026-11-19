using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Orionis.ImportTests.Editor
{
    public static class HeroSaverDeformationImport
    {
        const string Folder = HeroSaverMotionImport.Folder;

        [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Upgrade HeroSaver leg and grip candidates")]
        static void UpgradeMenu() => Upgrade();

        [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Calibrate HeroSaver grips in crouch (Play mode)")]
        static void CalibrateMenu() => Calibrate();

        [MenuItem("Orionis/General Art Lab/Legacy Experiments/HeroSaver/Save HeroSaver grip defaults (Edit mode)")]
        static void SaveCalibrationMenu() => SaveCalibration();

        public static string Upgrade()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop the HeroSaver preview first.");
            var view = Object.FindAnyObjectByType<HeroSaverDiagnostic>();
            if (!view || !view.gameObject.scene.path.EndsWith("/HeroSaverDiagnostic.unity"))
                throw new InvalidOperationException("Open the HeroSaver diagnostic scene.");
            foreach (var rig in view.partRigs)
            {
                UpgradeLegs(rig);
                UpgradeGrips(rig);
                rig.Select(2, 1);
            }
            view.selectedMotion = 2;
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            EditorSceneManager.SaveScene(view.gameObject.scene);
            AssetDatabase.SaveAssets();
            if (File.Exists(Folder + "/grip-calibration.json")) return SaveCalibration();
            return "Whole-leg comparison weights and four captured-palm grip pivots installed.";
        }

        static void UpgradeLegs(HeroSaverParts rig)
        {
            var slot = rig.slots[2];
            var boots = rig.legs != null && rig.legs.boots != null && rig.legs.boots.Length > 0
                ? rig.legs.boots : slot.variants[0].objects;
            if (rig.legs != null && rig.legs.renderers != null && rig.legs.renderers.Length > 0) rig.legs.Apply(0);
            foreach (var obj in slot.variants[1].objects.Where(o => o && o.name.StartsWith("Calf correction")))
                Object.DestroyImmediate(obj);
            var skins = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s =>
                s.name.StartsWith("02_bodyLower") || s.name.StartsWith("03_unnamed_3") ||
                s.name.StartsWith("21_legs") || s.name.StartsWith("24_feet") || s.name.StartsWith("25_feet") ||
                s.name == "Candidate bodyLower" || (s.name.StartsWith("Export ") && s.name.EndsWith(" bodyLower"))).ToArray();
            var original = skins.Select(s => s.sharedMesh).ToArray();
            var corrected = skins.Select(CorrectLeg).ToArray();
            rig.legs = new HeroSaverLegWeights { renderers = skins, original = original, corrected = corrected, boots = boots };
            slot.label = "Leg deformation";
            slot.variants = new[] {
                new HeroSaverVariant { label = "Original weights", objects = Array.Empty<GameObject>() },
                new HeroSaverVariant { label = "Leg correction candidate", objects = Array.Empty<GameObject>() },
                new HeroSaverVariant { label = "Corrected legs / hidden boots", objects = Array.Empty<GameObject>() }
            };
        }

        static Mesh CorrectLeg(SkinnedMeshRenderer skin)
        {
            var mesh = Object.Instantiate(skin.sharedMesh);
            var weights = mesh.boneWeights;
            var points = mesh.vertices;
            var joints = new[] { "L", "R" }.Select(side => new {
                thigh = Array.FindIndex(skin.bones, b => b.name == "thigh." + side),
                shin = Array.FindIndex(skin.bones, b => b.name == "shin." + side)
            }).Where(pair => pair.thigh >= 0 && pair.shin >= 0).ToArray();
            if (joints.Length == 0) throw new InvalidOperationException("Leg bones missing from " + skin.name);
            for (int i = 0; i < weights.Length; i++)
            {
                var old = weights[i];
                var influences = new float[skin.bones.Length];
                influences[old.boneIndex0] += old.weight0; influences[old.boneIndex1] += old.weight1;
                influences[old.boneIndex2] += old.weight2; influences[old.boneIndex3] += old.weight3;
                var point = skin.transform.TransformPoint(points[i]);
                foreach (var pair in joints)
                {
                    float total = influences[pair.thigh] + influences[pair.shin];
                    if (total == 0) continue;
                    // Always measure in the captured bind frame, independent of
                    // the preview's current pose or Humanoid reference correction.
                    var knee = skin.transform.TransformPoint(mesh.bindposes[pair.shin].inverse.MultiplyPoint3x4(Vector3.zero));
                    var hip = skin.transform.TransformPoint(mesh.bindposes[pair.thigh].inverse.MultiplyPoint3x4(Vector3.zero));
                    var axis = hip - knee;
                    float station = Vector3.Dot(point - knee, axis) / axis.sqrMagnitude;
                    float lower = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.12f, .12f, station));
                    influences[pair.thigh] = total * (1 - lower);
                    influences[pair.shin] = total * lower;
                }
                var order = Enumerable.Range(0, influences.Length).OrderByDescending(j => influences[j]).Take(4).ToArray();
                float sum = order.Sum(j => influences[j]);
                if (sum < .999f) throw new InvalidOperationException("Leg correction discarded material weight in " + skin.name);
                weights[i] = new BoneWeight {
                    boneIndex0 = order[0], weight0 = influences[order[0]] / sum,
                    boneIndex1 = order[1], weight1 = influences[order[1]] / sum,
                    boneIndex2 = order[2], weight2 = influences[order[2]] / sum,
                    boneIndex3 = order.Length > 3 ? order[3] : 0, weight3 = order.Length > 3 ? influences[order[3]] / sum : 0
                };
            }
            mesh.boneWeights = weights;
            mesh.name = "Leg correction " + skin.name;
            var animator = skin.GetComponentInParent<Animator>();
            string rigName = animator && animator.avatar && animator.avatar.isHuman ? "Humanoid-" : "Generic-";
            string path = Folder + "/Meshes/Leg-" + rigName + skin.name.Replace(' ', '_') + ".mesh";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); return existing; }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void UpgradeGrips(HeroSaverParts rig)
        {
            if (rig.grips != null && rig.grips.Length >= 4) return;
            rig.grips = new HeroSaverGrip[4];
            rig.replacedHeldItems = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(s => s.name.StartsWith("30_itemR") || s.name.StartsWith("31_itemL")).ToArray();
            for (int hand = 0; hand < 2; hand++)
            {
                string side = hand == 0 ? "R" : "L";
                var bone = rig.GetComponentsInChildren<Transform>(true).Single(t => t.name == "hand." + side);
                var glove = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s =>
                    s.name.StartsWith(hand == 0 ? "26_glovesR" : "27_glovesL"));
                int handIndex = Array.FindIndex(glove.bones, b => b == bone);
                var points = glove.sharedMesh.vertices;
                var weights = glove.sharedMesh.boneWeights;
                var palm = Enumerable.Range(0, points.Length).Where(i => {
                    var w = weights[i];
                    return (w.boneIndex0 == handIndex ? w.weight0 : 0) + (w.boneIndex1 == handIndex ? w.weight1 : 0) +
                        (w.boneIndex2 == handIndex ? w.weight2 : 0) + (w.boneIndex3 == handIndex ? w.weight3 : 0) > .9f;
                }).Select(i => glove.transform.TransformPoint(points[i])).ToArray();
                if (palm.Length == 0) throw new InvalidOperationException("Cannot identify the hand surface.");
                var center = palm.Aggregate(Vector3.zero, (sum, p) => sum + p) / palm.Length;
                for (int variant = 0; variant < 2; variant++)
                {
                    var item = rig.slots[hand + 4].variants[variant].objects.Single();
                    var skin = item.GetComponent<SkinnedMeshRenderer>();
                    if (skin)
                    {
                        var replacement = new GameObject("Original held item " + side, typeof(MeshFilter), typeof(MeshRenderer));
                        replacement.transform.SetParent(skin.transform, false);
                        replacement.GetComponent<MeshFilter>().sharedMesh = skin.sharedMesh;
                        replacement.GetComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                        replacement.transform.SetParent(bone, true);
                        skin.gameObject.SetActive(false);
                        item = replacement;
                        rig.slots[hand + 4].variants[variant].objects = new[] { item };
                    }
                    var pivot = new GameObject("Grip " + side + " " + variant).transform;
                    pivot.SetParent(bone, false);
                    pivot.position = Vector3.Lerp(bone.position, center, .65f);
                    item.transform.SetParent(pivot, true);
                    rig.grips[hand * 2 + variant] = new HeroSaverGrip { pivot = pivot };
                }
            }
        }

        public static string Calibrate()
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("Play the HeroSaver preview.");
            var view = Object.FindAnyObjectByType<HeroSaverDiagnostic>();
            view.SelectMotion(2);
            view.Sample(0);
            var offsets = new JArray();
            for (int hand = 0; hand < 2; hand++)
                for (int variant = 0; variant < 2; variant++)
                {
                    foreach (var rig in view.partRigs) rig.Select(hand + 4, variant);
                    view.AlignGrip(hand);
                    var rotation = view.partRigs[1].grips[hand * 2 + variant].rotation;
                    offsets.Add(new JArray(rotation.x, rotation.y, rotation.z));
                }
            File.WriteAllText(Folder + "/grip-calibration.json", offsets.ToString());
            foreach (var rig in view.partRigs) { rig.Select(4, 2); rig.Select(5, 0); }
            Capture(view, "crouch-corrected");
            var pivotRotation = view.pivot.localRotation;
            view.pivot.localRotation = Quaternion.Euler(0, 80, 0);
            Capture(view, "crouch-side");
            view.pivot.localRotation = pivotRotation;
            return "Crouch grip axes aligned forward around captured palm pivots.";
        }

        public static void Capture(HeroSaverDiagnostic view, string name)
        {
            HeroSaverImport.Capture(view.previewCamera, view.ActiveActor.GetComponentsInChildren<SkinnedMeshRenderer>(),
                Folder + "/" + name + ".png");
        }

        public static string SaveCalibration()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop playback before saving grip defaults.");
            var view = Object.FindAnyObjectByType<HeroSaverDiagnostic>();
            var rotations = JArray.Parse(File.ReadAllText(Folder + "/grip-calibration.json"));
            foreach (var rig in view.partRigs)
            {
                for (int i = 0; i < 4; i++)
                    rig.grips[i].rotation = new Vector3((float)rotations[i][0], (float)rotations[i][1], (float)rotations[i][2]);
                rig.Select(2, 1); rig.Select(4, 2); rig.Select(5, 0);
                rig.Apply();
            }
            PrefabUtility.SaveAsPrefabAsset(view.partRigs[0].grips[1].pivot.gameObject, Folder + "/RightHandItem.prefab");
            PrefabUtility.SaveAsPrefabAsset(view.partRigs[0].grips[3].pivot.gameObject, Folder + "/LeftHandItem.prefab");
            foreach (var pair in new[] { (view.actor, "Generic"), (view.motionActor, "Humanoid") })
            {
                var copy = Object.Instantiate(pair.Item1.gameObject);
                copy.transform.SetParent(null, false);
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                copy.transform.localScale = Vector3.one;
                copy.SetActive(true);
                PrefabUtility.SaveAsPrefabAsset(copy, Folder + "/HeroSaverModular-" + pair.Item2 + ".prefab");
                Object.DestroyImmediate(copy);
            }
            view.selectedMotion = 2;
            EditorSceneManager.MarkSceneDirty(view.gameObject.scene);
            EditorSceneManager.SaveScene(view.gameObject.scene);
            AssetDatabase.SaveAssets();
            return "Leg comparison and per-item grip defaults saved with modular prefabs.";
        }
    }
}
