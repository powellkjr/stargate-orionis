using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Orionis.RoomArtLab.Tests
{
    public sealed class FurnitureNavigationTests
    {
        [TestCase(0)] [TestCase(27)] [TestCase(90)]
        public void ActorsDetourAroundRotatedFurnitureAndKeepExactFinalFacing(float angle)
        {
            var cells = RoomArtLayouts.Cells(3, 3);
            var furniture = new[] { new FurnitureNavigation.Obstacle(new Vector2(1.5f, 1.5f), new Vector2(.4f, 1.2f), angle) };
            var nav = new FurnitureNavigation(cells, furniture);
            var actor = new DestinationActorMotion(cells, new Vector2(.5f, 1.5f), 90, furniture);
            var target = new Vector2(2.5f, 1.5f);
            Assert.That(nav.Clear(actor.Position, target), Is.False);
            actor.GoTo(target, 37); Assert.That(actor.Route.Count, Is.GreaterThan(1));
            float distance = 0;
            for (int i = 0; i < 2000 && actor.State != DestinationActorMotion.MotionState.Arrived; i++) {
                var previous = actor.Position; actor.Step(.02f); distance += Vector2.Distance(previous, actor.Position);
                Assert.That(nav.Clear(previous, actor.Position), Is.True, "A movement segment clipped furniture or a wall.");
            }
            Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived));
            Assert.That(actor.Position, Is.EqualTo(target)); Assert.That(actor.Facing, Is.EqualTo(37));
            Assert.That(distance, Is.GreaterThan(2.01f));
        }
        [Test] public void ContinuousChecksCatchThinObstaclesAndClearanceClosesNarrowGaps()
        {
            var cells = RoomArtLayouts.Cells(3, 3);
            var thin = new[] { new FurnitureNavigation.Obstacle(new Vector2(1.5f, 1.5f), new Vector2(.005f, 1.3f), 25) };
            var nav = new FurnitureNavigation(cells, thin);
            Assert.That(nav.Clear(new Vector2(.5f, 1.5f), new Vector2(2.5f, 1.5f)), Is.False);
            var path = nav.Plan(new Vector2(.5f, 1.5f), new Vector2(2.5f, 1.5f));
            var previous = new Vector2(.5f, 1.5f);
            foreach (var point in path) { Assert.That(nav.Clear(previous, point), Is.True); previous = point; }
            var barrier = new[] { new FurnitureNavigation.Obstacle(new Vector2(1.5f, .5f), new Vector2(.2f, .82f), 0) };
            var corridor = RoomArtLayouts.Cells(3, 1);
            Assert.Throws<InvalidOperationException>(() => new FurnitureNavigation(corridor, barrier).Plan(new Vector2(.5f, .5f), new Vector2(2.5f, .5f)));
            Assert.That(new FurnitureNavigation(corridor, barrier, 0).Plan(new Vector2(.5f, .5f), new Vector2(2.5f, .5f)), Is.Not.Empty);
        }
        [Test] public void BlockedOrUnreachableCommandsNeverReplaceExistingMotion()
        {
            var cells = RoomArtLayouts.Cells(3, 1);
            var furniture = new[] { new FurnitureNavigation.Obstacle(new Vector2(1.5f, .5f), new Vector2(.2f, 1), 0) };
            var actor = new DestinationActorMotion(cells, new Vector2(.3f, .5f), 0, furniture);
            actor.GoTo(new Vector2(.7f, .5f), 90); var route = actor.Route.ToArray(); var before = actor.Position;
            Assert.Throws<InvalidOperationException>(() => actor.GoTo(new Vector2(1.5f, .5f), 180));
            Assert.Throws<InvalidOperationException>(() => actor.GoTo(new Vector2(2.5f, .5f), 180));
            Assert.That(actor.Position, Is.EqualTo(before)); Assert.That(actor.Destination, Is.EqualTo(new Vector2(.7f, .5f)));
            Assert.That(actor.Route, Is.EqualTo(route)); Assert.That(actor.TargetFacing, Is.EqualTo(90));
            Assert.Throws<InvalidOperationException>(() => actor.Place(new Vector2(1.5f, .5f), 0));
            Assert.That(actor.Position, Is.EqualTo(before));
            Assert.Throws<InvalidOperationException>(() => new DestinationActorMotion(cells, new Vector2(.05f, .5f), 0, furniture));
        }
        private static MissionMapDocument Mission() => new MissionMapDocument(File.ReadAllText(Path.Combine(
            MissionMapEditorWindow.RepositoryRoot, "demos/shared/data/offworld/missing-operative-001.finalized.json")));
        [Test] public void RoughInOnlyAddsPresentationAndPreservesUserEditsWhenAppliedAgain()
        {
            var document = Mission(); var before = (JObject)document.Root.DeepClone();
            Assert.That(MissionRoomRoughIn.Apply(document), Is.EqualTo(56));
            foreach (var property in before.Properties().Where(p => p.Name != "mapPresentation"))
                Assert.That(JToken.DeepEquals(document.Root[property.Name], property.Value), Is.True, property.Name);
            var marker = document.Markers.Single(m => (string)m["id"] == "rough-gate-use"); marker["label"] = "User edited this";
            Assert.That(MissionRoomRoughIn.Apply(document), Is.EqualTo(0));
            Assert.That((string)marker["label"], Is.EqualTo("User edited this"));
            Assert.Throws<InvalidOperationException>(() => document.RemoveMarker("rough-gate-platform"));
            document.LinkFurniture("rough-gate-use", null); document.RemoveMarker("rough-gate-platform");
            Assert.That(document.Markers.Any(m => (string)m["id"] == "rough-gate-platform"), Is.False);
        }
        [Test] public void EveryRoomSketchHasReachableApproachesFacingTheirLinkedFurniture()
        {
            var document = Mission(); MissionRoomRoughIn.Apply(document);
            int approaches = 0;
            foreach (var room in document.Rooms.OfType<JObject>()) {
                string id = (string)room["stageId"]; var b = MissionMapDocument.Bounds(room);
                var cells = room["cells"].Select(c => new Vector2Int((int)c["x"] - b.x, (int)c["y"] - b.y)).ToArray();
                var nav = new FurnitureNavigation(cells, FurnitureNavigation.Furniture(document, id));
                var points = cells.SelectMany(c => Enumerable.Range(0, 8).SelectMany(y => Enumerable.Range(0, 8)
                    .Select(x => (Vector2)c + new Vector2((x + .5f) / 8, (y + .5f) / 8)))).Where(nav.CanStand).Take(1).ToArray();
                Assert.That(points.Length, Is.EqualTo(1), id + " must have clear actor floor space");
                var markers = document.Markers.Where(m => (string)m["stageId"] == id).ToArray();
                Assert.That(markers.Any(m => (string)document.Types.Single(t => (string)t["id"] == (string)m["typeId"])["kind"] == "FURNITURE"), Is.True, id);
                foreach (var marker in markers) {
                    var type = document.Types.Single(t => (string)t["id"] == (string)marker["typeId"]);
                    Assert.That(MissionMapDocument.MarkerFits(room, marker, type), Is.True, (string)marker["id"]);
                    if ((string)type["kind"] != "ACTOR_DESTINATION") continue;
                    approaches++; var target = new Vector2((float)marker["x"], (float)marker["y"]);
                    Assert.DoesNotThrow(() => nav.Plan(points[0], target), (string)marker["id"]);
                    if (marker["furnitureMarkerId"] != null) {
                        var furniture = document.Markers.Single(m => (string)m["id"] == (string)marker["furnitureMarkerId"]);
                        var direction = new Vector2((float)furniture["x"], (float)furniture["y"]) - target;
                        float angle = (float)marker["facing"] * Mathf.Deg2Rad;
                        Assert.That(Vector2.Dot(direction.normalized, new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle))), Is.GreaterThan(.9999f), (string)marker["id"]);
                    }
                }
            }
            Assert.That(approaches, Is.GreaterThan(25));
        }
    }
}
