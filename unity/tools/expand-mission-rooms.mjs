// Authored map edit: double area by widening every tile into two adjacent tiles.
// People and furniture retain size; linked work offsets retain their distances.
export function doubleRoomArea(raw,presentation=null){
 const mission=structuredClone(raw),layout=presentation?structuredClone(presentation):null;
 mission.map.width*=2;
 for(const room of mission.stages)room.cells=room.cells.flatMap(c=>[{x:c.x*2,y:c.y},{x:c.x*2+1,y:c.y}]);
 for(const instance of mission.instances)if(instance.mapPosition)instance.mapPosition.x*=2;
 function expand(p){
  const positions=new Map();
  for(const marker of p.markers){const type=p.markerTypes.find(t=>t.id===marker.typeId);if(type?.kind!=='FURNITURE')continue;
   const room=raw.stages.find(r=>r.stageId===marker.stageId);const width=Math.max(...room.cells.map(c=>c.x))-Math.min(...room.cells.map(c=>c.x))+1;
   const angle=marker.facing*Math.PI/180;const extent=(Math.abs(Math.cos(angle))*(marker.width??type.width)+Math.abs(Math.sin(angle))*(marker.depth??type.depth))/2;
   const x=marker.x-extent<.21?marker.x:width-marker.x-extent<.21?width*2-(width-marker.x):marker.x*2;
   positions.set(marker.id,{before:marker.x,after:x});
  }
  for(const marker of p.markers){const linked=positions.get(marker.furnitureMarkerId),own=positions.get(marker.id);marker.x=own?own.after:linked?linked.after+(marker.x-linked.before):marker.x*2;}
  for(const anchor of p.doorAnchors){const t=raw.transitions.find(t=>t.transitionId===anchor.transitionId);anchor.fromCell.x=anchor.fromCell.x*2+(t.directionFrom==='EAST'?1:0);anchor.toCell.x=anchor.toCell.x*2+(t.directionTo==='EAST'?1:0);}
 }
 if(mission.mapPresentation)expand(mission.mapPresentation);
 if(layout)expand(layout);
 return {mission,presentation:layout};
}
