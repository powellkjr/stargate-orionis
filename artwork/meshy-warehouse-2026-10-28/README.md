# Meshy warehouse equipment — October 28, 2026

Nine textured, reusable items matching the user's3×3 reference categories:
cargo containers, storage racks and scanner/conveyors, each in military, sleek
and utilitarian styles. This batch is imported into the independent Room Art
Lab only; game promotion is described in the linked handoff.

- [Blender master](Meshy-Warehouse-Masters.blend): nine collections, original
  source inspection scene, full-quality meshes and separate hidden LOD1 copies.
- [Individual textured GLBs](exports/) and [manifest](manifest.json).
- [Source inspection](inspection.json), [Blender validation](blender-validation.json),
  [Unity validation](unity-validation.json).
- [Overhead comparison](unity-overhead.png), [three-quarter comparison](unity-three-quarter.png).
- [Game-chat handoff](../../docs/meshy-warehouse-game-handoff.md).

Lab source root: `unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/MeshyWarehouse/`.
`Prefabs/<id>.prefab` references `Models/<id>__LOD0.fbx` and `__LOD1.fbx`, a shared
`Materials/MeshyWarehouse.mat` and original PBR maps. The material uses the existing
lab furniture PBR shader; no duplicate shader is needed. Roots have bottom-center
pivots, a two-level LODGroup and one BoxCollider, with no Rigidbody/MeshCollider.
`Scenes/WarehouseComparison.unity` references the isolated labeled comparison rig.

## Geometry and cleanup

The source contains181,802 vertices,316,240 triangles,845 disconnected components,
UVs/normals and three embedded2048px JPEGs. SHA256:
`0b00fbb194123870deb686c2fbb76f431708c80892eee49b21d1c3a3f422bcbd`.
The original Downloads file and preserved [source copy](source/) remain identical.

Meshy added extra models behind/in front of intended items. The user explicitly
excluded the extra shipping container and rear military scanner plus connecting
loops; the rear military rack was also excluded consistently with the supplied
reference and duplicate-removal preference. All exclusions remain in the original
source scene and are itemized by component root in the manifest:

| Excluded surplus | Triangles |
| --- | ---: |
| Duplicate shipping container | 10,946 |
| Rear military scanner | 35,431 |
| Connecting cable loops | 7,766 |
| Rear military storage rack | 34,476 |
| Total | 88,619 |

No source face was cut and no replacement geometry was invented. All845 source
components and all316,240 triangles are accounted for as retained or excluded.
Front projection alone was insufficient: measured empty row/depth gaps and
reviewed component assignments preserve the correct whole assets.

| Asset ID | LOD0 triangles | LOD1 triangles |
| --- | ---: | ---: |
| `cargo-container__military` | 10,868 | 5,433 |
| `cargo-container__sleek` | 8,414 | 4,207 |
| `cargo-container__utilitarian` | 11,364 | 5,682 |
| `storage-rack__military` | 36,664 | 18,331 |
| `storage-rack__sleek` | 18,078 | 9,038 |
| `storage-rack__utilitarian` | 38,860 | 19,429 |
| `cargo-scanner__military` | 34,937 | 17,468 |
| `cargo-scanner__sleek` | 21,232 | 10,615 |
| `cargo-scanner__utilitarian` | 47,204 | 23,602 |
| Total | 227,621 | 113,805 |

Every50% LOD copy passes sampled bidirectional surface error<=12mm and bounds
error<=15mm; worst observed surface sample is2.87mm. Full masters are untouched.
Source-generated irregularities, open surfaces and differences from the concept
picture remain; this is separation/cleanup, not reconstruction of the drawing.
Container X width1.2m and rack/scanner height2.2m are provisional art scales.
Native orientation/proportions are retained; Unity+Z is Blender-Y.

## Textures and room lists

Original base color (sRGB), normal (normal-map/linear) and metallic/roughness
(linear) JPEG bytes are preserved. The derived `metallic-smoothness.png` packs
original metallic B into R and1-roughness G into A. No new color or occlusion map
was invented. glTF export's shared metallic/roughness sampler warning is benign;
all three original images are verified embedded in each GLB reimport.

Right panel pack: **Meshy Warehouse**. First-pass choices add75 assignments:

- Containers: Warehouse, Material/Supply/Equipment/Ration Storage, Receiving;
  Missing Operative Hidden Store/Outer Yard; Last Transmission Courtyard and
  Maintenance Shelter.
- Racks: Warehouse, Material/Supply/Equipment/Ration Storage, Workshop,
  Maintenance; Missing Operative Hidden Store/Processing; Last Transmission
  Maintenance Shelter.
- Scanners: Receiving, Analysis, Warehouse; Missing Operative Processing/Analysis Lab.

Each list gets all three style alternatives. These are candidate art entries,
not placed inventory, authored capacities or scanner/room Services. One-time
warehouse seeding preserves existing choices/placements and later unassigns.
Drag/drop, fitting, scale/rotation and Remove/Delete use the existing controls.

From the repository root in Git Bash:

```bash
node unity/tools/meshy-furniture.mjs show-warehouse
node unity/tools/meshy-furniture.mjs validate-warehouse
node unity/tools/meshy-furniture.mjs open-warehouse
```

`build-warehouse` rebuilds and validates only this batch; it uses the shared
textured-batch builder also used by the original furniture menus. `open-warehouse`
uses the normal Unity save prompt; build/validate preserve ordinary scenes.
Blender scripts run in a separate batch scene in this order: `inspect_source.py`,
`prepare_warehouse.py`, `optimize_warehouse.py`, `export_warehouse.py`,
`validate_exports.py`. Existing masters/LODs refuse blind rebuilds.

Validation:27/27 clean GLB/FBX reimports;9/9 prefab checks;46/46 lab Editor tests,
including all-item placement/removal and original furniture regressions;6/6
Node projection/room mapping tests. Comparison rendering was visually reviewed.
