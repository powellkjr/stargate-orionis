import {readFileSync, writeFileSync, mkdirSync} from 'node:fs';
import {dirname, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {createHash} from 'node:crypto';
import {generateMap, sourceRequirements, validateGeneratedMap, PATTERNS} from '../../demos/shared/map/generator.mjs';

const root = fileURLToPath(new URL('../../', import.meta.url));
const args = process.argv.slice(2);
const option = (name, fallback) => {
  const index = args.indexOf(name);
  if (index < 0) return fallback;
  if (!args[index + 1] || args[index + 1].startsWith('--')) throw Error('Missing value for ' + name);
  return args[index + 1];
};
for (let index = 0; index < args.length; index += 2)
  if (!['--source', '--seed', '--pattern', '--out', '--count', '--request'].includes(args[index])) throw Error('Unknown option ' + args[index]);
const sourcePath = resolve(root, option('--source', 'demos/shared/data/offworld/missing-operative-001.finalized.json'));
const sourceText = readFileSync(sourcePath, 'utf8');
const source = JSON.parse(sourceText);
const requirements = args.includes('--request') ? JSON.parse(readFileSync(resolve(root, option('--request')), 'utf8')) : sourceRequirements(source);
const archetypes = JSON.parse(readFileSync(resolve(root, 'demos/shared/data/offworld/archetypes.json'), 'utf8')).archetypes.stage;
for (const stage of requirements.stages ?? [])
  if (!Object.hasOwn(archetypes, stage.archetypeId)) throw Error('Unknown authored Stage archetype ' + stage.archetypeId);
const seed = option('--seed', '104729');
const pattern = option('--pattern', 'HALLWAY');
const request = {...requirements, seed, pattern};
if (args.includes('--count')) {
  const count = Number(option('--count'));
  if (!Number.isInteger(count) || count < 1 || count > 10000) throw Error('Count must be from 1 to 10000.');
  let passed = 0;
  const failures = [];
  for (const mode of PATTERNS) for (let index = 0; index < count; index++) {
    const input = {...request, seed: seed + ':' + index, pattern: mode};
    const result = generateMap(input);
    const errors = result.status === 'VALID' ? validateGeneratedMap(result, input) : result.trace.diagnostics;
    if (errors.length) failures.push({seed: input.seed, pattern: mode, errors});
    else passed++;
  }
  console.log(JSON.stringify({total: count * PATTERNS.length, passed, failed: failures.length, failures}));
  if (failures.length) process.exitCode = 1;
} else {
  const result = generateMap(request);
  result.provenance = {sourceMissionId: source.mission.missionId, sourceSha256: createHash('sha256').update(sourceText).digest('hex')};
  const output = option('--out');
  if (output) {
    const path = resolve(root, output);
    if (path === sourcePath) throw Error('Preview output must not replace the authored mission.');
    mkdirSync(dirname(path), {recursive: true});
    writeFileSync(path, JSON.stringify(result, null, 2) + '\n');
  } else console.log(JSON.stringify(result));
  if (result.status !== 'VALID') process.exitCode = 1;
}
