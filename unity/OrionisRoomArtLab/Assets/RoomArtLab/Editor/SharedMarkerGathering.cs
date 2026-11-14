using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Orionis.RoomArtLab
{
    // Disposable presentation reservations. No mission schema or execution rules.
    public sealed class SharedMarkerGathering
    {
        public readonly struct Spot
        {
            public readonly Vector2 Position;
            public readonly float Facing;
            public readonly bool IsPrimary;
            public Spot(Vector2 position, float facing, bool primary = false) { Position = position; Facing = facing; IsPrimary = primary; }
        }
        public const int Capacity = 4;
        public const int HexSpots = 6;
        private readonly Dictionary<DestinationActorMotion, Spot> reservations = new Dictionary<DestinationActorMotion, Spot>();
        private readonly List<DestinationActorMotion> waiting = new List<DestinationActorMotion>();
        private readonly List<Spot> vacant = new List<Spot>();
        public IReadOnlyDictionary<DestinationActorMotion, Spot> Reservations => reservations;
        public IReadOnlyList<DestinationActorMotion> Waiting => waiting;
        public Vector2 Center { get; private set; }
        public string MarkerId { get; private set; }
        public DestinationActorMotion Primary { get; private set; }
        private FurnitureNavigation navigation;
        private float savedFacing;
        public bool Contains(DestinationActorMotion actor) => reservations.ContainsKey(actor) || waiting.Contains(actor);
        public bool Available(DestinationActorMotion actor, Vector2 point) => reservations.All(pair => pair.Key == actor || Vector2.Distance(pair.Value.Position, point) > ActorAvoidance.Separation);
        public void Clear() { reservations.Clear(); waiting.Clear(); vacant.Clear(); Primary = null; MarkerId = null; }
        public void Release(DestinationActorMotion actor)
        {
            waiting.Remove(actor);
            if (reservations.TryGetValue(actor, out var spot)) {
                reservations.Remove(actor); if (!spot.IsPrimary) vacant.Insert(0, spot);
            }
            if (Primary == actor) Primary = null;
        }
        public void Begin(string markerId, Vector2 center, float markerFacing, IReadOnlyList<DestinationActorMotion> actors,
            FurnitureNavigation nav, DestinationActorMotion primary = null)
        {
            if (actors.Count == 0 || actors.Distinct().Count() != actors.Count || primary != null && !actors.Contains(primary))
                throw new InvalidOperationException("Choose distinct room actors and a primary from that group.");
            if (!DestinationActorMotion.Finite(markerFacing) || !nav.CanStand(center)) throw new InvalidOperationException("Shared marker must be on clear floor space.");
            // A repeated command keeps existing assignments and their routes stable.
            if (MarkerId == markerId && Center == center && savedFacing == markerFacing && Primary == primary && actors.All(Contains) && actors.Count == reservations.Count + waiting.Count) return;
            var next = new Dictionary<DestinationActorMotion, Spot>();
            if (primary != null) {
                var probe = primary.Copy(); probe.GoTo(center, markerFacing);
                next.Add(primary, new Spot(center, Mathf.Repeat(markerFacing, 360), true));
            }
            var companions = actors.Where(a => a != primary).ToArray();
            int count = primary == null ? Capacity : Capacity - 1;
            var eligible = companions.Take(count).ToArray();
            var overflow = companions.Skip(count).ToArray();
            var spots = new List<Spot>();
            // Six spokes remain a hex regardless of party size. Blocked spokes
            // are skipped; radius can expand along a spoke without rotating it.
            for (int slot = 0; slot < HexSpots; slot++) {
                float bearing = markerFacing + slot * 360f / HexSpots;
                foreach (float radius in new[] { .45f, .65f, .85f }) {
                    var p = center + new Vector2(Mathf.Sin(bearing * Mathf.Deg2Rad), -Mathf.Cos(bearing * Mathf.Deg2Rad)) * radius;
                    if (!nav.Clear(center, p) || spots.Any(s => Vector2.Distance(s.Position, p) < .36f)) continue;
                    if (overflow.Any(a => Vector2.Distance(a.Position, p) < ActorAvoidance.Separation + .02f)) continue;
                    if (!eligible.Any(a => Reachable(nav, a.Position, p))) continue;
                    var direction = center - p;
                    spots.Add(new Spot(p, Mathf.Repeat(Mathf.Atan2(direction.x, -direction.y) * Mathf.Rad2Deg, 360))); break;
                }
            }
            // Minimise total route length across the four reservations, rather than
            // letting command order send nearby actors across one another.
            var assigned = Match(eligible, spots, nav);
            foreach (var pair in assigned) next.Add(pair.Key, pair.Value);
            if (next.Count == 0) throw new InvalidOperationException("No reachable gathering spots fit around this marker. Choose more open floor space.");
            if (primary != null && companions.Where(a => !next.ContainsKey(a)).Any(a => Vector2.Distance(a.Position, center) < ActorAvoidance.Separation))
                throw new InvalidOperationException("A waiting actor occupies the primary work position. Move them before gathering here.");
            var commands = next.Select(pair => { var copy = pair.Key.Copy(); copy.GoTo(pair.Value.Position, pair.Value.Facing); return (actor: pair.Key, copy); }).ToArray();
            Clear(); Center = center; MarkerId = markerId; Primary = primary; navigation = nav; savedFacing = markerFacing;
            foreach (var command in commands) { command.actor.AcceptCommand(command.copy); reservations.Add(command.actor, next[command.actor]); }
            foreach (var actor in companions.Where(a => !next.ContainsKey(a))) { actor.Stop(); waiting.Add(actor); }
            vacant.AddRange(spots.Where(s => !next.Values.Any(used => used.Position == s.Position)));
        }
        public void Refill(IReadOnlyList<DestinationActorMotion> roomActors)
        {
            foreach (var actor in waiting.ToArray()) {
                if (reservations.Count >= Capacity) break;
                int index = vacant.FindIndex(s => roomActors.All(other => other == actor || Vector2.Distance(other.Position, s.Position) > ActorAvoidance.Separation) && Reachable(navigation, actor.Position, s.Position));
                if (index < 0) continue;
                var spot = vacant[index]; actor.GoTo(spot.Position, spot.Facing);
                reservations.Add(actor, spot); waiting.Remove(actor); vacant.RemoveAt(index);
            }
        }
        private static bool Reachable(FurnitureNavigation nav, Vector2 from, Vector2 to)
        {
            try { nav.Plan(from, to); return true; } catch (InvalidOperationException) { return false; }
        }
        private static Dictionary<DestinationActorMotion, Spot> Match(DestinationActorMotion[] actors, List<Spot> spots, FurnitureNavigation nav)
        {
            // At most four active actors; queued overflow stays in insertion order.
            actors = actors.Take(Capacity).ToArray();
            var costs = new float[actors.Length, spots.Count];
            for (int a = 0; a < actors.Length; a++) for (int s = 0; s < spots.Count; s++) {
                try {
                    var route = nav.Plan(actors[a].Position, spots[s].Position); var previous = actors[a].Position; float length = 0;
                    foreach (var point in route) { length += Vector2.Distance(previous, point); previous = point; } costs[a, s] = length;
                } catch (InvalidOperationException) { costs[a, s] = float.PositiveInfinity; }
            }
            int bestCount = -1; float bestCost = float.PositiveInfinity;
            var best = new Dictionary<DestinationActorMotion, Spot>(); var current = new Dictionary<DestinationActorMotion, Spot>(); var used = new bool[spots.Count];
            void Search(int actor, float cost) {
                if (actor == actors.Length) {
                    if (current.Values.Any(spot => actors.Any(a => !current.ContainsKey(a) && Vector2.Distance(a.Position, spot.Position) < ActorAvoidance.Separation))) return;
                    if (current.Count > bestCount || current.Count == bestCount && cost < bestCost) { bestCount = current.Count; bestCost = cost; best = new Dictionary<DestinationActorMotion, Spot>(current); }
                    return;
                }
                for (int s = 0; s < spots.Count; s++) if (!used[s] && !float.IsPositiveInfinity(costs[actor, s])) {
                    used[s] = true; current.Add(actors[actor], spots[s]); Search(actor + 1, cost + costs[actor, s]); current.Remove(actors[actor]); used[s] = false;
                }
                Search(actor + 1, cost);
            }
            Search(0, 0); return best;
        }
    }
}
