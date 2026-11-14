using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Orionis.RoomArtLab.Tests
{
    public sealed class MeshyGatesTests
    {
        [Test] public void GatePrefabsRetainAllGeometryExceptTheUserApprovedSkirt()
        {
            var report = MeshyGatesBuild.Validate();
            Assert.That(report.passed, Is.True); Assert.That(report.assets.Length, Is.EqualTo(9));
            Assert.That(report.assets.Sum(a => a.triangles), Is.EqualTo(388092 - 8060));
            Assert.That(report.assets.Single(a => a.id.EndsWith("06")).triangles, Is.EqualTo(43494));
        }
        [Test] public void EveryGateCanBeBuiltAndRemovedThroughTheRoomPreview()
        {
            var catalog = RoomArtAssetCatalog.Load();
            using (var preview = new RoomArtPreview()) {
                preview.Rebuild(RoomArtTopology.Build(RoomArtLayouts.Cells(4, 4), Array.Empty<RoomArtEdge>()), 1);
                foreach (var asset in catalog.assets.Where(a => a.pack == "Meshy Gates")) {
                    Assert.That(RoomArtPropLibrary.CanPlace(asset), Is.True);
                    preview.SetPlacements(new[] { new RoomArtPlacement { id = "gate-test", assetId = asset.id, position = new Vector3(8, 0, 8) } }, catalog);
                    Assert.That(preview.PlacementErrors, Is.Null); Assert.That(preview.PlacedCount, Is.EqualTo(1)); Assert.That(preview.Fits("gate-test"), Is.True);
                    preview.SetPlacements(Array.Empty<RoomArtPlacement>(), catalog); Assert.That(preview.PlacedCount, Is.Zero);
                }
            }
        }
    }
}
