export function validatePropColors(data,ids){
 if(data?.version!==1||!Number.isInteger(data.revision)||data.revision<0||!data.assets||Array.isArray(data.assets)||typeof data.assets!=='object')throw Error('Invalid prop-color document');
 if(Object.keys(data).some(key=>!['version','revision','assets'].includes(key)))throw Error('Unknown prop-color document field');
 for(const [id,choice] of Object.entries(data.assets)){
  if(!ids.includes(id))throw Error('Unknown prop '+id);
  if(!choice||Object.keys(choice).some(key=>!['paint','accent'].includes(key)))throw Error('Unknown color field');
  for(const key of ['paint','accent'])if(typeof choice[key]!=='string'||!/^(#[0-9a-fA-F]{6}([0-9a-fA-F]{2})?)?$/.test(choice[key]))throw Error('Invalid prop color');
 }
 return data;
}
