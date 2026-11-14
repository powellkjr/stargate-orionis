# Personnel and NPC appearance tool

**Saved head accessories:** the Appearance panel now has Hair, Eyewear, Facial
hair, Headgear, Comms, Face gear and Headband selectors covering both32-item
packs. Each slot supports None; **Remove all head accessories** clears all slots.
**Set hair / beard color** replaces hair hue while preserving ties/bands and
other materials. These choices use the existing **Save to game data**, Reload,
Discard and Restore default flow for personnel and mission-scoped NPCs. Existing
records remain unchanged until saved; no accessories are assigned automatically.
Candidate fits, opaque lenses and the detached microphone still need cleanup.

Positioning now uses32 authored accessory adjustments plus per-head fitting data
for all nine generated heads. All54 personnel use their original hairStyle and
hairColor, via the shared model-binding hairStyles mapping. NPC overrides and
other appearance choices are preserved; no NPC hairstyle is inferred without
an authored recipe. **Use original hairstyle and hair color** restores the source
pair. Native painted scalp hair also receives the selected tone in saved previews.
For original heads with built-in equipment, **Use plain native head** provides
an explicit alternative; no head is automatically replaced.

[Four model-based portrait samples](../head-accessory-art-lab/portrait-review-contact.png)
use the current saved appearances and refreshed accessory fits. **Capture standard
portrait** in the imported/captured picture controls uses the same fixed25-degree
three-quarter view, level camera, charcoal background, neutral preview lights and
head/shoulder framing. Camera orbit does not change this capture preset. Capture
creates a draft; **Save to game data** still commits it through the existing flow.
No existing picture is replaced by generating the four review samples.

Sample PNGs are640-square; normal tool captures are512-square with identical
framing. `portrait-review.json` records the complete saved looks and preset;
`portrait-review-image-checks.json` records four valid/nonblank PNGs,0 failures.
Regenerate with `node unity/tools/art-lab.mjs portrait-accessory-review` and
`python artwork/head-accessory-art-lab/scripts/compose_portrait_review.py`.

**Helm on/off:** `helmetState` stores `on` or `off` independently of the selected
headgear; absent legacy state means on. **Helm on** toggles the saved preview.
**Head with helm off** selects optional `bareHead`; empty means the same head.
The shared renderer suppresses the headgear slot when off, preserving its stored
ID, hairstyle, colors and other accessory slots. This is presentation state,
not an equipment/custody change or a new gameplay helmet rule.

Portrait capture always forces off on a temporary appearance copy, then restores
the equipped preview and saves only a portrait draft through the existing flow.
Eyewear, facial hair and other independently configured accessories are retained.
Four updated samples show this policy; Brett's cap/bob collision is removed.

The purchased native assets combine equipment with heads. Shared bindings author
13 native equipped-head aliases to the purchased unequipped base. Fourteen saved
looks now preload that configurable `bareHead`; this substitutes the bare base
rather than surgically removing gear from the original mesh. All64 configured
looks preload on without changing any existing fields or explicit overrides.
`preload-helmet-state.mjs` is idempotent and preserves user-set counterparts/states;
backup, changes and verification are under `helmet-state/`. New head selections
use the same shared bindings. No purchased meshes are changed.

Eight focused data tests and four Unity checks pass (on/off mesh rendering,
equipment restoration and saveable portrait draft). Four sample PNGs pass the
image checks. Before bulk portraits, clean the generated female neck tint-mask
patches exposed by close-ups. Existing imported/custom pictures remain preserved;
roster/NPC batch replacement has not run.

Optional shared fields include `helmetState`, `bareHead`, `hair`, `eyewear`, `facialHair`, `headgear`, `comms`,
`faceGear`, `headband` and `hairColor` in `character-appearances.json`. Empty or
absent IDs mean None; empty/absent hairColor keeps original atlas colors. IDs are
validated against their slot. Portrait capture includes the selected accessories.
The shared CharacterAccessoryLibrary applies saved parts to the existing Head
bone in both previews and the staged game presentation. No new skeleton is used.

Saved-choice verification is limited to four items from each pack (eight total),
using a temporary copy of current data: personnel/NPC roundtrip, renderer creation,
per-slot removal and preservation of unrelated records. Evidence:
`../head-accessory-art-lab/saved-accessory-validation.json` and
`../head-accessory-art-lab/saved-personnel-accessories.png`. Five focused Node
checks pass, including wrong-slot/unknown-ID/color rejection and legacy records.
The staged shared runtime compiles offline; the game Editor was not operated.

**First-pass preload:** all54 personnel now have explicit profile/3D/portrait
choices. The user-authored `personnel-profile-policy.json` reserves soft/oval
faces and bun/braid/tied hair for female presentation during randomization.
Existing profiles with any of those traits form this pass's41 female/13 male
assignments. Existing explicit/angular female profiles, including Tabitha, remain
valid. Nineteen given names were reassigned within authored pools; surnames and
Unit IDs remain unchanged. Six female facial-hair mismatches were cleared.
One extra Scientist given name, Adelaide, supports the nine existing female
Scientist profiles. Compatible and unisex names were retained.

Preloaded3D heads match each presentation; body/outfit choices keep the authored
profession defaults. Existing user overrides, including the saved NPC edit,
are preserved. The female3D heads are bald: the2D hairstyle choice does not
create a missing3D bun/braid/tied-hair mesh.

All54 personnel now preload **Skin tone** from their original portrait recipe's
`skinColor` and **Clothing tint** from `uniformColor`. Other part, portrait and
NPC choices are retained. Skin is shared across the head, neck and exposed arms;
clothing/headgear tints affect the remaining regions. **Use original skin and
uniform colors** restores only these two source colors for the selected person.
Clothing tint multiplies the selected texture/palette, retaining its painted
colors and shading; skin replaces the source hue while retaining facial shading.

`first-pass/` preserves the before-data, all54 assignments,19 rename mappings,
test log and offline save-validation report. A bounded, fingerprint-checked
name-only migration admits the previous roster and changes matching names by
Unit ID. The offline codec check confirms all other saved values are preserved;
it never writes an existing campaign save. Historical projections keep their
original names while the active snapshot receives the current authored names.

Open the independent **OrionisArtLab** Unity Editor, then choose
**Orionis → Personnel → Configure personnel and NPCs**. Play mode is unnecessary.
The window is separate from the existing character-parts/animation viewer.

Select Personnel or NPCs, search by name/ID/profession/mission, choose a head and
body, and set their palettes and tints independently. Drag the preview to turn
the character; scroll to zoom. Available parts are the existing24 heads and18
bodies, including the nine fitted heads and bodies. Generated parts keep their
own texture colors and support tint; native parts also support the nine purchased
palette atlases. Owned skin masks and mesh color eligibility gates separate skin
from clothing on all42 parts. The region shader preserves source texture UVs,
normals and cloth details. Mesh positions, rig weights and purchased assets stay
unchanged. No vendor material is edited. Color conversion supports the Gamma
Art Lab and Linear game projects. Painted skin uses controlled diffuse shading
to prevent the old highlights from washing out the chosen tone.

Profile pictures can retain the game default, use an existing personnel portrait,
import a PNG/JPEG, or capture the currently configured character. Import/capture
is a draft until **Save to game data**. Capture uses consistent512px bust framing
and the preview's current turn angle. The body preview uses the native rest pose.
Save, Reload, Discard changes and Restore default appearance are explicit;
switching/closing with an unsaved edit prompts to save or discard it.

The **Original data** tab shows the original simulator portrait, its exact JSON,
part/style names, color swatches, source file and JSON pointer, renderer path and
name-generation sources. **Copy JSON** copies the authored record; **Resolved
values** includes the renderer defaults. Source inspection is read-only. The
Existing portrait selector also offers **View this portrait's source**, including
when another person's portrait was assigned. NPCs show their authored mission
instance JSON and clearly state when no individual portrait recipe exists.

For example, **Tabitha Godfrey = unit-30**. Her recipe remains in
`demos/shared/data/personnel-presentation.json` at `/units/unit-30`: angular face,
tied hair `#8a4b26`, skin `#8d5b3c`, wide eyes, firm mouth, jacket `#3b4c57` and band
collar `#7b6ef6`. The game atlas is generated by `unity/tools/personnel-profiles.mjs`
using `demos/shared/portraits/portrait-bust.mjs`. Its source-signature check passes
for all54 portraits. These sprites remain reproducible from JSON; they do not
define a corresponding Toon Soldiers mesh combination. Browser-only simulator
edits under `sgc-personnel-presentation-v1` remain separate until saved through
the simulator's shared-JSON endpoint.

## Data and game integration

- Identities/names/professions come from the same shared roster builder used by
  the simulator; NPCs come from all existing finalized mission fixtures.
- Existing `demos/shared/data/character-model-bindings.json` remains the default
  head/outfit authority. The profession art picks are a fallback for actors
  without an individual binding. The tool does not edit equipment mappings.
- Explicit appearance overrides are authored in
  `demos/shared/data/character-appearances.json`, validated against the adjacent
  schema. Personnel keys are Unit IDs; NPC keys are `missionId/instanceId`.
- Restore default removes only the selected override, revealing the current
  default binding. It does not replace any other record or rewind game progress.
- Saves use an exclusive writer lease, reload current data, compare the selected
  record with the version originally opened, and atomically replace the file.
  Unrelated edits are preserved; stale edits to the same character are rejected.
- Imported/captured portraits are content-addressed PNGs under `portraits/` here.
  Source files remain untouched. Existing SVG portrait definitions are unchanged.
- Save stages the validated appearance data, referenced portraits and prepared
  art dependencies into the game's `Resources/CharacterAppearances/` assets.
  The game uses the choices when constructing models on its next launch;
  configured portraits are also consumed by personnel/NPC cards. Actors with no
  override keep their existing model/portrait behavior. Mission-scoped NPC model
  choices are refreshed when a pooled actor changes mission.
- Stats, professions, physical equipment, campaign data and save files are not
  authored by this tool. No game Editor commands are issued by Save or projection.

The reusable `Orionis.CharacterArt` assembly, meshes, bind poses and source
materials are prepared in the lab. Staging preserves GUID references and refuses
to overwrite differing existing game dependencies outside its owned output.
`Assets/Runtime/CharacterAppearance/` in the game is a staged copy of the lab
assembly. Edit its source in the lab, rebuild the library, and stage again.

## Maintenance and checks

From repository root in Git Bash, with the Art Lab Editor open:

```bash
node unity/tools/art-lab.mjs build-personnel
node unity/tools/character-appearance-data.mjs stage
node unity/tools/art-lab.mjs open-personnel
node unity/tools/art-lab.mjs open-personnel-source unit-30
node unity/tools/art-lab.mjs verify-personnel
node unity/tools/art-lab.mjs verify-saved-accessories
node unity/tools/character-appearance-data.mjs check
node --test unity/tools/character-appearance-data.test.mjs
node unity/tools/personnel-profiles.mjs --check
node --test unity/tools/preload-personnel-profiles.test.mjs
node unity/tools/art-lab.mjs verify-skin-bodies
node unity/tools/art-lab.mjs verify-skin-heads
node --test unity/tools/preload-personnel-colors.test.mjs
```

`build-personnel` requires Art Lab Play stopped and prepares the library from the
existing GameActions scene without replacing the ordinary scene. `stage` uses
the generated dependency manifest; `check` validates current authored overrides
and verifies game projection freshness. If canonical JSON is edited manually,
run `stage` before launching the game. A projection failure is reported separately
from a successful canonical save, so an authored edit is never silently lost.

Validation evidence: `validation.json`, `character-preview.png` and
`portrait-preview.png`. The focused lab check covers42 part rebinds, independent
tints, source material/scene preservation, all54 personnel/21 NPC default looks,
portrait capture, personnel save roundtrip, mission-scoped NPC IDs, unrelated
edits, stale-write rejection and default reset. Node checks also reject gameplay
fields, unknown parts/colors/portraits, unsafe image names and incompatible
palette atlases, and protect differing game dependencies. Game runtime assemblies
were compiled offline; the user-controlled game Editor and campaign were not
operated for this tool's verification.

`skin-color-pass/` contains the before-data archive,54-person source-color
mapping, per-part renders and color-isolation reports. The optional
`node unity/tools/preload-personnel-colors.mjs` command reapplies source skin and
uniform colors to existing personnel overrides using an exclusive writer lease;
it deliberately replaces those two colors, so use it only for a requested reset.
Run `stage` afterwards. NPCs without an authored portrait recipe keep their
saved colors. Masks are derived from the source atlases with explicit native
face/hair boundaries and anatomical gates; generated painted details may still
need cosmetic refinement in close-up. Edit masks/material preparation in
`CharacterColorRegionBuilder.cs`, rebuild and review the rendered evidence.

## Primary and secondary clothing colors

Under **Body**, enable **Set primary clothing** or **Set secondary clothing**
and choose each color independently. Primary covers the main uniform or panels.
Secondary covers contrasting armor and trim. Unchecked channels use the existing
uniform tint. **Use original skin and uniform colors** clears both overrides.
**Save to game data** persists the optional `bodyPrimaryColor` and
`bodySecondaryColor` fields through the normal appearance projection.

All18 bodies use owned masks. Skin regions and black glove fabric are isolated
from both clothing channels. `clothing-channels/manifest.json` records27 material
slots and their mask sources. `BodyClothingBuilder.cs` stages those masks and
canonical shading textures during preparation. Four representative renders in
`clothing-channels/review.png` cover the general, infantry, scientist and envoy.
Their checks cover independent colors, skin/glove isolation and native palette
consistency. Existing appearance records continue to use their saved body tint.
