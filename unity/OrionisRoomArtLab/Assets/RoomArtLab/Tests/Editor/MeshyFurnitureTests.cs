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
        [Test] public void RoomPreviewUsesOneQualityLevelAndPreservesTexturedPbrMaterial()
        {
            var catalog = RoomArtAssetCatalog.Load();
            var asset = catalog.assets.Single(a => a.pack == "Meshy Furniture" && a.path.EndsWith("/medical-bed__military.prefab"));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomArtPropLibrary.ImportPath(asset));
            var material = prefab.GetComponentInChildren<Renderer>().sharedMaterial;
            string original = EditorJsonUtility.ToJson(material);
            var existing = Resources.FindObjectsOfTypeAll<GameObject>();
            using (var preview = new RoomArtPreview()) {
                preview.Rebuild(RoomArtTopology.Build(RoomArtLayouts.Cells(1, 1), Array.Empty<RoomArtEdge>()), 1);
                var entry = new RoomArtPlacement { id = "meshy-test", assetId = asset.id, position = new Vector3(2, 0, 2) };
                preview.SetPlacements(new[] { entry }, catalog);
                Assert.That(preview.PlacementErrors, Is.Null); Assert.That(preview.PlacedCount, Is.EqualTo(1)); Assert.That(preview.Fits(entry.id), Is.True);
                var prop = Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.name == "Room furnishings" && !existing.Contains(g))
                    .SelectMany(g => g.GetComponentsInChildren<MeshFilter>()).Where(f => f.GetComponent<Renderer>().sharedMaterial.shader.name == "Orionis/Art/Meshy Furniture PBR").ToArray();
                var own = prop.Where(f => f.transform.parent.name == asset.label).ToArray();
                Assert.That(own.Sum(f => Enumerable.Range(0, f.sharedMesh.subMeshCount).Sum(i => (int)f.sharedMesh.GetIndexCount(i) / 3)), Is.EqualTo(24018));
                foreach (var renderer in own.Select(f => f.GetComponent<Renderer>())) {
                    Assert.That(renderer.sharedMaterial.GetTexture("_MainTex"), Is.EqualTo(material.GetTexture("_MainTex")));
                    Assert.That(renderer.sharedMaterial.GetTexture("_BumpMap"), Is.EqualTo(material.GetTexture("_BumpMap")));
                    Assert.That(renderer.sharedMaterial.GetTexture("_MetallicGlossMap"), Is.EqualTo(material.GetTexture("_MetallicGlossMap")));
                }
            }
            Assert.That(EditorJsonUtility.ToJson(material), Is.EqualTo(original));
        }
    }
}
