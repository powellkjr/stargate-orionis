using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Orionis.RoomArtLab.Tests
{
    public sealed class MissionMapEditorTests
    {
        private string temporary;
        private static string Fixture(string name = "missing-operative-001") => Path.Combine(MissionMapEditorWindow.RepositoryRoot, "demos/shared/data/offworld/" + name + ".finalized.json");
        private static MissionMapDocument Load() => new MissionMapDocument(File.ReadAllText(Fixture()));
        [SetUp] public void Setup() { temporary = Path.Combine(Path.GetTempPath(), "orionis map " + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(temporary); }
        [TearDown] public void Cleanup()
        {
            foreach (var window in Resources.FindObjectsOfTypeAll<MissionMapEditorWindow>().Where(w =>
                w.titleContent.text == "Map editor input test" || w.titleContent.text == "Orionis.RoomArtLab.MissionMapEditorWindow")) {
                window.DiscardChanges(); Undo.ClearUndo(window); window.Close();
            }
            if (Directory.Exists(temporary)) Directory.Delete(temporary, true);
        }
        [Test] public void EditingRoundTripPreservesEveryUnownedGameplayTreeAndUnknownField()
        {
            var document = Load(); var before = (JObject)document.Root.DeepClone();
            document.Root["futureAuthorNotes"] = new JObject { ["value"] = "do not discard", ["number"] = 1234567890123456789L, ["timestampText"] = "2026-10-31T00:00:00.000Z" };
            document.PutType("actor", "Talk here", "ACTOR_DESTINATION", .5, .5);
            document.PutMarker("talk", "Talk destination", "actor", "stage-gate-yard", .5, .5, 450);
            var copy = new MissionMapDocument(document.Text);
            foreach (var property in before.Properties()) Assert.That(JToken.DeepEquals(copy.Root[property.Name], property.Value), Is.True, property.Name);
            Assert.That(copy.Root["futureAuthorNotes"]["number"].Value<long>(), Is.EqualTo(1234567890123456789L));
            Assert.That((string)copy.Root["futureAuthorNotes"]["timestampText"], Is.EqualTo("2026-10-31T00:00:00.000Z"));
            Assert.That((double)copy.Markers.Single()["facing"], Is.EqualTo(90));
            Assert.That(MissionMapEditorWindow.ValidateFile(Write("round trip.json", copy.Text)), Does.Contain("\"success\":true"));
        }
        private string Write(string name, string text) { var path = Path.Combine(temporary, name); File.WriteAllText(path, text); return path; }
        [Test] public void MovingIrregularRoomsKeepsShapeAndMovesOnlyOwnedPositionsAndAnchors()
        {
            var d = Load(); d.Root["map"]["width"] = 40; d.Root["map"]["height"] = 40;
            d.AddRoom("stage-test", "stage_room_basic", 20, 20, 2, 2);
            ((JArray)d.Room("stage-test")["cells"]).Last.Remove();
            d.Instances.Add(new JObject { ["instanceId"] = "test", ["stageId"] = "stage-test", ["mapPosition"] = new JObject { ["x"] = 20.5, ["y"] = 20.5 } });
            d.PutType("actor", "Actor", "ACTOR_DESTINATION", .5, .5); d.PutMarker("spot", "Spot", "actor", "stage-test", .5, .5, 0);
            d.ResizeRoom("stage-test", 24, 25, 2, 2);
            Assert.That(d.Room("stage-test")["cells"].Count(), Is.EqualTo(3));
            Assert.That((double)d.Instances.Last["mapPosition"]["x"], Is.EqualTo(24.5));
            Assert.That((double)d.Markers.Single()["x"], Is.EqualTo(.5));
            Assert.Throws<InvalidOperationException>(() => d.ResizeRoom("stage-test", 39, 39, 2, 2));
        }
        [Test] public void ReferencedRoomsAndDoorsCannotDeleteGameplayOrSilentlyCascade()
        {
            var d = Load(); var before = d.Text;
            Assert.Throws<InvalidOperationException>(() => d.RemoveRoom("stage-gate-yard"));
            Assert.Throws<InvalidOperationException>(() => d.RemoveDoor("door-mainhall-to-holding"));
            Assert.That(d.Text, Is.EqualTo(before));
            d.Root["map"]["width"] = 40; d.Root["map"]["height"] = 40;
            d.AddRoom("empty", "stage_room_basic", 20, 20, 2, 2); d.RemoveRoom("empty");
            Assert.That(d.Rooms.Any(r => (string)r["stageId"] == "empty"), Is.False);
        }
        [Test] public void DoorEditsKeepLocksAndSelectExactSharedBoundaryWithoutChangingRules()
        {
            var d = Load(); var door = d.Door("door-mainhall-to-holding"); var rules = door["overrides"].DeepClone();
            d.SetDoor((string)door["transitionId"], "door_routine", (string)door["fromStageId"], (string)door["toStageId"], (string)door["directionFrom"]);
            Assert.That(JToken.DeepEquals(d.Door("door-mainhall-to-holding")["overrides"], rules), Is.True);
            Assert.That((string)d.Door("door-mainhall-to-holding")["archetypeId"], Is.EqualTo("door_hackable_basic"));
            Assert.That(d.Anchors.Count(), Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => d.SetDoor("impossible", "door_routine", "stage-gate-yard", "stage-analysis-lab", "NORTH"));
            MissionMapEditorWindow.ValidateFile(Write("door.json", d.Text));
        }
        [Test] public void SaveIsValidatedAtomicBackedUpAndRefusesStaleOrInvalidWrites()
        {
            var d = Load(); string path = Write("mission.json", d.Text), before = File.ReadAllText(path);
            d.PutType("actor", "Actor", "ACTOR_DESTINATION", .5, .5);
            d.Save(path, before, p => MissionMapEditorWindow.ValidateFile(p));
            Assert.That(File.ReadAllText(path + ".map-editor.bak"), Is.EqualTo(before));
            var saved = File.ReadAllText(path);
            Assert.Throws<IOException>(() => d.Save(path, before, p => MissionMapEditorWindow.ValidateFile(p)));
            d.Root["transitions"][0]["toStageId"] = "absent";
            Assert.Throws<InvalidDataException>(() => d.Save(path, saved, p => MissionMapEditorWindow.ValidateFile(p)));
            Assert.That(File.ReadAllText(path), Is.EqualTo(saved));
            Assert.That(Directory.GetFiles(temporary, "*.tmp"), Is.Empty);
        }
        [Test] public void TypeRemovalBindingsAndRotatedFootprintsRejectInvalidAuthoring()
        {
            var d = Load(); d.PutType("actor", "Actor", "ACTOR_DESTINATION", .5, .5);
            d.PutMarker("spot", "Spot", "actor", "stage-gate-yard", .5, .5, 0);
            Assert.Throws<InvalidOperationException>(() => d.RemoveType("actor"));
            Assert.Throws<InvalidOperationException>(() => d.PutMarker("spot2", "Bad binding", "actor", "stage-gate-yard", .5, .5, 0, "absent"));
            d.PutType("desk", "Desk", "FURNITURE", 4, 1);
            Assert.That(MissionMapDocument.MarkerFits(d.Room("stage-gate-yard"), d.Markers.Single(), d.Types.Single(t => (string)t["id"] == "desk")), Is.False);
            Assert.Throws<Newtonsoft.Json.JsonReaderException>(() => new MissionMapDocument("{\"map\":{},\"map\":{}}"));
        }
        [Test] public void WindowLoadsBothMissionsInAuthorModeWithoutChangingSceneOrSources()
        {
            var scene = SceneManager.GetActiveScene(); bool dirty = scene.isDirty;
            var window = ScriptableObject.CreateInstance<MissionMapEditorWindow>();
            try {
                foreach (var name in new[] { "missing-operative-001", "last-transmission-001" }) {
                    string path = Fixture(name), before = File.ReadAllText(path);
                    Assert.That(window.LoadFile(path), Is.True); Assert.That(File.ReadAllText(path), Is.EqualTo(before));
                }
                Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene)); Assert.That(scene.isDirty, Is.EqualTo(dirty));
                Assert.That(EditorApplication.isPlaying, Is.False);
            } finally { UnityEngine.Object.DestroyImmediate(window); }
        }
        [UnityTest] public IEnumerator ActualWindowDrawsAndCanvasMovesAndPlacesMarkersWithUndo()
        {
            var window = ScriptableObject.CreateInstance<MissionMapEditorWindow>();
            var scene = SceneManager.GetActiveScene(); bool dirty = scene.isDirty;
            var binding = BindingFlags.Instance | BindingFlags.NonPublic;
            object Get(string key) => typeof(MissionMapEditorWindow).GetField(key, binding).GetValue(window);
            void Set(string key, object value) => typeof(MissionMapEditorWindow).GetField(key, binding).SetValue(window, value);
            try {
                window.titleContent = new GUIContent("Map editor input test"); window.ShowUtility(); window.position = new Rect(100, 100, 1280, 900);
                Assert.That(window.LoadFile(Fixture()), Is.True);
                var doc = (MissionMapDocument)Get("document");
                // A disposable draft supplies an empty authoring area; no fixture writes.
                doc.Root["map"]["width"] = 40; doc.Root["map"]["height"] = 40;
                doc.AddRoom("stage-ui", "stage_room_basic", 20, 20, 3, 3);
                doc.PutType("actor-ui", "Actor destination", "ACTOR_DESTINATION", .5, .5);
                doc.PutType("desk-ui", "Wide desk", "FURNITURE", 2, 1);
                Set("draft", doc.Text); Set("zoom", 20f); Set("pan", Vector2.zero); Set("selectedType", "actor-ui"); Set("tool", 1);
                window.Repaint(); yield return null; yield return null;
                Vector2 Point(float x, float y) => new Vector2(370 + x * 20, 22 + y * 20);
                var point = Point(21.5f, 21.5f);
                window.SendEvent(new Event { type = EventType.MouseDown, button = 0, mousePosition = point });
                yield return null;
                doc = (MissionMapDocument)Get("document"); Assert.That(doc.Markers.Count(), Is.EqualTo(1));
                Assert.That((string)doc.Markers.Single()["typeId"], Is.EqualTo("actor-ui"));
                Set("tool", 0);
                window.SendEvent(new Event { type = EventType.MouseDown, button = 0, mousePosition = point });
                window.SendEvent(new Event { type = EventType.MouseDrag, button = 0, mousePosition = point + Vector2.right * 10, delta = Vector2.right * 10 });
                window.SendEvent(new Event { type = EventType.MouseUp, button = 0, mousePosition = point + Vector2.right * 10 });
                yield return null;
                doc = (MissionMapDocument)Get("document"); Assert.That((double)doc.Markers.Single()["x"], Is.EqualTo(2));
                Undo.PerformUndo(); yield return null;
                doc = (MissionMapDocument)Get("document"); Assert.That((double)doc.Markers.Single()["x"], Is.EqualTo(1.5));
                Undo.PerformRedo(); yield return null;
                doc = (MissionMapDocument)Get("document"); Assert.That((double)doc.Markers.Single()["x"], Is.EqualTo(2));
                Set("selectedKind", "room"); Set("selectedId", "stage-ui");
                window.Repaint(); yield return null;
                point = Point(20.25f, 20.75f);
                window.SendEvent(new Event { type = EventType.MouseDown, button = 0, mousePosition = point });
                window.SendEvent(new Event { type = EventType.MouseDrag, button = 0, mousePosition = point + Vector2.right * 20, delta = Vector2.right * 20 });
                window.SendEvent(new Event { type = EventType.MouseUp, button = 0, mousePosition = point + Vector2.right * 20 });
                yield return null;
                doc = (MissionMapDocument)Get("document"); Assert.That(MissionMapDocument.Bounds(doc.Room("stage-ui")).x, Is.EqualTo(21));
                Assert.That((double)doc.Markers.Single()["x"], Is.EqualTo(2));
                Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene)); Assert.That(scene.isDirty, Is.EqualTo(dirty));
                LogAssert.NoUnexpectedReceived();
            } finally { window.DiscardChanges(); Undo.ClearUndo(window); window.Close(); }
        }
    }
}
