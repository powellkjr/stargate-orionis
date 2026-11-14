using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Orionis.Presentation.Navigation;

namespace Orionis.Tests
{
    public sealed class ActorAvoidanceTests
    {
        private static Vector2Int[] Cells(int width,int height)=>Enumerable.Range(0,width*height).Select(i=>new Vector2Int(i%width,i/width)).ToArray();
        private static DestinationActorMotion Actor(float x, float y) => new DestinationActorMotion(Cells(3, 3), new Vector2(x, y), 90);
        private static void Run(DestinationActorMotion[] actors, int frames = 2000)
        {
            var nav = new FurnitureNavigation(Cells(3, 3));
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
            var cells = Cells(3, 1);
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
            var cells = Cells(3, 3);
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
