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
    }
}
