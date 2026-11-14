using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Orionis.RoomArtLab.Tests
{
    public sealed class RoomArtSnappingTests
    {
        private static Bounds Footprint => new Bounds(new Vector3(0, 1, 0), new Vector3(2, 2, 1));
        [Test] public void NineAnchorsAreOnTheFloorAndGridContactHonorsRotationAndScale()
        {
            var root = new GameObject("anchor test");
            try {
                RoomArtSnapping.AddAnchors(root, Footprint);
                Assert.That(root.transform.Find(RoomArtSnapping.AnchorRoot).childCount, Is.EqualTo(9));
                foreach (Transform point in root.transform.Find(RoomArtSnapping.AnchorRoot)) Assert.That(point.localPosition.y, Is.Zero);
                var position = RoomArtSnapping.Position(new Vector3(1.13f, 0, 2.17f), Footprint, 37, 1.3f, RoomArtSnapMode.Grid, RoomArtAnchor.BackRight, .25f, Array.Empty<RoomArtModule>());
                var contact = position + Quaternion.Euler(0, 37, 0) * RoomArtSnapping.Point(Footprint, RoomArtAnchor.BackRight) * 1.3f;
                Assert.That(contact.x / .25f, Is.EqualTo(Mathf.Round(contact.x / .25f)).Within(.0001));
                Assert.That(contact.z / .25f, Is.EqualTo(Mathf.Round(contact.z / .25f)).Within(.0001));
                var saved = JsonUtility.FromJson<RoomArtPlacement>(JsonUtility.ToJson(new RoomArtPlacement { anchor = RoomArtAnchor.BackRight, snapMode = RoomArtSnapMode.Grid, position = position }));
                Assert.That(saved.anchor, Is.EqualTo(RoomArtAnchor.BackRight)); Assert.That(saved.position, Is.EqualTo(position));
            } finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        [Test] public void OpenCellSeamsAreNotEdgesAndJoinedRoomCenterIsTheWholeFootprint()
        {
            var modules = RoomArtTopology.Build(RoomArtLayouts.Cells(2, 1), Array.Empty<RoomArtEdge>());
            var center = RoomArtSnapping.Position(new Vector3(2, 0, 2), Footprint, 0, 1, RoomArtSnapMode.RoomCenter, RoomArtAnchor.Automatic, .25f, modules);
            Assert.That(center, Is.EqualTo(new Vector3(4, 0, 2)));
            var edge = RoomArtSnapping.Position(new Vector3(4, 0, .3f), Footprint, 0, 1, RoomArtSnapMode.RoomEdge, RoomArtAnchor.Automatic, .25f, modules);
            Assert.That(edge.z, Is.EqualTo(.625f).Within(.0001)); Assert.That(edge.x, Is.EqualTo(4).Within(.0001));
        }
        [Test] public void AutomaticRotatedCornerKeepsBothSidesInsideTheWalls()
        {
            var modules = RoomArtTopology.Build(RoomArtLayouts.Cells(1, 1), Array.Empty<RoomArtEdge>());
            foreach (float yaw in new[] { 0f, 37f, 90f, 179f }) {
                var position = RoomArtSnapping.Position(new Vector3(.2f, 0, .2f), Footprint, yaw, .8f, RoomArtSnapMode.RoomCorner, RoomArtAnchor.Automatic, .25f, modules);
                var corners = new[] { RoomArtAnchor.FrontLeft, RoomArtAnchor.FrontRight, RoomArtAnchor.BackLeft, RoomArtAnchor.BackRight }
                    .Select(a => position + Quaternion.Euler(0, yaw, 0) * RoomArtSnapping.Point(Footprint, a) * .8f).ToArray();
                Assert.That(corners.Min(p => p.x), Is.EqualTo(.125f).Within(.0001));
                Assert.That(corners.Min(p => p.z), Is.EqualTo(.125f).Within(.0001));
            }
        }
        [Test] public void EverySciencePrefabHasNineReusableNamedAttachmentPoints()
        {
            var assets = RoomArtAssetCatalog.Load().assets.Where(a => a.pack == "Meshy Science").ToArray();
            Assert.That(assets.Length, Is.EqualTo(16));
            var catalog = RoomArtAssetCatalog.Load();
            var modules = RoomArtTopology.Build(RoomArtLayouts.Cells(1, 1), Array.Empty<RoomArtEdge>());
            using (var preview = new RoomArtPreview()) {
                preview.Rebuild(modules, 1);
                foreach (int index in new[] { 0, 5, 10, 15 }) {
                    var asset = assets[index];
                    using (var library = new RoomArtPropLibrary()) {
                        var model = library.Build(asset);
                        try {
                            var bounds = RoomArtPropLibrary.Bounds(model);
                            var position = RoomArtSnapping.Position(new Vector3(.2f, 0, .2f), bounds, 37, .7f, RoomArtSnapMode.RoomCorner, RoomArtAnchor.Automatic, .25f, modules);
                            var entry = new RoomArtPlacement { id = "snap-preview", assetId = asset.id, position = position, yaw = 37, scale = .7f };
                            preview.SetPlacements(new[] { entry }, catalog);
                            Assert.That(preview.PlacementErrors, Is.Null); Assert.That(preview.Fits(entry.id), Is.True, asset.label);
                        } finally { UnityEngine.Object.DestroyImmediate(model); }
                    }
                }
            }
            foreach (var asset in assets) {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomArtPropLibrary.ImportPath(asset));
                var anchors = prefab.transform.Find(RoomArtSnapping.AnchorRoot);
                Assert.That(anchors, Is.Not.Null, asset.label); Assert.That(anchors.childCount, Is.EqualTo(9));
                var box = prefab.GetComponent<BoxCollider>(); var bounds = new Bounds(box.center, box.size);
                foreach (RoomArtAnchor anchor in Enum.GetValues(typeof(RoomArtAnchor))) {
                    if (anchor == RoomArtAnchor.Automatic) continue;
                    Assert.That(Vector3.Distance(anchors.Find(anchor.ToString()).localPosition, RoomArtSnapping.Point(bounds, anchor)), Is.LessThan(.0001));
                }
            }
        }
    }
}
