using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Orionis.Presentation.Navigation
{
    // Disposable presentation motion, not campaign navigation or an execution rule.
    public sealed class DestinationActorMotion
    {
        public enum MotionState { Idle, Moving, Turning, Arrived }
        private readonly HashSet<Vector2Int> cells;
        private readonly FurnitureNavigation navigation;
        private List<Vector2> route = new List<Vector2>();
        private int waypoint;
        public Vector2 Position { get; private set; }
        public Vector2 Spawn { get; private set; }
        public float Facing { get; private set; }
        public float SpawnFacing { get; private set; }
        public float TargetFacing { get; private set; }
        public Vector2 Destination { get; private set; }
        public Vector2 RouteOrigin { get; private set; }
        public MotionState State { get; private set; }
        public IReadOnlyList<Vector2> Route => route;
        public IEnumerable<Vector2> RemainingRoute=>route.Skip(waypoint);
        public float MovementSpeed { get; private set; }
        public bool IsYielding { get; private set; }
        // Routes are replaced on commands, never mutated by stepping or copies.
        internal DestinationActorMotion Copy() => (DestinationActorMotion)MemberwiseClone();
        public bool AllowsDetours=true;
        internal float AvoidanceLookAhead=.55f;
        internal void Accept(DestinationActorMotion next) {
            Position = next.Position; Facing = next.Facing; State = next.State; MovementSpeed = next.MovementSpeed;
            IsYielding = next.IsYielding; route = next.route; waypoint = next.waypoint; RouteOrigin = next.RouteOrigin;
        }
        internal void Hold() { MovementSpeed = 0; IsYielding = State == MotionState.Moving; }
        internal void Detour(Vector2 via) {
            if(!AllowsDetours)throw new InvalidOperationException("Yield within the resolved doorway corridor.");
            var next = navigation.Plan(Position, via); next.AddRange(navigation.Plan(via, Destination));
            route = next; waypoint = 0; RouteOrigin = Position;
        }
        public float Speed = .4f, TurnSpeed = 180;
        public DestinationActorMotion(IEnumerable<Vector2Int> roomCells, Vector2 start, float facing,
            IEnumerable<FurnitureNavigation.Obstacle> furniture = null, float clearance = FurnitureNavigation.DefaultClearance)
        {
            cells = new HashSet<Vector2Int>(roomCells); navigation = new FurnitureNavigation(cells, furniture, clearance); Place(start, facing);
        }
        public static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static Vector2Int Cell(Vector2 value) => new Vector2Int(Mathf.FloorToInt(value.x), Mathf.FloorToInt(value.y));
        public static Vector3 World(Vector2 local) => new Vector3(local.x * MapWorldSurface.Cell, .02f, -local.y * MapWorldSurface.Cell);
        public static Vector2 Local(Vector3 world) => new Vector2(world.x, -world.z) / MapWorldSurface.Cell;
        public static Vector3 Forward(float facing) => Quaternion.Euler(0, facing, 0) * Vector3.forward;
        private void RequireInside(Vector2 point)
        {
            if (!Finite(point.x) || !Finite(point.y) || !cells.Contains(Cell(point))) throw new InvalidOperationException("Choose a position inside this room.");
            if (!navigation.CanStand(point)) throw new InvalidOperationException("Position is blocked by furniture or wall clearance.");
        }
        public void Place(Vector2 start, float facing)
        {
            RequireInside(start); if (!Finite(facing)) throw new InvalidOperationException("Facing must be finite.");
            Spawn = Position = Destination = RouteOrigin = start; SpawnFacing = Facing = TargetFacing = Mathf.Repeat(facing, 360);
            State = MotionState.Idle; MovementSpeed = 0; IsYielding = false; route=new List<Vector2>(); waypoint = 0;
        }
        public void Reset() => Place(Spawn, SpawnFacing);
        public void Stop() { route=new List<Vector2>(); waypoint = 0; State = MotionState.Idle; MovementSpeed = 0; IsYielding = false; }
        public void FaceOnArrival(float facing)
        {
            if (!Finite(facing)) throw new InvalidOperationException("Facing must be finite.");
            TargetFacing=Mathf.Repeat(facing,360);
            if(State==MotionState.Idle||State==MotionState.Arrived)State=MotionState.Turning;
        }
        public void GoTo(Vector2 target, float facing)
        {
            RequireInside(target); if (!Finite(facing)) throw new InvalidOperationException("Facing must be finite.");
            var next = navigation.Plan(Position, target); // Resolve before replacing an existing command.
            route=new List<Vector2>(next); waypoint = 0;
            RouteOrigin = Position; IsYielding = false;
            Destination = target; TargetFacing = Mathf.Repeat(facing, 360);
            State = Vector2.Distance(Position, target) < .00001f ? MotionState.Turning : MotionState.Moving;
        }
        public void FollowRoute(IReadOnlyList<Vector2> points,float facing)
        {
            if(points.Count<2||!Finite(facing))throw new InvalidOperationException("A resolved route and finite facing are required.");
            var previous=Position;
            foreach(var point in points){RequireInside(point);if(!navigation.Clear(previous,point))throw new InvalidOperationException("Resolved corridor is obstructed.");previous=point;}
            route=new List<Vector2>(points);waypoint=0;RouteOrigin=Position;Destination=points[points.Count-1];TargetFacing=Mathf.Repeat(facing,360);State=MotionState.Moving;IsYielding=false;
        }
        public void Step(float seconds)
        {
            if (!Finite(seconds) || seconds < 0 || !Finite(Speed) || Speed <= 0 || !Finite(TurnSpeed) || TurnSpeed <= 0)
                throw new InvalidOperationException("Preview time, speed and turning rate must be finite and positive.");
            IsYielding = false;
            float remaining = seconds, travelled = 0;
            while (remaining > .000001f && (State == MotionState.Moving || State == MotionState.Turning)) {
                float dt = Mathf.Min(remaining, .02f); remaining -= dt;
                if (State == MotionState.Turning) { // Already at the point; finish any remaining heading alignment.
                    MovementSpeed = 0; Facing = Mathf.MoveTowardsAngle(Facing, TargetFacing, TurnSpeed * dt);
                    if (Mathf.Abs(Mathf.DeltaAngle(Facing, TargetFacing)) < .01f) { Facing = TargetFacing; State = MotionState.Arrived; }
                    continue;
                }
                Advance(dt);
                travelled += MovementSpeed * dt;
            }
            Facing = Mathf.Repeat(Facing, 360);
            if (State != MotionState.Moving) MovementSpeed = 0;
            else if (seconds > 0) MovementSpeed = travelled / seconds;
        }
        private float RemainingDistance()
        {
            float distance = 0; var previous = Position;
            for (int i = waypoint; i < route.Count; i++) { distance += Vector2.Distance(previous, route[i]); previous = route[i]; }
            return distance;
        }
        private float PathHeading()
        {
            // Look down the next part of the route so the torso starts steering
            // before a corner. Translation stays on the collision-checked segments.
            float lookAhead = Mathf.Max(.25f, Speed * .4f); var point = Position;
            for (int i = waypoint; i < route.Count; i++) {
                float length = Vector2.Distance(point, route[i]);
                if (length >= lookAhead) { point = Vector2.MoveTowards(point, route[i], lookAhead); break; }
                lookAhead -= length; point = route[i];
            }
            var direction = point - Position;
            return direction.sqrMagnitude > 1e-10f ? Mathf.Atan2(direction.x, -direction.y) * Mathf.Rad2Deg : TargetFacing;
        }
        private void Advance(float dt)
        {
            while (waypoint < route.Count - 1 && Vector2.Distance(Position, route[waypoint]) < .00001f) { Position = route[waypoint]; waypoint++; }
            float remaining = RemainingDistance(), heading = PathHeading();
            float turnTime = Mathf.Abs(Mathf.DeltaAngle(heading, TargetFacing)) / TurnSpeed;
            float blendDistance = Mathf.Max(.35f, Speed * (turnTime + .2f) * 2);
            float approach = Mathf.SmoothStep(0, 1, Mathf.Clamp01(1 - remaining / blendDistance));
            // Keep the feet facing along the path while translating. Finish
            // wider turns in the Turning state after reaching the marker.
            float desiredFacing = heading + Mathf.Clamp(Mathf.DeltaAngle(heading,TargetFacing),-60,60)*approach;
            float distance = Vector2.Distance(Position, route[waypoint]);
            float advance = Mathf.Min(Speed * dt, distance);
            bool last = waypoint == route.Count - 1;
            // Keep the user's selected travel pace. Blend heading during travel;
            // an unusually low turn rate finishes alignment after reaching the point.
            var previous = Position; Position = Vector2.MoveTowards(Position, route[waypoint], advance);
            bool reached = Vector2.Distance(Position, route[waypoint]) < .000001f;
            Facing = Mathf.MoveTowardsAngle(Facing, desiredFacing, TurnSpeed * dt);
            if (last && reached) {
                Position = Destination;
                State = Mathf.Abs(Mathf.DeltaAngle(Facing, TargetFacing)) < .01f ? MotionState.Arrived : MotionState.Turning;
                if (State == MotionState.Arrived) Facing = TargetFacing;
            } else if (reached) {
                Position = route[waypoint]; waypoint++;
            }
            MovementSpeed = Vector2.Distance(previous, Position) / dt;
        }
    }
}
