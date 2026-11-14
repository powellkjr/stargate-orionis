using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Orionis.RoomArtLab.Tests
{
    public sealed class MeshyWarehouseTests
    {
        [Test] public void NineWarehousePrefabsMatchCleanedCountsPivotsMaterialsAndLods()
        {
            var report = MeshyWarehouseBuild.Validate();
            Assert.That(report.passed, Is.True); Assert.That(report.prefabCount, Is.EqualTo(9));
            Assert.That(report.assets.Sum(a => a.lod0Triangles), Is.EqualTo(227621));
            Assert.That(report.assets.Sum(a => a.lod1Triangles), Is.EqualTo(113805));
            Assert.That(report.assets.Single(a => a.id == "storage-rack__military").dimensions.z, Is.LessThan(1), "Duplicate rear rack must not remain");
        }
        [Test] public void EveryWarehouseItemCanBePlacedAndRemovedWithoutMutatingSourceMaterials()
        {
            var catalog = RoomArtAssetCatalog.Load();
            using (var preview = new RoomArtPreview()) {
                preview.Rebuild(RoomArtTopology.Build(RoomArtLayouts.Cells(2, 2), Array.Empty<RoomArtEdge>()), 1);
                foreach (var asset in catalog.assets.Where(a => a.pack == "Meshy Warehouse")) {
                    Assert.That(RoomArtPropLibrary.CanPlace(asset), Is.True);
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomArtPropLibrary.ImportPath(asset));
                    var mat = prefab.GetComponentInChildren<Renderer>().sharedMaterial; string before = EditorJsonUtility.ToJson(mat);
                    preview.SetPlacements(new[] { new RoomArtPlacement { id = "warehouse-test", assetId = asset.id, position = new Vector3(4, 0, 4) } }, catalog);
                    Assert.That(preview.PlacementErrors, Is.Null); Assert.That(preview.PlacedCount, Is.EqualTo(1)); Assert.That(preview.Fits("warehouse-test"), Is.True);
                    preview.SetPlacements(Array.Empty<RoomArtPlacement>(), catalog); Assert.That(preview.PlacedCount, Is.Zero);
                    Assert.That(EditorJsonUtility.ToJson(mat), Is.EqualTo(before));
                }
            }
        }
    }
}
