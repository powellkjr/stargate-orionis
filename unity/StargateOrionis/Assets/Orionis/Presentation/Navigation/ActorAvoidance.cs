using System;
using System.Collections.Generic;
using UnityEngine;

namespace Orionis.Presentation.Navigation
{
    // Shared presentation clock: plan together, then commit only collision-free sweeps.
    public static class ActorAvoidance
    {
        public const float Separation = FurnitureNavigation.DefaultClearance * 2 + .02f;
        public static bool Conflicts(Vector2 a, Vector2 nextA, Vector2 b, Vector2 nextB)
        {
            var relative = a - b; var velocity = nextA - nextB - relative;
            float t = velocity.sqrMagnitude < 1e-12f ? 0 : Mathf.Clamp01(-Vector2.Dot(relative, velocity) / velocity.sqrMagnitude);
            return (relative + velocity * t).sqrMagnitude < Separation * Separation;
        }
        public static void RequireSpace(IReadOnlyList<DestinationActorMotion> actors, DestinationActorMotion selected, Vector2 point)
        {
            foreach (var actor in actors) if (actor != selected && Vector2.Distance(point, actor.Position) < Separation)
                throw new InvalidOperationException("Another preview actor occupies that position. Move them before placing or resetting here.");
        }
        public static void Step(IReadOnlyList<DestinationActorMotion> actors, float seconds)
        {
            if (!DestinationActorMotion.Finite(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            if(actors.Count==0)return;
            if(actors.Count==1){actors[0].Step(seconds);return;}
            bool active=false;foreach(var actor in actors)if(actor.State==DestinationActorMotion.MotionState.Moving||actor.State==DestinationActorMotion.MotionState.Turning){active=true;break;}
            if(!active)return;
            while (seconds > .000001f) {
                float dt = Mathf.Min(seconds, .02f); seconds -= dt; Advance(actors, dt);
            }
        }
        private static void Advance(IReadOnlyList<DestinationActorMotion> actors, float dt)
        {
            int count = actors.Count;
            var plans = new DestinationActorMotion[count]; var future = new Vector2[count]; var held = new bool[count];
            for (int i = 0; i < count; i++) { plans[i] = actors[i].Copy(); var prediction = plans[i].Copy(); prediction.Step(actors[i].AllowsDetours?Mathf.Max(dt,actors[i].AvoidanceLookAhead):dt); future[i] = prediction.Position; }
            // Stable insertion priority. Lower-priority walkers choose a side first.
            for (int i = count - 1; i >= 0; i--) {
                // Corridor followers use the actual swept step. Forecasting straight
                // lines through queued corners can make the leader yield to its follower.
                if (actors[i].State != DestinationActorMotion.MotionState.Moving || !actors[i].AllowsDetours) continue;
                if (!Risk(i, future[i], actors, future)) continue;
                bool occupied = false;
                for (int j = 0; j < count; j++) if (j != i && actors[j].State != DestinationActorMotion.MotionState.Moving &&
                    Vector2.Distance(actors[i].Destination, actors[j].Position) < Separation) occupied = true;
                bool found = false;
                var direction = (future[i] - actors[i].Position).normalized;
                var right = new Vector2(-direction.y, direction.x);
                if (!occupied) foreach (float distance in new[] { .35f, .55f, .8f }) {
                    foreach (float side in new[] { 1f, -1f }) {
                        var candidate = actors[i].Copy();
                        try { candidate.Detour(actors[i].Position + right * distance * side + direction * .12f); }
                        catch (InvalidOperationException) { continue; }
                        var prediction = candidate.Copy(); prediction.Step(Mathf.Max(dt,actors[i].AvoidanceLookAhead));
                        if (Risk(i, prediction.Position, actors, future)) continue;
                        plans[i] = candidate; future[i] = prediction.Position; found = true; break;
                    }
                    if (found) break;
                }
                if (!found) { held[i] = true; future[i] = actors[i].Position; }
            }
            for (int i = 0; i < count; i++) { if (!held[i]) plans[i].Step(dt); else plans[i].Hold(); }
            // Swept relative circles prevent swaps/tunnelling, including cascading stops.
            for (int pass = 0; pass < count; pass++) {
                bool changed = false;
                for (int i = 0; i < count; i++) for (int j = i + 1; j < count; j++) {
                    if (!Conflicts(actors[i].Position, plans[i].Position, actors[j].Position, plans[j].Position)) continue;
                    if (!held[j] && !Conflicts(actors[i].Position, plans[i].Position, actors[j].Position, actors[j].Position))
                    { Hold(j); continue; }
                    if (!held[i] && !Conflicts(actors[i].Position, actors[i].Position, actors[j].Position, plans[j].Position))
                    { Hold(i); continue; }
                    Hold(i);
                    Hold(j);

                    void Hold(int index)
                    {
                        if (held[index]) return;
                        held[index] = true;
                        plans[index] = actors[index].Copy();
                        plans[index].Hold();
                        changed = true;
                    }
                }
                if (!changed) break;
            }
            for (int i = 0; i < count; i++) actors[i].Accept(plans[i]);
        }
        private static bool Risk(int index, Vector2 next, IReadOnlyList<DestinationActorMotion> actors, Vector2[] future)
        {
            for (int j = 0; j < actors.Count; j++)
            {
                if(j==index)continue;
                // A corridor follower yields in the swept step. Its proposed
                // advance must not make the leader stop in the doorway.
                if(!actors[j].AllowsDetours&&actors[j].State==DestinationActorMotion.MotionState.Moving)continue;
                if(Conflicts(actors[index].Position,next,actors[j].Position,future[j]))return true;
            }
            return false;
        }
    }
}
