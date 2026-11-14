# Unity handoff: female modular chest and weapons

Assets in this folder:
- `chest.fbx`: alternate chest, 3,137 vertices, UVs, embedded color/roughness/metallic/emission maps, 22-bone canonical rig.
- `itemR-character-space.fbx`: recommended right-hand static weapon, captured character-space placement preserved.
- `itemL-character-space.fbx`: recommended left-hand static weapon, captured character-space placement preserved.
- `bodyUpper.fbx`, `bodyLower.fbx`: female body-shape references with canonical skin weights. These source body meshes contain clothing-related hidden/cut-out areas; they are NOT a complete standalone female base character.
- `Modular-Female-Equipment.blend`: inspection scene with female body references, chest and weapons. Other character parts were intentionally not exported for this modular test.
- `textures/`: per-part texture tiles. UVs retained; color/emission are sRGB, roughness/metallic are linear data.
- `itemR.fbx` and `itemL.fbx`: intermediate hand-frame exports. Prefer the character-space versions to avoid assumptions about Unity's imported bone axes.

## Unity integration

Import into a separate folder in the existing project. Use its current render pipeline and convert roughness to smoothness as required. FBX material appearance is not Unity-validated.

Chest: instantiate at the canonical character root in the bind pose. Remap the chest SkinnedMeshRenderer.bones by bone name to the existing character's 22 bones, preserving order. Set rootBone to the corresponding existing root. Preserve the mesh bindposes, object transform and UVs; remove the duplicate imported skeleton only after remapping. Disable the old chest. Inspect fit on the female reference first. Male-body fit is NOT established by skeleton compatibility. Clothing requires body-hiding rules or fit adjustments if the body penetrates it.

Weapons: load a recommended character-space asset under the character root with identity root placement while the character is in its bind pose. Parent the weapon mesh transform to `hand.R` or `hand.L` using worldPositionStays=true and retain the resulting local transform. Do not zero its local transform afterwards. Save that attachment as a prefab, then test animation playback. This captures the imported axis convention rather than assuming it matches Blender/glTF axes.

## Evidence and limits

All 22 canonical source inverse-bind matrices match the new capture exactly by bone name. The new source skeleton has 1,959 controls; the canonical rig remains 22 bones.

The chest capture did not contain usable original weights. Weights were transferred from the captured female torso, collapsed onto canonical bones, and spatially smoothed. In 20-degree tests, worst chest edge stretch improved from 4.45x to 1.57x. Final p99 ratios: spine 1.198, chest 1.207, left/right upper arm 1.067. This is a modular integration candidate, not a guarantee of production-quality fit under extreme animation. See `blender-validation.json`.

Chest FBX reimport: one mesh, 22 bones, UVs and five image nodes. Recommended weapon exports reimport as static meshes with no armature. Weapon placement reconstructs captured geometry within 0.00000018 model units. See `weapon-attachment.json`.

No claim that the new female outfit fits the old male mesh; test those separately. No complete new-character export or body masking system was built in this pass.

## Future HeroForge captures

For a clean equipment swap, duplicate the character, keep species/body type/proportions/pose fixed, and change only the desired chest or weapon. After the page finishes loading and painting, capture both the rig/geometry ZIP and color-atlas ZIP from that same outfit without intervening changes. Keep a baseline capture plus each variant in separate folders. For different body shapes, capture and label each shape; clothing may need separate fitted variants even when bones match.

The supplied captures were sufficient for this pass. To improve chest weighting later, the capture exporter should retain original weights even when raw-to-reconstructed coordinates differ, with bind-frame compatibility reported separately.
