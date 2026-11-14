// Authored forward-salvage contracts; no runtime Recipe or technology invention.
export function validateWorkshopSalvage(data,{items,rooms,resources}){
 if(data?.format!=='orionis-workshop-salvage-1'||!Array.isArray(data.recipes)||!data.recipes.length)throw Error('Invalid Workshop salvage format');
 const ids=new Set(),subjects=new Set(),fields=['id','itemId','roomDefinitionId','profession','minimumTier','toolService','roomService','durationTicks','outputs','consumesWhole'];
 for(const r of data.recipes){
  if(!r||fields.some(k=>!Object.hasOwn(r,k))||Object.keys(r).some(k=>!fields.includes(k))||!r.id||ids.has(r.id)||subjects.has(r.itemId)||!items[r.itemId]?.processCompatibility?.salvage||!rooms.some(x=>x.id===r.roomDefinitionId&&Number.isSafeInteger(x.schema?.function?.slotConfig?.item?.perPhysicalRoom)&&x.schema.function.slotConfig.item.perPhysicalRoom>0&&Number.isSafeInteger(x.schema.function.activeProjectsPerGroup)&&x.schema.function.activeProjectsPerGroup>0)||!['TECHNICIAN','SCIENTIST','SOLDIER','SCOUT','MEDIC','DIPLOMAT'].includes(r.profession)||!Number.isSafeInteger(r.minimumTier)||r.minimumTier<1||r.minimumTier>3||!Number.isSafeInteger(r.durationTicks)||r.durationTicks<1||r.consumesWhole!==true||!(r.toolService===null||typeof r.toolService==='string'&&r.toolService)||r.roomService!==null||!r.outputs||Array.isArray(r.outputs)||!Object.keys(r.outputs).length||Object.entries(r.outputs).some(([key,value])=>!resources.includes(key)||!Number.isSafeInteger(value)||value<=0))throw Error('Invalid authored Workshop salvage Recipe');
  ids.add(r.id);subjects.add(r.itemId);
 }
 return data;
}
