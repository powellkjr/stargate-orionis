using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Orionis.ArtLab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Orionis.Editor
{
    public static class ReweightedBodyBuilder
    {
        const string Folder = RiggedCharacterCandidateBuilder.Folder + "/Reweighted";
        const string OriginalPrefix = "Generated_Body_";
        const string RevisedPrefix = "Reweighted_Body_";

        [Serializable]
        sealed class Manifest
        {
            public RiggedCharacterCandidateBuilder.ModularEntry[] assets;
        }

        internal static int AddToPreview(GameActionPreview view)
        {
            var entries = JsonUtility.FromJson<Manifest>(File.ReadAllText(Folder + "/manifest.json")).assets;
            var panel = view.parts;
            var originals = panel.bodies.Where(name => name.StartsWith(OriginalPrefix, StringComparison.Ordinal)).ToArray();
            var revisions = entries.ToDictionary(entry => OriginalPrefix + entry.name.Substring(RevisedPrefix.Length));
            if (originals.Length != 9 || !originals.All(revisions.ContainsKey) || revisions.Count != originals.Length)
                throw new InvalidOperationException("Expected a reweighted mesh for each of the nine original Meshy bodies.");

            var choices = new List<string>();
            foreach (var name in panel.bodies)
            {
                if (name.StartsWith(RevisedPrefix, StringComparison.Ordinal)) continue;
                choices.Add(name);
                if (!revisions.TryGetValue(name, out var entry)) continue;
                if (!view.sourceRenderers.Any(renderer => renderer.name == entry.name))
                {
                    var original = view.sourceRenderers.Single(renderer => renderer.name == name);
                    RiggedCharacterCandidateBuilder.BuildPart(view, entry, Folder, targetMaterials: original.sharedMaterials);
                }
                choices.Add(entry.name);
            }
            panel.bodies = choices.ToArray();
            return revisions.Count;
        }

        public static string Install()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Character Art Lab playback before importing bodies.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save pending Art Lab scene edits before importing bodies.");

            var scene = SceneManager.GetActiveScene();
            if (scene.path != GameActionPreviewBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GameActionPreviewBuilder.ScenePath);
            var view = UnityEngine.Object.FindFirstObjectByType<GameActionPreview>();
            if (view == null || view.gameObject.scene != scene)
                throw new InvalidOperationException("Character Art Lab preview is missing.");
            int count = AddToPreview(view);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the Character Art Lab scene.");
            return $"Installed {count} reweighted Meshy choices beside their originals.";
        }

        public static string ShowCrouchComparison()
        {
            var view = UnityEngine.Object.FindFirstObjectByType<GameActionPreview>();
            if (!EditorApplication.isPlaying || view == null)
                throw new InvalidOperationException("Play the Character Art Lab first.");
            view.SelectAction(Array.FindIndex(view.actions, action => action.label == "Crouch · ready"));
            view.SetPaused(true);
            view.SetView(12, 25);
            view.parts.open = true;

            var baked = new Mesh();
            try
            {
                const string Outfit = "02_Standard_Field_Engineer";
                foreach (var name in new[] { "TS_Body_05_engineer", OriginalPrefix + Outfit, RevisedPrefix + Outfit })
                {
                    view.parts.SelectBody(Array.IndexOf(view.parts.bodies, name));
                    view.Sample(.45f);
                    var skin = view.sourceRenderers.OfType<SkinnedMeshRenderer>().Single(renderer => renderer.name == name);
                    skin.BakeMesh(baked);
                    if (!skin.enabled || baked.vertexCount != skin.sharedMesh.vertexCount ||
                        baked.vertices.Any(point => !float.IsFinite(point.sqrMagnitude)))
                        throw new InvalidOperationException("Could not display the crouch sample for " + name);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(baked);
            }
            return "Toon Engineer, original Meshy Engineer, and reweighted Meshy Engineer sampled on Crouch · ready at 45%. Reweighted version shown.";
        }
    }
}
