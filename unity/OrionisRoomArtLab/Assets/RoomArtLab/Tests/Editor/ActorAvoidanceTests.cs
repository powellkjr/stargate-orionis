using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Orionis.RoomArtLab.Tests
{
    public sealed class ActorAvoidanceTests
    {
        private static DestinationActorMotion Actor(float x, float y) => new DestinationActorMotion(RoomArtLayouts.Cells(3, 3), new Vector2(x, y), 90);
        private static void Run(DestinationActorMotion[] actors, int frames = 2000)
        {
            var nav = new FurnitureNavigation(RoomArtLayouts.Cells(3, 3));
            for (int frame = 0; frame < frames; frame++) {
                var before = actors.Select(a => a.Position).ToArray(); ActorAvoidance.Step(actors, .02f);
                for (int i = 0; i < actors.Length; i++) {
                    Assert.That(nav.Clear(before[i], actors[i].Position), Is.True);
                    for (int j = i + 1; j < actors.Length; j++) Assert.That(ActorAvoidance.Conflicts(before[i], actors[i].Position, before[j], actors[j].Position), Is.False, "Swept actors overlap");
                }
                if (actors.All(a => a.State != DestinationActorMotion.MotionState.Moving && a.State != DestinationActorMotion.MotionState.Turning)) break;
            }
        }
        private static void Arrived(params DestinationActorMotion[] actors)
        {
            foreach (var actor in actors) { Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived), $"Stuck at {actor.Position}"); Assert.That(actor.Position, Is.EqualTo(actor.Destination)); Assert.That(actor.Facing, Is.EqualTo(actor.TargetFacing)); }
        }
        [Test] public void HeadOnWalkersPassAndFaceTheirMarkers()
        {
            var a = Actor(.5f, 1.5f); var b = Actor(2.5f, 1.5f);
            a.GoTo(b.Position, 0); b.GoTo(a.Position, 180); Run(new[] { a, b }); Arrived(a, b);
        }
        [Test] public void ReceivingWalkersPassWithFurnishedInteriorAndOccupiedBench()
        {
            var room = RoomArtCatalog.Load().rooms.Single(r => r.id == ReceivingInteriorPreview.RoomId);
            Assert.That((room.width, room.height), Is.EqualTo((1, 1)));

            var catalog = RoomArtAssetCatalog.Load();
            var layout = ReceivingInteriorPreview.Build(catalog, out var placements);
            var bounds = MissionMapDocument.Bounds(layout.Room(room.id));
            Assert.That((bounds.width, bounds.height), Is.EqualTo((3, 3)));
            var cells = RoomArtLayouts.Cells(bounds.width, bounds.height);
            var furniture = ReceivingInteriorPreview.NavigationObstacles(layout);
            Assert.That(placements.Length, Is.EqualTo(8));
            using var preview = new RoomArtPreview();
            var modules = RoomArtTopology.Build(cells.Select(c => new Vector2Int(c.x, -c.y - 1)),
                ReceivingInteriorPreview.DoorEdges, ReceivingInteriorPreview.PreviewCellSize);
            Assert.That(modules.Where(m => m.Role == RoomArtRole.Floor).Max(m => m.Position.x + m.Size.x / 2),
                Is.EqualTo(10f).Within(.001f));
            preview.Rebuild(modules, 1);
            preview.SetPlacements(placements, catalog);
            Assert.That(preview.PlacementErrors, Is.Null);
            Assert.That(preview.PlacedCount, Is.EqualTo(placements.Length));

            var nav = new FurnitureNavigation(cells, furniture);
            var stations = layout.Markers.Where(marker => marker["furnitureMarkerId"] != null).ToArray();
            Assert.That(stations.Length, Is.EqualTo(placements.Length));
            Assert.That(nav.CanStand(new Vector2(2.6f, 1.2f)), Is.False);
            foreach (var station in stations) {
                var approach = new Vector2((float)station["x"], (float)station["y"]);
                Assert.That(nav.CanStand(approach), Is.True, (string)station["id"]);
                Assert.DoesNotThrow(() => nav.Plan(ReceivingInteriorPreview.West, approach), (string)station["id"]);
                Assert.DoesNotThrow(() => nav.Plan(ReceivingInteriorPreview.East, approach), (string)station["id"]);
            }
            var workPosition = ReceivingInteriorPreview.WorkPosition(layout);
            var worker = new DestinationActorMotion(cells, workPosition, 180, furniture);
            var west = new DestinationActorMotion(cells, ReceivingInteriorPreview.West, 90, furniture);
            var east = new DestinationActorMotion(cells, ReceivingInteriorPreview.East, 270, furniture);
            west.GoTo(east.Position, 90);
            east.GoTo(west.Position, 270);
            var actors = new[] { worker, west, east };
            for (int frame = 0; frame < 600 && (west.State != DestinationActorMotion.MotionState.Arrived ||
                east.State != DestinationActorMotion.MotionState.Arrived); frame++) {
                var before = actors.Select(actor => actor.Position).ToArray();
                ActorAvoidance.Step(actors, .02f);
                for (int i = 0; i < actors.Length; i++) {
                    Assert.That(nav.Clear(before[i], actors[i].Position), Is.True, "Actor crossed a wall or furnishing.");
                    for (int j = i + 1; j < actors.Length; j++)
                        Assert.That(ActorAvoidance.Conflicts(before[i], actors[i].Position, before[j], actors[j].Position), Is.False);
                }
            }
            Arrived(west, east);
            Assert.That(worker.Position, Is.EqualTo(workPosition));
        }
        [Test] public void SixReceivingWorkersRotateThroughUnsharedStations()
        {
            var layout = ReceivingInteriorPreview.Build(RoomArtAssetCatalog.Load(), out _);
            var furniture = ReceivingInteriorPreview.NavigationObstacles(layout);
            var cells = RoomArtLayouts.Cells(ReceivingInteriorPreview.Size, ReceivingInteriorPreview.Size);
            var nav = new FurnitureNavigation(cells, furniture);
            var shift = new ReceivingShift(ReceivingInteriorPreview.Stations(layout));
            var workers = Enumerable.Range(0, ReceivingShift.WorkerCount).Select(worker => {
                var station = shift.StationFor(worker);
                return new DestinationActorMotion(cells, station.Position, station.Facing, furniture);
            }).ToArray();
            var workedAt = workers.Select(_ => new System.Collections.Generic.HashSet<Vector2>()).ToArray();
            for (int frame = 0; frame < 3600; frame++) {
                shift.Update(workers, .02f);
                Assert.That(workers.Select((actor, worker) => shift.StationFor(worker).Position).Distinct().Count(), Is.EqualTo(workers.Length));
                var before = workers.Select(actor => actor.Position).ToArray();
                ActorAvoidance.Step(workers, .02f);
                for (int i = 0; i < workers.Length; i++) {
                    Assert.That(nav.Clear(before[i], workers[i].Position), Is.True);
                    for (int j = i + 1; j < workers.Length; j++)
                        Assert.That(ActorAvoidance.Conflicts(before[i], workers[i].Position, before[j], workers[j].Position), Is.False);
                    if (shift.Working(i)) {
                        Assert.That(workers[i].Position, Is.EqualTo(shift.StationFor(i).Position));
                        workedAt[i].Add(workers[i].Position);
                    }
                }
                if (workedAt.All(places => places.Count >= 3)) break;
            }
            Assert.That(workedAt.Select(places => places.Count), Is.All.GreaterThanOrEqualTo(3));
        }
        private static string[] BaseRoomIds() => RoomArtCatalog.Load().rooms.Select(room => room.id).ToArray();

        [TestCaseSource(nameof(BaseRoomIds))]
        public void FurnishedBaseRoomHasClearEntrancesAndReachableWorkPositions(string roomId)
        {
            var room = RoomArtCatalog.Load().rooms.Single(r => r.id == roomId);
            var layout = BaseRoomFurnishings.Build(room, RoomArtAssetCatalog.Load(), out var placements);
            float side = BaseRoomFurnishings.Side(room);
            int size = Mathf.CeilToInt(side);
            var nav = new FurnitureNavigation(RoomArtLayouts.Cells(size, size),
                InteriorPreviewGeometry.NavigationObstacles(layout, roomId, side, size));
            var doors = layout.Markers.Where(marker => ((string)marker["id"]).EndsWith("-door"))
                .Select(marker => new Vector2((float)marker["x"], (float)marker["y"])).ToArray();
            Assert.That(doors.Length, Is.EqualTo(2));
            Assert.DoesNotThrow(() => nav.Plan(doors[0], doors[1]));
            var stations = InteriorPreviewGeometry.Stations(layout);
            Assert.That(placements.Length, Is.GreaterThanOrEqualTo(roomId == "hallway" ? 1 : 8));
            Assert.That(stations.Length, Is.EqualTo(roomId == "hallway" ? 0 : 8));
            for (int i = 0; i < stations.Length; i++) {
                var (point, _) = stations[i];
                foreach (var door in doors)
                    Assert.DoesNotThrow(() => nav.Plan(door, point), $"Station {i + 1} at {point}");
                for (int j = i + 1; j < stations.Length; j++)
                    Assert.That(Vector2.Distance(point, stations[j].Position), Is.GreaterThan(ActorAvoidance.Separation),
                        $"Stations {i + 1} and {j + 1} overlap at {point} and {stations[j].Position}.");
            }
            if (stations.Length == 0) return;
            var shift = new ReceivingShift(stations);
            var workers = Enumerable.Range(0, ReceivingShift.WorkerCount).Select(worker => {
                var station = shift.StationFor(worker);
                return new DestinationActorMotion(RoomArtLayouts.Cells(size, size), station.Position, station.Facing,
                    InteriorPreviewGeometry.NavigationObstacles(layout, roomId, side, size));
            }).ToArray();
            var worked = workers.Select(_ => new System.Collections.Generic.HashSet<Vector2>()).ToArray();
            for (int frame = 0; frame < 6000 && worked.Any(places => places.Count < 2); frame++) {
                shift.Update(workers, .02f);
                var before = workers.Select(actor => actor.Position).ToArray();
                ActorAvoidance.Step(workers, .02f);
                for (int i = 0; i < workers.Length; i++) {
                    Assert.That(nav.Clear(before[i], workers[i].Position), Is.True);
                    for (int j = i + 1; j < workers.Length; j++)
                        Assert.That(ActorAvoidance.Conflicts(before[i], workers[i].Position, before[j], workers[j].Position), Is.False);
                    if (shift.Working(i)) worked[i].Add(workers[i].Position);
                }
            }
            Assert.That(worked.Select(places => places.Count), Is.All.GreaterThanOrEqualTo(2), "Each worker must use two stations.");
        }
        [Test] public void CrossingTrafficReachesBothDestinations()
        {
            var a = Actor(.5f, 1.5f); var b = Actor(1.5f, .5f);
            a.GoTo(new Vector2(2.5f, 1.5f), 270); b.GoTo(new Vector2(1.5f, 2.5f), 90); Run(new[] { a, b }); Arrived(a, b);
        }
        [Test] public void IdleActorIsWalkedAround()
        {
            var a = Actor(.5f, 1.5f); var b = Actor(1.5f, 1.5f);
            a.GoTo(new Vector2(2.5f, 1.5f), 180); Run(new[] { a, b }); Arrived(a); Assert.That(b.Position, Is.EqualTo(b.Spawn));
        }
        [Test] public void OccupiedDestinationWaitsThenResumes()
        {
            var a = Actor(.5f, 1.5f); var b = Actor(2.5f, 1.5f); a.GoTo(b.Position, 0);
            Run(new[] { a, b }, 700); Assert.That(a.IsYielding, Is.True);
            b.GoTo(new Vector2(2.5f, 2.5f), 180); Run(new[] { a, b }); Arrived(a, b);
        }
        [Test] public void UnobstructedTimingAndBlendedTurnsAreUnchanged()
        {
            var a = Actor(.5f, .5f); var solo = Actor(.5f, .5f); a.GoTo(new Vector2(2.5f, .5f), 0); solo.GoTo(a.Destination, 0);
            for (int i = 0; i < 250; i++) { ActorAvoidance.Step(new[] { a }, .02f); solo.Step(.02f); Assert.That(a.Position, Is.EqualTo(solo.Position)); Assert.That(a.Facing, Is.EqualTo(solo.Facing)); }
            Assert.That(Vector2.Distance(a.Position, a.Destination), Is.LessThan(.0001f));
        }
        [Test] public void FastWalkersCannotTunnelDuringLargeFrames()
        {
            var a = Actor(.5f, 1.5f); var b = Actor(2.5f, 1.5f); a.Speed = b.Speed = 2;
            a.GoTo(b.Position, 90); b.GoTo(a.Position, 270);
            for (int i = 0; i < 12; i++) { ActorAvoidance.Step(new[] { a, b }, .6f); Assert.That(Vector2.Distance(a.Position, b.Position), Is.GreaterThanOrEqualTo(ActorAvoidance.Separation)); }
            Arrived(a, b);
        }
        [Test] public void FasterActorOvertakesWithoutSlowingClearTravel()
        {
            var a = Actor(.3f, 1.5f); var b = Actor(.9f, 1.5f); a.Speed = .8f; b.Speed = .25f;
            a.GoTo(new Vector2(2.5f, 1.5f), 0); b.GoTo(new Vector2(2.5f, 2.5f), 180); Run(new[] { a, b }); Arrived(a, b);
        }
        [Test] public void NarrowFurniturePassageYieldsAndResumesWhenBlockerLeaves()
        {
            var cells = RoomArtLayouts.Cells(3, 1);
            var furniture = new[] {
                new FurnitureNavigation.Obstacle(new Vector2(1.5f, .175f), new Vector2(3, .35f), 0),
                new FurnitureNavigation.Obstacle(new Vector2(1.5f, .825f), new Vector2(3, .35f), 0) };
            var nav = new FurnitureNavigation(cells, furniture);
            var a = new DestinationActorMotion(cells, new Vector2(.5f, .5f), 90, furniture);
            var b = new DestinationActorMotion(cells, new Vector2(1.5f, .5f), 90, furniture);
            a.GoTo(new Vector2(2.5f, .5f), 0);
            for (int i = 0; i < 300; i++) {
                var previous = a.Position; ActorAvoidance.Step(new[] { a, b }, .02f);
                Assert.That(nav.Clear(previous, a.Position), Is.True);
                Assert.That(ActorAvoidance.Conflicts(previous, a.Position, b.Position, b.Position), Is.False);
            }
            Assert.That(a.IsYielding, Is.True); Assert.That(a.State, Is.EqualTo(DestinationActorMotion.MotionState.Moving));
            for (int i = 0; i < 500; i++) ActorAvoidance.Step(new[] { a }, .02f);
            Arrived(a);
        }
        [Test] public void MultipleWalkersPreserveFurnitureClearanceWhilePassing()
        {
            var cells = RoomArtLayouts.Cells(3, 3);
            var furniture = new[] { new FurnitureNavigation.Obstacle(new Vector2(1.5f, 1.5f), new Vector2(.4f, .7f), 20) };
            var nav = new FurnitureNavigation(cells, furniture);
            var a = new DestinationActorMotion(cells, new Vector2(.5f, 1.5f), 90, furniture);
            var b = new DestinationActorMotion(cells, new Vector2(2.5f, 1.5f), 270, furniture);
            var c = new DestinationActorMotion(cells, new Vector2(1.5f, .5f), 180, furniture);
            a.GoTo(b.Position, 0); b.GoTo(a.Position, 180); c.GoTo(new Vector2(1.5f, 2.5f), 90);
            var actors = new[] { a, b, c };
            for (int frame = 0; frame < 2000; frame++) {
                var before = actors.Select(actor => actor.Position).ToArray(); ActorAvoidance.Step(actors, .02f);
                for (int i = 0; i < actors.Length; i++) {
                    Assert.That(nav.Clear(before[i], actors[i].Position), Is.True);
                    for (int j = i + 1; j < actors.Length; j++) Assert.That(ActorAvoidance.Conflicts(before[i], actors[i].Position, before[j], actors[j].Position), Is.False);
                }
                if (actors.All(actor => actor.State == DestinationActorMotion.MotionState.Arrived)) break;
            }
            Arrived(actors);
        }
        [Test] public void PlacementRejectsOccupiedPositionsWithoutChangingCommands()
        {
            var a = Actor(.5f, .5f); var b = Actor(1.5f, .5f); a.GoTo(new Vector2(2.5f, .5f), 90);
            Assert.Throws<System.InvalidOperationException>(() => ActorAvoidance.RequireSpace(new[] { a, b }, a, b.Position));
            Assert.That(a.State, Is.EqualTo(DestinationActorMotion.MotionState.Moving)); Assert.That(a.Position, Is.EqualTo(a.Spawn));
        }
    }
}
