# Light Field Technician: shared-skeleton fitting pilot

The first generated body is fitted and skinned to the existing Toon Soldiers skeleton. In the character lab, open **Try character parts / colors → Body → Fitted · 01_Light_Field_Technician**. This choice animates with the original character's live bones and retains the existing head, backpack and equipment system. The separate static body01 entry remains available for comparison. The other eight generated bodies and nine generated heads remain unrigged.

## Working files

- [Blender master](Light-Field-Technician-Shared-Rig.blend)
- [Skinned FBX](light-field-technician-shared-rig.fbx)
- [Skinned GLB](light-field-technician-shared-rig.glb)
- [Fitting/weight report](blender-rig-validation.json)
- [Clean FBX/GLB reimports](roundtrip-validation.json)
- [Unity animation/socket report](unity-rig-validation.json)
- Unity review: [walk](unity-0.png), [crouch/rifle](unity-1.png), [hammer work](unity-2.png), [conversation](unity-3.png)

Lab implementation: `Assets/Orionis/Art/GeneratedCharacters/RiggedPilot/` contains the imported FBX and actor-space skinned mesh. `RiggedCharacterCandidateBuilder` maps exported bones by name to the existing actor's Transform instances and builds bind poses from their rest matrices. The imported duplicate skeleton is discarded after mesh preparation; the preview does not run a second Animator.

## Fitting and preservation

The untouched candidate's arm span was too narrow. A separate working copy uses a localized piecewise arm-span/depth correction and a small lower-body midpoint adjustment; the maximum vertex displacement is approximately0.385m. The torso was not uniformly stretched to make the hands reach the original sockets. The original candidate GLB/FBX and native Blender master remain unchanged.

The working copy retains10,324 vertices,18,400 triangles, original face connectivity, UV coordinates and source material. Weights transfer from nearest triangles of `TS_Body_07_unequipped` with barycentric interpolation, side constraints,80 local smoothing passes and consistent weights at coincident seams. Vertices are not welded. Each vertex has at most four normalized influences; none is unweighted. The original23 bones/rest hierarchy are retained; no finger bones or new humanoid rig were introduced.

## Validation and limits

- Blender bind/rest position error is below3.24e-7m. Clean FBX/GLB reimports preserve23 bones and18,400 triangles, with maximum geometry error below5.52e-6m and skinned rest error below2.9e-6m. FBX weights match; GLB influence normalization differs by less than1e-4.
- Unity confirms the pilot binds to the existing live skeleton, stays finite and moves in walk, crouch, hammer-work and conversation clips at five sampled times each. Only one body and one head render. Original equipment parent/local transforms are unchanged.
- Initial sharp weight transitions were corrected. Worst local edge ratios are approximately2.62 walk,3.74 crouch,4.75 hammer and2.73 conversation; the pilot check rejects a ratio of5 or greater for edges longer than3mm. These are deformation diagnostics, not a claim of production-quality topology.
- Screenshots establish a usable animated fitting study. Dense generated topology, small armor/cloth deformation and close-up neck/grip contact still warrant review. Preserved socket transforms do not certify collision-free grip for every tool or every animation. There is no new finger animation.
- No automatic production promotion or changes to vendor assets/game Editor. Further bodies should receive their own fitting/deformation review rather than blindly copying this body's fit coordinates.

From the repository root in Git Bash:

```bash
node unity/tools/art-lab.mjs verify-rigged-pilot
node unity/tools/art-lab.mjs show-rigged-pilot
```

Reproducible Blender fitting/roundtrip scripts: `../scripts/rig_pilot_body.py` and `../scripts/validate_rig_pilot.py`. Their named-scene guards prevent accidental replacement of existing work. The live proof is an art study, not a new gameplay profession or equipment definition.
