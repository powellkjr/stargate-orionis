using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Orionis.RoomArtLab.Tests
{
    public sealed class SharedMarkerGatheringTests
    {
        private static readonly Vector2 Center = new Vector2(2, 1.5f);
        private static readonly Vector2Int[] Cells = RoomArtLayouts.Cells(4, 3);
        private static DestinationActorMotion[] Party(FurnitureNavigation.Obstacle[] furniture = null) => new[] {
            new DestinationActorMotion(Cells, new Vector2(.5f, .5f), 0, furniture),
            new DestinationActorMotion(Cells, new Vector2(3.5f, .5f), 0, furniture),
            new DestinationActorMotion(Cells, new Vector2(.5f, 2.5f), 0, furniture),
            new DestinationActorMotion(Cells, new Vector2(3.5f, 2.5f), 0, furniture) };
        private static void Arrive(SharedMarkerGathering group, DestinationActorMotion[] actors, FurnitureNavigation nav)
        {
            for (int frame = 0; frame < 2000; frame++) {
                var previous = actors.Select(a => a.Position).ToArray(); ActorAvoidance.Step(actors, .02f);
                for (int i = 0; i < actors.Length; i++) {
                    Assert.That(nav.Clear(previous[i], actors[i].Position), Is.True);
                    for (int j = i + 1; j < actors.Length; j++) Assert.That(ActorAvoidance.Conflicts(previous[i], actors[i].Position, previous[j], actors[j].Position), Is.False);
                }
                if (group.Reservations.Keys.All(a => a.State == DestinationActorMotion.MotionState.Arrived)) break;
            }
            foreach (var pair in group.Reservations) {
                Assert.That(pair.Key.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived), $"Stuck at {pair.Key.Position}, reserved {pair.Value.Position}");
                Assert.That(pair.Key.Position, Is.EqualTo(pair.Value.Position)); Assert.That(pair.Key.Facing, Is.EqualTo(pair.Value.Facing));
                if (!pair.Value.IsPrimary) {
                    var direction = Center - pair.Key.Position;
                    float facing = Mathf.Atan2(direction.x, -direction.y) * Mathf.Rad2Deg;
                    Assert.That(Mathf.Abs(Mathf.DeltaAngle(pair.Key.Facing, facing)), Is.LessThan(.001f));
                }
            }
        }
        [Test] public void FourActorsReserveDistinctSpotsAndGatherFacingTheMarker()
        {
            var actors = Party(); var nav = new FurnitureNavigation(Cells); var group = new SharedMarkerGathering();
            group.Begin("shared", Center, 0, actors, nav);
            Assert.That(group.Reservations.Count, Is.EqualTo(4)); Assert.That(group.Waiting, Is.Empty);
            Assert.That(group.Reservations.Values.Select(s => s.Position).Distinct().Count(), Is.EqualTo(4));
            foreach (var spot in group.Reservations.Values) {
                var offset = spot.Position - Center;
                float bearing = Mathf.Repeat(Mathf.Atan2(offset.x, -offset.y) * Mathf.Rad2Deg, 360);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(bearing, Mathf.Round(bearing / 60) * 60)), Is.LessThan(.001f), "Reservations must use hex bearings, not square corners.");
            }
            Arrive(group, actors, nav);
        }
        [TestCase(false)] [TestCase(true)] public void PrimaryKeepsWorkFacingAndCompanionsAvoidTheMachine(bool alreadyWorking)
        {
            var furniture = new[] { new FurnitureNavigation.Obstacle(new Vector2(2, .95f), new Vector2(2.4f, .7f), 0) };
            var actors = Party(furniture); var nav = new FurnitureNavigation(Cells, furniture); var group = new SharedMarkerGathering();
            if (alreadyWorking) actors[0].Place(Center, 0);
            group.Begin("machine", Center, 0, actors, nav, actors[0]);
            Assert.That(group.Reservations[actors[0]].IsPrimary, Is.True); Assert.That(actors[0].Destination, Is.EqualTo(Center));
            Assert.That(actors[0].TargetFacing, Is.EqualTo(0));
            Assert.That(group.Reservations.Values.Count(s => !s.IsPrimary), Is.EqualTo(3));
            foreach (var spot in group.Reservations.Values.Where(s => !s.IsPrimary)) Assert.That(spot.Position.y, Is.GreaterThan(Center.y), "Use the three open hex directions behind the worker at wide furniture.");
            if (alreadyWorking) { ActorAvoidance.Step(actors, .1f); Assert.That(actors[0].Position, Is.EqualTo(Center)); Assert.That(actors[0].Facing, Is.EqualTo(0)); }
            Arrive(group, actors, nav);
        }
        [Test] public void RepeatedCommandKeepsReservationsAndRoutesStable()
        {
            var actors = Party(); var nav = new FurnitureNavigation(Cells); var group = new SharedMarkerGathering();
            group.Begin("shared", Center, 0, actors, nav); ActorAvoidance.Step(actors, .5f);
            var spots = actors.Select(a => a.Destination).ToArray(); var origins = actors.Select(a => a.RouteOrigin).ToArray(); var routes = actors.Select(a => a.Route.ToArray()).ToArray();
            group.Begin("shared", Center, 0, actors, nav);
            for (int i = 0; i < actors.Length; i++) { Assert.That(actors[i].Destination, Is.EqualTo(spots[i])); Assert.That(actors[i].RouteOrigin, Is.EqualTo(origins[i])); Assert.That(actors[i].Route, Is.EqualTo(routes[i])); }
        }
        [Test] public void EdgeMarkerAdaptsSpotsToWalls()
        {
            var actors = Party(); var nav = new FurnitureNavigation(Cells); var group = new SharedMarkerGathering();
            group.Begin("edge", new Vector2(.2f, .2f), 0, actors, nav);
            Assert.That(group.Reservations.Count, Is.EqualTo(2)); Assert.That(group.Waiting.Count, Is.EqualTo(2));
            foreach (var spot in group.Reservations.Values) Assert.That(nav.CanStand(spot.Position), Is.True);
        }
        [Test] public void OverflowUsesAFreeHexSpotWithoutChangingOtherReservations()
        {
            var actors = Party().Concat(new[] { new DestinationActorMotion(Cells, new Vector2(2, 2.5f), 0) }).ToArray();
            var nav = new FurnitureNavigation(Cells); var group = new SharedMarkerGathering(); group.Begin("shared", Center, 0, actors, nav);
            Assert.That(group.Reservations.Count, Is.EqualTo(4)); Assert.That(group.Waiting.Single(), Is.EqualTo(actors[4]));
            group.Refill(actors); Assert.That(group.Reservations.Count, Is.EqualTo(4), "Unused hex candidates must not raise party capacity.");
            Arrive(group, actors, nav);
            var otherSpots = actors.Skip(1).Take(3).Select(a => a.Destination).ToArray();
            group.Release(actors[0]); actors[0].GoTo(new Vector2(.3f, 1.5f), 0);
            for (int i = 0; i < 2000; i++) { group.Refill(actors); ActorAvoidance.Step(actors, .02f); }
            Assert.That(group.Waiting, Is.Empty); Assert.That(group.Reservations.Count, Is.EqualTo(4));
            Assert.That(actors.Skip(1).Take(3).Select(a => a.Destination), Is.EqualTo(otherSpots)); Arrive(group, actors, nav);
            group.Clear(); Assert.That(group.Reservations, Is.Empty); Assert.That(group.Waiting, Is.Empty); Assert.That(group.Primary, Is.Null);
        }
        [Test] public void InvalidCommandPreservesOldReservationsAndMotion()
        {
            var actors = Party(); var nav = new FurnitureNavigation(Cells); var group = new SharedMarkerGathering(); group.Begin("shared", Center, 0, actors, nav);
            var before = actors.Select(a => a.Destination).ToArray();
            Assert.Throws<InvalidOperationException>(() => group.Begin("bad", new Vector2(-1, -1), 0, actors, nav));
            Assert.That(group.MarkerId, Is.EqualTo("shared")); Assert.That(actors.Select(a => a.Destination), Is.EqualTo(before));
        }
        [Test] public void LimitedSpaceQueuesActorsInsteadOfOverlappingSpots()
        {
            var cells = RoomArtLayouts.Cells(3, 1);
            var furniture = new[] {
                new FurnitureNavigation.Obstacle(new Vector2(1.5f, .175f), new Vector2(3, .35f), 0),
                new FurnitureNavigation.Obstacle(new Vector2(1.5f, .825f), new Vector2(3, .35f), 0) };
            var actors = new[] { .2f, 1.5f, 2f, 2.5f }.Select(x => new DestinationActorMotion(cells, new Vector2(x, .5f), 90, furniture)).ToArray();
            var group = new SharedMarkerGathering(); group.Begin("narrow", new Vector2(.4f, .5f), 30, actors, new FurnitureNavigation(cells, furniture));
            Assert.That(group.Reservations.Count, Is.InRange(1, 3)); Assert.That(group.Waiting.Count, Is.EqualTo(4 - group.Reservations.Count));
            foreach (var pair in group.Reservations) {
                Assert.That(group.Available(null, pair.Value.Position), Is.False);
                Assert.That(group.Available(pair.Key, pair.Value.Position), Is.True);
            }
        }
        [TestCase(false)] [TestCase(true)] public void DemoUsesFourReservationsAndDoesNotEditItsSnapshot(bool primary)
        {
            var window = ScriptableObject.CreateInstance<DestinationMovementWindow>();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            try {
                window.LoadGatheringDemo(primary);
                var group = (SharedMarkerGathering)typeof(DestinationMovementWindow).GetField("gathering", flags).GetValue(window);
                string snapshot = (string)typeof(DestinationMovementWindow).GetField("snapshot", flags).GetValue(window);
                Assert.That(typeof(DestinationMovementWindow).GetField("error", flags).GetValue(window), Is.Null);
                Assert.That(group.Reservations.Count, Is.EqualTo(4)); Assert.That(group.Primary != null, Is.EqualTo(primary));
                window.GatherAt("lab-gather"); Assert.That(typeof(DestinationMovementWindow).GetField("snapshot", flags).GetValue(window), Is.EqualTo(snapshot));
                var selected = group.Reservations.Keys.ElementAt(primary ? 0 : 3);
                var occupiedReservation = group.Reservations.First(pair => pair.Key != selected).Value.Position;
                Assert.Throws<InvalidOperationException>(() => window.PlaceSelectedActor(occupiedReservation, 0));
                Assert.That(group.Contains(selected), Is.True);
                window.MoveSelectedTo("lab-gather"); Assert.That(group.Contains(selected), Is.False);
            } finally { UnityEngine.Object.DestroyImmediate(window); }
        }
    }
}
