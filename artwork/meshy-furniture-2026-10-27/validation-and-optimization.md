# Meshy furniture validation and optimization

Verified October 27, 2026. Destination: existing Room Art Lab, per user steering.

All nine designs passed 27 clean-scene Blender reimports (nine GLB, eighteen FBX) and Unity prefab validation. Original GLB SHA-256: `f0e15eed4f5c91e5e28c0df81ac42de2d6707567909287da4ac68518bb6dd2d8`. Original and preserved copy remain byte-identical.

The source has one mesh/material, 115,313 vertices, 195,850 triangles, 759 disconnected components and three embedded 2048×2048 JPEGs. All source vertices, triangles and components are accounted for across the nine full-quality masters; zero source geometry was discarded.

The sleek inspection table was behind the sleek workbench. It is separated through an empty depth gap, not a fabricated missing design. Component grouping is three-dimensional and never splits a connected component.

| Asset | Full triangles | LOD1 triangles | Dimensions X/Y/Z (m) | Sampled max LOD error (mm) |
| --- | ---: | ---: | --- | ---: |
| medical-bed__military | 24018 | 12009 | 2.100 × 1.120 × 1.127 | 4.61 |
| medical-bed__sleek | 17124 | 8561 | 2.100 × 0.862 × 0.840 | 2.16 |
| medical-bed__utilitarian | 16608 | 8304 | 2.100 × 0.838 × 0.942 | 2.18 |
| inspection-table__military | 11740 | 5869 | 2.000 × 0.798 × 0.977 | 10.30 |
| inspection-table__sleek | 11906 | 5952 | 2.000 × 1.513 × 1.224 | 2.11 |
| inspection-table__utilitarian | 12008 | 6003 | 2.000 × 0.799 × 0.976 | 3.43 |
| fabrication-workbench__military | 35482 | 17740 | 2.000 × 1.225 × 1.077 | 2.15 |
| fabrication-workbench__sleek | 32608 | 16303 | 2.000 × 1.014 × 0.793 | 5.36 |
| fabrication-workbench__utilitarian | 34356 | 17177 | 2.000 × 1.225 × 1.076 | 2.44 |

LOD1 total: **97918 triangles**, a **50.00% reduction**. Full-quality LOD0 meshes remain unchanged. Surface error is a deterministic sampled two-way BVH measurement, not a formal maximum-distance proof. Every tested LOD passed ≤12mm sampled error and ≤15mm bounds change; all were visually reviewed at comparison scale.

Unity uses one shared physically based double-sided opaque material, preserving the source base-color/normal JPEGs. The original metallic/roughness JPEG is retained and losslessly repacked into metallic R / smoothness A for Unity. It is data-linear; base color is sRGB, normals import as a normal map. Source authored no occlusion map; none was invented. No colors or project-wide renderer settings were changed.

Prefabs have two LODs, ground-centered pivots, unchanged source proportions, a simple BoxCollider, no Rigidbody/MeshCollider or missing scripts. Prefab meshes disable Read/Write for runtime memory; master source meshes remain editable in Blender. Near/far LOD thresholds are provisional .15/.025 screen-relative height; tune in the final game camera. The room editor displays LOD0 only while fitting furnishings.

Warnings retained: generated source has disconnected shells/open or nonmanifold surfaces and occasional texture/normal artifacts; no automatic gap filling or unconfirmed cleanup was performed. The sleek inspection design is taller than the other inspection tables; its original proportions were preserved. GLB export emits a sampler warning for duplicated references to the same metallic/roughness image; all reimports retain the three maps. The initial export included an unrelated selected cube from another scene; active-scene-only export corrected that, and all final GLBs contain exactly one furniture mesh.

[Overhead comparison](unity-overhead.png) · [Three-quarter comparison](unity-three-quarter.png)
