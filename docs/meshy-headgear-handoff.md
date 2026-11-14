# Stargate Orionis —16 modular headgear and communications candidates

Processed October30,2026. All16 designs from the supplied4×4 reference are
separated, exported and imported into the independent OrionisArtLab as static
fitting candidates. **They still need fitting before personnel/game use.**
No complete heads, replacement characters or new skeletons were generated.

Update: these candidates are now session selections in the existing character
Art Lab **Head** tab, alongside the first pack. **Colors** recolors hair/beards
while preserving accessory materials. The personnel/NPC tool now saves selected
slots and hair/beard color through its existing Save/projection flow. Production
fitting remains pending; see `artwork/personnel-configuration/README.md`.

## Exact locations

Repository root: `C:/Users/Powel/Documents/projects/git/stargate-orionis`.

```text
artwork/meshy-headgear-2026-10-30/
  source/Meshy_AI_Futuristic_Headgear_C_1029235146_texture.glb
  source/Meshy_AI_headgear_4x4_concept_sheet.png
  Source-Inspection.blend
  Modular-Head-Accessory-Masters.blend
  exports/individual/{id}.glb       #centered inspection copies; original scale
  exports/individual/{id}.fbx
  exports/fit-studies/{id}.glb      #recorded provisional character-space transforms
  exports/fit-studies/{id}.fbx
  textures/base-color.jpg
  textures/normal.jpg
  textures/metallic-roughness.jpg
  manifest.json
  inspection.json
  validation.json
  source-buffer-validation.json
  normal-audit.json
  unity-validation.json
  fit-screening.json
  review/source-front.png
  review/source-back.png
  review/source-angled.png
  review/head-fit-front.png
  review/head-fit-three-quarter.png
  review/head-fit-side.png
```

Unity paths relative to `unity/OrionisArtLab/`:

```text
Assets/Orionis/Art/GeneratedHeadgear/Models/{id}.fbx
Assets/Orionis/Art/GeneratedHeadgear/Prefabs/{id}.prefab
Assets/Orionis/Art/GeneratedHeadgear/Textures/
Assets/Orionis/Art/GeneratedHeadgear/Accessory-Matte-Candidate.mat
Assets/Orionis/Art/GeneratedHeadgear/manifest.json
Assets/Editor/HeadAccessoryCandidateBuilder.cs
```

## Inventory

Use each ID as the filename, for example `headgear-04-security-beret.glb`.

| Cell | ID | Triangles |
|---|---|---:|
|1,1|headgear-01-combat-helmet|16,044|
|1,2|headgear-02-heavy-tactical-helmet|28,114|
|1,3|headgear-03-recon-helmet|22,240|
|1,4|headgear-04-security-beret|7,688|
|2,1|headgear-05-single-ear-headset|8,636|
|2,2|headgear-06-dual-ear-headset|16,148|
|2,3|headgear-07-tactical-earpiece|6,552|
|2,4|headgear-08-diplomatic-headset|6,812|
|3,1|headgear-09-engineering-hard-hat|30,298|
|3,2|headgear-10-welding-visor|19,622|
|3,3|headgear-11-medical-headlamp|10,694|
|3,4|headgear-12-scientific-sensor-headset|12,628|
|4,1|headgear-13-sensor-helmet|34,460|
|4,2|headgear-14-military-respirator|12,706|
|4,3|headgear-15-tactical-face-shield|21,024|
|4,4|headgear-16-offworld-exploration-helmet|13,608|

## Source preservation

All146,745 vertices and267,274 triangles were assigned exactly once; none were
deleted, welded, simplified, reshaped or regenerated.359 topology islands reduce
to18 physical groups when coincident seam positions are connected **for analysis
only**. Item08 includes its detached microphone; item12 includes its separate
small instrument. Both remain self-contained single exported assets.

Original GLB SHA256:
`e1a61f5e109e78bd1db7363f30325e0efa93362094c52a4abe980deb7ff57748`.

The native-grid master retains source coordinates. Individual inspection copies
translate objects only; fit studies use recorded uniform scale/translation, with
asymmetric ear-piece placement retained where applicable. There is no deformation
or attachment approval. Transform matrices, bounds, groups and counts are in the
manifest. GLB is Y-up; Blender is Z-up; FBX bounds validate in Unity meters with
Global Scale1.

Final GLBs copy the source position/normal/UV bytes directly and retain the source
material JSON and embedded JPEG bytes. An independent multiset check verifies
all source attributes occur exactly once across each16-item export set.64 clean
GLB/FBX reimports check geometry, UVs, dimensions and orientation. Source/working
normal and triangle-area audits are recorded separately. No skins, animation,
reference heads, lights or cameras are included in individual exports.

Validation: maximum position difference2.90e-7m; UV difference0; maximum unit-normal
vector difference0.000681 (approximately0.039 degrees from Blender/FBX encoding).
Source and working meshes contain no zero-length normals or zero-area triangles.

Unity imports the16 FBXs into shared matte URP/Lit candidate material with zero
metallic and low smoothness. The original GLB material remains untouched. A common
atlas is shared across candidates; material regions for clear lenses or tinting
have not been authored. The builder validates every prefab's triangle count and
dimensions. No ordinary scene, personnel assignment, game data or game Editor
state was changed. These assets have not been promoted to the game project.
Prefab construction uses an isolated preview scene and verifies the ordinary
scene's identity, root count and dirty state remain unchanged. It saves only
the owned candidate material, rather than globally saving other dirty assets.

## Meshy issues and fit constraints

- **Diplomatic headset:** the microphone is detached and its connecting boom is
  absent. Preserve the piece; reconnect/model the boom on a working copy during
  an approved cleanup pass. It has not been discarded or silently repaired.
- **Scientific headset:** a separate instrument piece is retained at its source
  position; review whether it should be connected or repositioned while fitting.
- **Visors:** the tactical face shield and exploration visor are opaque painted
  surfaces. The source material is OPAQUE and JPEGs provide no alpha channel.
  Transparent rendering needs deliberate lens face/material separation and
  clearance review, rather than merely lowering opacity on the entire accessory.
- **Fit:** overlays show forehead/crown clipping, helmet/beret shell conflicts,
  chin straps crossing cheeks, and visor/face intersections. Headset bands and
  microphone booms need ear/mouth positioning; headlamp/sensor bands need scalp
  clearance. These are provisional envelope studies, not runtime-ready fits.
- **Density/paint:**267k triangles total is dense for the visual style. Source
  maps retain painted highlights/shading. Optimize and clean only separate
  working copies after reviewing a performance budget. No de-lighting, retopology,
  artificial transparency or lamp/sensor functionality was added by extraction.

The reference head is:

```text
artwork/toon-soldiers-base-head-reference/toon-soldiers-base-head-reference.glb
TS_Head_00_unequipped_REFERENCE
Source FBX: Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX
Rigid attachment bone: Bip001 Head
```

Head dimensions in Unity XYZ are approximately0.32370×0.54156×0.42517m.
Blender bounds: X[-0.16185,0.16185], Y[-0.27382,0.15134],
Z[2.00319,2.54474]. The original reference has painted hair; it is a preserved
fit reference, not newly generated underlying head geometry inside accessories.

Fit against both the native heads and the nine generated female heads. Check
ears, nose, eyes, scalp, collar, hair, eyewear and backpacks in animation. Reuse
the actual actor's `Bip001 Head`; no whole-character regeneration is required.
The Blender reference skeleton has a0.0254 scale, so do not copy the manifest's
Blender bone matrices directly into Unity. Derive attachment offsets from the
actual Unity actor's rest pose or export correctly parented fitted attachments.

## Next pass and maintenance

Duplicate candidates, finish shell/strap/ear/mouth fitting, review the detached
microphone/instrument and lens materials, then create verified bone-local
attachments. Add them to the existing character/personnel tools without duplicate
Head/Body tabs, parallel profile definitions or loss of current skin/uniform/
portrait choices. Helmet/hair/mask exclusions need review; do not stack all parts.
Production promotion is a separate task after the fits are reviewed.

Git Bash commands, with the independent Art Lab Editor open and Play stopped:

```bash
node unity/tools/head-accessories.mjs stage headgear
node unity/tools/art-lab.mjs refresh
node unity/tools/art-lab.mjs build-headgear
node unity/tools/head-accessories.mjs check headgear
node artwork/meshy-headgear-2026-10-30/scripts/check_source_buffers.mjs
```

The earlier hair/eyewear/facial-hair pack remains separate and unchanged; see
`docs/meshy-head-accessories-handoff.md`. Both packs now have16 Art Lab fitting
prefabs,32 total; neither has been assigned to personnel.
