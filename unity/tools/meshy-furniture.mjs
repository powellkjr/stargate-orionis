import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
const root = fileURLToPath(new URL('../../', import.meta.url));
const project = resolve(root, 'unity/OrionisRoomArtLab');
const descriptor = JSON.parse(readFileSync(resolve(project, 'Library/Pipeline/.unity-pipeline-port')));
const normalized = path => resolve(path).replaceAll('\\', '/').toLowerCase();
if (normalized(descriptor.projectPath) !== normalized(project)) throw Error('Refusing mismatched Room Art Lab descriptor.');
const command = process.argv[2] ?? 'validate';
const code = command === 'build-science'
  ? 'Orionis.RoomArtLab.MeshyScienceBuild.BuildAndValidate(); return "Sixteen science prefabs built and validated";'
  : command === 'validate-science' ? 'return Orionis.RoomArtLab.MeshyScienceBuild.Validate();'
  : command === 'open-science' ? 'Orionis.RoomArtLab.MeshyScienceBuild.Open(); return "Science comparison opened";'
  : command === 'show-science' ? 'Orionis.RoomArtLab.RoomArtLabWindow.Open(); var w=UnityEditor.EditorWindow.GetWindow<Orionis.RoomArtLab.RoomArtLabWindow>(); var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance; var panel=(Orionis.RoomArtLab.RoomArtAssetPanel)w.GetType().GetField("assetPanel",flags).GetValue(w); panel.GetType().GetMethod("Reload",flags).Invoke(panel,null); panel.SelectBaseRoom("analysis"); panel.GetType().GetField("search",flags).SetValue(panel,"Meshy Science"); panel.GetType().GetField("filter",flags).SetValue(panel,2); w.Focus(); w.Repaint(); return "Room Art Lab: Analysis / assigned science equipment";'
  : command === 'build-warehouse'
  ? 'Orionis.RoomArtLab.MeshyWarehouseBuild.BuildAndValidate(); return "Nine warehouse prefabs built and validated";'
  : command === 'validate-warehouse' ? 'return Orionis.RoomArtLab.MeshyWarehouseBuild.Validate();'
  : command === 'open-warehouse' ? 'Orionis.RoomArtLab.MeshyWarehouseBuild.Open(); return "Warehouse comparison opened";'
  : command === 'show-warehouse' ? 'Orionis.RoomArtLab.RoomArtLabWindow.Open(); var w=UnityEditor.EditorWindow.GetWindow<Orionis.RoomArtLab.RoomArtLabWindow>(); var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance; var panel=(Orionis.RoomArtLab.RoomArtAssetPanel)w.GetType().GetField("assetPanel",flags).GetValue(w); panel.SelectBaseRoom("warehouse"); panel.GetType().GetField("search",flags).SetValue(panel,"Meshy Warehouse"); panel.GetType().GetField("filter",flags).SetValue(panel,2); w.Focus(); w.Repaint(); return "Room Art Lab: Warehouse / assigned equipment";'
  : command === 'build-gates'
  ? 'Orionis.RoomArtLab.MeshyGatesBuild.BuildAndValidate(); return "Nine gate prefabs built and validated";'
  : command === 'validate-gates' ? 'return Orionis.RoomArtLab.MeshyGatesBuild.Validate();'
  : command === 'show-gates' ? 'Orionis.RoomArtLab.RoomArtLabWindow.Open(); var w=UnityEditor.EditorWindow.GetWindow<Orionis.RoomArtLab.RoomArtLabWindow>(); var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance; var panel=(Orionis.RoomArtLab.RoomArtAssetPanel)w.GetType().GetField("assetPanel",flags).GetValue(w); panel.SelectBaseRoom("gate_room"); panel.GetType().GetField("search",flags).SetValue(panel,"Meshy Gates"); panel.GetType().GetField("filter",flags).SetValue(panel,2); w.Focus(); w.Repaint(); return "Room Art Lab: Gate Room / assigned gates";'
  : command === 'build'
  ? 'Orionis.RoomArtLab.MeshyFurnitureBuild.BuildAndValidate(); return "Nine Meshy furniture prefabs, comparison scene and validation evidence built.";'
  : command === 'validate' ? 'return Orionis.RoomArtLab.MeshyFurnitureBuild.Validate();'
  : command === 'open' ? 'Orionis.RoomArtLab.MeshyFurnitureBuild.Open(); return "Furniture comparison opened";'
  : command === 'show' ? 'Orionis.RoomArtLab.RoomArtLabWindow.Open(); var w=UnityEditor.EditorWindow.GetWindow<Orionis.RoomArtLab.RoomArtLabWindow>(); var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance; var panel=(Orionis.RoomArtLab.RoomArtAssetPanel)w.GetType().GetField("assetPanel",flags).GetValue(w); panel.SelectBaseRoom("infirmary"); panel.GetType().GetField("search",flags).SetValue(panel,"Meshy Furniture"); panel.GetType().GetField("filter",flags).SetValue(panel,2); w.Focus(); w.Repaint(); return "Room Art Lab: Infirmary / assigned Meshy beds";'
  : null;
if (!code) throw Error('Use build, validate, open, show; or build-/validate-/show-gates; or build-/validate-/open-/show-warehouse; or build-/validate-/open-/show-science.');
const response = await fetch(`http://127.0.0.1:${descriptor.port}/api/exec`, {
  method: 'POST', headers: { Authorization: `Bearer ${descriptor.evalToken}`, 'Content-Type': 'application/json' },
  body: JSON.stringify({ command: 'eval', parameters: { code, timeout: 120000 } }), signal: AbortSignal.timeout(125000),
});
const result = await response.json(); console.log(JSON.stringify(result));
if (!response.ok || result.success === false || result.result?.success === false || result.result?.result?.passed === false) process.exitCode = 1;
