# Meshy furniture batch

Nine independent textured designs, imported into the existing
`unity/OrionisRoomArtLab` at the user's request. Main-game promotion is deferred.

- [Blender master](Meshy-Furniture-Masters.blend): nine named asset collections,
  full-quality geometry, separate hidden LOD1 copies and original source scene.
- [Individual GLBs](exports/): exact nine requested filenames, each containing
  one complete furniture item with its original three embedded textures.
- [Manifest](manifest.json): source ownership, component groups, dimensions,
  triangle counts, export/prefab paths and validation status.
- [Validation and optimization report](validation-and-optimization.md).
- [Overhead comparison](unity-overhead.png) and
  [three-quarter comparison](unity-three-quarter.png).
- [Blender validation](blender-validation.json): 27 clean-scene roundtrips.
- [Unity validation](unity-validation.json): nine prefabs with correct geometry,
  pivots, scale, materials, LODs, colliders and resolved references.

The original Downloads GLB is unchanged; `source/` holds a verified identical
copy. All 195,850 source triangles and 759 disconnected components are accounted
for. The ninth item, `inspection-table__sleek`, was behind the sleek workbench
in depth rather than in the middle-center projected grid slot. Do not split
future batches from a concept-sheet grid without checking depth and components.

Unity files live in `Assets/RoomArtLab/Art/MeshyFurniture/`: `Models/` contains
FBX LOD0/LOD1 pairs, `Textures/` preserves the JPEG maps plus a derived metallic/
smoothness packing, `Materials/` contains one shared PBR material, `Prefabs/`
contains nine reusable items, and `Scenes/FurnitureComparison.unity` references
the labeled comparison rig with overhead and three-quarter cameras. The helper
saves/loads this comparison through isolated preview scenes, preserving the
user's current untitled scene and saved room prop placements.

Room Art Lab integration:

| Designs (all three families) | Assigned room art lists |
| --- | --- |
| Medical beds | Infirmary; Missing Operative Holding area; Last Transmission maintenance shelter |
| Inspection tables | Receiving; Analysis; Missing Operative Analysis lab |
| Fabrication workbenches | Workshop; Maintenance; Tech Platform; Missing Operative Processing; Last Transmission maintenance shelter |

There are 33 category-based assignments. This one-time addition preserves
earlier user assignments and removals. Later unassignments stay removed.
Search **Meshy** in the right panel; **Show assigned** respects the selected
base/mission room, while **Show all** shows the full nine-item pack. Drag entries
into the room as usual. The room editor renders LOD0 only while fitting an item;
the reusable prefab retains its measured optimized LOD1 and a simple BoxCollider.
No prefab grants gameplay Services or changes physical inventory.

From the repository root in Git Bash:

```bash
node unity/tools/meshy-furniture.mjs show
node unity/tools/meshy-furniture.mjs validate
node unity/tools/meshy-furniture.mjs open
```

The helper verifies the Room Art Lab descriptor before contacting its Editor.
`open` uses Unity's normal save prompt if the current ordinary scene is dirty.
`build` regenerates this batch's material/prefabs/rig, verifies the scene's nine
resolved nested prefabs/two cameras and refreshes both comparison images.

Reusable Blender MCP scripts in `scripts/`, executed in order:

1. `inspect_source.py`: separate source scene, connected-component report.
2. `prepare_furniture.py`: verified empty-band/depth grouping and centered masters.
3. `optimize_furniture.py`: independent LOD copies with sampled surface/bounds checks.
4. `export_furniture.py`: standalone GLBs, Unity FBXs and texture packing.
5. `validate_exports.py`: clean temporary-scene reimports with exact counts,
   UV/texture checks, orientation, pivot and dimensions.

The scripts refuse to rebuild existing Blender masters/LODs without an explicit
review, preserve the imported source, and use active-scene/selection-only exports.
`inspection-archive/` is historical grouping evidence, not a final asset source.
The generated meshes retain their original disconnected shells/open surfaces;
no unconfirmed fragment deletion or hole filling was performed. Sizes and simple
colliders are provisional art-production choices, not canonical game rules.
