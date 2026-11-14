"""Build owned clothing channels from the exported body UVs and source atlases."""
from pathlib import Path
import json
import base64
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
FOLDER = Path(__file__).resolve().parent
LAB = ROOT / 'unity/OrionisArtLab'
SKIN_RECTS = [
    (0, 0, 205, 137), (400, 25, 507, 137), (365, 175, 523, 270),
    (0, 330, 33, 408), (145, 325, 173, 347), (258, 475, 302, 552),
    (350, 508, 377, 578), (413, 496, 455, 524), (0, 545, 95, 700),
    (143, 689, 301, 822), (0, 705, 10, 818),
]

def reference(rgb, selected, fallback):
    values = rgb[selected]
    if not len(values):
        return fallback
    luminance = values @ np.array([.2126, .7152, .0722])
    return values[np.argsort(luminance)[int(len(values) * .7)]].tolist()

def raster(uv, triangles, size, eligible=None):
    image = Image.new('L', size)
    draw = ImageDraw.Draw(image)
    points = uv * np.array([size[0] - 1, -(size[1] - 1)]) + np.array([0, size[1] - 1])
    for triangle in triangles:
        if eligible is None or eligible[triangle].mean() > .5:
            draw.polygon([tuple(point) for point in points[triangle]], fill=255)
    return np.asarray(image) > 0

def main():
    rows = json.loads((FOLDER / 'geometry.json').read_text())
    output = FOLDER / 'masks'
    output.mkdir(exist_ok=True)
    textures = {}
    results = []
    for body in rows:
        native = body['id'].startswith('TS_')
        uv = np.array(body['uv'])
        vertices = np.array(body['vertices'])
        colors = np.array([list(base64.b64decode(value)) if isinstance(value, str) else value for value in body['colors']]) / 255
        for index, material in enumerate(body['materials']):
            source = material['texture']
            if source not in textures:
                image = Image.open(LAB / source).convert('RGB')
                textures[source] = (image, np.asarray(image) / 255, np.asarray(image.convert('HSV')) / 255)
            image, rgb, hsv = textures[source]
            h, s, v = hsv.transpose(2, 0, 1)
            triangles = np.array(material['triangles']).reshape(-1, 3)
            coverage = raster(uv, triangles, image.size)
            eligible = raster(uv, triangles, image.size, colors[:, 0])
            gloves = raster(uv, triangles, image.size, colors[:, 1])
            skin = (h > .025) & (h < .105) & (s > .42) & (v > .10)
            if native:
                allowed = Image.new('L', image.size)
                draw = ImageDraw.Draw(allowed)
                for rectangle in SKIN_RECTS:
                    draw.rectangle(rectangle, fill=255)
                skin &= np.asarray(allowed) > 0
                # Native palette variants share this atlas layout.
                secondary = ~((h > .47) & (h < .73) & (s > .24))
            else:
                number = int(body['id'].split('_')[2])
                if index == 0:
                    # These bodies have a separate fitted neck submesh. Warm
                    # collar trim in the garment submesh must remain clothing.
                    exposed = np.abs(vertices[:, 0]) > (.38 if number <= 6 else 1.10)
                    eligible = raster(uv, triangles, image.size, colors[:, 0] * exposed)
                skin &= eligible
                if 4 <= number <= 6:
                    # White science panels form the primary surface.
                    secondary = ~((v > .30) & (s < .24))
                else:
                    # Technical and diplomatic outfits use contrasting warm trim.
                    secondary = (h > .06) & (h < .22) & (s > .26) & (v > .08)
            valid_cloth = coverage & ~(skin & eligible) & ~gloves
            primary_pixels = valid_cloth & ~secondary
            secondary_pixels = valid_cloth & secondary
            key = f"{body['id']}-{index}"
            skin_path = output / f'{key}-skin.png'
            cloth_path = output / f'{key}-cloth.png'
            Image.fromarray((skin * 255).astype('uint8')).save(skin_path)
            channels = np.zeros((*skin.shape, 3), dtype='uint8')
            channels[:, :, 0] = (~secondary) * 255
            channels[:, :, 1] = secondary * 255
            Image.fromarray(channels).save(cloth_path)
            results.append({
                'id': body['id'], 'index': index, 'material': material['path'],
                'skin': str(skin_path.relative_to(FOLDER)).replace('\\', '/'),
                'cloth': str(cloth_path.relative_to(FOLDER)).replace('\\', '/'),
                'skinReference': reference(rgb, coverage & eligible & skin, [.8, .55, .32]),
                'primaryReference': reference(rgb, primary_pixels, [.3, .3, .3]),
                'secondaryReference': reference(rgb, secondary_pixels, [.5, .4, .2]),
                'primaryPixels': int(primary_pixels.sum()), 'secondaryPixels': int(secondary_pixels.sum()),
            })
    for body in rows:
        channels = [row for row in results if row['id'] == body['id']]
        assert sum(row['primaryPixels'] for row in channels) > 0, body['id']
        assert sum(row['secondaryPixels'] for row in channels) > 0, body['id']
    (FOLDER / 'manifest.json').write_text(json.dumps(results, indent=2) + '\n')
    print(json.dumps({'bodies': len(rows), 'materialChannels': len(results)}))

if __name__ == '__main__':
    main()
