using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Orionis.RoomArtLab
{
    // Conservative preview navigation. Expanded rectangles include actor clearance;
    // continuous segment checks prevent thin/rotated obstacles being skipped by the grid.
    public sealed class FurnitureNavigation
    {
        public readonly struct Obstacle
        {
            public readonly Vector2 Center, HalfSize;
            public readonly float Facing;
            public Obstacle(Vector2 center, Vector2 size, float facing)
            {
                if (!DestinationActorMotion.Finite(center.x) || !DestinationActorMotion.Finite(center.y) ||
                    !DestinationActorMotion.Finite(size.x) || !DestinationActorMotion.Finite(size.y) || size.x <= 0 || size.y <= 0 || !DestinationActorMotion.Finite(facing))
                    throw new ArgumentException("Furniture needs finite coordinates, facing and positive dimensions.");
                Center = center; HalfSize = size / 2; Facing = facing;
            }
            private Vector2 InLocal(Vector2 p)
            {
                var d = p - Center; float a = Facing * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                return new Vector2(c * d.x + s * d.y, -s * d.x + c * d.y);
            }
            public bool Blocks(Vector2 from, Vector2 to, float clearance)
            {
                var a = InLocal(from); var b = InLocal(to); var delta = b - a;
                var half = HalfSize + Vector2.one * clearance;
                float enter = 0, exit = 1;
                for (int axis = 0; axis < 2; axis++) {
                    if (Mathf.Abs(delta[axis]) < .000001f) {
                        if (a[axis] < -half[axis] || a[axis] > half[axis]) return false;
                    } else {
                        float t1 = (-half[axis] - a[axis]) / delta[axis], t2 = (half[axis] - a[axis]) / delta[axis];
                        enter = Mathf.Max(enter, Mathf.Min(t1, t2)); exit = Mathf.Min(exit, Mathf.Max(t1, t2));
                        if (enter > exit) return false;
                    }
                }
                return true;
            }
        }
        public const float DefaultClearance = .10f;
        private const int Resolution = 8, MaximumNodes = 131072;
        private readonly HashSet<Vector2Int> cells;
        private readonly List<Obstacle> obstacles;
        private readonly List<(Vector2 a, Vector2 b)> walls = new List<(Vector2, Vector2)>();
        private readonly float clearance;
        public FurnitureNavigation(IEnumerable<Vector2Int> source, IEnumerable<Obstacle> furniture = null, float radius = DefaultClearance)
        {
            if (!DestinationActorMotion.Finite(radius) || radius < 0) throw new ArgumentException("Clearance must be finite and nonnegative.");
            cells = new HashSet<Vector2Int>(source); obstacles = furniture?.ToList() ?? new List<Obstacle>(); clearance = radius;
            foreach (var c in cells) {
                if (!cells.Contains(c + Vector2Int.left)) walls.Add(((Vector2)c, (Vector2)c + Vector2.up));
                if (!cells.Contains(c + Vector2Int.right)) walls.Add(((Vector2)c + Vector2.right, (Vector2)c + Vector2.one));
                if (!cells.Contains(c + Vector2Int.down)) walls.Add(((Vector2)c, (Vector2)c + Vector2.right));
                if (!cells.Contains(c + Vector2Int.up)) walls.Add(((Vector2)c + Vector2.up, (Vector2)c + Vector2.one));
            }
        }
        public static Obstacle[] Furniture(MissionMapDocument document, string roomId) => document.Markers
            .Where(m => (string)m["stageId"] == roomId)
            .Select(m => (marker: m, type: document.Types.FirstOrDefault(t => (string)t["id"] == (string)m["typeId"])))
            .Where(p => (string)p.type?["kind"] == "FURNITURE")
            .Select(p => new Obstacle(new Vector2((float)p.marker["x"], (float)p.marker["y"]),
                new Vector2((float)p.type["width"], (float)p.type["depth"]), (float)p.marker["facing"])).ToArray();
        private bool Inside(Vector2 p) => DestinationActorMotion.Finite(p.x) && DestinationActorMotion.Finite(p.y) &&
            cells.Contains(new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y)));
        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
        private static float PointDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a; return Vector2.Distance(p, a + d * (d.sqrMagnitude < 1e-12f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude)));
        }
        private static float SegmentDistance(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            var r = b - a; var s = d - c; float cross = Cross(r, s);
            if (Mathf.Abs(cross) > 1e-7f) {
                float t = Cross(c - a, s) / cross, u = Cross(c - a, r) / cross;
                if (t >= 0 && t <= 1 && u >= 0 && u <= 1) return 0;
            }
            return Mathf.Min(Mathf.Min(PointDistance(a, c, d), PointDistance(b, c, d)), Mathf.Min(PointDistance(c, a, b), PointDistance(d, a, b)));
        }
        public bool Clear(Vector2 from, Vector2 to)
        {
            if (!Inside(from) || !Inside(to)) return false;
            foreach (var obstacle in obstacles) if (obstacle.Blocks(from, to, clearance)) return false;
            foreach (var wall in walls) if (SegmentDistance(from, to, wall.a, wall.b) <= clearance + .00001f) return false;
            return true;
        }
        public bool CanStand(Vector2 point) => Clear(point, point);
        private static Vector2 Point(Vector2Int node) => ((Vector2)node + Vector2.one * .5f) / Resolution;
        private static Vector2Int Node(Vector2 point) => new Vector2Int(Mathf.FloorToInt(point.x * Resolution), Mathf.FloorToInt(point.y * Resolution));
        private IEnumerable<Vector2Int> Connections(Vector2 point)
        {
            var middle = Node(point);
            for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) {
                var node = middle + new Vector2Int(x, y); if (Clear(point, Point(node))) yield return node;
            }
        }
        private readonly struct Entry
        {
            public readonly Vector2Int Node;
            public readonly float Cost, Priority;
            public readonly int Serial;
            public Entry(Vector2Int node, float cost, float priority, int serial) { Node = node; Cost = cost; Priority = priority; Serial = serial; }
        }
        public List<Vector2> Plan(Vector2 from, Vector2 to)
        {
            if (!CanStand(from)) throw new InvalidOperationException("Actor start is blocked by furniture or wall clearance. Place it in open floor space.");
            if (!CanStand(to)) throw new InvalidOperationException("Destination is blocked by furniture or wall clearance. Move its approach marker to open floor space.");
            if (Clear(from, to)) return new List<Vector2> { to };
            var ends = new HashSet<Vector2Int>(Connections(to));
            var open = new SortedSet<Entry>(Comparer<Entry>.Create((a, b) => { int order = a.Priority.CompareTo(b.Priority); return order != 0 ? order : a.Serial.CompareTo(b.Serial); }));
            var costs = new Dictionary<Vector2Int, float>(); var parents = new Dictionary<Vector2Int, Vector2Int>();
            var standing = new Dictionary<Vector2Int, bool>(); int serial = 0, expanded = 0;
            foreach (var node in Connections(from)) {
                float cost = Vector2.Distance(from, Point(node)); costs[node] = cost; parents[node] = node;
                open.Add(new Entry(node, cost, cost + Vector2.Distance(Point(node), to), serial++));
            }
            Vector2Int? finish = null;
            while (open.Count > 0 && expanded++ < MaximumNodes) {
                var entry = open.Min; open.Remove(entry); var current = entry.Node;
                if (entry.Cost > costs[current] + .000001f) continue;
                if (ends.Contains(current)) { finish = current; break; }
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
                    if (x == 0 && y == 0) continue;
                    var next = current + new Vector2Int(x, y);
                    if (!standing.TryGetValue(next, out bool valid)) { valid = CanStand(Point(next)); standing[next] = valid; }
                    if (!valid || !Clear(Point(current), Point(next))) continue;
                    float cost = entry.Cost + Vector2.Distance(Point(current), Point(next));
                    if (costs.TryGetValue(next, out float old) && cost >= old - .000001f) continue;
                    costs[next] = cost; parents[next] = current;
                    open.Add(new Entry(next, cost, cost + Vector2.Distance(Point(next), to), serial++));
                }
            }
            if (!finish.HasValue) throw new InvalidOperationException("No route with actor clearance reaches this destination. Check furniture spacing and blocked passages.");
            var path = new List<Vector2> { to }; var cursor = finish.Value;
            while (true) { path.Add(Point(cursor)); var parent = parents[cursor]; if (parent == cursor) break; cursor = parent; }
            path.Reverse();
            var smooth = new List<Vector2>(); Vector2 last = from; int index = 0;
            while (index < path.Count) {
                int furthest = path.Count - 1; while (furthest > index && !Clear(last, path[furthest])) furthest--;
                smooth.Add(path[furthest]); last = path[furthest]; index = furthest + 1;
            }
            return smooth;
        }
    }
}
