"""Retain neutral module hands for the lab's existing per-prop grip system.

The package FBXs stay untouched. Lookup pairs undo only the parser's baked hand
shape on Unity-side review copies; the original assembled references stay posed.
"""
import json, struct
from pathlib import Path
import numpy as np

repo = Path(__file__).resolve().parents[2]
import argparse
arguments = argparse.ArgumentParser()
arguments.add_argument('--stage', type=Path, default=repo / 'artwork/herosaver-downloads-2026-11-14')
stage = arguments.parse_args().stage.resolve()
root = repo / 'unity/OrionisArtLab/Assets/ImportTests/HeroSaver/Batch20261114'
for record in json.loads((stage / 'processing-index.json').read_text()):
    if record['status'] != 'ready': continue
    destination = root / record['capture'] / 'Source/neutral-hands.json'
    if destination.exists():
        continue  # Already staged; parser intermediates may have been cleaned.
    source = stage / record['capture']
    data = (source / 'source/capture/character.glb').read_bytes()
    length = struct.unpack_from('<I', data, 12)[0]
    doc = json.loads(data[20:20+length]); binary = data[28+length:]
    def access(i):
        a = doc['accessors'][i]; v = doc['bufferViews'][a['bufferView']]
        return np.frombuffer(binary, dtype='<f4', count=a['count']*3, offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,3)
    meshes = {m['name']: m for m in doc['meshes']}
    rows = []
    for asset in json.loads((source / 'assets.json').read_text()):
        if asset['name'] not in ['chest','chestOuter','glovesL','glovesR'] or 'captured finger grip baked' not in asset['weightSource']: continue
        attrs = meshes[asset['sourceMeshName']]['primitives'][0]['attributes']
        baked = np.array(asset['part']['pos']).reshape(-1,3)
        rest = access(attrs['POSITION']).copy(); normals = access(attrs['NORMAL']).copy()
        if np.max(np.abs(baked-rest)) < 1e-7: continue
        for a in [baked, rest, normals]: a[:,0] *= -1
        rows.append({'name': asset['name'], 'baked': baked.tolist(), 'rest': rest.tolist(), 'normals': normals.tolist()})
    destination.write_text(json.dumps(rows, separators=(',',':')))
    print(record['capture'], len(rows), 'neutral module hand copies')
