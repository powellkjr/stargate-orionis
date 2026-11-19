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
    }
}
