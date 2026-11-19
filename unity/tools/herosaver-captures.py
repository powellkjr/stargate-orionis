"""Import raw HeroSaver capture ZIPs through the existing parser, then stage new parts."""
import argparse, hashlib, json, os, re, subprocess, sys, zipfile
from pathlib import Path

repo = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--input', required=True, type=Path)
parser.add_argument('--parser', type=Path, default=repo.parent/'herosaver_v2/tools/herosaver/package.py')
args = parser.parse_args()
source = args.input.resolve()
archives = [source] if source.is_file() else sorted(source.glob('*.zip'))
if not archives: parser.error('Select a HeroSaver ZIP or a folder containing capture ZIPs.')
if not args.parser.is_file(): parser.error('HeroSaver package.py not found: '+str(args.parser))
stage = repo/'artwork/herosaver-imports'
stage.mkdir(exist_ok=True)
manifest = repo/'unity/OrionisArtLab/Assets/ImportTests/HeroSaver/Batch20261114/manifest.json'
known = {s['sourceCaptureSha256'] for s in json.loads(manifest.read_text())['sets']}
records = []
env = dict(os.environ, PYTHONDONTWRITEBYTECODE='1', PYTHONIOENCODING='utf-8')
for archive in archives:
    with zipfile.ZipFile(archive) as z:
        # Processed deliveries retain an original raw archive. Reparse that source.
        nested = [n for n in z.namelist() if n.startswith('source/') and n.endswith('.zip')]
        if 'assets-manifest.json' in z.namelist():
            if len(nested) != 1: raise ValueError('Expected one original capture in '+str(archive))
            raw = z.read(nested[0]); name = Path(nested[0]).name
        elif 'rig-capture.json' in z.namelist():
            raw = archive.read_bytes(); name = archive.name
        else:
            print('Skipped unrelated ZIP:', archive.name, flush=True)
            continue
    sha = hashlib.sha256(raw).hexdigest()
    if sha in known:
        print('Already imported:', archive.name, flush=True)
        continue
    stamp = re.search(r'\d{4}-\d\d-\d\dT\d\d-\d\d-\d\d-\d{3}Z', name)
    identity = stamp[0] if stamp else 'capture-'+sha[:16]
    output = stage/identity
    package = output/'HeroSaver-Modular.zip'
    if not package.exists():
        original = stage/(identity+'-source.zip')
        if original.exists() and hashlib.sha256(original.read_bytes()).hexdigest() != sha:
            raise ValueError('Capture identity collision: '+identity)
        original.write_bytes(raw)
        print('Parsing capture:', name, flush=True)
        with (stage/(identity+'.log')).open('w', encoding='utf-8') as log:
            subprocess.run([sys.executable, str(args.parser), '--capture', str(original), '--out', str(output)], env=env, stdout=log, stderr=subprocess.STDOUT, check=True)
    records.append({'capture': identity, 'archive': str(archive), 'sha256': sha, 'package': str(package), 'status': 'ready'})
    known.add(sha)
(stage/'capture-inventory.json').write_text(json.dumps(records, indent=2))
(stage/'processing-index.json').write_text(json.dumps(records, indent=2))
if records:
    for tool in ['herosaver-append.py', 'herosaver-neutral-grips.py']:
        subprocess.run([sys.executable, str(repo/'unity/tools'/tool), '--stage', str(stage)], env=env, check=True)
    for tool in ['herosaver-grips.py', 'herosaver-hip-placements.py']:
        subprocess.run([sys.executable, str(repo/'unity/tools'/tool)], env=env, check=True)
(stage/'last-import.json').write_text(json.dumps({'newCaptures': len(records), 'stage': str(stage)}, indent=2))
print('Ready for Unity:', len(records), 'new captures', flush=True)
