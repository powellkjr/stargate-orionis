using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Orionis.RoomArtLab.Tests
{
    public sealed class OffworldMapGeneratorTests
    {
        [TestCase("missing-operative-001", "HALLWAY")]
        [TestCase("missing-operative-001", "ADJACENT")]
        [TestCase("missing-operative-001", "OPEN")]
        [TestCase("last-transmission-001", "HALLWAY")]
        [TestCase("last-transmission-001", "ADJACENT")]
        [TestCase("last-transmission-001", "OPEN")]
        public void ExistingAuthoredStagesGenerateAndRenderInAnIsolatedPreview(string mission, string pattern)
        {
            var source = Path.Combine(MissionMapEditorWindow.RepositoryRoot, "demos/shared/data/offworld", mission + ".finalized.json");
            string before = File.ReadAllText(source);
            var authored = JObject.Parse(before);
            var scene = SceneManager.GetActiveScene();
            bool dirty = scene.isDirty;
            var window = ScriptableObject.CreateInstance<OffworldMapGeneratorWindow>();
            try {
                window.Generate(source, "lab-native-104729", pattern);
                var generated = window.Result;
                Assert.That((string)generated["status"], Is.EqualTo("VALID"));
                Assert.That((bool)generated["playable"], Is.False);
                var document = new MissionMapDocument(generated["document"].ToString());
                Assert.That(document.Rooms.Select(r => (string)r["stageId"]),
                    Is.EquivalentTo(authored["stages"].Select(r => (string)r["stageId"])));
                Assert.That(document.Instances, Is.Empty);
                foreach (var edge in document.Doors) {
                    var boundaries = document.Boundaries((string)edge["fromStageId"], (string)edge["toStageId"], (string)edge["directionFrom"]);
                    var anchor = document.Anchors.Single(a => (string)a["transitionId"] == (string)edge["transitionId"]);
                    Assert.That(boundaries.Any(b => JToken.DeepEquals(b["fromCell"], anchor["fromCell"]) &&
                        JToken.DeepEquals(b["toCell"], anchor["toCell"])), Is.True);
                }
                var preview = (RoomArtPreview)typeof(OffworldMapGeneratorWindow).GetField("preview", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
                Assert.That(preview.ContentRoot.gameObject.scene, Is.Not.EqualTo(scene));
                var names = preview.ContentRoot.GetComponentsInChildren<Transform>().Select(t => t.name).ToArray();
                Assert.That(names.Any(name => name.Contains("Straight")), Is.EqualTo(pattern != "OPEN"));
                Assert.That(File.ReadAllText(source), Is.EqualTo(before));
            } finally { Object.DestroyImmediate(window); }
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene));
            Assert.That(scene.isDirty, Is.EqualTo(dirty));
        }
    }
}
