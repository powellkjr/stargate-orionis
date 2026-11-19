# HeroSaver personnel and NPC transition checklist

Updated November 17, 2026 against the General Art Lab's installed catalog.

The intended destination is HeroSaver male/female bases with modular appearance
and profession equipment throughout personnel, workers and mission NPCs. This
checklist records capture coverage and the remaining integration work.

## What the General Art Lab actually contains

- [x] Fixed male and female bases with separate repaired rest/motion prefabs.
- [x] Modular Builder scene bound to the installed catalog by matching Unity GUID.
- [x] 37 capture presets, 454 stable option IDs, 313 canonical appearances.
  Exact duplicate aliases hide141 entries and preserve all361 earlier IDs.
- [x] 21 populated slots, including hair, facial hair, face gear, layered clothing,
  boots, gloves, shoulders, back, belt and both hands.
- [x] All 594 distinct source-model paths referenced by the catalog exist locally.
- [x] 21 named hair styles, including one Chimpfolk style for nonhuman NPCs.
- [x] 31 held-prop styles per hand, 30 belt styles per side and ten back styles.
  These lists share reflected alternatives. Left and right totals overlap.
- [x] Existing focused review reports cover both bases in Walk/Crouch, reflected
  props, captured grips and repaired neck surfaces.
- [ ] Final art approval and production acceptance of the assembled combinations.

A checked capture means the relevant option exists in the installed catalog.
It does not establish fit on every body, final art approval or game integration.
Counts include alternate captured appearances. The viewer groups repeated style
names in every slot and retains distinct captured variants behind its variant selector.

Open **Orionis > General Art Lab > Characters > Open Modular Builder**, then
**Start Preview**. General owns reusable character assets. Personnel/NPC
configuration now belongs to Game Content Lab.

## Hair shortlist coverage

Twelve of the 24 previously selected hair styles are exact catalog matches.
Unchecked entries show the closest captured alternative when one is useful.
Source names are matched using the thumbnail IDs in the supplied option list.

### All hairstyles already named in our personnel data

- [ ] `crop` / Military Standard. Exact style missing. Short Straight Spikes
  (`dwarvenMaleStraight01`) or Straight Faded Cut (`shortFadedSidesStraight`)
  can provide interim short cuts.
- [x] `swept` / Short Swept-Back Hair (`sweptBackMedium`).
- [ ] `bob` / Bob. Exact style missing. Asymmetric Bob (`bobAssymShort`),
  Fluffy Medium Bob (`mediumBob`) and Textured Side Part Bob
  (`fiftiesDressTextured`) are captured alternatives.
- [ ] `braid` / Dutch Braid. Exact style missing. Viking Braid (`longVikingMale`)
  is captured, but its intended female military fit needs review.
- [x] `curls` / Short Sponge Twists (`shortTexturedCurls`).
- [ ] `bun` / Ballerina Bun. No bun style in the installed hair list. French
  Twist is an available updo, but a dedicated bun is still needed.
- [ ] `tied` / Low Ponytail. Exact style missing. Short Half-Ponytail
  (`halfPonytailShort`) is captured, with a different silhouette.
- [ ] `receding` / Straight Short Receding Hair. Exact style missing. Textured
  Short Receding Hair (`recedingShortCasualTextured`) covers the receding category.
- [x] `bald` / `none` can use the bare base head and an empty Hair slot.

These are proposed replacement mappings. Existing saved appearance bindings
still reference the earlier character library.

### Additional variety selected earlier

- [x] Short Cut Hair (`shortCut`).
- [x] Straight Faded Cut (`shortFadedSidesStraight`).
- [x] Textured Faded Cut (`shortFadedSidesTextured`).
- [ ] Short Textured Twists. Short Sponge Twists is a related captured alternative.
- [ ] Cornrows.
- [x] Short Messy Textured Hair (`shortMessyTextured`).
- [x] Side-Swept Straight Hair (`dwarvenMaleStraight03`).
- [x] Side-Swept Textured Hair (`dwarvenMaleTextured03`).
- [x] Textured Short Receding Hair (`recedingShortCasualTextured`).
- [ ] Curly Short Swoop.
- [x] Curly Medium Bob (`mediumBobTextured`).
- [ ] Straight Side Part Bob. Textured Side Part Bob is a captured alternative.
- [ ] Braided Bun Textured.
- [ ] Braided Bun Straight.
- [x] French Twist (`frenchTwist`).
- [x] Short Half-Ponytail (`halfPonytailShort`).

### Other captured hair we can already use

- [x] Short Straight Spikes (`dwarvenMaleStraight01`).
- [x] Viking Braid (`longVikingMale`).
- [x] Feathered Bowl Cut (`kPop`).
- [x] Short Slicked Back Hair (`shortSlickedBack`).
- [x] Asymmetric Bob (`bobAssymShort`).
- [x] Fluffy Medium Bob (`mediumBob`).
- [x] Textured Side Part Bob (`fiftiesDressTextured`).
- [x] Side Part (`sidePart`).
- [x] Chimpfolk Hair (`chimpFolk`), reserved as a possible nonhuman NPC option.

## Profession outfit coverage

The following choices provide starting assemblies. A captured chest, helmet or
coat alone does not establish that every piece of the original outfit was captured.

| Profession / presentation | Captured candidates | Remaining need |
|---|---|---|
| Soldier / Guard | `army`, `tacticalArmorFuture`, `cyberpunkNova`, `cyberpunkZonecrafter` | Choose standard and heavy appearances, review both bases and equipment clearance |
| Scout | Seeker, `stealthSuit` chest, `uniformFuture`, `leatherArmor` | Choose and approve the light field preset |
| Technician | `shirtArcaneMachinist`, `coverallArcaneMachinist`, `pantsArcaneMachinist`, mechanic gloves, overalls | Choose a coherent technical uniform and colors |
| Scientist | Arcane Machinist, `uniformFuture`, `timekeeperAssembly` | A clearly readable laboratory/science uniform or coat |
| Medical | `uniformFuture`, surgical mask, syringe | A clearly readable medical uniform and treatment kit |
| Worker | Overalls, bomber jacket/T-shirt, Arcane Machinist, work pouches | Review practical workwear and carrying props |
| Captain / Officer | `airshipCaptain`, `uniformFuture` | Establish command colors and insignia |
| Diplomat | Sherwani, Saree, Airship Captain and Timekeeper pieces | Choose formal civilian/diplomatic presets |
| Civilian / mission NPC | Bomber jacket, sleuth, eighties jacket, western clothes, leather armor | Assign appearances to authored mission roles |

Earlier eight-outfit inspection shortlist

- [x] Airship Captain (`airshipCaptain` plus outer chest and accessories).
- [x] Arcane Machinist (shirt, coverall, pants, boots, gloves, shoulders and belt).
- [x] Electric Defenders Apogee (`cyberpunkNova` parts).
- [x] Electric Defenders Perigee (`cyberpunkZonecrafter` parts).
- [x] Seeker Outfit (`seeker` chest, outer chest, pants/skirt, boots, gloves and hood).
- [ ] Diving Suit. A `spaceSuit` backpack does not supply a sealed suit.
- [x] Sherwani (`shalwarKameez` clothing, coat, skirt and shoes).
- [x] Saree (`sari`, sash, pants/skirt, shoes, hood and cape).

Other earlier outfit candidates

- [x] Mercenary Leathers (`leatherArmor` clothing, gloves, boots and shoulders).
- [x] Timekeeper Assembly (`timekeeperAssembly` and related clothing/accessories).
- [x] Glacial Hunter Outfit (`coldWeather` coat, pants/skirt, boots, gloves, hood and neck piece).
- [x] Monarch's Regalia (`emperorRegalia` clothing, skirt, boots and gloves).

## First 16 equipment picks

Fifteen of the 16 requested props are present. The flask and grenade are captured
as belt equipment. The open journal has a mirrored captured variant.
The installed catalog also supplies useful science and medical props that were
absent from the earlier pasted item selection.

- [ ] Digital Camera (`camera`). No exact capture. Scanner is available.
- [x] Old School Toolbox (`toolboxVintage`), held prop.
- [x] Screwdriver (`screwDriver`), held and belt variants.
- [x] Tool Belt (`pouchSetTools`), available in belt slots.
- [x] Carpenter's Square (`speedSquare`), held and belt variants.
- [x] Ruler (`ruler`), held and belt variants.
- [x] Compass Journal (`bookCompassLocked`), available in Belt right.
- [x] Open Compass Journal (`bookCompassLockedOpen_mirrored`), held prop.
- [x] Wasteland Canister (`canisterOrderOfEternity`), held prop.
- [x] Arcane Machinist Flask (`deviceArcaneMachinist`), belt capture.
- [x] Airship Captain's Shotgun (`airshipCaptainShotgun`), held and belt variants.
- [x] Alien Pistol (`rifleAlien`), held and belt variants.
- [x] Alien Grenade (`grenadeAlien`), belt capture.
- [x] Modern Crutch (`crutch`).
- [x] Forearm Crutch (`crutchForeArm`).
- [x] Nanotech Cane (`caneScifi`).

### Useful equipment already captured beyond that shortlist

- [x] Modern semiautomatic pistol (`pistolModernSemiauto`) and holster variants.
- [x] Futuristic pistol (`pistolMaximus`) and combat rifle (`rifleCombatPathfinder`).
- [x] Heavy exhaust cannon, plasma thrower and railgun.
- [x] Scanner (`scanner`) for scientists, scouts and analysis work.
- [x] Surgical syringe (`syringeSurgical`) for medical roles.
- [x] Sci-fi radio (`walkieTalkieScifi`) for field personnel.
- [x] Cargo case (`cargoScifi02`), claw hammer (`hammerClaw`) and rope coil.
- [x] Tool pouches, empty tool pouches, vial bag and waterskin.
- [x] Carry frame bag, antenna backpack, flamethrower backpack, space-suit backpack
  and charge pack.
- [x] Cyberdeck/deck and flashlight attachments.
- [x] Ritual/assault daggers, gem/orb props and lanterns for mission NPC variety.
- [ ] Earlier optional ceremonial/civilian picks such as Royal Scepter, Folding
  Fan, Ornate Metal Scroll, Plate, Rolling Pin, Baseball and Polyhedral Dice.
  A soccer ball is present as a separate recreational option.

## Head equipment coverage

- [x] Army, tactical, open assault, captain and both Electric Defenders headwear.
- [x] Steampunk goggles, modern sport glasses and aviators.
- [x] Surgical mask, welding mask and several lower-face coverings.
- [x] Eight eyebrow styles, eight upper-beard styles and six lower-beard styles.
- [x] Round thin glasses (`glassesRoundThin`), Nerd glasses (`glassesNerd`),
  sport glasses and medical mirror headband (`headbandSurgicalMirror`). The
  medical band is currently selectable in Helmet.
- [ ] Dedicated medical headlamp, scientific sensor headset and communications
  headset options. No standalone headband/comms slot exists in the current catalog.

## Work required for a complete transition

- [x] Male/female base assembly, repaired head placement and modular equipment
  swapping exist in the General Art Lab.
- [x] Existing Idle, Walk and Crouch clips can drive the review bases.
- [x] Captured static grip shapes can follow the animated wrists/arms.
- [ ] Approve representative combat, technical, medical and civilian assemblies
  on both bases, including walk/crouch, neck, knee, glove and clothing coverage.
- [ ] Decide the core clothing set and capture the remaining high-priority hair.
- [ ] Provide independent skin, hair/beard, primary uniform and secondary equipment
  recoloring. Current Builder uses captured materials and a gloss control.
- [ ] Add stable HeroSaver base/module references and saved outfit selections to
  the shared appearance data, with deliberate migration of existing profile IDs.
- [ ] Connect those saved appearances to Game Content Lab's Personnel/NPC editor,
  preserving source hairstyle, hair color, skin color, uniform color and portraits.
- [ ] Generate portraits from the same saved assembly with helm-off appearance.
- [ ] Bind HeroSaver actors in game presentation for all personnel, workers and
  mission NPCs, including visible equipped tools, helm on/off and saved loads.
- [ ] Check the game's required combat, work, interaction and gesture animations.
  The current motion review covers three clips. Captured grips are static shapes,
  and the current Humanoid mapping has no articulated finger-bone mappings.
- [ ] Keep four bone influences active for rendering and pose baking, and carry
  the reviewed body coverage, rigid attachments and surface fixes into runtime.
- [ ] Remove Toon Soldiers and Meshy body/head references from active character
  selection, presets and actor spawning after the migrated appearances work.
- [ ] Decide whether the existing animation clips remain. Replacing character
  geometry and replacing animation sources are separate migration decisions.

Suggested remaining capture order is a low compact bun, Dutch Braid, Low Ponytail,
a true military crop, Cornrows, clear laboratory and medical clothing, then a
camera. Formal diplomatic clothing, Textured Faded Cut and the other priority
tools/weapons are now captured.

## Audit sources and limits

The November17 completion verified the loaded catalog, all21 slot lists and a
clothing variant swap on both bases. Four new assemblies were sampled in Walk or
Crouch on both bases with zero invalid vertices, foreign bones or missing
materials. All361 previous option identities remain in place. The current outfit,
pose, camera and paused playback state were restored and checked.

The November17 representative alignment pass supersedes the apparent broad
clothing/hair displacement in those immediate screenshots. Background suspension
had prevented player frames and left stale skin rendering/deferred source props.
Settled front/side views align the Sherwani clothing and Short Cut hair on both
fixed bases. Missing Unity grip references were installed for all14 new held
choices. Rest wrist posing/reset and immediate source-prop hiding were fixed.

The shotgun/toolbox maintain approximately0.7-1.15mm nearest hand/prop contact
in Rest, Walk and Crouch on both bases. The unarmed crouch clip still overlaps
large held items, requiring equipment-specific animation polish. Other designs
remain individual fit-review candidates before production replacement. See the
[alignment summary](../artwork/herosaver-imports/alignment/summary.json) and
[front/side/motion review](../artwork/herosaver-imports/alignment/review.png).

Current completion evidence is
[completion-validation.json](../artwork/herosaver-imports/completion-validation.json).
Four rendered samples are `artwork/herosaver-imports/sample-1.png` through
`sample-4.png`. Earlier validation reports below are historical evidence.

Unity asset paths are relative to `unity/OrionisArtLab`.

- Catalog [ModuleCatalog.asset](../unity/OrionisArtLab/Assets/ImportTests/HeroSaver/Batch20261114/ModuleCatalog.asset).
- Bound scene [HeroSaverBaseReview.unity](../unity/OrionisArtLab/Assets/ImportTests/HeroSaver/BaseReview/HeroSaverBaseReview.unity).
- Capture provenance [manifest.json](../unity/OrionisArtLab/Assets/ImportTests/HeroSaver/Batch20261114/manifest.json).
- Modular behavior and recorded checks [batch README](../unity/OrionisArtLab/Assets/ImportTests/HeroSaver/Batch20261114/README.md).
- Repaired bases and prior findings [base README](../unity/OrionisArtLab/Assets/ImportTests/HeroSaver/BaseReview/README.md).
- Prior focused checks [downloads-validation.json](../unity/OrionisArtLab/Assets/ImportTests/HeroSaver/Batch20261114/downloads-validation.json)
  and [gear-list-validation.json](../unity/OrionisArtLab/Assets/ImportTests/HeroSaver/Batch20261114/gear-list-validation.json).
- Current saved appearance data [character-appearances.json](../demos/shared/data/character-appearances.json)
  and existing hairstyle bindings [character-model-bindings.json](../demos/shared/data/character-model-bindings.json).

## Complete installed slot index

These are the exact labels currently stored in the catalog. Combined labels can
represent paired parts. Capture variants sharing the same label are listed once.

- **Back**. `airshipCaptain`, `utilityCarryFrameBag`, `bagScifiAntennae`, `bagScifiFlameThrower`, `spaceSuit`, `scifiMegaChargepack`, `capeSari`, `bagScifiMilitary`, `scifiEnergyCell`, `backpackCamping`.
- **Chest**. `airshipCaptain`, `caster`, `jacketBomberTShirt`, `sleuth`, `eightiesJacketUndershirt`, `outlawWesternShirt`, `army`, `policeNoir`, `tacticalArmorFuture`, `uniformFuture`, `shirtArcaneMachinist`, `stealthSuit`, `cyberpunkNova`, `cyberpunkZonecrafter`, `leatherArmor`, `timekeeperAssembly`, `seeker`, `sari`, `shalwarKameez`, `emperorRegaliaShirtBelted`.
- **Outer chest**. `airshipCaptainOuter`, `overallsOuter`, `sleuthCoat`, `coatSteampunkButtons`, `outlawWesternCoat`, `coverallArcaneMachinist`, `creatureAlien`, `bandolierGorgugOuter`, `cyberpunkNovaCoat`, `cyberpunkZonecrafterCoat`, `leatherArmorOuter`, `collarTimekeeperAssembly`, `seekerOuter`, `sariSashOuter`, `coatShalwarKameez`, `emperorRegaliaOuter`, `coldWeather`.
- **Feet**. `airshipCaptain`, `caster`, `bootsMidAnkleLaced`, `sleuth`, `trenchcoatDetective`, `outlawWestern`, `army`, `peasant`, `tacticalArmorFuture`, `streetClothesFuture`, `bootArcaneMachinist`, `cyberpunkNova`, `cyberpunkZonecrafter`, `leatherArmor`, `bootTimekeeperAssembly`, `seeker`, `shoesSari`, `shoesShalwarKameez`, `emperorRegalia`, `coldWeather`.
- **Gloves**. `airshipCaptainAlt / airshipCaptain`, `caster`, `mechanicFuture`, `sleuth`, `arcaneMachinist`, `seekerAlt`, `manacle`, `tacticalArmorFuture`, `heavyArmor`, `arcaneMachinist / arcaneMachinistAlt`, `cyberpunkNova`, `cyberpunkZonecrafter`, `leatherArmor`, `timekeeperAssembly`, `seeker / seekerAlt`, `emperorRegalia`, `coldWeather`.
- **Helmet**. `airshipCaptain`, `sleuth`, `hatSteampunkLaces`, `outlawWestern`, `army`, `policeNoirSargent`, `tacticalArmorFuture`, `assaultArmorFutureOpen`, `cyberpunkNova`, `cyberpunkZonecrafter`, `timekeeperAssembly`, `hoodSeeker`, `hoodSari`, `headbandSurgicalMirror`, `hackerFutureForehead`, `scifiPlugsuitSoldier`, `coldWeather`.
- **Legs**. `airshipCaptain`, `casterPants`, `pantsOveralls`, `sleuth`, `trenchcoatDetective`, `outlawWestern`, `army`, `tacticalArmorFuture`, `pantsArcaneMachinist`, `cyberpunkNovaPants`, `cyberpunkZonecrafter`, `leatherArmorPants`, `pantsTimekeeperAssembly`, `seekerPants`, `pantsSari`, `pantsShalwarKameez`, `emperorRegaliaPants`, `coldWeatherPants`.
- **Shoulders**. `airshipCaptain`, `caster`, `steampunk`, `tacticalArmorFuture`, `arcaneMachinist`, `weaverArmor`, `leatherArmor`, `timekeeperAssembly / timekeeperAssemblyAlt`.
- **Eyebrows**. `fcSet4`, `fcSet1`, `triangle`, `standard`, `archedAngularThin`, `angularThin`, `straightHammer`, `dip`.
- **Beard upper**. `dwarvenMaleTextured01`, `beard01Mustache`, `copStache`, `mustacheLargeCurled`, `dwarvenMaleTextured02`, `beard03Mustache`, `muttonChopsMustache`, `muttonChopsMustacheFront`.
- **Beard lower**. `beard01Open`, `chinstrap`, `beard01`, `apeFolk`, `chimpFolk`, `muttonChops`.
- **Right hand**. `pistolModernSemiauto`, `heavyExhaustCannon`, `caneScifi`, `daggerRitual`, `heavyPlasmaThrower`, `cargoScifi02`, `hammerClaw`, `crutch`, `orbSteelErina`, `speedSquare`, `screwDriver`, `airshipCaptainShotgun`, `canisterOrderOfEternity`, `rifleAlien`, `gemRoughFlat`.
- **Left hand**. `pistolMaximus`, `rifleCombatPathfinder`, `scanner`, `daggerAssault`, `heavyRailgun`, `syringeSurgical`, `ropeCoil`, `walkieTalkieScifi`, `crutchForeArm`, `gemRoughTall`, `ruler`, `toolboxVintage`, `bookCompassLockedOpen_mirrored`, `gyre`, `crossbowAlien`, `gemRoughRockFlat`.
- **Belt right**. `pistolModernSemiautoHolster`, `bagColdWeatherSide`, `deck / cylinderScifi`, `yakutSheath`, `bagWithVials`, `bookCompassLocked`, `pouchSetToolsEmpty`, `scifiOrb`, `pouchSetTools`, `lanternSpellcastingSmall`, `speedSquare`, `screwDriver / cylinderLeatherStitch`, `airshipCaptainShotgun`, `grenadeAlien`, `rifleAlien`, `scrollClosed / cylinderLeatherStitch`.
- **Belt left**. `pistolModernSemiautoHolsterOnly`, `pouchLionguard`, `cyberdeck / cylinderScifi`, `daggerDeathAssassinSheath`, `flashlightCyberpunk / cylinderScifi`, `waterskin01`, `pouchSetTools`, `soccerBall`, `lanternSpellcasting`, `ruler / cylinderLeatherStitch`, `setTools`, `deviceArcaneMachinist`, `gyre`, `crossbowAlien`, `magePack`.
- **Outer legs**. `casterSkirt`, `beltArcaneMachinist`, `cyberpunkNovaSkirt`, `leatherArmorSkirt`, `skirtTimekeeperAssembly`, `seekerSkirtLongAlt`, `skirtSari`, `skirtShalwarKameez`, `emperorRegaliaSkirt`, `coldWeatherSkirt`.
- **Hair**. `sweptBackMedium`, `halfPonytailShort`, `frenchTwist`, `dwarvenMaleStraight01`, `dwarvenMaleStraight03`, `longVikingMale`, `kPop`, `shortTexturedCurls`, `shortSlickedBack`, `bobAssymShort`, `mediumBob`, `shortMessyTextured`, `recedingShortCasualTextured`, `fiftiesDressTextured`, `shortFadedSidesStraight`, `sidePart`, `chimpFolk`, `dwarvenMaleTextured03`, `shortCut`, `shortFadedSidesTextured`, `mediumBobTextured`.
- **Face upper**. `gogglesSteampunkBolts`, `glassesModernSport`, `glassesAviators`, `blindfold`, `maskPistolDervish`, `gogglesSeeker`, `glassesRoundThin`, `glassesSport`, `glassesNerd`.
- **Face lower**. `orderOfEternity`, `outlawWestern`, `maskSurgical`, `stealthAssassin`, `cyberpunkNova`, `cyberpunkZonecrafter`, `streetClothesFuture`.
- **Mask**. `weldingMask`.
- **Neck**. `ColdWeather`.
