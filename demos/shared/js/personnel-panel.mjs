import {portraitBustSvg,accessorySlots,accessorySlot,accessoriesBySlot} from '../portraits/portrait-bust.mjs?v=personnel-20260925-2';
import accessoryCatalog from '../data/accessories.json' with {type:'json'};
const ACC_BY_ID=accessoryCatalog.accessories;
const esc=s=>String(s??'').replace(/[&<>"']/g,c=>'&#'+c.charCodeAt(0)+';');
// Shared staffing identity panel; each simulator supplies its own actions below it.
export function personnelPanel(unit,{profession,branch}={}){
  const appearance=unit.portrait?.appearance||{};
  const slotAccessories=accessoriesBySlot(appearance,ACC_BY_ID);
  const selected={};
  for(const slot of accessorySlots){selected[slot]=slotAccessories[slot]||'';}
  let html=`<div class=\"personnel-panel class-chip\"><div class=\"portrait\">${portraitBustSvg(appearance)}</div><div class=\"class-copy\"><div class=\"class-name\">${esc(unit.name)}</div><div class=\"class-short profession\">${esc(profession)}</div><div class=\"class-meta branch-label\">${esc(branch??'Base path')}</div><label class=\"personnel-favorite\"><input type=\"checkbox\" data-field=\"favorite\" ${unit.favorite?'checked':''}> Favorite</label></div>`;
  const slotLabels={'Hair':'Hair','Eyewear':'Eyewear','Facial hair':'Facial hair','Headgear':'Headgear','Comms':'Comms','Face gear':'Face gear','Headband':'Headband'};
  html+=`<div class=\"accessory-slots\">`;
  for(const slot of accessorySlots){
    const accId=selected[slot]||'';
    const accLabel=accId?ACC_BY_ID[accId]?.label||slot: 'None';
    html+=`<label class=\"accessory-slot\"><input type=\"checkbox\" data-slot=\"${slot}\" ${accId?'checked':''}> ${slotLabels[slot]}: ${accLabel}</label>`;
  }
  html+=`</div></div>`;
  return html;
}
