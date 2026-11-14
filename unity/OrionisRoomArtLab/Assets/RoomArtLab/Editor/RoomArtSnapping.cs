using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Orionis.RoomArtLab
{
    public enum RoomArtSnapMode { Free, Grid, RoomCenter, RoomEdge, RoomCorner }
    public enum RoomArtAnchor { Automatic, Center, Front, Back, Left, Right, FrontLeft, FrontRight, BackLeft, BackRight }
    public static class RoomArtSnapping
    {
        public const string AnchorRoot = "Placement anchors";
        public static Vector3 Point(Bounds bounds, RoomArtAnchor anchor)
        {
            var point = bounds.center; point.y = bounds.min.y;
            if (anchor == RoomArtAnchor.Front || anchor == RoomArtAnchor.FrontLeft || anchor == RoomArtAnchor.FrontRight) point.z = bounds.max.z;
            if (anchor == RoomArtAnchor.Back || anchor == RoomArtAnchor.BackLeft || anchor == RoomArtAnchor.BackRight) point.z = bounds.min.z;
            if (anchor == RoomArtAnchor.Left || anchor == RoomArtAnchor.FrontLeft || anchor == RoomArtAnchor.BackLeft) point.x = bounds.min.x;
            if (anchor == RoomArtAnchor.Right || anchor == RoomArtAnchor.FrontRight || anchor == RoomArtAnchor.BackRight) point.x = bounds.max.x;
            return point;
        }
        public static void AddAnchors(GameObject root, Bounds localBounds)
        {
            var previous = root.transform.Find(AnchorRoot);
            if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var owner = new GameObject(AnchorRoot); owner.transform.SetParent(root.transform, false);
            foreach (RoomArtAnchor anchor in Enum.GetValues(typeof(RoomArtAnchor))) {
                if (anchor == RoomArtAnchor.Automatic) continue;
                var marker = new GameObject(anchor.ToString()); marker.transform.SetParent(owner.transform, false);
                marker.transform.localPosition = Point(localBounds, anchor);
            }
        }
        private struct Boundary { public Vector3 a, b, inward; public string group; }
        public static Vector3 Position(Vector3 desired, Bounds bounds, float yaw, float scale, RoomArtSnapMode mode,
            RoomArtAnchor anchor, float grid, IReadOnlyList<RoomArtModule> modules)
        {
            desired.y = 0;
            if (mode == RoomArtSnapMode.Free) return desired;
            var rotation = Quaternion.Euler(0, yaw, 0);
            Func<RoomArtAnchor, Vector3> offset = a => rotation * (Point(bounds, a) * scale);
            Vector3 target, inward = Vector3.zero;
            if (mode == RoomArtSnapMode.Grid) {
                var active = anchor == RoomArtAnchor.Automatic ? RoomArtAnchor.Center : anchor;
                var point = desired + offset(active); grid = Mathf.Max(.05f, grid);
                target = new Vector3(Mathf.Round(point.x / grid) * grid, 0, Mathf.Round(point.z / grid) * grid);
                var result = target - offset(active); result.y = 0; return result;
            }
            var floors = modules.Where(m => m.Role == RoomArtRole.Floor).ToArray();
            // Stay in the independent room/group beneath the pointer.
            var floor = floors.FirstOrDefault(f => Mathf.Abs(desired.x - f.Position.x) <= f.Size.x / 2 + .001f && Mathf.Abs(desired.z - f.Position.z) <= f.Size.z / 2 + .001f);
            if (floor == null) return desired;
            floors = floors.Where(f => f.Group == floor.Group).ToArray();
            if (mode == RoomArtSnapMode.RoomCenter) {
                var lo = new Vector3(floors.Min(f => f.Position.x - f.Size.x / 2), 0, floors.Min(f => f.Position.z - f.Size.z / 2));
                var hi = new Vector3(floors.Max(f => f.Position.x + f.Size.x / 2), 0, floors.Max(f => f.Position.z + f.Size.z / 2));
                target = (lo + hi) / 2;
                // An irregular room's bounding center may be outside its actual floor.
                if (!floors.Any(f => Mathf.Abs(target.x - f.Position.x) <= f.Size.x / 2 + .001f && Mathf.Abs(target.z - f.Position.z) <= f.Size.z / 2 + .001f)) target = new Vector3(floor.Position.x, 0, floor.Position.z);
            } else {
                var boundaries = new List<Boundary>();
                foreach (var f in floors) foreach (var normal in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) {
                    var neighbor = f.Position + new Vector3(normal.x * f.Size.x, 0, normal.z * f.Size.z);
                    if (floors.Any(other => (other.Position - neighbor).sqrMagnitude < .001f)) continue;
                    var middle = new Vector3(f.Position.x + normal.x * f.Size.x / 2, 0, f.Position.z + normal.z * f.Size.z / 2);
                    var tangent = new Vector3(normal.z * f.Size.x / 2, 0, -normal.x * f.Size.z / 2);
                    boundaries.Add(new Boundary { a = middle - tangent, b = middle + tangent, inward = -normal, group = f.Group });
                }
                if (mode == RoomArtSnapMode.RoomEdge) {
                    var options = boundaries.Select(edge => {
                        var vector = edge.b - edge.a;
                        var point = edge.a + vector * Mathf.Clamp01(Vector3.Dot(desired - edge.a, vector) / vector.sqrMagnitude);
                        return new { point, edge.inward };
                    }).OrderBy(option => (option.point - desired).sqrMagnitude).First();
                    inward = options.inward; target = options.point + inward * (RoomArtTopology.WallDepth / 2 + .025f);
                } else {
                    var options = boundaries.SelectMany(edge => new[] { edge.a, edge.b }).Distinct().Select(point => {
                        var normals = boundaries.Where(edge => edge.a == point || edge.b == point).Select(edge => edge.inward).Distinct().ToArray();
                        return new { point, normals, inward = normals.Aggregate(Vector3.zero, (a, b) => a + b) };
                    }).Where(option => option.normals.Length == 2 && Mathf.Abs(Vector3.Dot(option.normals[0], option.normals[1])) < .01f)
                      .OrderBy(option => (option.point - desired).sqrMagnitude).ToArray();
                    if (options.Length == 0) return desired;
                    inward = options[0].inward; target = options[0].point + inward * (RoomArtTopology.WallDepth / 2 + .025f);
                }
            }
            var selected = anchor;
            if (selected == RoomArtAnchor.Automatic) {
                selected = RoomArtAnchor.Center;
                if (inward != Vector3.zero) selected = Enum.GetValues(typeof(RoomArtAnchor)).Cast<RoomArtAnchor>()
                    .Where(a => a != RoomArtAnchor.Automatic).OrderBy(a => Vector3.Dot(offset(a), inward)).First();
            }
            var contact = offset(selected);
            if (anchor == RoomArtAnchor.Automatic && mode == RoomArtSnapMode.RoomCorner) {
                var corners = new[] { RoomArtAnchor.FrontLeft, RoomArtAnchor.FrontRight, RoomArtAnchor.BackLeft, RoomArtAnchor.BackRight }.Select(offset).ToArray();
                contact = new Vector3(inward.x > 0 ? corners.Min(p => p.x) : corners.Max(p => p.x), 0,
                    inward.z > 0 ? corners.Min(p => p.z) : corners.Max(p => p.z));
            }
            var position = target - contact; position.y = 0; return position;
        }
    }
}
