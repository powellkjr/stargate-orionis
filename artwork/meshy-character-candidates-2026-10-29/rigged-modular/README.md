# Fitted modular heads and bodies

**Blender weight review:** [Toon-Meshy Weight Review](toon-weight-review/Toon-Meshy-Weight-Review.blend)
contains nine reweighted bodies. The [comparison](toon-weight-review/comparison.png)
shows Toon reference, previous Meshy and reweighted Meshy from left to right.
The engineer is in the upper row and the envoy is in the lower row.
[Per-body metrics](toon-weight-review/weight-review.json) record donor weight
agreement and stretch in the two poses. The Unity export set is the neck-fit
revision below.

**Current neck-fit exports:** [neck-interface-v2](neck-interface-v2/README.md)
supersedes the interface described below. It matches native Spine/Head overlap,
trims only working-copy lower necks and adds a matte body-neck material. Root
exports/master remain the previous revision; current Unity motion/selection
reports and close-ups are written here.

All nine generated bodies and nine generated female heads are fitted/skinned to the original23-bone Toon Soldiers skeleton. The character lab's existing Body and Head tabs offer18 bodies and24 heads, including purchased parts. Choose either first: changing one preserves the other. Animation/equipment changes preserve the combination; Restore profession appearance intentionally restores its original preset. Generated entries have their own textures, including the preserved subtle head skin correction. No duplicate unrigged entries appear in these lists.

## Files

- [Manifest](manifest.json): part IDs, labels, source IDs, counts, fitted bounds, rest error and maximum fitting displacement.
- `body-01.fbx` … `body-09.fbx` and equivalent GLBs: individual skinned bodies.
- `head-01.fbx` … `head-09.fbx` and equivalent GLBs: individual skinned heads.
- [Combined Blender master](Modular-Fitted-Masters.blend):18 separate fitted scenes; original native masters remain in the parent heads/outfits folders.
- [Artifact checks](artifact-validation.json) verify exact bone names, one skin/mesh per GLB, weights, topology counts and source maps.
- [Unity checks](unity-validation.json) record mixed selections, per-part walk/crouch/hammer/conversation measurements and equipment preservation.
- Review: `pair-01.png` … `pair-09.png`; `neck-01.png` … `neck-03.png`; `old-head-new-body*.png`, `new-head-old-body*.png`; `rifle-ready-head-01.png` … `rifle-ready-head-09.png`.

Unity assets are under `Assets/Orionis/Art/GeneratedCharacters/RiggedModular/`. `RiggedCharacterCandidateBuilder` converts imported mesh-object coordinates to actor space, sets rest bind poses and references the actor's native bone Transforms. Imported duplicate rigs are discarded; no new Animator/skeleton runs beside the existing character.

## Fitting and corrections

Bodies use per-candidate arm-span fitting based on the pilot's anatomical landmarks, local depth corrections and a small collar midpoint correction. They transfer limb weights from the original plain body with side constraints,80 local smoothing passes, consistent weights at coincident vertices and a normalized four-influence limit. The Envoy adds garment-panel fitting: long skirt/sash pieces follow the hips/torso rather than opposite legs; upper panels use stable accessory weights. Shared UV-seam weights are then matched and the panel transitions smoothed over240 passes before the final four-influence limit. This preserves joined surfaces while keeping sleeves and trouser legs articulated. Geometry is not welded, reduced or retopologized; original UVs/face connectivity remain intact.

Heads align their neck axis and lower cut to the original head interface. **Chin correction:** the first neck-fit method extrapolated beyond the narrow neck envelope into some chin vertices. The corrected method is bounded to the neck cross-section and clamps its target extent. Face/chin vertices follow the Head bone; the current lower sleeve blends Spine/Head, matching native overlap; the earlier revision used Neck. This avoids the pointed chin/neck stretch seen in rifle-ready. The verifier checks head/face weight ownership and rejects an unexpectedly low neck bound, and captures every head in that pose.

Final validation passes864 selection-order checks and72 part/clip cases (360 sampled poses), including jaw ownership and posed UV-seam continuity below1mm. The Envoy's walk/crouch/hammer/conversation99.9th-percentile edge ratios are1.73/2.65/2.80/1.81; its maximum is6.56. The solver suppresses stray calf/foot influences in high garment regions after smoothing, and reapplies seam equality before limiting influences. Final original/generated parts restoration checks also pass.

These are fitted working copies, not edits to purchased assets or original Meshy exports. The standalone GLBs retain source appearance maps; Unity uses the separate matched head albedo/material variant. Body armor/cloth and tool grips still merit close-up art review per animation. No finger bones, facial rig, collision solver, new profession rules or production-game promotion are included.

## Verification commands

From the repository root in Git Bash:

```bash
node unity/tools/art-lab.mjs verify-modular
node unity/tools/art-lab.mjs verify-parts
node unity/tools/art-lab.mjs show-candidates
node artwork/meshy-character-candidates-2026-10-29/scripts/check_rigged_modular.mjs
node artwork/meshy-character-candidates-2026-10-29/scripts/check_candidates.mjs
node unity/tools/head-reference-check.mjs
```

The full modular walkthrough exercises432 pairs in both selection orders (864 selection checks) and18 parts ×4 animations ×5 sample times. Deformation limits reject nonfinite/exploded meshes, edge stretch of8 or greater, or99.9th-percentile edge stretch of3 or greater for edges longer than3mm. These diagnostics do not certify perfect contact for every animation.

Reproducible fitting uses `../scripts/rig_modular_batch.py`, based on the reviewed pilot solver. `refine_envoy.py` and `refine_heads.py` load the source masters/vendor FBX read-only in headless Blender and update only fitted outputs. The manifest allows resuming completed parts; existing fitted scenes must be explicitly archived before replacing a part. Per-part expanded fitting scripts accompany refined outputs for inspection.
