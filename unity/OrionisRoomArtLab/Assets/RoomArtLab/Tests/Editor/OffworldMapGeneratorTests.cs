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
        [TestCase("hack-door-processing-to-lab")]
        [TestCase("enter-code-door-processing-to-lab")]
        public void AuthoredOptionalRecessRendersAndIsReachableWithoutChangingNominalDoors(string method)
        {
            var source = Path.Combine(MissionMapEditorWindow.RepositoryRoot, "demos/shared/data/offworld/missing-operative-001.finalized.json");
            string before = File.ReadAllText(source); var scene = SceneManager.GetActiveScene(); bool dirty = scene.isDirty;
            var window = ScriptableObject.CreateInstance<OffworldMapGeneratorWindow>();
            try {
                window.GenerateEnriched(source, "m2", method);
                var result = window.Result; var plan = result["trace"]["enrichment"];
                Assert.That((string)plan["status"], Is.EqualTo("ENRICHED"));
                Assert.That((string)plan["registry"]["provider"]["engine"], Is.EqualTo("demos/shared/mission-author"));
                Assert.That(JToken.DeepEquals(result["document"]["transitions"], plan["nominal"]["transitions"]), Is.True);
                foreach (var addition in plan["additions"]) {
                    Assert.That((string)addition["realization"]["recipeInstanceId"], Is.EqualTo(method));
                    string id = (string)addition["stageId"];
                    var stage = result["document"]["stages"].Single(s => (string)s["stageId"] == id);
                    var room = result["trace"]["placements"].Single(p => (string)p["stageId"] == id)["room"];
                    var cells = stage["cells"].Select(c => new Vector2Int((int)c["x"], (int)c["y"])).ToArray();
                    var start = new Vector2((float)room["x"] + .5f, (float)room["y"] + .5f);
                    var nav = new FurnitureNavigation(cells);
                    foreach (var c in addition["cells"])
                        Assert.That(nav.Plan(start, new Vector2((int)c["x"] + .5f, (int)c["y"] + .5f)), Is.Not.Empty);
                }
                var preview = (RoomArtPreview)typeof(OffworldMapGeneratorWindow).GetField("preview", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
                Assert.That(preview.ContentRoot.gameObject.scene, Is.Not.EqualTo(scene));
                Assert.That(File.ReadAllText(source), Is.EqualTo(before));
            } finally { Object.DestroyImmediate(window); }
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene)); Assert.That(scene.isDirty, Is.EqualTo(dirty));
        }

        [Test]
        public void ASourceWithoutAuthoredEnvironmentBindingsRemainsAnUnresolvedPreview()
        {
            var source = Path.Combine(MissionMapEditorWindow.RepositoryRoot, "demos/shared/data/offworld/last-transmission-001.finalized.json");
            var window = ScriptableObject.CreateInstance<OffworldMapGeneratorWindow>();
            try {
                window.GenerateEnriched(source, "m2");
                Assert.That((string)window.Result["status"], Is.EqualTo("VALID"));
                var plan = window.Result["trace"]["enrichment"];
                Assert.That((string)plan["status"], Is.EqualTo("UNRESOLVED"));
                Assert.That(plan["additions"], Is.Empty);
                Assert.That(plan["diagnostics"].Values<string>().Any(s => s.Contains("no authored Mission Author")), Is.True);
            } finally { Object.DestroyImmediate(window); }
        }

        [Test]
        public void CompatibleContentPassesClearanceAndExportsOnlyANewReviewedCopy()
        {
            var source = Path.Combine(MissionMapEditorWindow.RepositoryRoot, "demos/shared/data/offworld/last-transmission-001.finalized.json");
            string before = File.ReadAllText(source), path = Path.Combine(Path.GetTempPath(), "orionis-generated-review-" + System.Guid.NewGuid().ToString("N") + ".json");
            var scene = SceneManager.GetActiveScene(); bool dirty = scene.isDirty;
            var window = ScriptableObject.CreateInstance<OffworldMapGeneratorWindow>();
            try {
                window.GenerateContent(source, "m1b", true);
                Assert.That((string)window.Result["binding"]["status"], Is.EqualTo("READY_FOR_CLEARANCE"));
                var clearance = window.Result["binding"]["clearance"];
                Assert.That((string)clearance["status"], Is.EqualTo("PASSED"), clearance.ToString());
                Assert.That((int)clearance["routes"], Is.GreaterThan(0));
                Assert.Throws<System.InvalidOperationException>(() => window.ExportHandoff(source));
                window.ExportHandoff(path);
                MissionMapEditorWindow.ValidateFile(path);
                Assert.That((string)JObject.Parse(File.ReadAllText(path + ".review.json"))["binding"]["clearance"]["status"], Is.EqualTo("PASSED"));
                Assert.Throws<System.InvalidOperationException>(() => window.ExportHandoff(path));
                window.Result["provenance"]["sourceSha256"] = "stale";
                Assert.Throws<System.InvalidOperationException>(() => window.ExportHandoff(path + ".stale.json"));
                Assert.That(File.Exists(path + ".stale.json"), Is.False);
                Assert.That(File.ReadAllText(source), Is.EqualTo(before));
            } finally { Object.DestroyImmediate(window); if (File.Exists(path)) File.Delete(path); if (File.Exists(path + ".review.json")) File.Delete(path + ".review.json"); }
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene)); Assert.That(scene.isDirty, Is.EqualTo(dirty));
        }

        private static JObject ClearanceFixture()
        {
            return JObject.Parse(@"{'status':'READY_FOR_CLEARANCE','instances':[], 'mission':{
                'mission':{'missionId':'clearance-test'},'map':{'width':3,'height':1},
                'stages':[{'stageId':'room','cells':[{'x':0,'y':0},{'x':1,'y':0},{'x':2,'y':0}]}],
                'transitions':[],'instances':[], 'mapPresentation':{'version':1,'doorAnchors':[],
                'markerTypes':[{'id':'f','kind':'FURNITURE','width':1,'depth':1},{'id':'a','kind':'ACTOR_DESTINATION','width':0.2,'depth':0.2}],
                'markers':[{'id':'work','stageId':'room','typeId':'a','x':2.5,'y':0.5,'facing':0}]}}}");
        }

        [Test]
        public void ClearanceUsesActualFurnitureRoutesAndRejectsASealedWorkStation()
        {
            var binding = ClearanceFixture();
            Assert.That((string)GeneratedContentClearance.Check(binding)["status"], Is.EqualTo("PASSED"));
            ((JArray)binding["mission"]["mapPresentation"]["markers"]).Add(JObject.Parse(@"{'id':'blocker','stageId':'room','typeId':'f','x':1.5,'y':0.5,'facing':0}"));
            var blocked = GeneratedContentClearance.Check(binding);
            Assert.That((string)blocked["status"], Is.EqualTo("BLOCKED"));
            Assert.That((int)blocked["furniture"], Is.EqualTo(1));
            Assert.That(blocked["diagnostics"].Count(), Is.GreaterThan(0));
        }

        [Test]
        public void ClearanceRejectsOverlappingActorsAndUnreviewedContent()
        {
            var binding = ClearanceFixture();
            ((JArray)binding["instances"]).Add(JObject.Parse(@"{'instanceId':'a','stageId':'room','kind':'PERSON','position':{'x':1.5,'y':0.5}}"));
            ((JArray)binding["instances"]).Add(JObject.Parse(@"{'instanceId':'b','stageId':'room','kind':'PERSON','position':{'x':1.5,'y':0.5}}"));
            Assert.That(GeneratedContentClearance.Check(binding)["diagnostics"].Values<string>().Any(s => s.Contains("actor overlap")), Is.True);
            binding["status"] = "BLOCKED";
            Assert.That((string)GeneratedContentClearance.Check(binding)["status"], Is.EqualTo("BLOCKED"));
        }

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
                if (pattern == "HALLWAY") {
                    var halls = generated["trace"]["hallways"];
                    Assert.That(halls["junctions"].Count(), Is.GreaterThan(0));
                    Assert.That(halls["hiddenPassages"].Count(), Is.GreaterThan(0));
                    Assert.That(halls["blockedDoorIds"].Count(), Is.GreaterThan(0));
                    foreach (var passage in halls["hiddenPassages"])
                        foreach (var cell in passage["cells"])
                            Assert.That(halls["ordinaryCells"].Any(c => JToken.DeepEquals(c, cell)), Is.False);
                    var restored = ScriptableObject.CreateInstance<OffworldMapGeneratorWindow>();
                    try {
                        typeof(OffworldMapGeneratorWindow).GetMethod("Accept", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(restored, new object[] { generated });
                        Assert.That(JToken.DeepEquals(restored.Result["trace"]["hallways"], halls), Is.True);
                    } finally { Object.DestroyImmediate(restored); }
                }
                foreach (var edge in document.Doors) {
                    var boundaries = document.Boundaries((string)edge["fromStageId"], (string)edge["toStageId"], (string)edge["directionFrom"]);
                    var anchor = document.Anchors.Single(a => (string)a["transitionId"] == (string)edge["transitionId"]);
                    Assert.That(boundaries.Any(b => JToken.DeepEquals(b["fromCell"], anchor["fromCell"]) &&
                        JToken.DeepEquals(b["toCell"], anchor["toCell"])), Is.True);
                }
                var preview = (RoomArtPreview)typeof(OffworldMapGeneratorWindow).GetField("preview", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
                if (pattern == "HALLWAY") {
                    var modules = (System.Collections.Generic.IReadOnlyList<RoomArtModule>)typeof(RoomArtPreview).GetField("modules", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(preview);
                    foreach (string blocked in generated["trace"]["hallways"]["blockedDoorIds"].Values<string>()) {
                        var edge = document.Doors.Single(e => (string)e["transitionId"] == blocked);
                        var anchor = document.Anchors.Single(a => (string)a["transitionId"] == blocked);
                        foreach (bool from in new[] { true, false }) {
                            var c = anchor[from ? "fromCell" : "toCell"];
                            var cell = new Vector2Int((int)c["x"], -(int)c["y"] - 1);
                            var side = (RoomArtSide)System.Enum.Parse(typeof(RoomArtSide), (string)edge[from ? "directionFrom" : "directionTo"], true);
                            Assert.That(modules.Any(m => m.Cell == cell && m.Side == side && m.Role == RoomArtRole.Straight), Is.True);
                            Assert.That(modules.Any(m => m.Cell == cell && m.Side == side && m.Role == RoomArtRole.StraightDoor), Is.False);
                        }
                    }
                }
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
