// Independent glTF-level validation: resolve joints/inverse-bind matrices rather
// than applying the mesh node transform alone to a skinned POSITION accessor.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const folder = fileURLToPath(new URL('../', import.meta.url));
const data = fs.readFileSync(path.join(folder, 'toon-soldiers-base-body-reference.glb'));
const jsonSize = data.readUInt32LE(12), gltf = JSON.parse(data.subarray(20, 20 + jsonSize));
const bin = data.subarray(28 + jsonSize);
const require = (condition, message) => { if (!condition) throw Error(message); };
const identity = () => [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1];
const multiply = (a, b) => Array.from({ length: 16 }, (_, i) => {
  const row = i % 4, col = Math.floor(i / 4); let sum = 0;
  for (let k = 0; k < 4; k++) sum += a[k * 4 + row] * b[col * 4 + k]; return sum;
});
function local(node) {
  if (node.matrix) return node.matrix;
  const [x, y, z, w] = node.rotation ?? [0, 0, 0, 1], scale = node.scale ?? [1, 1, 1], translation = node.translation ?? [0, 0, 0];
  const matrix = [1 - 2 * (y * y + z * z), 2 * (x * y + z * w), 2 * (x * z - y * w), 0,
    2 * (x * y - z * w), 1 - 2 * (x * x + z * z), 2 * (y * z + x * w), 0,
    2 * (x * z + y * w), 2 * (y * z - x * w), 1 - 2 * (x * x + y * y), 0, ...translation, 1];
  for (let c = 0; c < 3; c++) for (let r = 0; r < 3; r++) matrix[c * 4 + r] *= scale[c]; return matrix;
}
const parents = new Map(); gltf.nodes.forEach((n, i) => (n.children ?? []).forEach(child => parents.set(child, i)));
const world = i => parents.has(i) ? multiply(world(parents.get(i)), local(gltf.nodes[i])) : local(gltf.nodes[i]);
function accessor(index) {
  const a = gltf.accessors[index], view = gltf.bufferViews[a.bufferView];
  const components = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4, MAT4: 16 }[a.type];
  const bytes = { 5121: 1, 5123: 2, 5125: 4, 5126: 4 }[a.componentType];
  require(components && bytes && !a.sparse, 'Unsupported accessor');
  return Array.from({ length: a.count }, (_, i) => Array.from({ length: components }, (_, component) => {
    const offset = (view.byteOffset ?? 0) + (a.byteOffset ?? 0) + i * (view.byteStride ?? components * bytes) + component * bytes;
    return a.componentType === 5126 ? bin.readFloatLE(offset) : a.componentType === 5123 ? bin.readUInt16LE(offset) : a.componentType === 5121 ? bin[offset] : bin.readUInt32LE(offset);
  }));
}
require(gltf.meshes.length === 1 && gltf.skins.length === 1, 'Expected one body mesh and one skin');
require(!gltf.animations?.length && !gltf.cameras?.length, 'Unexpected animation/camera');
const node = gltf.nodes.find(n => n.mesh !== undefined), primitive = gltf.meshes[node.mesh].primitives[0];
const positions = accessor(primitive.attributes.POSITION), joints = accessor(primitive.attributes.JOINTS_0), weights = accessor(primitive.attributes.WEIGHTS_0);
const skin = gltf.skins[node.skin], bind = accessor(skin.inverseBindMatrices), matrices = skin.joints.map((joint, i) => multiply(world(joint), bind[i]));
const lo = [Infinity, Infinity, Infinity], hi = [-Infinity, -Infinity, -Infinity];
for (let i = 0; i < positions.length; i++) {
  const p = positions[i], point = [0, 0, 0];
  for (let influence = 0; influence < 4; influence++) {
    const m = matrices[joints[i][influence]], weight = weights[i][influence];
    for (let r = 0; r < 3; r++) point[r] += weight * (m[r] * p[0] + m[4 + r] * p[1] + m[8 + r] * p[2] + m[12 + r]);
  }
  point.forEach((value, axis) => { lo[axis] = Math.min(lo[axis], value); hi[axis] = Math.max(hi[axis], value); });
}
const manifest = JSON.parse(fs.readFileSync(path.join(folder, 'manifest.json')));
const expectedLo = [manifest.minimum_blender[0], manifest.minimum_blender[2], -manifest.maximum_blender[1]];
const expectedHi = [manifest.maximum_blender[0], manifest.maximum_blender[2], -manifest.minimum_blender[1]];
const error = Math.max(...lo.map((x, i) => Math.abs(x - expectedLo[i])), ...hi.map((x, i) => Math.abs(x - expectedHi[i])));
require(error < .00001, 'External Y-up skin-space bounds mismatch: ' + JSON.stringify({ lo, hi, expectedLo, expectedHi, error }));
require(accessor(primitive.indices).length === 1644, 'Triangle count changed');
require(skin.joints.length === 23, 'Skeleton joints lost');
require(gltf.images.length === 1 && gltf.images[0].mimeType === 'image/png' && gltf.images[0].bufferView !== undefined, 'Missing embedded PNG');
const report = { passed: true, meshCount: 1, triangles: 548, positionAccessorVertices: positions.length, skinCount: 1, joints: 23,
  animations: 0, gltfYUpSkinnedBounds: { minimum: lo, maximum: hi }, maxExternalBoundsError: error,
  embeddedImageMime: gltf.images[0].mimeType, glbBytes: data.length };
fs.writeFileSync(path.join(folder, 'gltf-structure-validation.json'), JSON.stringify(report, null, 2) + '\n');
console.log(JSON.stringify(report));
