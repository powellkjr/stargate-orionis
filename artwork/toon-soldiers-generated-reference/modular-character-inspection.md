# Stargate Orionis: Toon Soldiers modular character reference

Inspection report prepared October 29, 2026.

## Purpose and scope

Create original modular character variations—especially female heads, hairstyles,
and body variations—that fit the existing purchased Toon Soldiers character
system. Preserve the existing system, scale, materials, proportions and animation
compatibility.

This inspection did not modify source assets, generate models, export reference
images, import models or change Unity Editor state. The findings below come from
local FBX geometry and skinning data, Unity importer metadata, serialized prefabs,
the existing builder code and previously recorded previews.

**Key result:** heads and bodies are separate modular meshes. All eight supplied
character prefabs share the same Humanoid avatar. Heads are skinned to both the
head and spine bones, rather than being rigid attachments to the head bone.

All repository paths below are relative to:

```text
C:/Users/Powel/Documents/projects/git/stargate-orionis/
```

Paths beginning with `Assets/` are relative to the specified Unity project.

## 1. Installed original assets

Full purchased pack in the game project:

```text
unity/StargateOrionis/Assets/Toon_Soldiers/ToonSoldiers_2/
```

Equivalent pack in the independent character lab:

```text
unity/OrionisArtLab/Assets/Toon_Soldiers/ToonSoldiers_2/
```

Importer metadata identifies **Toon Soldiers version 2.1**. The customizable FBX
in the game and character lab was verified byte-identical.

Both projects also contain an older `Assets/ToonSoldiers_demo/` pack. Use the full
customizable pack for modular reference work, rather than the older demo model.
No original Blender or other editable DCC source file was found in the inspected
full-pack asset folders; the supplied geometry source is FBX.

## 2. Source meshes and supplied prefabs

The main source model is:

```text
Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX
```

It contains nine separate body mesh objects and fifteen separate head mesh
objects. These are **individual objects/mesh assets inside one FBX**, not nine
body FBX files and fifteen head FBX files. They are separate skinned renderers,
not one indivisible complete-character mesh.

### Body mesh objects

```text
TS_Body_01_infantry
TS_Body_02_gunner
TS_Body_03_scout
TS_Body_04_sniper
TS_Body_05_engineer
TS_Body_06_medic
TS_Body_07_unequipped
TS_Body_08_trench
TS_Body_09_general
```

Uniforms and armor are incorporated into these body variants. An independent
armor-mesh selection library was not found in this customizable model.

### Head mesh objects

```text
TS_Head_00_unequipped
TS_Head_01_infantry
TS_Head_02_Scout
TS_Head_04_sniper
TS_Head_05_engineer
TS_Head_06_medic_A
TS_Head_07_medic_B
TS_Head_08_beret
TS_Head_09_general
TS_Head_10_glasses
TS_Head_11_gasmask
TS_Head_12_gasmask_helmet
TS_Head_13_gasmask_general
TS_Head_14_gasmask_medic
TS_Head_15_gunner_only
```

Helmets, hats, glasses and masks belong to the head variants. No independently
selectable hair or helmet mesh library was found in this model. No separately
identified female-head, female-body or hairstyle library was found in this pack.

### Separate accessory model files

```text
Assets/Toon_Soldiers/ToonSoldiers_2/models/backpacks/backpack_ammobox.FBX
Assets/Toon_Soldiers/ToonSoldiers_2/models/backpacks/backpack_engineer.FBX
Assets/Toon_Soldiers/ToonSoldiers_2/models/backpacks/backpack_flammer.FBX
Assets/Toon_Soldiers/ToonSoldiers_2/models/backpacks/backpack_medic.FBX
Assets/Toon_Soldiers/ToonSoldiers_2/models/backpacks/backpack_standard.FBX
Assets/Toon_Soldiers/ToonSoldiers_2/models/weapons/weapon_*.FBX
```

The weapon folder contains nineteen supplied weapon/tool model files. Loose
items such as medikits, ammo boxes and projectiles are under `models/extra_models/`.

### Supplied character prefabs

Directory:

```text
Assets/Toon_Soldiers/ToonSoldiers_2/prefabs/
```

Files:

```text
ToonSoldiers_infantry.prefab
ToonSoldiers_gunner.prefab
ToonSoldiers_scout.prefab
ToonSoldiers_sniper.prefab
ToonSoldiers_engineer.prefab
ToonSoldiers_medic.prefab
ToonSoldiers_flammer.prefab
ToonSoldiers_officer.prefab
```

Each supplied prefab contains all nine body options and fifteen head options,
with the outfit determined by active/enabled renderers and attached equipment.

## 3. Modular assembly and shared skeleton

All eight supplied prefabs reference the same avatar from
`ToonSoldiers_customizable.FBX`:

```text
Avatar fileID: 9000000
Source FBX GUID: 317bd1d2b778cf0448b311d615661b6e
```

Relevant bone chain:

```text
Bip001
└── Bip001 Pelvis
    └── Bip001 Spine
        └── Bip001 Neck
            └── Bip001 Head
```

- All fifteen heads are `SkinnedMeshRenderer` objects weighted to
  **`Bip001 Head` and `Bip001 Spine`**. Their renderer root bone is `Bip001 Spine`.
- Head mesh objects sit under the character root rather than being rigid children
  of the head bone. Their skinning makes them follow the shared skeleton.
- Bodies use different subsets of the same skeleton, approximately14–20 weighted
  bones depending on the body. This is not a separate skeleton for each outfit.
- The inspected skeleton has no dedicated hair, jaw or finger bones.
- Matching bone names alone does not establish compatibility. Bind poses,
  transforms, skin weights and the renderer's bone mapping must also agree.

The lab's `GameActionPreview.ApplyGeometry()` enables exactly the selected body
and head renderers and disables the other variants, preventing stacked outfits.

### Accessory attachments

| Accessory | Existing socket | Parent bone |
| --- | --- | --- |
| Backpack | `Backpack_container` | `Bip001 Spine` |
| Right-hand equipment | `WeaponContainer` | `Bip001 R Hand` |
| Left-hand equipment | `WeaponContainer_L` | `Bip001 L Hand` |

The parts builder instantiates supplied accessory models into those sockets with
zero local position, identity local rotation and unit local scale. The model's
authored orientation and socket transform together establish its fit.

## 4. Measured dimensions, proportions and fit

Measurements below were derived from source FBX geometry, file units and prefab
transforms, not an animated pose. Values are approximate **Unity units at the
existing imported scale**. They are not a proposed canonical physical height.

The FBX declares a unit factor of **2.54cm**; Unity uses the file scale with importer
global scale1. Source mesh axes are converted into Unity's Y-up coordinates.

| Reference mesh | Width X | Height Y | Depth Z |
| --- | ---: | ---: | ---: |
| `TS_Head_00_unequipped` | 0.324 | 0.542 | 0.425 |
| `TS_Head_01_infantry`, including headwear | 0.428 | 0.583 | 0.516 |
| `TS_Body_07_unequipped` | 2.754 | 2.139 | 0.759 |
| `TS_Body_01_infantry` | 2.754 | 2.234 | 0.818 |

Body width includes extended arms in the source pose; it is not torso width.
A plain body/head combination reaches roughly2.545 units high. Preserve the
existing stylized head-to-body ratio instead of normalizing parts to realistic
human proportions or an assumed1.8m complete character.

### Rest-pose attachment positions

These character-space positions were calculated from the serialized, unanimated
infantry prefab hierarchy at its existing root transform:

| Attachment | X | Y | Z |
| --- | ---: | ---: | ---: |
| `Bip001 Neck` | approximately0 | 2.017394 | -0.013356 |
| `Bip001 Head` | approximately0 | 2.137831 | 0.020439 |
| `Backpack_container` | approximately0 | 1.850922 | -0.294417 |
| `WeaponContainer` | 1.270370 | 1.769394 | 0.135256 |
| `WeaponContainer_L` | -1.270001 | 1.769390 | 0.135256 |

The plain head's lowest geometry lies at approximatelyY=2.0032 around the neck
interface. That is a geometry bound, not a replacement for examining the actual
neck boundary, vertex positions and weight transition.

Heads share the assembly coordinate system, but their outer dimensions are
**not identical**. Several gas-mask head objects also have X scale1.081761.
`TS_Head_15_gunner_only` and bulky headwear require specific clearance checks.
Do not assume every head/body pairing is free of collar or helmet intersections.

**Do not independently center or ground-align exported heads.** Preserve their
character-space origin, transform and bind relationship. Camera framing can be
changed without changing the component's actual placement.

## 5. Materials, textures and recoloring

Character materials and supplied palette variants:

```text
Assets/Toon_Soldiers/ToonSoldiers_2/models/Materials/ToonSoldiers_material.mat
Assets/Toon_Soldiers/ToonSoldiers_2/models/Materials/Color/ToonSoldiers_{color}.mat
Assets/Toon_Soldiers/ToonSoldiers_2/models/Materials/textures/ToonSoldiers_texture_{color}.tga
```

Available colors:

```text
black, blue, brown, green, grey, olive, red, white, yellow
```

Each palette material points to its corresponding atlas texture. The inspected
blue character atlas is1024×1024,24-bit TGA.

Equipment materials and atlases:

```text
models/Materials/ToonSoldiers_equipment.mat
models/Materials/ToonSoldiers_weapons.mat
models/Materials/textures/TS_equipment_texture.tga
models/Materials/textures/TS_weapons_texture.tga
```

The lab supports independent **head-atlas and body-atlas selection**. It does not
currently offer independent skin, hair, cloth and armor color masks. Applying
one whole-material tint would affect multiple visible regions, including skin.

A new Meshy texture will not automatically work with these palette swaps. New
parts must either use compatible atlas UV regions or receive an explicitly
designed material/palette implementation. Preserve purchased atlas files and
materials; perform any future adaptation on new assets or working copies.

## 6. Existing builder and equipment-selection tools

The independent character lab is `unity/OrionisArtLab`.

| Exact repository path | Purpose |
| --- | --- |
| `unity/OrionisArtLab/Assets/Orionis/Art/GameActions/GameActions.unity` | Existing character/action preview scene |
| `unity/OrionisArtLab/Assets/Editor/CharacterPartsBuilder.cs` | Discovers body/head options, attaches accessories and records the parts catalog |
| `unity/OrionisArtLab/Assets/Editor/GameActionPreviewBuilder.cs` | Builds the preview and profession/equipment presets |
| `unity/OrionisArtLab/Assets/Runtime/CharacterPartsPanel.cs` | Body, Head, Backpack, Hand prop, Colors and Other props UI |
| `unity/OrionisArtLab/Assets/Runtime/GameActionPreview.cs` | Selects visible parts, motions and equipment |
| `artwork/toon-soldiers-proof/parts-catalog.json` | Existing9-body/15-head/5-backpack/19-hand-prop inventory |
| `artwork/toon-soldiers-proof/profession-picks.json` | Existing outfit, palette and equipment choices |

The lab's **Try character parts / colors** panel already exposes the modular
options. Equipment selection uses profession-specific `equipmentSlotMap` entries.
The six profession presets are:

| Profession | Body | Head | Backpack | Palette |
| --- | --- | --- | --- | --- |
| Soldier | `TS_Body_01_infantry` | `TS_Head_15_gunner_only` | Ammobox | Red |
| Technician | `TS_Body_05_engineer` | `TS_Head_05_engineer` | Engineer | Yellow |
| Scientist | `TS_Body_08_trench` | `TS_Head_10_glasses` | None | Blue |
| Medical | `TS_Body_06_medic` | `TS_Head_06_medic_A` | Medic | Blue |
| Scout | `TS_Body_04_sniper` | `TS_Head_02_Scout` | Standard | Green |
| Diplomat | `TS_Body_09_general` | `TS_Head_08_beret` | None | Yellow |

Worker, Guard and Captain NPC appearance presets also exist.

The game integration uses:

```text
unity/StargateOrionis/Assets/Orionis/Editor/OffworldCharacterImporter.cs
unity/StargateOrionis/Assets/Orionis/Resources/OffworldCharacters/
unity/StargateOrionis/Assets/Orionis/Presentation/OffworldCharacterPool.cs
```

The importer builds selected profession prefabs, retaining the chosen body/head
and equipment while removing unused renderers on the generated copies. Its output
includes `SOLDIER.prefab`, `TECHNICIAN.prefab`, `SCIENTIST.prefab`, `MEDIC.prefab`,
`SCOUT.prefab`, `DIPLOMAT.prefab`, `WORKER.prefab`, `GUARD.prefab` and `CAPTAIN.prefab`.
Those generated role prefabs are not the best source for the complete parts
inventory. Extend the existing selection/import process for new variants rather
than replacing the character system.

## 7. Existing reference-sheet equivalent

No standalone modular character reference-sheet image was found in the inspected
installed Toon Soldiers folders. The available equivalents are:

1. The customizable FBX containing every head/body option.
2. The vendor sample scene:
   `Assets/Toon_Soldiers/ToonSoldiers_2/scene/ToonSoldiers_sample_scene.unity`.
3. The character lab's parts browser and `parts-catalog.json`.
4. Existing reference captures:
   `artwork/toon-soldiers-proof/parts-ui.png`, `parts-colors.png`, and
   `profession-*.png`.

These are enough to produce a purpose-built, consistently framed reference sheet.
Existing UI screenshots are useful context but are not clean isolated component
exports.

## 8. Best references for original Meshy variants

All object names below refer to objects in `ToonSoldiers_customizable.FBX`.

| Intended new component | Primary reference | Additional fit reference |
| --- | --- | --- |
| Female face/head variations | `TS_Head_00_unequipped` | `TS_Body_07_unequipped` neck/collar interface |
| Hair silhouette and scalp fit | `TS_Head_00_unequipped` | `TS_Head_08_beret`, `TS_Head_01_infantry` for headwear clearance |
| Unarmored body variations | `TS_Body_07_unequipped` | Existing head, hand and backpack interfaces |
| Armored body variations | `TS_Body_01_infantry` | Equipped profession silhouettes and movement clearance |
| Engineer clothing variations | `TS_Body_05_engineer` | Engineer head/backpack |
| Medical clothing variations | `TS_Body_06_medic` | Medic head/backpack |
| Coat variations | `TS_Body_08_trench` | Existing arm and leg movement clearance |

For a first batch, female replacement heads using the existing neck interface are
the most contained scope. Hair can initially be incorporated into complete head
variants, matching the current assembly model. Independently swappable hairstyles
would require an explicit accessory category/slot that the present selector does
not expose.

## 9. Proposed reference-image export workflow

This is a proposal only; no reference images have been exported yet.

### Preferred first step: Unity reference rendering

Use the independent character lab because it already has the imported meshes,
materials and modular selection logic.

1. Create a temporary isolated preview without replacing or saving over the
   user's ordinary scene. Work on temporary instances, not vendor assets.
2. Hold the character in its source rest pose. Disable animation playback on the
   temporary instance and show one selected component at a time.
3. Preserve all mesh transforms, material assignments, skinning and proportions.
   Do not reposition the head to the floor or scale every component to fill an
   arbitrary image rectangle.
4. Render individual PNGs from consistent **front, side and three-quarter** views,
   using orthographic cameras, neutral lighting and a transparent or neutral
   background. Verify anatomical front before assigning angle labels.
5. Keep one fixed camera scale across all head images and another fixed scale
   across all body images. Frame using the union of category bounds so hats and
   bulky variants remain visible. Move cameras to frame components instead of
   changing the components themselves.
6. Also render an assembled plain-head/plain-body reference, neck-interface
   close-ups and representative armored/headwear clearance views.
7. Record asset path, submesh name, bounds, transforms, skeleton/bone references,
   material/palette, camera angles and framing settings alongside the PNGs.

Suggested future output naming:

```text
heads/TS_Head_00_unequipped_front.png
heads/TS_Head_00_unequipped_side.png
heads/TS_Head_00_unequipped_three-quarter.png
bodies/TS_Body_07_unequipped_front.png
bodies/TS_Body_07_unequipped_side.png
bodies/TS_Body_07_unequipped_three-quarter.png
fit/plain-head_plain-body_neck-interface.png
reference-manifest.json
```

### Later Blender fit/rig work

If mesh inspection or fitting requires Blender, use a separate working copy of
the supplied FBX. Preserve skeleton names, scale, rest pose, mesh placement and
skin weights, and verify the roundtrip against the Unity measurements. Use
Blender for inspecting the neck boundary, fitting original generated geometry,
transferring/reviewing weights and adjusting topology. Unity remains the primary
reference for the actual current material appearance.

## 10. Constraints for generated parts

- Generate original modular parts, not unrelated complete characters with a
  replacement skeleton.
- Match the existing stylized proportions, unit scale and character-space
  placement. Preserve shoulder, hand, foot and accessory interfaces when changing
  body shape.
- Match the actual neck boundary and collar overlap, not only the head bounding
  box. Compatible attachment positions do not imply identical head dimensions.
- Reuse the existing skeleton and correctly remap renderer bones and bind poses.
  Preserve the head/spine weight transition; a static head parented only to the
  head bone is not equivalent to the current skinned head.
- Match existing material/UV requirements if palette swapping is expected.
  Generated textures with unrelated UV layouts require deliberate adaptation.
- Preserve helmet, collar, backpack and equipment clearance in representative
  poses. Hair must account for headwear fit; new hair bones or simulation would
  be additional scope.
- Keep the existing low-poly, faceted visual language. Inspect topology and
  silhouette before accepting high-detail generated geometry.
- Validate replacement parts in the existing rest pose and representative idle,
  turn, walk, crouch and work/combat motions before promotion to the game.
- A visually matching PNG, a generated mesh or an automatically rigged complete
  character does not by itself establish compatibility with this assembly system.

## Inspection limitations

The character-lab automation descriptor was unavailable, so its Editor was not
launched or changed. Dimensions and attachment positions were inspected directly
from FBX and prefab data. No new live animation or fit validation was performed.
Exact neck boundary topology and final deformation need targeted inspection during
the proposed reference-export/fit stage. The repository task tracker was left
unchanged during the original inspection to honor the user's read-only request.
