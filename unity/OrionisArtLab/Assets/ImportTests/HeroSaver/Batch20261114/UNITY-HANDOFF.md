# Unity handoff: captured equipment variants

9 of 9 captures packaged and checked in Blender.

Keep each package in its own Unity import folder. Mesh/material names repeat across variants; do not merge or overwrite their texture folders. Each package contains Character.fbx, per-part FBXs, textures, parts.json, assets-manifest.json, Blender inspection scene, validation reports, and its exact original source ZIP under source/.

| Capture (UTC filename) | Meshes | Textured meshes | Equipment labels |
|---|---:|---:|---|
| HeroSaver-2026-11-14T02-19-40-529Z.zip | 30 | 30 | standard, human, humanToes, humanZ, airshipCaptain, airshipCaptainOuter, airshipCaptainAlt, fcSet4, dwarvenMaleTextured01, beard01Open, pistolModernSemiauto, pistolMaximus, pistolModernSemiautoHolster, connect, pistolModernSemiautoHolsterOnly |
| HeroSaver-2026-11-14T02-24-26-113Z.zip | 31 | 31 | standard, human, humanToes, humanZ, connect, caster, casterPants, casterSkirt, sweptBackMedium, fcSet1, beard01Mustache, chinstrap, heavyExhaustCannon, rifleCombatPathfinder, bagColdWeatherSide, pouchLionguard, utilityCarryFrameBag |
| HeroSaver-2026-11-14T02-32-55-559Z.zip | 29 | 29 | standard, humanToes, human, humanZ, triangle, copStache, beard01, halfPonytailShort, bootsMidAnkleLaced, pantsOveralls, jacketBomberTShirt, mechanicFuture, overallsOuter, caneScifi, bagScifiAntennae, deck, cylinderScifi, cyberdeck, scanner |
| HeroSaver-2026-11-14T02-38-00-046Z.zip | 27 | 27 | standard, humanToes, human, humanZ, frenchTwist, sleuth, sleuthCoat, daggerRitual, daggerAssault, yakutSheath, connect, daggerDeathAssassinSheath |
| HeroSaver-2026-11-14T02-53-54-703Z.zip | 27 | 27 | standard, humanToes, human, humanZ, frenchTwist, sleuth, sleuthCoat, daggerRitual, daggerAssault, yakutSheath, connect, daggerDeathAssassinSheath |
| HeroSaver-2026-11-14T02-56-57-063Z.zip | 31 | 31 | standard, humanToes, human, humanZ, frenchTwist, connect, trenchcoatDetective, eightiesJacketUndershirt, coatSteampunkButtons, hatSteampunkLaces, gogglesSteampunkBolts, steampunk, archedAngularThin, orderOfEternity, arcaneMachinist, heavyPlasmaThrower, heavyRailgun, flashlightCyberpunk, cylinderScifi, bagWithVials |
| HeroSaver-2026-11-14T03-10-06-900Z.zip | 28 | 28 | standard, humanToes, human, humanZ, connect, archedAngularThin, outlawWestern, frenchTwist, outlawWesternCoat, outlawWesternShirt, glassesModernSport, bagScifiFlameThrower, bookCompassLocked, waterskin01, syringeSurgical, cargoScifi02 |
| HeroSaver-2026-11-14T03-14-59-740Z.zip | 29 | 29 | standard, humanToes, human, humanZ, connect, frenchTwist, army, archedAngularThin, glassesAviators, maskSurgical, seekerAlt, spaceSuit, pouchSetToolsEmpty, pouchSetTools, ropeCoil, hammerClaw |
| HeroSaver-2026-11-14T03-22-15-841Z.zip | 27 | 27 | standard, humanToes, human, humanZ, frenchTwist, archedAngularThin, peasant, trenchcoatDetective, policeNoirSargent, weldingMask, blindfold, stealthAssassin, policeNoir, manacle, caneScifi, walkieTalkieScifi, soccerBall, scifiOrb |

## Integration request for the Unity chat

1. Import each variant separately using the project's existing render pipeline. Start with Generic rig import; Humanoid mapping has not been validated.
2. Inspect Character.fbx as the assembled reference. Every delivered part maps back to the source through parts.json and assets-manifest.json.
3. For skinned equipment swaps, remap renderer bones by name and preserve bone order, bindposes and transforms. Remove duplicated skeletons only after rebinding. Disable the old equipment mesh.
4. For *-character-space.fbx weapons, align the asset root to the character root in bind pose, parent the mesh to its named hand using worldPositionStays=true, and preserve the resulting local transform.
5. Configure sRGB for color/emission and linear data for roughness/metallic; convert roughness to smoothness for the project shader. Verify the actual game lighting and material extraction.
6. Test swaps against the matching body variant, then run actual gameplay animations and check clipping, skinned-mesh bounds and attachments. Body-shape/clothing fit is not guaranteed by shared bone names.

## Validation limits

All ready captures passed canonical 22-bone bind-pose checks, Blender material setup, assembled FBX reimport mesh/UV counts and source-ZIP checksums. These are smoke tests: the FBXs contain no gameplay animation set, and Unity has not yet been tested. Face details are rigid head attachments. Some parts use transferred weights. HeroForge custom shading and transparency are approximated.

batch-index.json lists source hashes, parts and any joints with edge-stretch ratios above 2; these require visual deformation review rather than treating every finite joint test as production approval.
