"""Parse new Downloads captures with the existing HeroSaver package entry point."""
import json, os, subprocess, sys, time
from pathlib import Path

repo = Path(__file__).resolve().parents[2]
stage = repo / 'artwork/herosaver-downloads-2026-11-14'
parser = Path('C:/Users/Powel/Documents/projects/git/herosaver_v2/tools/herosaver/package.py')
inventory = json.loads((stage / 'capture-inventory.json').read_text())
results = []
for item in inventory:
    target = stage / item['capture']
    package = target / 'HeroSaver-Modular.zip'
    if package.exists():
        status = 'ready'
    else:
        print('Parsing', item['capture'], flush=True)
        target.mkdir(exist_ok=True)
        env = dict(os.environ, PYTHONDONTWRITEBYTECODE='1', PYTHONIOENCODING='utf-8')
        with (stage / (item['capture'] + '.log')).open('w', encoding='utf-8') as log:
            result = subprocess.run([sys.executable, str(parser), '--capture', item['archive'], '--out', str(target)], env=env, stdout=log, stderr=subprocess.STDOUT)
        status = 'ready' if result.returncode == 0 and package.exists() else 'failed'
    results.append(dict(item, status=status, package=str(package)))
    (stage / 'processing-index.json').write_text(json.dumps(results, indent=2))
    print(status, item['capture'], flush=True)
print('Finished:', len(results), 'captures;', sum(r['status']=='ready' for r in results), 'ready', flush=True)
