"""Append parsed HeroSaver deliveries; preserve existing capture and option order."""
import hashlib, json, zipfile
from pathlib import Path
from PIL import Image

repo = Path(__file__).resolve().parents[2]
import argparse
arguments = argparse.ArgumentParser()
arguments.add_argument('--stage', type=Path, default=repo / 'artwork/herosaver-downloads-2026-11-14')
stage = arguments.parse_args().stage.resolve()
root = repo / 'unity/OrionisArtLab/Assets/ImportTests/HeroSaver/Batch20261114'
manifest = json.loads((root / 'manifest.json').read_text())
existing = {s['id'] for s in manifest['sets']}
records = json.loads((stage / 'processing-index.json').read_text())
assert len(records) == len(json.loads((stage / 'capture-inventory.json').read_text())), 'Parsing still in progress'
for record in records:
    if record['status'] != 'ready':
        print('Not imported:', record['capture'], record['status'])
        continue
    identity = record['capture']
    if identity in existing:
        continue
    archive = Path(record['package'])
    dest = root / identity
    for folder in ['Source', 'Textures', 'Materials', 'Prefabs']:
        (dest / folder).mkdir(parents=True, exist_ok=True)
    files = []
    with zipfile.ZipFile(archive) as z:
        raw = [n for n in z.namelist() if n.startswith('source/') and n.endswith('.zip')]
        assert len(raw) == 1 and hashlib.sha256(z.read(raw[0])).hexdigest() == record['sha256']
        delivery = json.loads(z.read('assets-manifest.json'))
        validation = json.loads(z.read('blender-validation.json'))
        for name in z.namelist():
            if ('/' not in name and name.endswith(('.fbx', '.json', '.md'))) or (name.startswith('textures/') and name.endswith('.png')):
                data = z.read(name)
                (dest / ('Textures' if name.startswith('textures/') else 'Source') / Path(name).name).write_bytes(data)
                files.append({'entry': name, 'sha256': hashlib.sha256(data).hexdigest()})
        parts = []
        for part in delivery['assets']:
            name = part['name']
            prefix = 'Assets/ImportTests/HeroSaver/Batch20261114/' + identity + '/Textures/'
            textures = {k: prefix + name + '-' + k + '.png' for k in ['colorAtlasMap', 'emissiveAtlasMap', 'roughness', 'metallic']}
            m = Image.open(dest / 'Textures' / (name + '-metallic.png')).convert('L')
            r = Image.open(dest / 'Textures' / (name + '-roughness.png')).convert('L')
            zero = Image.new('L', r.size)
            Image.merge('RGBA', (m, zero, zero, r.point(lambda v: 255-v))).save(dest / 'Textures' / (name + '-packed.png'))
            textures['packed'] = prefix + name + '-packed.png'
            color = Image.open(dest / 'Textures' / (name + '-colorAtlasMap.png')).convert('RGBA')
            hist = color.convert('RGB').convert('L').histogram()
            assert (dest / 'Source' / part['file']).exists()
            parts.append(dict(part, textures=textures, cutout=color.getchannel('A').getextrema()[0] < 255, nonBlackFraction=sum(hist[5:])/sum(hist)))
        outliers = [j['bone'] for j in validation.get('joint_tests', []) if j.get('edge_ratio_p99', 0) > 2]
        manifest['sets'].append({'id': identity, 'capture': identity, 'sourceCaptureSha256': record['sha256'], 'archive': str(archive), 'archiveSha256': hashlib.sha256(archive.read_bytes()).hexdigest(), 'outlierJoints': outliers, 'parts': parts, 'files': files})
    print('Staged', identity, len(parts), 'parts')
(root / 'manifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
print('Total:', len(manifest['sets']), 'captures')
