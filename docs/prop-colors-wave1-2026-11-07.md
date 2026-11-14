# Selective prop colors and gate opening

The first wave implements all 25 approved candidates: four pilots and 21 high-priority assets from the October 31 audit. Game integration was explicitly approved. Purchased models, textures, equipment identities, campaign saves and gate rules remain unchanged.

## Controls

In either art lab, open **Orionis > Art > Prop Color Lab**. Select a prop, enable **Replace paint / reservoir**, then choose a color or an Orange/Blue/Green/White preset. Some models also offer independent accent trim. **Save color choices** persists the choice and stages settings into both labs and the game. **Original colors** restores the preview; save afterward to persist that reset.

Saved defaults live in `demos/shared/data/prop-colors.json`, with schema validation and stale-write protection. Blank channels preserve original materials. Colors are cosmetic and never select a different equipment type. Room Art Lab also supports **Local prop colors** on a selected placement; these remain lab placement overrides, separate from shared defaults.

## Included assets

- Equipment: Medigun, Needle Gun, welder; ammo box/crate and medikit; standard, engineer, medic and ammunition backpacks.
- Head accessories: tactical goggles; combat, heavy tactical, recon and sensor helmets; security beret, engineering hard hat, welding visor and offworld exploration helmet.
- Room props: military, sleek and utilitarian cargo containers; science analysis table, scanning chamber and portable sensor.

Owned UV masks select paint, fabric, reservoirs and trim while protecting optical panels, metal and identifying markings. Source shading is retained by replacing the selected region's reference hue while preserving luminance. The ammunition backpack uses complete painted face regions to avoid speckled recoloring. Original shared materials are restored when replacement is disabled. Shared recolor materials and per-renderer property blocks keep instance choices isolated; mesh and settings lookup are cached.

Source code is in `unity/OrionisArtLab/Assets/Runtime/PropArt/`. The staging tool copies the appropriate runtime into Room Art Lab and the game. Room Art Lab uses the Built-in shader pass; character lab and game retain the dual URP/Built-in shader. Game catalogs use explicit script GUID links so they survive an Editor restart.

## Open gate

All nine gate models have measured aperture centers/radii derived from Unity-imported geometry. A blue animated event-horizon surface fills the aperture only while open. Room Art Lab exposes **Gate connection open** for preview.

The game's `GameGateVisualBinding` reads existing `CampaignState.Expedition.GateOpen` and updates the surface. It does not write campaign data, start connections, change timers or change traversal. The same binding is installed on base and mission gate art. Meshes/material instances created for the surface are disposed with the gate.

## Verification and limits

- Earlier isolated lab renders cover original/orange/blue for all 25 assets and open/closed for all nine gates. Reports and PNGs are under `artwork/prop-colors-wave1/review/`.
- Four detailed protected-region comparisons cover Medigun, hard hat, sleek container and scanning chamber. Unmasked pixels stayed within three byte values.
- Final offline compilation passes for PropArt (zero warnings/errors) and game presentation (zero errors; two existing warnings).
- Four Node checks pass, including 25 staged catalog entries, unique/resolvable Unity resource GUIDs, persistent settings parity, masks and render evidence.
- Existing character appearance check passes: 472 dependencies, 75 configured people, zero writes.
- Both lab endpoints were closed during final verification on November 7. Final caching changes were compiled offline; a fresh live Editor render and in-game visual acceptance remain unverified. No game Editor or campaign saves were operated.

Run checks from Git Bash at the repository root:

```bash
node --test unity/tools/prop-colors.test.mjs
node unity/tools/character-appearance-data.mjs check
```

For future approved updates, `node unity/tools/prop-colors-stage.mjs settings` stages only settings to all three projects; `tools` updates lab tools; `game` stages reviewed resources/runtime into the game. Lab verification commands in `prop-colors.mjs` validate the target project's descriptor and never target the game Editor.
