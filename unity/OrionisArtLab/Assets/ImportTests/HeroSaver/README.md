Current entry: **Orionis > General Art Lab > Home > Open Modular Builder**.
Use **Start Preview** explicitly. This library now belongs to
`unity/OrionisArtLab`, preserving all asset GUIDs. The diagnostic/import steps
below document original captures and maintenance; everyday tools use the Home.

# HeroSaver Unity import

The original Generic character is `HeroSaver.prefab`. Open
`HeroSaverDiagnostic.unity` and enter Play mode to select the supplied joint
test or the Idle, Walk, Crouch and LowReach animation previews. Pause,
scrub, rotate and zoom from the left panel. Modular controls are on the right.

The import uses the existing game's URP quality asset and forward renderer.
The diagnostic scene uses Bootstrap's flat ambient color and the offworld
map's directional light, with a floor for scale and shadow reference.
The review instance is normalized to a 1.8 m body height. The prefab
retains the imported source units.

## Materials

Each of the 24 parts has a separate URP/Lit material and an explicit FBX
material remap. Extracted external textures from the handoff provide the
same images as the embedded FBX textures.

- Base color and emission import as sRGB.
- Roughness, metallic and packed maps import as linear data.
- Packed red is metallic. Packed alpha is `255 - roughness`.
  Green and blue are unused. Material metallic and smoothness scales are 1.
- Both eyes and `03_unnamed_3` use alpha clipping at 0.5, based on alpha
  sampled within their source UV surfaces. Other parts use opaque materials.
- All supplied emission images have black RGB, so this source has no
  visible emission despite the connected emission maps.

The source's custom normals, sheen and physical alpha response remain
approximations with URP/Lit. This folder contains no recreation of the
HeroForge shader.

## Rig and bounds

The model imports as Generic with its own animation and skeleton.
The prefab forces four bone influences per vertex and updates its skin
offscreen, independent of the game's quality setting.
Each skinned renderer receives bounds spanning every sampled source
animation frame, plus a small margin. Rigid items are also checked for
drift relative to their assigned bone.

The separate `Modular/Source/HeroSaver-Humanoid.fbx` uses an explicit
Humanoid mapping and Unity's Enforce T-Pose reference correction. Its FBX
bytes match the Generic source. Only its Unity import settings differ.
The original equipment pose produced a 218.39-degree aggregate reference
alignment error. The corrected reference scores zero. A valid avatar alone
was insufficient to validate the first retargeting attempt.

Idle, Walk and LowReach use the existing game clips. Crouch uses the same
Toon Soldiers clip available in the Character Art Lab. Two phases of each
clip were checked for finite skin geometry and captured in `Modular/`.
The original Generic joint diagnostic remains selectable.

`Evidence/unity-validation.json` records the imported parts, bones, joint
motion, attachment errors and bounds. Front, back and individual diagnostic
pose renders are in the same folder.

## Validation result

Unity 6000.5.2f1 imported all 24 skinned parts and 22 Generic bones. The
single supplied clip is 9.17 seconds at 24 fps. Its 221 source frames
produced finite geometry and animated all 21 non-root joints.
All materials resolve to supported URP/Lit assets and all parts retain UVs
and source triangle counts. All 24 packed maps match the original metallic
and inverted roughness channels exactly. The 100 copied source files pass
SHA-256 verification.

The live right-elbow test reaches 45 degrees. At that pose no baked vertex
falls outside its live renderer bounds. Rigid attachment sample drift
stays below 0.00000002 in bone-local coordinates over the supplied clip.
The preview defaults to Crouch with the whole-leg correction and calibrated
left-hand gun selected. The right-hand item is empty for a clear grip review.

Unity-side fixes include explicit material remaps, four-influence skinning,
and animation bounds computed with the FBX's 100× mesh transforms accounted
for. Editor pose captures render fresh baked geometry to avoid a cached
GPU pose within the same Editor frame. Live playback gives the diagnostic
graph sole control of the Animator, so pose selection and scrubbing work.

The supplied sequence tests 20-degree rotations and 45-degree elbow/knee
bends. Lower-leg armor seams visibly open in bent poses and need an art
fit/weight review before gameplay animation acceptance. Materials render
darker than the Blender studio image in the game's directional/ambient
lighting, especially the face and eyes. Custom HeroForge shading remains
approximate.

## Modular and shin comparison

The right panel selects original or partial female body references,
original/female/hidden chest, original/corrected legs or hidden boots, leg clothing,
original/modular/empty hand items, backpack, helmet and belt equipment.
Selections are shared between the Generic and Humanoid previews.

The female chest and two body references share the canonical 22 bones.
Their original bindposes and mesh transforms were retained, with bone
references remapped by name. Rest geometry was checked before and after
remapping with a 0.001-unit tolerance. The body references have authored
hidden regions and do not form a complete standalone body. Female chest
fit on the original body remains unapproved.

Each original/modular weapon has its own pivot near the captured palm.
The original rigid skinned items are replaced by rigid mesh copies for this
candidate only. Their captured placement remains the zero-rotation reset.
Grips are initially aligned by the weapon's long axis in the crouch pose;
this is a provisional fit, not an authored grip socket or two-hand IK.
Use the per-hand pitch/yaw/roll sliders, **Captured grip** reset or
**Align item forward** to compare. These are session controls.
`Modular/grip-calibration.json` stores the four installed default rotations.
`RightHandItem.prefab` and `LeftHandItem.prefab` include the modular palm
pivots. Both `HeroSaverModular-Generic.prefab` and
`HeroSaverModular-Humanoid.prefab` include the comparison parts and controls.

The source boot's upper-shin region averages about 90% thigh and 10% shin
influence. Trousers and underlying lower-body vertices below the knee also
follow the thigh. The earlier boot-only correction left these layers moving
apart. The whole-leg candidate repartitions thigh/shin influence around the
existing knee plane, with a short blend, across lower body and leg clothing
(including the partial body reference). Boots use that same bounded knee
transition; forcing the entire boot onto shin folded armor above the knee
under the leg. Existing foot/ankle and hips channels remain. Original
weights remain selectable. Humanoid foot IK is
enabled with a preview toggle. Boot-top clearance and deep-bend seam fit
still need art review; this candidate does not rebuild that geometry.

The source femur is about 2.4 times its shin length. In the kneeling crouch,
the original right knee landed below the ankle, collapsing the calf armor.
`HeroSaverKneeImport.cs` creates a separate Humanoid reference with each
knee halfway from hip to ankle, preserving ankle positions and rebinding
meshes to preserve the standing shape. This midpoint is a provisional art
assumption. `KneeAlignedAvatar.asset` is independent of the imported avatar.
The source Generic rig remains available; `Previous-Humanoid.prefab`
preserves the earlier Humanoid preview. Original-weight toggles on the new
Humanoid keep its revised pivots. Generic/Humanoid correction meshes are
stored separately. Use **Build HeroSaver knee-aligned candidate** in Edit
mode to rebuild after an initial install. Install/repair entry points also
apply it. Compare `right-knee-ik.png` (old) with `right-knee-pivot.png` and
`right-knee-pivot-rear.png` (new), and inspect the entire crouch cycle.

`HeroSaverDeformationImport.cs` builds these candidates. The install/repair
entry points retain the upgrade and saved grip defaults. Under **Orionis →
Import Tests**, use **Upgrade HeroSaver leg and grip candidates** in Edit
mode; **Calibrate HeroSaver grips in crouch** in Play mode writes offsets,
then **Save HeroSaver grip defaults** in Edit mode saves the scene/prefabs.
Calibration recalculates the long-axis fit; it does not save slider edits.
`crouch-corrected.png` and `crouch-side.png` show the current candidate.
`leg-grip-validation.json` records four focused Walk/Crouch samples with
zero invalid vertices. Those numeric checks do not prove anatomical fit.

`Modular/reference-pose-validation.json` and `motion-validation.json`
record the reference alignment and focused motion checks. The
`shin-weights-0.png` and `shin-weights-1.png` images compare the same walking
phase. The partial female outfit and hand candidates are captured in
`female-modular-review.png`.

Stage modular handoff files with `python unity/tools/herosaver-modular.py`.
Use `--check` to verify their hashes and packed maps. The Unity
**Orionis → Import Tests → Install HeroSaver motions and modular parts**
menu installs them into an initial saved diagnostic scene.

## Export library

`Exports/` adds the five FBX sets from `herosaver_v2/exports`: female-modular,
my-character, my-character2, my-character3 and my-character4. Each supplies
a chest, partial upper/lower body references, and two character-space hand
items. The combined-smoke GLB set has identical geometry and textures to
female-modular and is not duplicated. Source packages remain untouched.

The right panel's **Export sets** buttons choose matching body/chest/items
together; individual slot buttons let you mix them. Existing boot, helmet,
backpack, leg clothing and belt options remain. These are partial outfit
references: mixing original clothing with a different body can expose gaps
or intersections. New weapons use independent palm pivots and the existing
grip controls; automatic long-axis alignment is a provisional grip fit.
No gameplay equipment or saved character appearance changes are made.

`HeroSaverExportImport.cs` installs both Generic and knee-aligned Humanoid
variants, preserving rest geometry when remapping bones and updating knee
bindposes. Lower-body references participate in the existing leg correction.
`Exports/HeroSaverExports-Generic.prefab` and `HeroSaverExports-Humanoid.prefab`
contain the full library. Each set also has right/left attachment prefabs,
URP materials, packed smoothness textures and a crouch review render.

Stage with `python unity/tools/herosaver-exports.py`; verify preserved file
hashes with `python unity/tools/herosaver-exports.py --check`. In the saved
diagnostic, use **Orionis → Import Tests → Install HeroSaver export sets**
in Edit mode, **Calibrate HeroSaver export grips** in Play mode, then
**Save HeroSaver export library** in Edit mode. Calibration recalculates
long-axis offsets rather than recording manual slider edits. The saved
default set is my-character, using its recovered color atlas. Keep source
folder names as comparison labels.

Import checks covered all 25 parts on both rigs: maximum rest remap error
below 0.000002 units, no missing materials or non-URP shaders. All five sets
were rendered in crouch. Source/staged SHA-256 checks covered 135 files.
These focused checks do not certify clothing fit or every animation pose.

### Complete capture appearance and broken color bundles

The initial five-part FBX conversion omitted the capture's head parts.
`herosaver-appearance.py` now reads the complete GLB captures and stages 50
additional pieces: faces, ears, eyes, teeth, hair, eyebrows and facial hair.
`herosaver-appearance-blender.py` exports these as static head-space FBX
modules; `HeroSaverAppearanceImport.cs` preserves their captured placement
when binding them to the preview's head. Three additional slots select
head/skin, hair/eyebrows and facial hair/accessories independently. Set
buttons select matching appearance parts and hide the old helmet for review.
No absent accessory geometry is invented. These attachments use the head
bone; the preview does not add facial animation controls.

The full captures also exposed a source color failure missed in the first
import. my-character2/3/4 each contain only one nonblack color-atlas pixel,
and their reports include WebGL readPixels error1282. A file marked captured
does not establish usable color data. my-character has a second usable
atlas, which is now selected instead of its nearly empty first atlas.
Female/combined colors are also usable. For those two sets, head and existing
body/equipment maps use recovered colors. Sets2/3/4 use explicitly labeled
neutral previews until working captures are supplied. Their intended skin
colors cannot be reconstructed from the almost-empty atlases.

`Exports/appearance-manifest.json` records atlas pixel coverage and capture
failures. Each set's `Appearance/` folder contains source-derived geometry,
textures, close-up renders and head/hair/accessory attachment prefabs. The
full library rig prefabs include all choices. To rebuild, run
`python unity/tools/herosaver-appearance.py`, then run
`unity/tools/herosaver-appearance-blender.py` through Blender in background
mode. In Unity Edit mode use **Install HeroSaver appearance modules**.
The source HeroSaver userscript and source bundles are not modified.

## Reproduce

From the repository root in Git Bash, stage the source handoff once.

```bash
python unity/tools/herosaver-import.py
```

Then run `herosaver-inspect-blender.py` through Blender with the supplied
Blender source open to sample source UV alpha. In Unity, use
**Orionis → Import Tests → Import and validate HeroSaver**.
The importer saves only this diagnostic scene and generated assets.

Verify preserved inputs with

```bash
python unity/tools/herosaver-import.py --check
```

The original FBX, Blender file and external textures stay in
`herosaver_v2/experiments/color/`. The copied FBX in `Source/` is
byte-identical, with Unity-side settings stored in its meta file.
