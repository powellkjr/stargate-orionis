# Meshy modular hair, eyewear and facial hair

All16 designs from the supplied4×4 reference are separated and imported as
static fitting candidates in OrionisArtLab. They are now session selections under
**Head**, with hair/beard recoloring under **Colors**; see the
[integration guide](../head-accessory-art-lab/README.md). Original GLB, reference image and
three2048px textures are preserved. No source triangles or vertices were removed.

Read the self-contained [Unity handoff](../../docs/meshy-head-accessories-handoff.md)
for exact paths,16-item inventory, validation, normal-format differences and
remaining fit constraints. The package is **not production-fitted** or assigned
to personnel; scalp/ear, nose/temple and beard/jaw conflicts remain visible in
the fit studies.

- [Source grid](review/source-front.png)
- [Front head overlays](review/head-fit-front.png)
- [Three-quarter overlays](review/head-fit-three-quarter.png)
- [Side overlays](review/head-fit-side.png)
- [Blender master](Modular-Head-Accessory-Masters.blend)
- [Individual inspection exports](exports/individual/)
- [Provisional character-space exports](exports/fit-studies/)
- [Manifest](manifest.json), [reimport validation](validation.json),
  [lossless source-buffer export](lossless-glb-export.json),
  [independent source-buffer check](source-buffer-validation.json),
  [normal audit](normal-audit.json), [Unity validation](unity-validation.json)

`Source-Inspection.blend` and the **Accessories Native Grid Masters** scene keep
original coordinates. **Accessories Individual Inspection** translates copies
to their own centers. **Accessories Provisional Head Fit** contains the existing
reference head/rig and uniformly transformed candidates; its accessories start
hidden from rendering to avoid stacking all16. Enable one to inspect it.

The review images use flat texture-only emission on disposable copies; source
materials remain unchanged. No cast shadows, lights, recoloring or generated
models were added to the source exports. Scripts under `scripts/` document
inspection, separation, direct source-buffer GLB export, validation and reviews.
