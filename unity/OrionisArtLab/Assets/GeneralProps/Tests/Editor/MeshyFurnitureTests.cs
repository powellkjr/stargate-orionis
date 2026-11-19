using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Orionis.RoomArtLab.Tests
{
    public sealed class MeshyFurnitureTests
    {
        [Test] public void AllNineFurniturePrefabsHaveValidGeometryPivotsMaterialsAndLods()
        {
            var report = MeshyFurnitureBuild.Validate();
            Assert.That(report.passed, Is.True); Assert.That(report.prefabCount, Is.EqualTo(9));
            Assert.That(report.assets.Sum(a => a.lod0Triangles), Is.EqualTo(195850));
            Assert.That(report.assets.Sum(a => a.lod1Triangles), Is.EqualTo(97918));
        }
    }
}
