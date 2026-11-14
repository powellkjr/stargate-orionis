import { readFileSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
const batch = fileURLToPath(new URL('../', import.meta.url));
const project = resolve(batch, '../../unity/OrionisRoomArtLab');
const descriptor = JSON.parse(readFileSync(resolve(project, 'Library/Pipeline/.unity-pipeline-port')));
const normalize = value => resolve(value).replaceAll('\\', '/').toLowerCase();
if (normalize(descriptor.projectPath) !== normalize(project)) throw Error('Wrong Room Art Lab descriptor');
const temporary = resolve(batch, 'work/assignment-persistence.json').replaceAll('\\', '/');
const code = `
var catalog = Orionis.RoomArtLab.RoomArtAssetCatalog.Load();
var store = new Orionis.RoomArtLab.RoomArtAssetStore(catalog);
var assets = System.Linq.Enumerable.Where(catalog.assets, a => a.pack == "Meshy Science").ToArray();
if (assets.Length != 16) throw new System.Exception("Expected sixteen catalog props");
foreach (var asset in assets) if (store.RoomCount(asset.id) < 2) throw new System.Exception("Missing room assignments: " + asset.id);
var path = ${JSON.stringify(temporary)};
System.IO.File.Copy(Orionis.RoomArtLab.RoomArtAssetStore.DefaultPath, path, true);
var saved = UnityEngine.JsonUtility.FromJson<Orionis.RoomArtLab.RoomArtAssetAssignments>(System.IO.File.ReadAllText(path));
if (saved.scienceVersion != 1) throw new System.Exception("Science migration incomplete");
var chosen = saved.assignments.First(a => assets.Any(asset => asset.id == a.assetId));
var candidate = new Orionis.RoomArtLab.RoomArtAssetStore(catalog, path);
candidate.Set(chosen.roomId, chosen.assetId, false);
var reopened = new Orionis.RoomArtLab.RoomArtAssetStore(catalog, path);
if (reopened.Assigned(chosen.roomId, chosen.assetId)) throw new System.Exception("Unassign was lost");
var state = UnityEngine.JsonUtility.FromJson<Orionis.RoomArtLab.RoomArtAssetAssignments>(System.IO.File.ReadAllText(path));
if (state.scienceVersion != 1 || state.warehouseVersion != saved.warehouseVersion) throw new System.Exception("Pack version was lost");
reopened.Set(chosen.roomId, chosen.assetId, true);
var again = new Orionis.RoomArtLab.RoomArtAssetStore(catalog, path);
if (!again.Assigned(chosen.roomId, chosen.assetId)) throw new System.Exception("Assign was lost");
return new { passed=true, catalogCount=assets.Length, scienceAssignments=saved.assignments.Count(a => assets.Any(asset => asset.id == a.assetId)), persistedUnassignAndReassign=true, persistenceTestUsedSeparateFile=true, projectPath=UnityEngine.Application.dataPath };
`;
const response = await fetch(`http://127.0.0.1:${descriptor.port}/api/exec`, {
  method: 'POST', headers: { Authorization: `Bearer ${descriptor.evalToken}`, 'Content-Type': 'application/json' },
  body: JSON.stringify({ command: 'eval', parameters: { code, timeout: 30000 } }), signal: AbortSignal.timeout(35000),
});
const result = await response.json();
writeFileSync(resolve(batch, 'assignment-validation.json'), JSON.stringify(result, null, 2));
console.log(JSON.stringify(result));
if (!response.ok || result.success === false || result.result?.success === false) process.exitCode = 1;
