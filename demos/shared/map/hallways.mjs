// Lab geometry only. No gameplay locks, discovery rules or transit archetypes.
const key = c => c.x + ',' + c.y;
const line = (a, b) => {
  const cells = [{...a}]; let {x, y} = a;
  while (x !== b.x) { x += Math.sign(b.x - x); cells.push({x, y}); }
  while (y !== b.y) { y += Math.sign(b.y - y); cells.push({x, y}); }
  return cells;
};
const rect = r => Array.from({length: r.height}, (_, y) => Array.from({length: r.width}, (_, x) => ({x: r.x + x, y: r.y + y}))).flat();

export function hallwayLayout(request, ordered, random) {
  const w = Math.max(...ordered.map(s => s.width)), h = Math.max(...ordered.map(s => s.height));
  const rows = Math.ceil((ordered.length - 1) / 2), middle = w + 7, right = 2 * w + 11;
  const entry = {x: middle - Math.floor(ordered[0].width / 2), y: 4 + rows * (h + 3), width: ordered[0].width, height: ordered[0].height};
  const map = {width: right + 4, height: entry.y + entry.height + 2};
  if (map.width > request.maxWidth || map.height > request.maxHeight) return null;
  const placements = [{stageId: ordered[0].stageId, room: entry}];
  const cells = [new Map(rect(entry).map(c => [key(c), c]))], ordinary = new Map(), mainPath = [];
  const addHall = path => { for (const c of path) { ordinary.set(key(c), c); cells[0].set(key(c), c); } };
  let previous = {x: middle, y: entry.y - 1};
  for (let row = rows - 1; row >= 0; row--) {
    const x = middle + Math.floor(random() * 3) - 1, y = 3 + row * (h + 3);
    const bend = {x: previous.x, y: y + h + 1}, next = {x, y: y + h + 1}, top = {x, y};
    for (const target of [bend, next, top]) {
      const segment = line(previous, target); addHall(segment); mainPath.push(...segment); previous = target;
    }
    for (let side = 0; side < 2; side++) {
      const index = 1 + row * 2 + side;
      if (index >= ordered.length) continue;
      const s = ordered[index], room = {x: side ? right - s.width : 3, y, width: s.width, height: s.height};
      placements[index] = {stageId: s.stageId, room}; cells[index] = new Map(rect(room).map(c => [key(c), c]));
      const cy = y + Math.floor(s.height / 2), end = {x: side ? room.x - 1 : room.x + room.width, y: cy};
      addHall(line({x, y: cy}, end));
    }
  }
  const transitions = [], anchors = [], blockedDoorIds = [], hiddenPassages = [];
  const connect = (a, b, fromCell, toCell) => {
    const dx = toCell.x - fromCell.x, dy = toCell.y - fromCell.y;
    const dir = dx === 1 ? ['EAST', 'WEST'] : dx === -1 ? ['WEST', 'EAST'] : dy === 1 ? ['SOUTH', 'NORTH'] : ['NORTH', 'SOUTH'];
    const transitionId = 'generated-link-' + (transitions.length + 1);
    transitions.push({transitionId, fromStageId: ordered[a].stageId, toStageId: ordered[b].stageId, directionFrom: dir[0], directionTo: dir[1]});
    anchors.push({transitionId, fromCell, toCell}); return transitionId;
  };
  for (let i = 1; i < ordered.length; i++) {
    const r = placements[i].room, side = (i - 1) % 2;
    const to = {x: side ? r.x : r.x + r.width - 1, y: r.y + Math.floor(r.height / 2)};
    connect(0, i, {x: to.x + (side ? -1 : 1), y: to.y}, to);
  }
  // Outer-side routes stay in separate space from all main/branch hall cells.
  // One bypass also isolates its destination by blocking the ordinary door.
  for (let side = 0; side < 2; side++) {
    const a = 1 + side, b = a + 2;
    if (b >= ordered.length) continue;
    const ar = placements[a].room, br = placements[b].room, outside = side ? right + 1 : 1;
    const start = {x: side ? ar.x + ar.width - 1 : ar.x, y: ar.y + Math.floor(ar.height / 2)};
    const end = {x: side ? br.x + br.width - 1 : br.x, y: br.y + Math.floor(br.height / 2)};
    const path = [start];
    for (const target of [{x: outside, y: start.y}, {x: outside, y: end.y}, end]) path.push(...line(path.at(-1), target).slice(1));
    for (const c of path.slice(1, -1)) cells[a].set(key(c), c);
    const transitionId = connect(a, b, path.at(-2), end);
    hiddenPassages.push({transitionId, cells: path, purpose: side ? 'SHORTCUT' : 'ONLY_ACCESS'});
    if (!side) blockedDoorIds.push(transitions[b - 1].transitionId);
  }
  const junctions = [...ordinary.values()].filter(c => [[1,0],[-1,0],[0,1],[0,-1]].filter(([x,y]) => ordinary.has(key({x:c.x+x,y:c.y+y}))).length >= 3);
  return {map, placements, transitions, anchors,
    stages: ordered.map((s, i) => ({stageId:s.stageId, archetypeId:s.archetypeId, playerLabel:s.label ?? s.stageId, cells:[...cells[i].values()].sort((a,b) => a.y-b.y || a.x-b.x)})),
    hallways: {ordinaryCells:[...ordinary.values()], mainPath, junctions, hiddenPassages, blockedDoorIds}};
}

export function validateHallways(result) {
  const h = result.trace?.hallways;
  if (!h) return result.request?.pattern === 'HALLWAY' ? ['Missing hallway geometry.'] : [];
  const errors = [], stages = new Map(result.document.stages.map(s => [s.stageId, new Set(s.cells.map(key))]));
  const ordinary = new Set(h.ordinaryCells.map(key)), hidden = new Set(), links = new Map(result.document.transitions.map(e => [e.transitionId,e]));
  const blocked = new Set(h.blockedDoorIds), concealed = new Set(h.hiddenPassages.map(p => p.transitionId));
  const entry = result.request.entryStageId;
  const visit = includeHidden => {
    const reached = new Set([entry]), queue = [entry];
    for (const id of queue) for (const edge of links.values()) {
      if (blocked.has(edge.transitionId) || !includeHidden && concealed.has(edge.transitionId)) continue;
      const next = edge.fromStageId === id ? edge.toStageId : edge.toStageId === id ? edge.fromStageId : null;
      if (next && !reached.has(next)) { reached.add(next); queue.push(next); }
    }
    return reached;
  };
  const normalReach = visit(false), allReach = visit(true);
  const entryCells = stages.get(entry);
  for (const c of h.ordinaryCells) if (!entryCells?.has(key(c))) errors.push('Ordinary corridor has no physical footprint.');
  for (let i=0;i<h.mainPath.length;i++) {
    const c=h.mainPath[i], prev=h.mainPath[i-1];
    if (!ordinary.has(key(c)) || prev && Math.abs(c.x-prev.x)+Math.abs(c.y-prev.y)>1) errors.push('Invalid main hallway path.');
  }
  for (const passage of h.hiddenPassages) {
    const edge = links.get(passage.transitionId), path=passage.cells;
    if (!edge || path.length<3) { errors.push('Invalid hidden passage.'); continue; }
    const from=stages.get(edge.fromStageId), to=stages.get(edge.toStageId);
    if (!from?.has(key(path[0])) || !to?.has(key(path.at(-1)))) errors.push('Hidden passage endpoint is outside its room.');
    if (ordinary.has(key(path[0]))) errors.push('Hidden passage crosses an ordinary hallway.');
    const anchor=result.document.mapPresentation.doorAnchors.find(a=>a.transitionId===edge.transitionId);
    if (!anchor || key(anchor.fromCell)!==key(path.at(-2)) || key(anchor.toCell)!==key(path.at(-1))) errors.push('Hidden passage does not meet its door.');
    for (let i=1;i<path.length;i++) {
      const c=path[i],prev=path[i-1];
      if (Math.abs(c.x-prev.x)+Math.abs(c.y-prev.y)!==1) errors.push('Disconnected hidden passage.');
      if (ordinary.has(key(c))) errors.push('Hidden passage crosses an ordinary hallway.');
      if (i<path.length-1) {
        if (!from?.has(key(c)) || hidden.has(key(c))) errors.push('Invalid or intersecting hidden footprint.');
        hidden.add(key(c));
        for (const p of result.trace.placements) if (p.stageId!==edge.fromStageId && p.stageId!==edge.toStageId && c.x>=p.room.x && c.x<p.room.x+p.room.width && c.y>=p.room.y && c.y<p.room.y+p.room.height) errors.push('Hidden passage crosses another room.');
      }
    }
  }
  for (const id of blocked) {
    const edge=links.get(id), target=edge?.toStageId;
    if (!edge || concealed.has(id) || !allReach.has(target) || normalReach.has(target) || !h.hiddenPassages.some(p=>links.get(p.transitionId)?.toStageId===target)) errors.push('Blocked room lacks a valid hidden-only entrance.');
  }
  if ([...stages.keys()].some(id=>!allReach.has(id))) errors.push('Stage unreachable with blocked doors closed.');
  return errors;
}
