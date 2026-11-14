# Meshy headgear and communications pack

Sixteen separate fitting candidates from the supplied4×4 sheet. All source
geometry/textures are preserved; the detached diplomatic microphone and separate
scientific instrument stay with their intended accessories.

The main character Art Lab now exposes these as session selections under
**Head**. Hair/beard recoloring is under **Colors**; see the
[integration guide](../head-accessory-art-lab/README.md). The separate personnel
tool now saves accessory choices; final fitting remains separate work.

Read the [self-contained Unity handoff](../../docs/meshy-headgear-handoff.md)
for inventory, exact paths, validation and fit constraints. **These are static
fitting candidates, selectable in the personnel tool with provisional fits.**

- [Source grid](review/source-front.png), [back](review/source-back.png)
- [Front fit studies](review/head-fit-front.png)
- [Three-quarter fit studies](review/head-fit-three-quarter.png)
- [Side fit studies](review/head-fit-side.png)
- [Blender master](Modular-Head-Accessory-Masters.blend)
- [Individual GLBs/FBXs](exports/individual/)
- [Character-space fit studies](exports/fit-studies/)
- [Manifest](manifest.json), [64 reimport checks](validation.json),
  [independent source-buffer check](source-buffer-validation.json),
  [normal audit](normal-audit.json), [Unity checks](unity-validation.json)

`Source-Inspection.blend` and the **Accessories Native Grid Masters** scene retain
original coordinates. **Accessories Individual Inspection** centers copies for
viewing; **Accessories Provisional Head Fit** has the existing Toon Soldiers head
and uniformly transformed studies. Accessory fit objects start hidden from
rendering; enable one to inspect it. Scripts reproduce the full preparation.

Review images use flat texture-only emission on disposable copies. Original
maps/materials remain unchanged. No new models, hidden geometry removal,
transparency, lamp functionality or new skeletons were generated.
