# Shared neck interface correction

This is the current fitted export set for the independent character Art Lab.
The previous `../Modular-Fitted-Masters.blend` and original Meshy/vendor files
are retained. `Modular-Neck-Interface-v2.blend` contains18 corrected scenes;
adjacent FBX/GLB files are individual skinned parts.

The original plain body supplies neck skin weighted to Spine. Its head has an
open lower sleeve with Spine/Head weights overlapping that skin. It does not
use a Neck-weighted sleeve. These copies follow that arrangement.

Body neck surfaces and nearby collars move locally toward the original body
skin; the remaining body fitting and Envoy garment solver are retained. Neck
skin uses a separate matte material slot with the existing outfit atlas:
metallic0, smoothness0.15 and normal strength0.35 in Unity. Uniform and armor
material settings are retained.

Head lower sleeves are trimmed at a sloped interface and fitted continuously to
the native open neck ring. Facial geometry is preserved. This deliberately changes
**neck-only topology** in working copies; cut vertices interpolate their UVs.
Original untrimmed sources remain unchanged. Faces/jaws remain Head-owned;
lower sleeves blend Spine/Head with the native lower-ring ratio and a continuous
transition, avoiding nearest-triangle weight jumps on dense meshes. Exports
retain the exact23 bones, no animations.

`neck-fit-report.json` records body displacements and head operations. Projection
distances include collar/clavicle points outside the central neck and do not
claim that every body vertex matches the source. `artifact-validation.json`
checks skinning, maps and topology counts. Side captures compare the original
pair, each new head on the original body, each new body with the original head,
and all nine new pairs, in native rest and rifle-ready with backpack hidden.
These complement the parent folder's motion/selection checks; they do not
guarantee perfect garment contact in every animation.

Reproduce from the previous master using headless Blender and
`../../scripts/fit_neck_interfaces.py`. From repository root in Git Bash:

```bash
node artwork/meshy-character-candidates-2026-10-29/scripts/check_rigged_modular.mjs ../rigged-modular/neck-interface-v2
node unity/tools/art-lab.mjs verify-modular
node unity/tools/art-lab.mjs review-necks
node unity/tools/art-lab.mjs verify-parts
```

The Unity builder binds meshes to the existing lab actor's bone Transforms.
No vendor assets, original textures or production game assets are overwritten.

Final validation:229 export checks,864 selection-order checks and360 animation
samples pass, plus the existing parts/colors/attachments/restoration walkthrough.
Female-head crouch maximum edge ratios are1.66–1.84;99.9th percentiles1.53–1.60.
`neck-review.json` indexes56 matched side views. Six `review-*.png` contact sheets
show variants01–09 in row order. The long protruding sleeve/detached fit is
corrected in the reviewed silhouettes; small skin-tone/overlap transitions remain
visible at close inspection. Those are cosmetic polish, not a new rig requirement.
