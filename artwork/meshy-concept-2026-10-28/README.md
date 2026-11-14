# Meshy Stargate concepts — October 28, 2026

Nine gate/platform concepts from the supplied `Meshy_AI_Create_a_3×3_concept_1028023811_generate.glb`.
Original byte-identical source is in [source/](source/); SHA256
`318603dd661e6198347006f21db2f7d08b4c90a2efba4f3927263240a25c2db9`.
This batch belongs only to the independent Room Art Lab.

- [Blender master](Meshy-Gates-Masters.blend): nine collections, quality copies,
  and the untouched source inspection scene.
- [Individual GLBs](exports/), [manifest](manifest.json),
  [topology inspection](inspection.json), [clean reimport report](blender-validation.json).
- Unity: `unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/MeshyGates/`
  contains eighteen FBX quality exports, nine prefabs, a shared neutral material
  and `Scenes/GateComparisonRig.prefab` with camera/light for isolated review.
- [Unity validation](unity-validation.json), [comparison image](unity-comparison.png).

Concept01–09 follow the original front-view grid, left to right, top to bottom.
Each includes its main connected mesh and nearby detached details assigned by
nearest surface. No arbitrary loose-part prefabs or semantic family names were
invented. All nineteen original components were accounted for before cleanup.

The source has **no textures, UV coordinates, materials or vertex colors**.
Neutral gray is a provisional preview material, not recovered source texturing.
Uniform scaling keeps proportions and sets platform width to a provisional6m;
origins are bottom center. Native front becomes Unity+Z. Gate/platform dimensions
may exceed a particular room layout; use the existing fit warning/scale control.

User-approved cleanup removes the ice-like hanging skirt below concept06's
platform: source Blender Z < -0.16, including crossing faces. Exactly8,060 source
triangles were removed from that derived asset. Its original51,554 triangles
become43,494; all other concepts retain their full geometry. The resulting hidden
underside remains open; no cap or new design detail was invented. Source GLB and
source scene retain the skirt. Final LOD0 batch totals380,032 triangles.

LOD1 trials use50%,65%,80% triangle targets with sampled bidirectional surface
error <=12mm and bounds error <=15mm. Only concepts01,03,05 pass a reduction;
other LOD1 copies retain full geometry rather than exceed the error budget.
See `lod1.trials` and fallback warnings in the manifest. These are measured
preview assets; no broad production/performance claim is implied.

All nine are listed under **Meshy Gates** in the right asset panel. First-pass
assignments add each to Base/Gate Room, Missing Operative/Gate Yard and Last
Transmission/Gate Clearing (27 assignments). These are art choices only.
The one-time migration preserves existing furniture choices, placements and
subsequent gate unassigns. No gameplay Services or gate interactions are added.

Rebuild Unity from the repository root in Git Bash:

```bash
node unity/tools/room-art-lab.mjs stage
node unity/tools/room-art-lab.mjs refresh
node unity/tools/meshy-furniture.mjs build-gates
node unity/tools/meshy-furniture.mjs show-gates
```

Blender scripts run through the installed MCP in a fresh batch session in this
order: `inspect_source.py`, `prepare_gates.py`, `cleanup_gate.py`,
`optimize_gates.py`, `export_gates.py`, `validate_exports.py`. Keep the source
inspection scene names. Cleanup is a one-time operation after separation.
Existing masters should be inspected rather than blindly rebuilding over them.
