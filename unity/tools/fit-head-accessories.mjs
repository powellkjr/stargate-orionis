// Authored presentation transforms. Original meshes, UVs, textures and rigs stay intact.
import fs from 'node:fs';
import path from 'node:path';
import {root} from './character-appearance-data.mjs';
const folder=path.join(root,'artwork/head-accessory-art-lab');
const source=JSON.parse(fs.readFileSync(path.join(folder,'fit-source-geometry.json')));
const vector=([x,y,z])=>({x,y,z});
const scalp=[0,2.54,.02],eyes=[0,2.32,.26],jaw=[0,2.27,.25];
// Offset XYZ in meters; scale XYZ about the specified anatomical pivot.
// Screenshot pass: item yaw/roll aligns cap/ear cutouts, not outer-volume centers.
// Beards shorten the back-to-front span independently of chin height.
const authored=[
 ['accessory-01-short-crop-hair',[0,-.003,.018],[1.02,1.10,1.06],scalp],
 ['accessory-02-swept-hair',[.008,-.016,.018],[1.01,1.09,1.0],scalp,[0,6,7]],
 ['accessory-03-bob-hair',[0,-.012,.022],[1.01,1.04,1.04],scalp,[0,-8,0]],
 ['accessory-04-braid-hair',[.025,-.020,.065],[1.02,1.08,1.06],scalp,[0,12,0]],
 ['accessory-05-curly-hair',[0,-.009,.018],[1,1.04,1.02],scalp],
 ['accessory-06-bun-hair',[.023,-.018,.018],[1.04,1.12,.92],scalp,[0,8,0]],
 ['accessory-07-ponytail-hair',[.027,-.018,.022],[1.04,1.12,1.05],scalp,[0,8,0]],
 ['accessory-08-close-cropped-hair',[0,-.010,.006],[1.02,1.10,1.08],scalp,[0,-6,8]],
 ['accessory-09-rectangular-glasses',[0,.017,.017],[1,1,.75],eyes],
 ['accessory-10-round-glasses',[0,.014,.015],[1,1,.78],eyes],
 ['accessory-11-sunglasses',[0,.023,.028],[1,1,.78],eyes],
 ['accessory-12-tactical-goggles',[0,.020,.030],[1.02,1,.95],eyes],
 ['accessory-13-lab-safety-visor',[0,.018,.035],[1.02,1,.95],eyes],
 ['accessory-14-goatee',[0,0,.016],[1,.77,.38],jaw],
 ['accessory-15-short-beard',[0,-.011,.025],[1.0,.98,.75],jaw],
 ['accessory-16-full-beard',[0,-.011,.025],[1.0,.98,.80],jaw],
 ['headgear-01-combat-helmet',[0,.005,.015],[1.06,1.26,1.05],scalp],
 ['headgear-02-heavy-tactical-helmet',[0,.010,.005],[1.03,1.14,1],scalp],
 ['headgear-03-recon-helmet',[0,0,.018],[1.06,1.32,1.05],scalp],
 ['headgear-04-security-beret',[0,.015,-.010],[1.03,1.10,1.10],scalp],
 ['headgear-05-single-ear-headset',[0,-.018,-.012],[1.02,1,.62],[0,2.35,.02],[8,0,0]],
 ['headgear-06-dual-ear-headset',[0,-.018,-.010],[1.02,1,.64],[0,2.35,.02],[8,0,0]],
 ['headgear-07-tactical-earpiece',[.010,0,-.015],[1,1,.88],[.17,2.35,.02]],
 ['headgear-08-diplomatic-headset',[0,-.012,0],[1.02,1,.95],[0,2.35,.02]],
 ['headgear-09-engineering-hard-hat',[0,.055,.012],[1.03,1,1.06],scalp],
 ['headgear-10-welding-visor',[0,-.025,.070],[1.03,1.06,1.02],[0,2.35,.02]],
 ['headgear-11-medical-headlamp',[0,-.006,.035],[1.02,1,1.05],[0,2.44,.02]],
 ['headgear-12-scientific-sensor-headset',[0,-.004,.030],[1.02,1,1.05],[0,2.44,.02]],
 ['headgear-13-sensor-helmet',[0,.010,.020],[1.05,1.10,1],scalp],
 ['headgear-14-military-respirator',[0,.005,.025],[1.02,.98,.90],jaw],
 ['headgear-15-tactical-face-shield',[0,0,.080],[1.03,1.10,1],[0,2.35,.02]],
 ['headgear-16-offworld-exploration-helmet',[0,0,.070],[1.03,1.28,1.30],scalp]
];
// Calibrated on a small representative set, then shared by accessory slot.
// Hair uses the cap contact region. Comms height compresses around the ear line
// so moving the microphone up does not lift the headband off the scalp.
const slotCorrections={
 hair:{position:[-.020,-.029,-.040],rotation:[-20,0,0],scale:[1,1,1.12],pivot:scalp},
 eyewear:{position:[-.010,-.012,-.015],rotation:[0,6,0],pivot:[0,2.32,.03]},
 comms:{position:[0,.006,-.015],scale:[1,.85,1],pivot:[0,2.35,.02]},
 headgear:{position:[0,0,.020],rotation:[0,18,0],pivot:[0,2.44,.025]},
 faceGear:{position:[.008,0,.020],pivot:[0,2.35,.025]},
 headband:{position:[0,0,.020],rotation:[0,18,0],pivot:[0,2.44,.025]}
};
const fits=authored.map(([id,position,scale,pivot,rotation=[0,0,0]])=>({id,head:'',field:'',position:vector(position),rotation:vector(rotation),scale:vector(scale),pivot:vector(pivot)}));
if(JSON.stringify(authored.map(x=>x[0]).sort())!==JSON.stringify(source.items.map(x=>x.id).sort()))throw Error('Positioning records must cover every exported accessory exactly once');
const fields=['hair','eyewear','facialHair','headgear','comms','faceGear','headband'];
function envelope(head,part){
 let points=head.vertices.filter(v=>part==='scalp'?v[1]>2.38:part==='jaw'?v[1]>2.11&&v[1]<2.26:true);
 const lo=[0,1,2].map(i=>Math.min(...points.map(v=>v[i]))),hi=[0,1,2].map(i=>Math.max(...points.map(v=>v[i])));
 return {width:hi[0]-lo[0],depth:hi[2]-lo[2],centerX:(lo[0]+hi[0])/2,centerZ:(lo[2]+hi[2])/2,front:hi[2],top:hi[1]};
}
for(const [field,correction] of Object.entries(slotCorrections)){
 fits.push({id:'',head:'',field,position:vector(correction.position),rotation:vector(correction.rotation??[0,0,0]),scale:vector(correction.scale??[1,1,1]),pivot:vector(correction.pivot)});
}
const native=source.heads.find(h=>h.id==='TS_Head_00_unequipped'),clamp=(x,a,b)=>Math.max(a,Math.min(b,x));
for(const head of source.heads.filter(h=>h.id.startsWith('Generated_Head_')))for(const field of fields){
 const group=['hair','headband'].includes(field)?'scalp':field==='facialHair'?'jaw':'whole';
 const baseline=envelope(native,group),target=envelope(head,group);
 const x=clamp(target.width/baseline.width,.94,1.16),z=['eyewear','facialHair'].includes(field)?1:clamp(target.depth/baseline.depth,.94,1.15);
 const offsetZ=['eyewear','facialHair'].includes(field)?target.front-baseline.front:target.centerZ-baseline.centerZ;
 const offsetY=envelope(head,'whole').top-envelope(native,'whole').top;
 fits.push({id:'',head:head.id,field,position:vector([target.centerX-baseline.centerX,offsetY,offsetZ]),rotation:vector([0,0,0]),scale:vector([x,1,z]),pivot:vector([0,2.35,baseline.centerZ])});
}
fs.writeFileSync(path.join(folder,'fit-adjustments.json'),JSON.stringify({version:1,notes:'Per-item positioning plus head-specific envelope adjustment; transform-only working copies. Native helmet-equipped heads use the native reference envelope. Source geometry is not modified.',fits},null,2)+'\n');
const headSlotAdjustments=fits.filter(fit=>fit.head).length;
fs.writeFileSync(path.join(folder,'fit-adjustment-summary.json'),JSON.stringify({items:authored.length,generatedHeads:source.heads.length-1,headSlotAdjustments,slotAdjustments:slotCorrections,geometryChanged:false,adjustments:authored.map(([id,offset,scale,pivot,rotation=[0,0,0]])=>({id,offsetMeters:offset,scale,pivotMeters:pivot,rotationDegrees:rotation}))},null,2)+'\n');
console.log(JSON.stringify({positionedItems:authored.length,headSlotAdjustments,slotAdjustments:Object.keys(slotCorrections).length,sourceGeometryChanged:false}));
