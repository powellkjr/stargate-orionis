using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Orionis.RoomArtLab.Tests
{
    public sealed class DestinationMovementTests
    {
        private static Vector2Int[] Cells => RoomArtLayouts.Cells(3, 2);
        [Test] public void FinalFacingBlendsIntoTravelBeforeTheActorStops()
        {
            var actor = new DestinationActorMotion(Cells, new Vector2(.5f, .5f), 90);
            actor.GoTo(new Vector2(2.5f, .5f), 0);
            bool anticipated = false, nearlyAlignedBeforeArrival = false; int simultaneousFrames = 0;
            for (int i = 0; i < 1200 && actor.State != DestinationActorMotion.MotionState.Arrived; i++) {
                var previous = actor.Position; float facing = actor.Facing; actor.Step(.02f);
                float distance = Vector2.Distance(actor.Position, actor.Destination);
                if (distance > .15f && distance < .3f && Mathf.Abs(Mathf.DeltaAngle(actor.Facing, 0)) < 75) anticipated = true;
                if (distance > .002f && distance < .02f && Mathf.Abs(Mathf.DeltaAngle(actor.Facing, 0)) < 5) nearlyAlignedBeforeArrival = true;
                if (Vector2.Distance(previous, actor.Position) > .00001f && Mathf.Abs(Mathf.DeltaAngle(facing, actor.Facing)) > .1f) simultaneousFrames++;
                Assert.That(actor.State, Is.Not.EqualTo(DestinationActorMotion.MotionState.Turning), "Travel must not end with a separate stationary turn.");
            }
            Assert.That(anticipated && nearlyAlignedBeforeArrival, Is.True);
            Assert.That(simultaneousFrames, Is.GreaterThan(10));
            Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived));
            Assert.That(actor.Position, Is.EqualTo(actor.Destination)); Assert.That(actor.Facing, Is.EqualTo(0));
        }
        [Test] public void SteeringAnticipatesFurnitureCornersWithoutLeavingSafeSegments()
        {
            var cells = RoomArtLayouts.Cells(3, 3); var start = new Vector2(.5f, 1.5f); var target = new Vector2(2.5f, 1.5f);
            var obstacles = new[] { new FurnitureNavigation.Obstacle(new Vector2(1.5f, 1.5f), new Vector2(.4f, 1.2f), 0) };
            var nav = new FurnitureNavigation(cells, obstacles); var path = nav.Plan(start, target);
            var direction = path[0] - start; float firstHeading = Mathf.Atan2(direction.x, -direction.y) * Mathf.Rad2Deg;
            var actor = new DestinationActorMotion(cells, start, firstHeading, obstacles); actor.GoTo(target, 90);
            bool anticipated = false;
            for (int i = 0; i < 1500 && actor.State != DestinationActorMotion.MotionState.Arrived; i++) {
                var previous = actor.Position; actor.Step(.02f);
                Assert.That(nav.Clear(previous, actor.Position), Is.True);
                float distance = Vector2.Distance(actor.Position, path[0]);
                if (distance > .05f && distance < .2f && Vector2.Distance(actor.Position, start) < Vector2.Distance(start, path[0]) &&
                    Mathf.Abs(Mathf.DeltaAngle(actor.Facing, firstHeading)) > 3) anticipated = true;
            }
            Assert.That(anticipated, Is.True, "Facing should start following the next leg before reaching the corner.");
            Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived));
        }
        [Test] public void CruiseTimingIsPreservedAndSlowTurnsFinishAtTheDestination()
        {
            var actor = new DestinationActorMotion(Cells, new Vector2(.5f, .5f), 270) { Speed = 2, TurnSpeed = 30 };
            actor.GoTo(new Vector2(.9f, .5f), 90); actor.Step(.5f);
            Assert.That(actor.Position, Is.EqualTo(actor.Destination), "Slow rotation must not stretch the travel duration.");
            Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Turning));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(actor.Facing, 270)), Is.GreaterThan(10));
            for (int i = 0; i < 1000 && actor.State != DestinationActorMotion.MotionState.Arrived; i++) {
                actor.Step(.02f);
            }
            Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived)); Assert.That(actor.Facing, Is.EqualTo(90));
            var a = new DestinationActorMotion(Cells, new Vector2(.5f, .5f), 0);
            var b = new DestinationActorMotion(Cells, new Vector2(.5f, .5f), 0);
            a.GoTo(new Vector2(2.5f, .5f), 180); b.GoTo(new Vector2(2.5f, .5f), 180);
            a.Step(1); for (int i = 0; i < 50; i++) b.Step(.02f);
            Assert.That(Vector2.Distance(a.Position, b.Position), Is.LessThan(.0001));
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(a.Facing, b.Facing)), Is.LessThan(.01));
        }
        [Test] public void SelectedSpeedSetsTravelDurationWithoutSteeringOrArrivalSlowdown()
        {
            var actor = new DestinationActorMotion(Cells, new Vector2(.5f, .5f), 270) { Speed = .4f };
            actor.GoTo(new Vector2(2.5f, .5f), 0);
            float elapsed = 0;
            while (Vector2.Distance(actor.Position, actor.Destination) > .000001f && elapsed < 6) {
                float before = actor.Position.x; actor.Step(.02f); elapsed += .02f;
                if (Vector2.Distance(actor.Position, actor.Destination) > .001f) Assert.That(actor.Position.x - before, Is.EqualTo(.008f).Within(.00001));
            }
            Assert.That(elapsed, Is.EqualTo(5).Within(.04), "Two cells at 0.4 cells/s should take the original five seconds.");
            Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived));
            Assert.That(actor.Facing, Is.EqualTo(0));
        }
        [TestCase(0)] [TestCase(90)] [TestCase(180)] [TestCase(270)] [TestCase(37)] [TestCase(359)]
        public void ActorsReachExactMarkerPositionThenSavedFacingWithoutOvershoot(float facing)
        {
            var actor = new DestinationActorMotion(Cells, new Vector2(.5f, .5f), 350);
            var destination = new Vector2(2.5f, 1.5f); actor.GoTo(destination, facing);
            for (int tick = 0; tick < 1500 && actor.State != DestinationActorMotion.MotionState.Arrived; tick++) actor.Step(.02f);
            Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived));
            Assert.That(actor.Position, Is.EqualTo(destination)); Assert.That(Mathf.Abs(Mathf.DeltaAngle(actor.Facing, facing)), Is.LessThan(.001));
            var world = DestinationActorMotion.World(actor.Position);
            Assert.That(DestinationActorMotion.Local(world), Is.EqualTo(destination));
            Assert.That(Vector3.Angle(DestinationActorMotion.Forward(actor.Facing), Quaternion.Euler(0, facing, 0) * Vector3.forward), Is.LessThan(.01));
            actor.Step(100); Assert.That(actor.Position, Is.EqualTo(destination)); Assert.That(actor.Facing, Is.EqualTo(facing));
        }
        [Test] public void ArrivalWaitsForTurningAndResetOrStopCancelsOldMovement()
        {
            var actor = new DestinationActorMotion(Cells, new Vector2(.5f, .5f), 0) { TurnSpeed = 90 };
            actor.GoTo(actor.Position, 180); actor.Step(.5f);
            Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Turning));
            Assert.That(actor.Position, Is.EqualTo(actor.Spawn)); Assert.That(Mathf.Abs(Mathf.DeltaAngle(actor.Facing, 180)), Is.EqualTo(135).Within(.001));
            actor.Step(2); Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived));
            actor.GoTo(new Vector2(2.5f, 1.5f), 90); actor.Step(.2f); actor.Stop(); var stopped = actor.Position;
            actor.Step(3); Assert.That(actor.Position, Is.EqualTo(stopped)); Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Idle));
            actor.Reset(); Assert.That(actor.Position, Is.EqualTo(actor.Spawn)); Assert.That(actor.Facing, Is.EqualTo(0));
            actor.Step(20); Assert.That(actor.Position, Is.EqualTo(actor.Spawn));
        }
        [Test] public void ConcaveRoomRoutesStayInCellsAndInvalidCommandsPreserveCurrentMotion()
        {
            var cells = new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) };
            var actor = new DestinationActorMotion(cells, new Vector2(2.5f, .5f), 0);
            actor.GoTo(new Vector2(.5f, 2.5f), 270); Assert.That(actor.Route.Count, Is.GreaterThan(1));
            var target = actor.Destination;
            Assert.Throws<InvalidOperationException>(() => actor.GoTo(new Vector2(2, 2), 0)); Assert.That(actor.Destination, Is.EqualTo(target));
            for (int i = 0; i < 2000 && actor.State != DestinationActorMotion.MotionState.Arrived; i++) {
                actor.Step(.02f); Assert.That(cells, Does.Contain(new Vector2Int(Mathf.FloorToInt(actor.Position.x), Mathf.FloorToInt(actor.Position.y))));
            }
            Assert.That(actor.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived));
            var disconnected = new DestinationActorMotion(new[] { Vector2Int.zero, new Vector2Int(3, 3) }, new Vector2(.5f, .5f), 0);
            Assert.Throws<InvalidOperationException>(() => disconnected.GoTo(new Vector2(3.5f, 3.5f), 0));
            Assert.Throws<InvalidOperationException>(() => actor.GoTo(actor.Position, float.NaN));
        }
        [Test] public void MultiplePreviewActorsHaveIndependentPositionsAndDestinationFacings()
        {
            var a = new DestinationActorMotion(Cells, new Vector2(.5f, .5f), 0) { Speed = 2 };
            var b = new DestinationActorMotion(Cells, new Vector2(2.5f, 1.5f), 180) { Speed = .5f };
            a.GoTo(new Vector2(2.5f, .5f), 90); b.GoTo(new Vector2(.5f, 1.5f), 270);
            for (int i = 0; i < 150; i++) { a.Step(.05f); b.Step(.05f); }
            Assert.That(a.Facing, Is.EqualTo(90)); Assert.That(b.Facing, Is.EqualTo(270));
            Assert.That(a.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived)); Assert.That(b.State, Is.EqualTo(DestinationActorMotion.MotionState.Arrived));
            a.Reset(); Assert.That(b.Position, Is.EqualTo(b.Destination));
        }
        [Test] public void ExistingCharacterWalkActuallyAnimatesAndFinalForwardMatchesMarkerInIsolatedPreview()
        {
            var scene = SceneManager.GetActiveScene(); bool dirty = scene.isDirty;
            using (var preview = new RoomArtPreview()) {
                preview.Rebuild(RoomArtTopology.Build(Cells.Select(c => new Vector2Int(c.x, -c.y - 1)), Array.Empty<RoomArtEdge>()), 1);
                var actor = new DestinationActorMotion(Cells, new Vector2(.5f, .5f), 0);
                var visual = new DestinationActorVisual(preview.ContentRoot, "Destination visual verification");
                var root = visual.Root;
                try {
                    Assert.That(root.scene, Is.Not.EqualTo(scene)); Assert.That(root.GetComponentsInChildren<SkinnedMeshRenderer>().Length, Is.GreaterThan(0));
                    Assert.That(root.GetComponentsInChildren<SkinnedMeshRenderer>()
                        .All(skin => skin.updateWhenOffscreen && skin.forceMatrixRecalculationPerRender), Is.True);
                    Assert.That(root.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(DestinationActorVisual.PrefabPath);
                    Assert.That(source.GetComponentInChildren<Animator>().runtimeAnimatorController, Is.Not.Null);
                    Assert.That(root.transform.GetChild(0).localScale, Is.EqualTo(source.transform.localScale * DestinationActorVisual.GameScale));
                    visual.Update(actor, 0); Assert.That(visual.ClipState, Is.EqualTo("Idle"));
                    actor.GoTo(new Vector2(2.5f, 1.5f), 37); actor.Step(.15f); visual.Update(actor, .15f);
                    var bones = root.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(s => s.bones).Where(t => t).Distinct().ToArray();
                    var rotations = bones.Select(t => t.localRotation).ToArray();
                    actor.Step(.2f); visual.Update(actor, .2f);
                    Assert.That(visual.ClipState, Is.EqualTo("Walk"));
                    Assert.That(bones.Where((bone, i) => Quaternion.Angle(bone.localRotation, rotations[i]) > .1f).Count(), Is.GreaterThan(2), "Walk clip must animate bones, not just translate a static mesh.");
                    for (int i = 0; i < 200; i++) { actor.Step(.05f); visual.Update(actor, .05f); }
                    Assert.That(visual.ClipState, Is.EqualTo("Idle"));
                    Assert.That(Vector3.Distance(root.transform.localPosition, DestinationActorMotion.World(actor.Destination)), Is.LessThan(.00001));
                    Assert.That(Vector3.Angle(root.transform.forward, DestinationActorMotion.Forward(37)), Is.LessThan(.01));
                    var hips = root.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Hips);
                    float idleHeight = hips.position.y;
                    visual.StationaryPose = "Work";
                    visual.Update(actor, .2f);
                    Assert.That(visual.ClipState, Is.EqualTo("Work"));
                    rotations = bones.Select(t => t.localRotation).ToArray();
                    visual.Update(actor, .3f);
                    Assert.That(bones.Where((bone, i) => Quaternion.Angle(bone.localRotation, rotations[i]) > .1f).Count(), Is.GreaterThan(2), "The game Work state must animate the bench actor.");
                    Assert.That(hips.position.y, Is.GreaterThan(idleHeight - .05f), "Bench work should retain standing posture.");

                    visual.StationaryPose = "Idle";
                    actor.Place(new Vector2(.5f, .5f), 90);
                    visual.Update(actor, 0);
                    actor.GoTo(new Vector2(1, .5f), 270);
                    for (int i = 0; i < 24; i++) { actor.Step(.05f); visual.Update(actor, .05f); }
                    Assert.That(visual.ClipState, Is.EqualTo("Walk"));
                    Assert.That(Vector3.Angle(root.transform.forward, Vector3.right), Is.LessThan(.01f),
                        "The moving rig must face its translation even when the motion model is blending toward a reversed arrival heading.");
                    for (int i = 0; i < 30; i++) { actor.Step(.05f); visual.Update(actor, .05f); }
                    Assert.That(visual.ClipState, Is.EqualTo("Idle"));
                    Assert.That(Vector3.Angle(root.transform.forward, Vector3.left), Is.LessThan(.01f));
                } finally { visual.Dispose(); }
                Assert.That(root == null, Is.True);
            }
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene)); Assert.That(scene.isDirty, Is.EqualTo(dirty));
        }
        [UnityTest] public IEnumerator MovementWindowUsesDraftMarkersAndRejectsFurnitureWithoutSavingMission()
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var window = ScriptableObject.CreateInstance<DestinationMovementWindow>();
            var path = Path.Combine(MissionMapEditorWindow.RepositoryRoot, "demos/shared/data/offworld/missing-operative-001.finalized.json");
            string before = File.ReadAllText(path); var draft = new MissionMapDocument(before);
            draft.PutType("test-destination", "Test destination", "ACTOR_DESTINATION", .5, .5);
            draft.PutType("test-furniture", "Test desk", "FURNITURE", .5, .5);
            draft.PutMarker("test-north", "North destination", "test-destination", "stage-gate-yard", 1.5, 1.5, 0);
            draft.PutMarker("test-desk", "Desk", "test-furniture", "stage-gate-yard", 2.5, 1.5, 90);
            string text = draft.Text;
            try {
                window.titleContent = new GUIContent("Destination input test"); window.Show(); window.position = new Rect(100, 80, 1280, 850);
                window.LoadSnapshot(text, "stage-gate-yard", "test-north"); window.Repaint(); yield return null; yield return null;
                Assert.That(typeof(DestinationMovementWindow).GetField("error", flags).GetValue(window), Is.Null);
                window.MoveSelectedTo("test-north");
                Assert.Throws<InvalidOperationException>(() => window.MoveSelectedTo("test-desk"));
                window.AddActor(); window.MoveSelectedTo("test-north"); yield return null;
                Assert.That((string)typeof(DestinationMovementWindow).GetField("snapshot", flags).GetValue(window), Is.EqualTo(text));
                Assert.That(File.ReadAllText(path), Is.EqualTo(before)); Assert.That(EditorApplication.isPlaying, Is.False);
                LogAssert.NoUnexpectedReceived();
            } finally { window.Close(); }
        }
    }
}
