# Fixed male/female base review

Open **Orionis > Import Tests > Open fixed male and female base review**.
The isolated scene is `HeroSaverBaseReview.unity`. Male is left, female right.
Both actors share the same animation phase. Drag in the main view to rotate
and tilt them together around their body centers. Zoom remains on the bar.
Each side panel contains six live fixed views: Left, Right, Front, Back, Top
and 3/4. These remain fixed relative to the model during main-view orbit.
Click a thumbnail or its label to jump the main pair to that angle. The
thumbnails refresh at 10Hz, independently of the main playback frame rate.

Use Rest, Idle, Walk, Crouch and pause/scrub to inspect poses. Display modes:

- **Paint:** supplied materials.
- **Gray:** neutral geometry without paint/alpha, the default inspection mode.
- **Checker:** adjustable UV checker for surface distortion and UV seams.
  Checker discontinuities may be UV boundaries rather than physical holes.
- **Weights:** actual selected-bone vertex influences, blue0 / green0.5 /
  red1. Click the bone name to choose another bone. This is a read-only
  visualization, not a weight-painting editor. Rest uses captured meshes;
  during motion the source/correction toggle chooses the displayed weights.

Inspection meshes, colors, materials, layers and render targets are runtime
copies and are restored/disposed when the viewer stops. Source meshes are
not recolored or reweighted by these display controls.

## Surface repairs

**Surface repair** now selects separate repaired rest/motion copies for both
bases; switch it off to inspect the earlier captured/knee candidate. The
repaired files are `SurfaceRepairedBase.prefab` and
`SurfaceRepairedMotion.prefab` in each base folder. Original prefabs and FBXs
remain unchanged. Surface repair uses the existing knee candidate, so the
knee/leg toggle must remain enabled to select it.

The first boundary-only neck repair was rejected: it stretched the face's
neck edge while leaving the head placement wrong. That repair is superseded.
The current repair fits the **entire head assembly rigidly** to the matching
50-point body opening (male11.14 degrees, female11.59 degrees). Eyes, ears
and both tooth meshes receive the same transform as the face. No head vertex
receives a local stretch or weight blend. The small remaining fit residual is
absorbed by the body-side neck band, whose top edge follows the head bone.
The unchanged animation still supplies the head motion; the provided HeroForge
reference is a similar pose, not an exact source frame for this game clip.

Matching normals remove the neck lighting break. Shoulder/hip normals are
recomputed continuously across UV splits and the already matching torso waist
seam. UVs, separate parts and materials remain intact. Future head modules
must use the same rigid fit recorded in `Repairs/surface-repairs.json`.

The major geometric creases had an additional cause: the active project
skinning budget was **OneBone**. Native pose baking used only the dominant
influence despite the renderers requesting Bone4. The review now temporarily
uses **FourBones** and restores the previous budget on exit. Reusable body
integration must allow four influences, including when baking poses; a
renderer request alone did not make the old baking checks reliable. No
project-wide quality setting is saved by this repair. Earlier screenshots
made under OneBone are historical baselines, not the repaired result.

`Repairs/focused-validation.json` checks only rest, crouch and one half-walk
pose on both bases: six checks, zero invalid vertices and zero measured gap
at all50 paired neck points. `rigid-head-rest.png`, `rigid-head-crouch.png`
and `rigid-head-walk.png` show the current repair. All seven head parts were
also checked against the single rigid transform, with no head stretching.
Older `verified-*.png`, `inspection-repaired.png` and probe images record
superseded experiments, not the current repair. Art approval of the
new silhouette remains with the user. No broad suite or Test Runner ran.

To rebuild these copies in Edit mode: **Export base surface repair source**,
run `python unity/tools/herosaver-surface-repair.py`, then **Install base neck
and crease repairs**. This uses `HeroSaverSurfaceRepair.cs` and the generated
`Repairs/surface-repairs.json`, without modifying external source archives.

The knee/leg checkbox compares source Humanoid motion with a provisional
correction. Both use Unity's enforced Humanoid reference pose. The correction
moves knees halfway between hip and ankle, preserves ankle positions, updates
bindposes and repartitions thigh/shin weights near the knees. It does not
change the captured standing surface. Original files and captured-rest rigs
remain separate. One common preview scale normalizes the taller base to 1.8m;
the two bodies are not independently resized or reshaped.

## Initial review results (before surface repairs)

- All ten parts per base imported with their supplied UVs and URP materials.
  Both source and corrected Humanoid avatars are valid.
- Front/back/side rest views and a neutral-material inspection showed no large
  clothing-shaped missing body panels in the inspected views. This is visual
  coverage, not a watertight topology certification.
- Both delivered bases have a visible opening at the rear head/neck join.
  `Male-neck-back.png` and `Female-neck-back.png` document it. Double-sided
  rendering exposes interior geometry but does not close the outer seam.
  Repair/fit the join before using these as final equipment-fitting masters.
- Source-rig crouch visibly collapses the lower legs and sends a foot below
  the floor. The correction candidate substantially improves that pose;
  knee/ankle folds still need art approval. Compare `source-Crouch.png` and
  `candidate-Crouch.png`. Candidate status is not production acceptance.
- Compared the clip on its original Toon soldier reference with the same
  foot-IK setting. At phase0 the right knee flexes125.7 degrees from straight
  on the Toon rig,141.3 on either uncorrected base, and117.1 on either
  correction candidate. Half-phase results are similar. The clip includes
  a deep kneeling crouch; source retargeting exaggerates that bend. The
  viewer shows live left/right knee flexion values. See
  `knee-animation-comparison.json` for both sampled phases and settings.
- The rear shoulder and hip creases remain visible without paint. Existing
  local weights blend chest/shoulder/upper arm and hips/thigh/spine; they are
  not simply unweighted vertices. The knee correction does not repair these
  areas. `crease-weight-observations.json` records local influence samples.
  The delivered face is fully head-weighted while the upper body uses mixed
  neck/torso influences, compounding the already open head/neck join when
  bending. Neck joining and shoulder/hip deformation repair remain separate
  pending art work; the inspection controls do not claim to fix them.
- The textured bodies show patchy colors; neutral views establish those
  patches are material/texture appearance rather than absent body panels.
  Exact paint/material fidelity remains unresolved. Recoloring is deferred.
- Twelve paired numeric pose checks (three motions, two phases, two rig
  variants, each containing both bases) found zero nonfinite vertices and
  zero missing/non-URP materials. Those numeric checks do not override the
  visible source-rig crouch failure. No Unity Test Runner or broad suite ran.
- Corrected-rest maximum world error is about 0.0000021 units for each base.
  `import-validation.json` and `motion-validation.json` record the checks.

## Assets and reproduction

Each `Male/` and `Female/` folder contains an untouched copied `Character.fbx`,
source reports/textures, URP materials and three reusable prefabs:
`CapturedBase.prefab`, `SourceMotion.prefab`, `KneeAlignedMotion.prefab`.
Correction meshes and avatars are separate assets. Previous HeroSaver review
scenes and candidates were not replaced. External source archives are unmodified.
`HeroSaverBaseReview.cs` manages playback/orbit/UI, its `.Inspection.cs`
companion owns diagnostic mesh copies and fixed cameras, and
`BaseInspection.shader` renders checker and weight modes. The Editor
`HeroSaverBaseDiagnostics.cs` samples the original Toon reference.

Run from the repository root in Git Bash:

```bash
python unity/tools/herosaver-bases.py
python unity/tools/herosaver-bases.py --check
```

Then use **Build fixed male and female base review** in Unity Edit mode. The
builder creates only this isolated comparison. `--check` verifies 113 staged
files against both processed source archives without restaging them.

Next: repair the neck joins, review the leg correction and approve both fixed
body surfaces before fitting modular equipment. Keep recoloring for the later
material-mask pass.

## Captured modular equipment

The **Modules** button opens the November14 batch library. Choose Male/Female/
Both, apply an outfit, then cycle individual slots (including hair, eyebrows,
beards and face accessories). See `../Batch20261114/README.md` for provenance,
Generic assembled references and fitting limitations. Current bases and their
repair candidates remain separate from these captured equipment options.
