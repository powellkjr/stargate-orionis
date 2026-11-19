# HeroSaver character delivery

Import Character.fbx for the assembled captured character: one canonical 22-bone rig with separate textured mesh parts. No equipment is invented or required. Individual part FBXs are optional modular sources; do not instantiate them alongside Character.fbx unless replacing an existing part.

See assets-manifest.json for the exact delivered parts and socket assignments. For skinned replacements, remap bones by name to the existing rig while preserving renderer bone order and bind poses. For character-space weapons, align the imported root with the character in bind pose, then parent to the named hand with worldPositionStays=true and retain the resulting local transform.

Use sRGB for color/emission and linear data for roughness/metallic. Convert roughness to smoothness as required by the project shader. Unity rendering and Humanoid mapping remain untested. Face details are rigidly attached to the head; facial animation is not exported. Captured body geometry may contain clothing-driven cut-outs; inspect the actual mesh rather than assuming a complete anatomical body.

Blender joint and FBX reimport results are in blender-validation.json. These are smoke tests, not a guarantee of production-quality deformation in every pose.

Original capture archives are included under source/. See source-archives.json for names, SHA-256 checksums and whether an archive was reconstructed from an extracted directory.
