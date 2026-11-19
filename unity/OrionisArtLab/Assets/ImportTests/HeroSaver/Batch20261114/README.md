# November 14 modular capture library

Nine captures remain namespaced by timestamp. Source FBXs, provenance JSON and
textures are retained per capture; external archives are unmodified. This adds
equipment choices to the existing fixed male/female BaseReview scene, without
replacing either base or promoting a new body master.

Use the grouped bottom controls. Choose Male, Female or Both, select an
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
so covered skin is inferred from garment geometry during review. Clipping and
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

## Grouped review and modular repairs

Head, Body & clothing, Gear and Currently equipped controls remain visible along
the bottom. The live readout identifies selected parts, including reflected
variants. **Copy equipped report** / **Save equipped report** exports the exact
source capture/model, attachment bone, skin/rigid status, current pose and body
coverage. The automatic report is `Library/HeroSaverReview/current-equipment.json`.
`RestoreEquipped` restores this review format without changing gameplay saves.

The corrected-knee preview now redistributes module thigh/shin weights around
the same knee pivots used by the base; source/captured variants stay available.
Belt accessories are rigid hip attachments, and nonvisual connector pegs are
hidden. Hip placement is reconstructed from the original captured pelvis frame
by `unity/tools/herosaver-hip-placements.py`; this includes the soccerball and
flashlight. These models no longer deform with nearby clothing. Back pieces
that originally required transferred weights use a rigid chest attachment.

These captures retain full skin geometry and provide no separate body-hide
mask. The review therefore infers covered base-skin triangles by projecting onto
the selected chest, gloves, pants and boots, retaining uncovered hands/neck.
This is an explicit geometric fitting assumption, not a recovered authored
visibility rule. Source body UVs and geometry remain unchanged. Coarse garment
edges or unusual loose layers may still need an authored mask/art adjustment.

Gloss defaults to0.22 with a review slider. The override uses renderer property
blocks, retaining the original textures/material assets. Four-influence skinning
and the current arm animation timing remain unchanged.

Props from either hand are available in both hand lists; belt props are available
on either hip. Opposite-side selection reflects geometry, triangle winding,
attachment, wrist orientation and static finger pose across the bind-frame
symmetry plane. Text/asymmetric details mirror too. Separate left/right captures
are unnecessary for this reflection. A genuinely different grip or pose still
requires appropriate grip data; this does not invent a new finger pose.

Duplicate choices are hidden only when slot, geometry, normals, UVs, skin weights,
textures, placement and captured grip agree. Source files remain for provenance;
old option indices redirect to the kept choice. Duplicate outfit presets are
also omitted from cycling. `duplicate-review.json` records the retained aliases.

Rebuild the original batch and captured grips first, then run this from Git Bash:

```bash
python unity/tools/herosaver-hip-placements.py
```

In Edit mode use **Orionis > Import Tests > Repair modular catalog and remove
duplicate choices**. This configures the existing catalog without replacing
captured sources or fixed-base repair assets.

The focused modular-repair check records the sampled boot's average thigh
weight dropping from0.398 to0, with0.402 assigned to shin; foot influence is
retained. Soccerball and flashlight remain rigid at hips with zero local drift.
Opposite-hand cane attachment resolves to hand.L. No nonfinite vertices, foreign
bones or missing/pink materials were found. Fourteen duplicate choices and one
duplicate preset are hidden (111 choices / 8 presets). Stop cleanup restores
the prior skinning setting and leaves no temporary hand/body mesh references.
See `modular-repair-validation.json`. No broad suite or Test Runner ran.

Head controls now cycle named styles once each. Repeated captures with matching
visible texture/material data redirect to one appearance choice even when their
rig/mesh samples differ slightly. Real captured appearances of a style stay
behind its compact `1/N` look button, rather than repeating the style in the
main head list. Current appearance selections and original source captures are
preserved. Other equipment keeps the conservative geometry/weight duplicate
policy. Run the modular catalog repair installer after rebuilding the library.

The latest21 Downloads captures were processed with the existing HeroSaver
`tools/herosaver/package.py` entry point before Unity import. Processed ZIP deliveries and the processing index are under
`artwork/herosaver-downloads-2026-11-14/`; raw Downloads ZIPs stay unchanged.
The approved fixed bases are retained. New source bodies are assembled capture
references, and the captured collars are available in the Neck clothing slot.

For this staged batch, run from the repository root in Git Bash:

```bash
python unity/tools/herosaver-downloads.py
python unity/tools/herosaver-append.py
python unity/tools/herosaver-neutral-grips.py
python unity/tools/herosaver-grips.py
python unity/tools/herosaver-hip-placements.py
```

In the fixed-base review's Edit mode, use **Append parsed Downloads modular
captures**, then **Install original captured grips**, then **Repair modular
catalog and remove duplicate choices** under **Orionis > General Art Lab > Maintenance > Characters**.
Append keeps existing option indices. The latest parser exports wrist-local
props directly, so their additional prop correction is identity. Its baked
finger shapes stay in the assembled references; separate neutral module copies
support the lab's existing per-prop hand shaping without applying it twice.

Downloads import result:21 parsed captures /514 parts added;30 total capture
references and361 stable catalog IDs. Duplicate filtering hides128 redundant
capture choices, leaving233 distinct appearances (123 added). The focused
Unity check passed on both bases in Walk/Crouch, plus an opposite-hand prop
swap; all8 head lists have unique style names. Original125 option identities
and previous outfit/pose/camera were preserved. See
`downloads-import-validation.json` and `downloads-validation.json`.

Gear controls also show each named style once across compatible original and
reflected sources. The1/N button retains captured appearances, grips and
attachment variants. Each hand list has19 styles instead of28 entries; each
belt list has18 instead of28. Back has6 styles. Native-side captures are
preferred when first selecting a style, and saved variants remain selected.
See `gear-list-validation.json` for the focused list/variant-swap check.

Working-file cleanup retained all21 processed ZIPs (hash-checked against the
Unity manifest), original Downloads captures, imported assets and validation
reports. Redundant extracted source/delivery folders, GLBs, loose FBXs/Blender
copies, parser scripts/logs, scratch commands and snapshots were removed.
The neutral-hand lookup generator reuses already-staged lookup files; if those
need rebuilding, reparse the original capture into a fresh output directory.
See `artwork/herosaver-downloads-2026-11-14/cleanup-report.json`.

Lab location: General Art Lab (`unity/OrionisArtLab`), no longer the playable
project. Open **General Art Lab > Home > Open Modular Builder** and use
**Start Preview** explicitly. New captures use the Home import window; the
individual installer steps above are maintenance/history for existing batches.

## November17 import completion

The seven November16 UTC captures are installed, bringing the catalog to37
capture presets and454 stable option IDs. Duplicate aliases retain313 canonical
appearances and hide141 exact duplicates. All361 earlier option identities remain
in place. Every slot now groups identical style names into one row and keeps
captured appearance/grip/attachment variants behind the1/N control.

Current lists contain21 hair styles,31 held-prop styles per hand,30 belt styles
per side and10 back styles. The imported Seeker, Saree, Sherwani, royal and
cold-weather pieces include four new hair styles and the missing tools/weapons.
Source integrity and catalog preservation reports are in
`artwork/herosaver-imports/`. The current coverage checklist is
`docs/herosaver-transition-checklist-2026-11-15.md`.

All21 visible slot lists passed unique-name checks, and captured clothing
variants still switch on both bases. Four new outfits on both bases passed
finite-geometry, material and bone checks. Rendered review still shows alignment
and proportion mismatches in new clothing/hair and some held-prop placements.
These remain fitting candidates before production replacement. Current outfit,
pose, camera and paused state were restored. See
`artwork/herosaver-imports/completion-validation.json` and `sample-1.png` through
`sample-4.png` for the technical results and visual limits.

## Representative attachment alignment

`artwork/herosaver-imports/alignment/` records the Sherwani/Short Cut/shotgun/
toolbox check on both bases in Rest, Walk and Crouch. All14 new held options now
have actual Unity grip asset references. Rest applies captured wrist rotation,
and clearing a hand slot restores its rest wrist. Temporary source objects are
hidden before deferred destruction, avoiding ghost props during suspended frames.

Earlier apparent broad clothing/hair displacement came from stale skin rendering
while Unity's background player loop was suspended. Take fitting captures after
a player frame has advanced. The representative settled front/side views align;
large props still intersect in the unarmed crouch clip. This pass used isolated
copies to avoid concurrent recolor pilot changes and preserved the live preview.
`summary.json` and `review.png` record the results and limits.
