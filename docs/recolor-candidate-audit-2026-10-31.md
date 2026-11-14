# Selective recoloring candidates — October31,2026

The Medigun is an excellent first candidate. The visible green area is its central
reservoir/cartridge. It should accept an orange, blue or other chosen color while
the white casing, gray fittings, grip and barrel retain their original appearance.
This is selective color replacement, rather than a tint over the whole model.

This pass identifies candidates only. No production meshes, UVs, textures, shaders,
material assignments, saved character colors or game data were changed.

## Scope and findings

Reviewed the current39 Toon Soldiers equipment models and32 modular accessories,
using fresh disposable character-lab renders and material metadata. Compared the
four prepared room packs:9 furniture,9 warehouse,16 science and9 neutral gate
variants. Total114 entries:4 first-pilot items,21 other high-priority candidates,
49 medium,29 low and11 already recolorable. This is the active art inventory,
not an exhaustive audit of every purchased animation-demo prop.

[Equipment sheet](../artwork/recolor-candidate-audit/equipment-contact-sheet.png)
· [Accessory sheet](../artwork/recolor-candidate-audit/accessory-contact-sheet.png)
· [Exact114-item source/region inventory](../artwork/recolor-candidate-audit/candidate-list.json).

## Recommended first four

All four have one material per model. The painted/fluid regions are baked into
shared texture atlases, so they are not independently selectable material slots.
The effort estimates below are provisional until UV-island overlap is checked.

| Item | Recolor region | Keep original | Likely effort |
|---|---|---|---|
| Medigun | Green central reservoir/cartridge | White housing, gray end caps, grip and barrel | Low–medium |
| Needle Gun | Green central reservoir/cartridge | White housing, fittings, muzzle and grip | Low–medium |
| Medic backpack | Green side reservoir; body paint as a separate optional channel | Medical emblem, white casing, fittings and straps | Medium |
| Welder | Yellow/olive tool housing | Nozzle, hoses, metal fittings and grip | Low–medium |

These make a useful four-model pilot, using green/orange/blue on the same
reservoir region and a distinct housing control on the welder.

Their exact Unity-relative model sources, all in `unity/OrionisArtLab/`:

- `Assets/Toon_Soldiers/ToonSoldiers_2/models/weapons/weapon_medigun.FBX`
- `Assets/Toon_Soldiers/ToonSoldiers_2/models/weapons/weapon_needle_gun.FBX`
- `Assets/Toon_Soldiers/ToonSoldiers_2/models/backpacks/backpack_medic.FBX`
- `Assets/Toon_Soldiers/ToonSoldiers_2/models/weapons/weapon_welder.FBX`

![Four original equipment candidates](../artwork/recolor-candidate-audit/first-four.png)

## Next useful groups

| Group | Useful controls | Protected details | Priority |
|---|---|---|---|
| Ammo box/crate and Medikit | Case paint; optional trim | Medical emblem, hinges, latches, labels | High |
| Engineer/standard/ammo backpacks | Fabric/body paint and optional tank/case accent | Buckles, hoses, ammunition and metal | High |
| Combat/heavy/recon/sensor helmets | Shell paint and separate trim | Dark straps, sensor optics, pads and buckles | High |
| Engineering hard hat | Off-white shell and independent yellow trim | Utility mounts and inner band | High |
| Security beret | Fabric color | Badge and hardware | High |
| Welding/exploration helmets | Outer shell paint | Lens/visor and seals | High |
| Tactical goggles | Strap and separate frame | Lens and fasteners | High |
| Cargo containers, all3 families | Body paint and independent identifying stripe | Locks, hardware, labels and vents | High |
| Science analysis table, scanning chamber, portable sensor | Off-white shell and teal accent strips | Glass/display surfaces, optics and black structure | High |
| Other science machines | Housing plus narrow accent strips | Screen content, warning labels and working parts | Medium |
| Medical beds | Pad/mattress color separately from painted frame | Rails, metal and instrumentation | Medium |
| Fabrication/inspection tables and storage racks | Frame paint; separately stored crates if present | Tools, surface wear, contents and metal | Medium |
| Headsets, headlamp, glasses, respirator and face-shield harness | Outer housing/frame/band | Microphone, padding, lenses, filters and seals | Medium |
| Conventional dark firearms and small projectiles | Optional small paint/inset regions | Barrel, grip, exposed metal, ammunition and readable markings | Low unless specifically requested |
| Gate variants | Neutral overall placeholder finish only | Later glyph/ring/chevron work | Low: currently untextured placeholders |

Large readable surfaces give more useful variety than recoloring tiny screws or
turning all black weapon metal into a uniform solid color. Storage/rack contents
should stay independent of the outer rack's finish.

## Already supported

The8 hairstyles and3 facial-hair accessories already expose recoloring through
`hairColor`. Existing character skin/clothing controls also separate those regions.
They do not need another new color system. The21 remaining modular accessories
are currently marked `recolorable=false`; those are the new headgear/frame
candidates above.

The current body/head palette selector applies to `TS_Body_` and `TS_Head_`
renderers. It does not provide equivalent selective controls for these weapons,
backpacks or room props. The9 vendor palettes also do not include orange, so a
custom color should be possible rather than restricting the new controls to
those palette names.

## Important material findings for later implementation

- All39 reviewed equipment models and32 accessory models have one material each.
- Weapons share `models/Materials/ToonSoldiers_weapons.mat` and the1024px
  `models/Materials/textures/TS_weapons_texture.tga` atlas.
- Backpacks and extra equipment share `models/Materials/ToonSoldiers_equipment.mat`
  and the512px `models/Materials/textures/TS_equipment_texture.tga` atlas.
- These paths are inside `Assets/Toon_Soldiers/ToonSoldiers_2/` in the character lab.
- Textured Meshy room packs likewise share a material/atlas across several props.
  Their selected regions need authored UV-aware masks, not a global material tint.
- Preserve purchased/source textures; use derived mask assets and per-instance
  material properties or cloned materials. Changing the shared source material
  would recolor other equipment unintentionally.
- Replace source hue while preserving local brightness/shading in the mask.
  Multiplying orange over the existing saturated green cannot produce a clean
  orange. Keep normal/roughness maps and the rest of the albedo unchanged.
- Start with one paint/reservoir channel. Add a second accent channel only where
  useful. Screens, visors, status lights and medical/hazard markings remain
  separately protected; any later light/emission control is a different choice.
- Check UV reuse before promising independent colors for two regions that may
  share texels. Texture-color separation looks promising on the first four, but
  exact mask boundaries have not been authored or tested in this audit.
- Color choices remain appearance settings. They do not change equipment identity,
  Tools, capabilities, ammunition, inventory or medical gameplay behavior.

## Evidence

`artwork/recolor-candidate-audit/` contains the rendered source views,
`prop-material-inventory.json`, `accessory-material-inventory.json`, the existing
accessory recolor flags in `accessory-inventory.json`, and `candidate-list.json`.
The latter records exact source paths, proposed regions, protected regions and
priority for every scoped asset. Every source path was checked for existence.
No implementation or production recolor was performed.
