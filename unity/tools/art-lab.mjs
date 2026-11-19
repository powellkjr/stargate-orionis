// Explicitly targets the independent art Editor, never the game Editor.
import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const [command = 'status', jobId] = process.argv.slice(2);
const contentCommand=command!=='build-personnel'&&/personnel|helmet-portraits|^verify-skin|^review-neck|^export-neck-alignment|^review-reported-fits|^review-head-grid/.test(command);
const project = fileURLToPath(new URL(contentCommand?'../OrionisRoomArtLab/':'../OrionisArtLab/', import.meta.url));
const normalize = p => path.resolve(p).replaceAll('\\', '/').toLowerCase();
const descriptor = JSON.parse(await readFile(path.join(project, 'Library/Pipeline/.unity-pipeline-port'), 'utf8'));
if (normalize(descriptor.projectPath) !== normalize(project)) {
  throw new Error('Refusing automation: descriptor does not belong to the requested lab.');
}
if(command==='open-personnel-source'&&!/^unit-\d+$/.test(jobId??'unit-1'))throw new Error('Provide a personnel Unit ID.');
const code = {
  'build-reweighted-bodies': 'return Orionis.Editor.ReweightedBodyBuilder.Install();',
  'show-reweighted-crouch': 'return Orionis.Editor.ReweightedBodyBuilder.ShowCrouchComparison();',
  'review-neck-reference': 'return Orionis.Editor.HeadBodyAlignmentChecks.Reference();',
  'export-neck-alignment': 'return Orionis.Editor.HeadBodyAlignmentChecks.Export();',
  'review-neck-before': 'return Orionis.Editor.HeadBodyAlignmentChecks.Review("before");',
  'review-neck-after': 'return Orionis.Editor.HeadBodyAlignmentChecks.Review("after");',

  'show-head-grid': 'var view=UnityEngine.Object.FindFirstObjectByType<Orionis.ArtLab.GameActionPreview>(); if(!UnityEditor.EditorApplication.isPlaying||view==null)throw new System.Exception("Play the character Art Lab first"); view.parts.headAccessories.Clear(); view.parts.open=true; view.parts.SelectHead(System.Array.IndexOf(view.parts.heads,"Generated_Head_10_Variant")); view.parts.SelectBody(System.Array.IndexOf(view.parts.bodies,"TS_Body_01_infantry")); view.SelectAction(0); view.SetView(12,20); view.Sample(.35f); return "First new head shown on existing Infantry body; select Head for all sixteen";',

  'review-head-grid': 'return Orionis.Editor.HeadGridPersonnelChecks.ReviewPersonnel();',
  'verify-head-grid': 'return Orionis.Editor.HeadGridBatchChecks.VerifyAnimation();',
  'build-head-grid': 'return Orionis.Editor.HeadGridBatchBuilder.Install();',
  'verify-helmet-portraits': 'return Orionis.Editor.PersonnelAppearanceWindow.VerifyHelmetPortrait();',
  'review-reported-fits': 'return Orionis.Editor.PersonnelAppearanceChecks.ReviewReportedFits();',
  'export-accessory-fit': 'Orionis.Editor.HeadAccessoryArtLabBuilder.ExportFitData(); return "Read-only head/accessory geometry exported for positioning";',
  'portrait-accessory-review': 'return Orionis.Editor.PersonnelAppearanceChecks.BuildPortraitReview();',
  'verify-saved-accessories': 'return Orionis.Editor.PersonnelAppearanceChecks.VerifySavedAccessories();',
  'build-head-accessory-preview': 'Orionis.Editor.HeadAccessoryArtLabBuilder.Install(); return "Recolorable hair and accessory slots installed in existing Head/Colors tabs";',
  'verify-head-accessory-preview': 'return Orionis.Editor.HeadAccessoryArtLabChecks.Verify();',
  'build-headgear': 'Orionis.Editor.HeadAccessoryCandidateBuilder.BuildHeadgear(); return "Sixteen static headgear candidates prepared; production fit pending";',
  'build-accessories': 'Orionis.Editor.HeadAccessoryCandidateBuilder.Build(); return "Sixteen static accessory candidates prepared; production fit pending";',
  'export-head-references': 'var report=Orionis.Editor.HeadVariantReferenceExporter.Export(); return new {report.passed, images=report.captures.Length, report.sourceFilesUnchanged, report.sourceMaterialsUnchanged, report.ordinarySceneUnchanged};',
  refresh: 'UnityEditor.AssetDatabase.Refresh(); return "Art Lab refresh requested";',
  verify: 'Orionis.Editor.GameActionPreviewBuilder.Build(); return "Focused game action preview built";',
  open: 'if(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) throw new System.Exception("Stop Art Lab Play first"); Orionis.Editor.GameActionPreviewBuilder.Open(); return "Focused game action preview opened";',
  play: 'UnityEditor.EditorApplication.isPlaying=true; return "Art Lab Play requested";',
  stop: 'UnityEditor.EditorApplication.isPlaying=false; return "Art Lab Stop requested";',
  capture: 'Orionis.Editor.GameActionPreviewBuilder.Capture(); return "Focused game action render passed";',
  'verify-viewer': 'Orionis.Editor.GameActionPreviewBuilder.Verify(); return "Focused game action checks passed";',
  'build-library': 'Orionis.Editor.ToonSoldiersProofPreview.BuildAndVerify(); return "Legacy library preview built";',
  'open-library': 'Orionis.Editor.ToonSoldiersProofPreview.Open(); return "Legacy library preview opened";',
  'verify-library': 'Orionis.Editor.ToonSoldiersProofPreview.VerifyViewer(); return "Legacy library checks passed";',
  'build-actions': 'Orionis.Editor.GameActionPreviewBuilder.Build(); return "Focused game action preview built";',
  'open-actions': 'Orionis.Editor.GameActionPreviewBuilder.Open(); return "Focused game action preview opened";',
  'verify-actions': 'Orionis.Editor.GameActionPreviewBuilder.Verify(); return "Focused game action checks passed";',
  'verify-parts': 'Orionis.Editor.CharacterPartsBuilder.Verify(); return "Character parts checks passed";',
  'verify-candidates': 'Orionis.Editor.GeneratedCharacterCandidateBuilder.Verify(); return "Generated character candidate checks passed";',
  'verify-rigged-pilot': 'Orionis.Editor.RiggedCharacterCandidateBuilder.Verify(); return "Shared-rig body proof passed";',
  'verify-modular': 'Orionis.Editor.RiggedCharacterCandidateBuilder.VerifyModular(); return "All fitted modular parts and mixed selections checked";',
  'review-necks': 'Orionis.Editor.RiggedCharacterCandidateBuilder.ReviewNeckInterfaces(); return "Side neck comparisons captured against native baseline";',
  'build-personnel': 'Orionis.Editor.CharacterAppearanceBuilder.Build(); return "Personnel appearance library built";',
  'build-skin-pilot': 'Orionis.Editor.CharacterAppearanceBuilder.BuildSkinPilot(); return "Original and generated skin pilot prepared";',
  'verify-skin-pilot': 'return Orionis.Editor.PersonnelAppearanceWindow.VerifySkinColors();',
  'verify-skin-bodies': 'return Orionis.Editor.PersonnelAppearanceWindow.VerifySkinColors(true);',
  'verify-skin-heads': 'return Orionis.Editor.PersonnelAppearanceWindow.VerifySkinColors(false,true);',
  'inspect-skin-materials': 'var lib=Orionis.CharacterArt.CharacterAppearanceLibrary.Load();var rows=new System.Collections.Generic.List<object>();foreach(var id in new[]{"TS_Head_00_unequipped","TS_Body_07_unequipped","Generated_Head_01_Female","Generated_Body_01_Light_Field_Technician"}){var materials=lib.Materials(lib.Find(id),id.StartsWith("TS_")?"blue":"","#3B4C57FF","#8D5B3CFF");foreach(var material in materials){rows.Add(new{id,shader=material.shader.name,applySkin=material.GetFloat("_ApplySkin"),skin=material.GetColor("_SkinColor").ToString(),reference=material.GetColor("_SkinReference").ToString(),mask=material.GetTexture("_SkinMask").name});UnityEngine.Object.DestroyImmediate(material);}}return rows;',
  'open-personnel': 'Orionis.Editor.PersonnelAppearanceWindow.Open(); return "Personnel and NPC appearance window opened";',
  'open-personnel-source': 'Orionis.Editor.PersonnelAppearanceWindow.OpenOriginalPortrait('+JSON.stringify(jobId??'unit-1')+'); return "Original simulator portrait source opened";',
  'verify-personnel': 'return Orionis.Editor.PersonnelAppearanceChecks.Verify();',
  'inspect-neck-weights': 'var view=UnityEngine.Object.FindFirstObjectByType<Orionis.ArtLab.GameActionPreview>(); view.SelectAction(System.Array.FindIndex(view.actions,a=>a.label=="Crouch · ready")); var result=new System.Collections.Generic.List<object>(); foreach(var name in new[]{"TS_Head_00_unequipped","Generated_Head_01_Female"}){var skin=view.sourceRenderers.OfType<UnityEngine.SkinnedMeshRenderer>().Single(r=>r.name==name);view.headName=name;view.Sample(.6f);var rest=skin.sharedMesh.vertices;var weights=skin.sharedMesh.boneWeights;System.Func<int,object> point=i=>{var w=weights[i];return new{p=rest[i].ToString("F4"),weights=new[]{skin.bones[w.boneIndex0].name+":"+w.weight0,skin.bones[w.boneIndex1].name+":"+w.weight1}};};var baked=new UnityEngine.Mesh();skin.BakeMesh(baked);var posed=baked.vertices;var t=skin.sharedMesh.triangles;var edges=System.Linq.Enumerable.Range(0,t.Length).Select(i=>new{a=t[i],b=t[i/3*3+(i%3+1)%3]}).Where(e=>UnityEngine.Vector3.Distance(rest[e.a],rest[e.b])>.003f).Select(e=>new{e.a,e.b,ratio=UnityEngine.Vector3.Distance(posed[e.a],posed[e.b])/UnityEngine.Vector3.Distance(rest[e.a],rest[e.b])}).OrderByDescending(e=>e.ratio).Take(5).Select(e=>new{e.ratio,A=point(e.a),B=point(e.b)}).ToArray();result.Add(new{name,edges,native=name.StartsWith("TS_")?System.Linq.Enumerable.Range(0,rest.Length).Where(i=>rest[i].y<2.32f&&rest[i].z<.14f).Select(point).ToArray():null});UnityEngine.Object.DestroyImmediate(baked);}return result;',
  'inspect-native-coat': 'var view=UnityEngine.Object.FindFirstObjectByType<Orionis.ArtLab.GameActionPreview>(); var skin=view.sourceRenderers.OfType<UnityEngine.SkinnedMeshRenderer>().Single(r=>r.name=="TS_Body_09_general"); var rest=skin.sharedMesh.vertices; var t=skin.sharedMesh.triangles; var result=new System.Collections.Generic.List<object>(); foreach(var label in new[]{"Walk · unarmed","Crouch · ready","Hammer · work","Conversation"}){view.SelectAction(System.Array.FindIndex(view.actions,a=>a.label==label));view.bodyName=skin.name; var ratios=new System.Collections.Generic.List<float>(); foreach(var time in new[]{0f,.2f,.4f,.6f,.8f}){view.Sample(time);var baked=new UnityEngine.Mesh();skin.BakeMesh(baked);var v=baked.vertices;for(int i=0;i<t.Length;i++){int a=t[i],b=t[i/3*3+(i%3+1)%3];float d=UnityEngine.Vector3.Distance(rest[a],rest[b]);if(d>.003f)ratios.Add(UnityEngine.Vector3.Distance(v[a],v[b])/d);}UnityEngine.Object.DestroyImmediate(baked);}ratios.Sort();result.Add(new{label,max=ratios.Last(),p999=ratios[(int)((ratios.Count-1)*.999f)]});}return result;',
  'inspect-envoy': 'var view=UnityEngine.Object.FindFirstObjectByType<Orionis.ArtLab.GameActionPreview>(); var skin=view.sourceRenderers.OfType<UnityEngine.SkinnedMeshRenderer>().Single(r=>r.name.Contains("Senior_Diplomatic_Envoy")); view.SelectAction(System.Array.FindIndex(view.actions,a=>a.label=="Hammer · work")); view.bodyName=skin.name; view.Sample(.4f); var baked=new UnityEngine.Mesh(); skin.BakeMesh(baked); var rest=skin.sharedMesh.vertices; var posed=baked.vertices; var t=skin.sharedMesh.triangles; var weights=skin.sharedMesh.boneWeights; System.Func<int,string> describe=i=>{var w=weights[i]; return skin.bones[w.boneIndex0].name+":"+w.weight0+","+skin.bones[w.boneIndex1].name+":"+w.weight1+","+skin.bones[w.boneIndex2].name+":"+w.weight2+","+skin.bones[w.boneIndex3].name+":"+w.weight3;}; var edges=System.Linq.Enumerable.Range(0,t.Length).Select(i=>new {a=t[i],b=t[i/3*3+(i%3+1)%3]}).Where(e=>UnityEngine.Vector3.Distance(rest[e.a],rest[e.b])>.003f).Select(e=>new {e.a,e.b,ratio=UnityEngine.Vector3.Distance(posed[e.a],posed[e.b])/UnityEngine.Vector3.Distance(rest[e.a],rest[e.b])}).OrderByDescending(e=>e.ratio).Take(8).Select(e=>new {e.ratio,A=rest[e.a].ToString("F3"),B=rest[e.b].ToString("F3"),weightsA=describe(e.a),weightsB=describe(e.b)}).ToArray(); UnityEngine.Object.DestroyImmediate(baked); return edges;',
  'show-rigged-pilot': 'var view=UnityEngine.Object.FindFirstObjectByType<Orionis.ArtLab.GameActionPreview>(); view.SelectProfession(1); view.parts.open=true; view.parts.SelectBody(System.Array.IndexOf(view.parts.bodies,Orionis.Editor.RiggedCharacterCandidateBuilder.BodyName)); view.headName="TS_Head_00_unequipped"; view.SetView(15,15); view.Sample(.35f); return "Fitted technician body shown on shared skeleton";',
  'show-candidates': 'var view=UnityEngine.Object.FindFirstObjectByType<Orionis.ArtLab.GameActionPreview>(); if(!UnityEditor.EditorApplication.isPlaying||view==null) throw new System.Exception("Play the character lab first"); view.parts.open=true; view.parts.SelectCandidateHead(1); view.parts.SelectCandidateBody(1); view.SetView(10,0); view.Sample(.35f); return "Candidate pair 01 shown in existing parts panel";',
  'verify-dialogue': 'Orionis.Editor.AdditionalAnimationReview.Verify(); return "New-pack motion checks passed";',
}[command];
if (!['status', 'job'].includes(command) && !code) throw new Error('Use status, refresh, verify, verify-viewer, open, play, stop, capture, export-head-references, or job <id>.');
if (command === 'job' && !/^[a-f0-9]{32}$/i.test(jobId ?? '')) throw new Error('Provide the verification job ID.');
const endpoint = command === 'status' ? '/api/editor_status'
  : command === 'job' ? `/api/job?id=${encodeURIComponent(jobId)}` : '/api/exec';
const response = await fetch(`http://127.0.0.1:${descriptor.port}${endpoint}`, {
  method: code ? 'POST' : 'GET',
  headers: { Authorization: `Bearer ${descriptor.evalToken}`, 'Content-Type': 'application/json' },
  ...(code ? { body: JSON.stringify({ command: 'eval', job: command.startsWith('verify')||command.startsWith('build'), parameters: { code, timeout: 60000 } }) } : {}),
  signal: AbortSignal.timeout(65000),
});
const result = await response.json();
console.log(JSON.stringify(result, null, 2));
if (!response.ok || result.success === false || result.result?.success === false) process.exitCode = 1;
