# November 14 modular capture library

Nine captures remain namespaced by timestamp. Source FBXs, provenance JSON and
textures are retained per capture; external archives are unmodified. This adds
equipment choices to the existing fixed male/female BaseReview scene, without
replacing either base or promoting a new body master.

Use **Modules** in the review controls. Choose Male, Female or Both, select an
outfit preset, then cycle individual slots with the arrows. Empty removes the
previous slot. Hair, beards, eyebrows, headgear, upper/lower face accessories,
clothing layers, gloves, boots, shoulders, back/belt gear and both hands are
separate choices. Left/right pieces that form a pair travel together. **Paint**
shows supplied colors; Gray, Checker and Weights remain available. Recoloring
is deferred. Selection is a temporary review session, not a gameplay loadout.

Each capture also has Prefabs/AssembledGeneric.prefab, retaining its matching
body and every delivered part as an assembled reference. These have no gameplay
animation set and are not Humanoid validation. The modular viewer uses the
existing base avatars and game clips, rather than declaring each capture's rig
ready for retargeting.

Runtime swaps preserve renderer bone order and compensate bindposes against
the target's cached bind frame before removing duplicate skeletons. Hand props
use character-space assets and captured hand-local transforms. Head modules
on repaired bases receive the same rigid head fit as the repaired face. Only
selected parts are instantiated; mesh and material diagnostics are temporary.

URP/Lit materials use sRGB color/emission, linear roughness/metallic and packed
metallic R / smoothness A (1 minus roughness). Source alpha uses cutout shading;
HeroForge's custom shading/transparency is approximated. Shared names do not
guarantee clothing fit on both fixed bodies. No body-hiding masks were supplied,
so this import does not invent garment-specific body cutouts. Clipping and
source joint stretch flags remain art-review concerns, not production approval.

Reproduce from the repository root in Git Bash:

```bash
python unity/tools/herosaver-batch.py
```

Then use **Orionis > Import Tests > Install November14 modular batch** in the
fixed-base review scene in Edit mode. ModuleCatalog.asset is the generated
library; manifest.json preserves archive hashes and part provenance.

## Original hand grips

`Grips/` recovers18 held-hand shapes and wrist-relative prop placements from
original rig-capture.json data inside the supplied archives. The full captures
have finger, palm-cup and attachment transforms; Canonical22 collapsed those
weights to each wrist. The exporter also used a local body-surface fit to
unpose hand props. `unity/tools/herosaver-grips.py` reconstructs that recorded
export path, removes its prop fit and normalizes the original held pose into
the wrist bind frame. This changes no source archive, FBX or gameplay clip.

The viewer applies the selected prop's captured finger deformation to temporary
body/glove mesh copies and restores the open base when the hand slot is empty.
Wrist rotation uses the captured forearm-relative grip while the arms follow
the original game animation. An empty slot restores the clip wrist pose. These are static grips,
not new animated finger rigs. Nearest-surface transfer accommodates different
base/glove topology; unusually bulky or differently proportioned gloves still
need visual fit review. Existing shoulder/hip normals remain unchanged.

After staging or rebuilding the batch catalog, run this from Git Bash:

```bash
python unity/tools/herosaver-grips.py
```

Then run **Orionis > Import Tests > Install original captured grips** in Edit
mode. Run that step again after rebuilding ModuleCatalog.asset, so regenerated
hand choices regain their grip references. `source-grip-report.json` records
source reference counts and correction/contact measurements.

Focused grip validation checked pistols, cane/scanner and long props with gloves.
Empty right-hand mesh restoration was exact; the original clip wrist pose returns
when that slot is cleared. Captured wrist rotation remains fixed relative to the
animated forearm; props keep their hand parents and local transforms. No invalid
vertices or foreign skeleton bones were found. Bounds pass after the held pose
is rendered (an immediate pose-change read can still see prior-frame bounds).
Stopping restored the previous skinning budget and left no temporary grip mesh
references in Edit mode. No broad test suite or Test Runner was used. See
`Grips/focused-validation.json` and `Grips/captured-wrist-comparison.png`.
