"""Generate the Modular Builder pilot masks from the existing texture atlases."""
from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parents[1] / "OrionisArtLab/Assets/ImportTests/HeroSaver"
OUTPUT = ROOT / "Resources/HeroSaverRecolor"
OUTPUT.mkdir(parents=True, exist_ok=True)


def write_mask(source, name, include):
    with Image.open(source) as image:
        rgba = image.convert("RGBA")
        width, height = rgba.size
        mask = Image.new("L", rgba.size)
        mask.putdata([
            255 if a and include(r, g, b, (i % width) / width, (i // width) / height) else 0
            for i, (r, g, b, a) in enumerate(rgba.getdata())
        ])
        assert mask.getextrema() == (0, 255), name
        mask.save(OUTPUT / (name + ".png"))


male = ROOT / "BaseReview/Male/Textures"
# This face atlas has a distinct lip island. Leave its paint in the source color.
write_mask(male / "face-colorAtlasMap.png", "male-face",
           lambda r, g, b, x, y: ((x - .50) / .088)**2 + ((y - .236) / .047)**2 > 1)
# The base torso atlas contains bare skin only. The shirt is a separate atlas.
write_mask(male / "bodyUpper-colorAtlasMap.png", "male-upper",
           lambda r, g, b, x, y: True)
# The paired ear atlases match, as do the base legs and their unnamed overlay.
write_mask(male / "humanEarLowerL-colorAtlasMap.png", "male-ears",
           lambda r, g, b, x, y: True)
write_mask(male / "bodyLower-colorAtlasMap.png", "male-lower",
           lambda r, g, b, x, y: True)
hair = ROOT / "Batch20261114/2026-11-14T02-32-55-559Z/Textures/hairZ-colorAtlasMap.png"
# Keep the dark strands and reject the brighter orange hair tie.
write_mask(hair, "half-ponytail", lambda r, g, b, x, y: r < 70 or r - g < 24)
