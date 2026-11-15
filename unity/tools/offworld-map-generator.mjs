import {readFileSync, writeFileSync, mkdirSync} from 'node:fs';
import {dirname, resolve} from 'node:path';
import {fileURLToPath} from 'node:url';
import {createHash} from 'node:crypto';
import {generateMap, sourceRequirements, validateGeneratedMap, PATTERNS} from '../../demos/shared/map/generator.mjs';
import {bindMissionContent, findCompatibleMap} from '../../demos/shared/map/content-binding.mjs';
import {compileMission} from '../../demos/shared/offworld/mission.mjs';
import {mapLayout} from '../../demos/offworld-sandbox/map-layout.mjs';
import {validateMissionMap} from './mission-map-editor.mjs';
import {projectPackage} from './offworld-package.mjs';
import {createAuthorityRegistry} from '../../demos/shared/mission-author/adapters.mjs';
import {buildEnrichmentRegistry, enrichMap} from '../../demos/shared/map/enrichment.mjs';

const root = fileURLToPath(new URL('../../', import.meta.url));
const args = process.argv.slice(2);
const option = (name, fallback) => {
  const index = args.indexOf(name);
  if (index < 0) return fallback;
  if (!args[index + 1] || args[index + 1].startsWith('--')) throw Error('Missing value for ' + name);
  return args[index + 1];
};
for (let index = 0; index < args.length; index += 2)
  if (!['--source', '--seed', '--pattern', '--out', '--count', '--request', '--content', '--enrich', '--realization'].includes(args[index])) throw Error('Unknown option ' + args[index]);
const sourcePath = resolve(root, option('--source', 'demos/shared/data/offworld/missing-operative-001.finalized.json'));
const sourceText = readFileSync(sourcePath, 'utf8');
const source = JSON.parse(sourceText);
const requirements = args.includes('--request') ? JSON.parse(readFileSync(resolve(root, option('--request')), 'utf8')) : sourceRequirements(source);
const archetypes = JSON.parse(readFileSync(resolve(root, 'demos/shared/data/offworld/archetypes.json'), 'utf8')).archetypes.stage;
for (const stage of requirements.stages ?? [])
  if (!Object.hasOwn(archetypes, stage.archetypeId)) throw Error('Unknown authored Stage archetype ' + stage.archetypeId);
const seed = option('--seed', '104729');
const content = option('--content');
const enrichment = option('--enrich'), realization = option('--realization');
if (enrichment && enrichment !== 'authored') throw Error('Enrichment mode must be authored.');
if (realization && !enrichment) throw Error('A realization requires authored enrichment.');
if (enrichment && (args.includes('--count') || args.includes('--request'))) throw Error('Authored enrichment requires a single source-backed preview.');
if (content && !['review','compatible'].includes(content)) throw Error('Content mode must be review or compatible.');
if (content && (args.includes('--count') || args.includes('--request'))) throw Error('Content binding requires an authored source and a single layout.');
const pattern = option('--pattern', content === 'compatible' ? 'ADJACENT' : 'HALLWAY');
if (content === 'compatible' && pattern !== 'ADJACENT') throw Error('Compatible content search currently supports ADJACENT only.');
const request = {...requirements, seed, pattern};
const readData = path => JSON.parse(readFileSync(resolve(root,'demos/shared/data/'+path+'.json'),'utf8'));
const enrich = (result, compiled, offworld, items) => {
  if (!enrichment || result.status !== 'VALID') return result;
  const pack=readData('mission-author/catalogs'), context=readData('mission-author/context');
  let registry;
  if (!context.destinations.some(d=>d.id===compiled.mission.destinationId)) registry={status:'UNRESOLVED',entries:[],diagnostics:['This mission has no authored Mission Author destination/environment context. No environment was inferred from its room labels.']};
  else {
    const authority=createAuthorityRegistry({mission:compiled,offworld,items,theoryPack:readData('theory/stargate_theory_simulator_import'),professions:readData('base-classes'),physicalInstances:readData('instance')});
    registry=buildEnrichmentRegistry({pack,context,authority,seed});
  }
  const output=enrichMap(result,registry,{seed,recipeInstanceId:realization});
  output.trace.enrichment.inputSha256=createHash('sha256').update(JSON.stringify({pack,context,mission:source})).digest('hex');
  output.trace.enrichment.sourceFingerprints=['mission-author/catalogs','mission-author/context','offworld/archetypes','item','theory/stargate_theory_simulator_import','base-classes','instance'].map(path=>({path:'demos/shared/data/'+path+'.json',sha256:createHash('sha256').update(readFileSync(resolve(root,'demos/shared/data/'+path+'.json'))).digest('hex')}));
  return output;
};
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
  let result;
  if (content) {
    const catalog=JSON.parse(readFileSync(resolve(root,'demos/shared/data/offworld/archetypes.json'),'utf8'));
    const items=JSON.parse(readFileSync(resolve(root,'demos/shared/data/item.json'),'utf8'));
    const compiled=compileMission(source,{...catalog,itemDefinitions:items});
    const points=mapLayout(compiled,{units:[],activeWork:[]}).points;
    const fallback=Object.fromEntries(Object.entries(points).map(([id,p])=>[id,{x:p.x/100,y:p.y/100}]));
    result=content==='compatible'?findCompatibleMap(source,seed,fallback):generateMap(request);
    if (enrichment) { result=enrich(result,compiled,catalog,items); delete result.binding; }
    if (result.status==='VALID') {
      result.binding ??= bindMissionContent(source,result,fallback);
      result.binding.optionalDestinations=(result.trace.enrichment?.additions??[]).map((a,index)=>({id:'optional-recess-'+index,stageId:a.stageId,position:{x:a.cells[0].x+.5,y:a.cells[0].y+.5}}));
      if (enrichment && result.trace.enrichment?.status!=='ENRICHED') {
        result.binding.status='BLOCKED'; result.binding.diagnostics.push('Requested authored enrichment is unresolved; disable enrichment for an ordinary M1b handoff.');
      }
      for (const placed of result.binding.instances ?? []) placed.kind=compiled.indexes.instances[placed.instanceId]?.mapGlyph==='PERSON'?'PERSON':'OBJECT';
      if (result.binding.status==='GEOMETRY_BOUND') try {
        validateMissionMap(result.binding.mission);
        const projected=projectPackage(compileMission(result.binding.mission,{...catalog,itemDefinitions:items}),[],items);
        result.binding.status='READY_FOR_CLEARANCE';
        result.binding.projection={supported:true,missionId:projected.mission.id,subjects:projected.mission.travel.field.subjects.length};
      } catch(error) { result.binding.status='BLOCKED';result.binding.diagnostics.push(error.message); }
    }
  } else {
    result = generateMap(request);
    if (enrichment) {
      const offworld=readData('offworld/archetypes'), items=readData('item');
      result=enrich(result,compileMission(source,{...offworld,itemDefinitions:items}),offworld,items);
    }
  }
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
