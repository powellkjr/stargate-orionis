# Head/body alignment review

This is the follow-up to the sixteen-head import. It refines all16 fitted heads,
with detailed review limited to source cells1/4/9/16 (IDs10/13/18/25).

- `alignment-comparison.png`: before/after side rest views on native plain body
  and generated Technician body. `before-side.png`, `after-side.png` and their
  front equivalents also include downward pitch.
- `native-comparison.png`: original native head baseline beside the initial fit.
- `before/`, `after/`: front, side and three-quarter renders at rest and25° down.
  These are temporary preview scenes; character assignments are never written.
- `before/source-geometry.json`, `after/source-geometry.json`: actual shared
  library meshes, skin triangles, bone names, bindposes and weights used to audit
  the interface. Body geometry remains unchanged.
- `before-manifest.json`, `Before-Alignment.blend`: previous fitted geometry;
  source/native grid masters remain unchanged. For material viewing, remap the archive's unpacked texture root to the parent
  batch's textures folder if Blender cannot resolve it.
- `surface-alignment-metrics.json`: front-neck depth discrepancies against native
  sections at2.04/2.06/2.08/2.10m; means roughly23–25mm before versus1–1.4mm after.
- `interface-validation.json`: all16 native boundary position/weight matches.
  Native bottom opening is0 Head/1 Spine. Intermediate native neck vertices may
  have0.3 Head; that is not the bottom-ring weight.

The preparation script records each bounded uniform anatomical translation and
fits only the throat/lower sleeve. Faces retain their proportions and original UV
features. Bone/joint transforms, body assets and saved data are unchanged. New
crown-height shifts propagate through the existing accessory fitting helper.

Diagnostics: `export-neck-alignment`, `review-neck-reference`, `review-neck-before`
and `review-neck-after` through the Art Lab CLI. `analyze_sections.py before|after`
measures saved geometry; `measure_interface.py` runs in isolated Blender and
checks the actual purchased reference. The native source scene must be evaluated
before inspecting world coordinates. The standard four-head animation and
personnel save/preview checks are also repeated after changing skin weights.

This pass preserves distinct face shapes; it does not reshape jaws to the old
soldier's exaggerated chin. Generated body collar silhouettes and texture borders
are retained, so a perfect seamless material match is not claimed for every outfit.
The older female head pack and individual accessory-shell issues remain separate.
