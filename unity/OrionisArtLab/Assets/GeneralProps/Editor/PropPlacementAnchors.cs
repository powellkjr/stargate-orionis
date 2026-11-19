using System;
using UnityEngine;
namespace Orionis.RoomArtLab
{
    public enum PropAnchor { Automatic, Center, Front, Back, Left, Right, FrontLeft, FrontRight, BackLeft, BackRight }
    public static class PropPlacementAnchors
    {
        public const string AnchorRoot = "Placement anchors";
        public static Vector3 Point(Bounds bounds, PropAnchor anchor)
        {
            var point = bounds.center; point.y = bounds.min.y;
            if (anchor == PropAnchor.Front || anchor == PropAnchor.FrontLeft || anchor == PropAnchor.FrontRight) point.z = bounds.max.z;
            if (anchor == PropAnchor.Back || anchor == PropAnchor.BackLeft || anchor == PropAnchor.BackRight) point.z = bounds.min.z;
            if (anchor == PropAnchor.Left || anchor == PropAnchor.FrontLeft || anchor == PropAnchor.BackLeft) point.x = bounds.min.x;
            if (anchor == PropAnchor.Right || anchor == PropAnchor.FrontRight || anchor == PropAnchor.BackRight) point.x = bounds.max.x;
            return point;
        }
        public static void AddAnchors(GameObject root, Bounds localBounds)
        {
            var previous = root.transform.Find(AnchorRoot);
            if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            var owner = new GameObject(AnchorRoot); owner.transform.SetParent(root.transform, false);
            foreach (PropAnchor anchor in Enum.GetValues(typeof(PropAnchor))) {
                if (anchor == PropAnchor.Automatic) continue;
                var marker = new GameObject(anchor.ToString()); marker.transform.SetParent(owner.transform, false);
                marker.transform.localPosition = Point(localBounds, anchor);
            }
        }
    }
}
