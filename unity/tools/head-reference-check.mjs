// Read-only verification of the exported reference package and preserved sources.
import { readFileSync, existsSync, readdirSync } from 'node:fs';
import { createHash } from 'node:crypto';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';
const root = fileURLToPath(new URL('../../', import.meta.url));
const output = resolve(root, 'artwork/toon-soldiers-generated-reference');
const project = resolve(root, 'unity/OrionisArtLab');
const report = JSON.parse(readFileSync(resolve(output, 'manifest/reference-manifest.json'), 'utf8'));
const require = (value, message) => { if (!value) throw Error(message); };
const near = (a, b) => Math.abs(a - b) < .0001;
const hash = bytes => createHash('sha256').update(bytes).digest('hex');
require(report.passed && report.sourceFilesUnchanged && report.sourceMaterialsUnchanged && report.ordinarySceneUnchanged, 'Exporter preservation checks failed');
require(report.captures.length === 15 && new Set(report.captures.map(c => c.file)).size === 15, 'Expected fifteen unique captures');
const expectedDirections = { front: [0, 0, 1], side: [1, 0, 0], 'three-quarter': [Math.SQRT1_2, 0, Math.SQRT1_2] };
const files = new Set();
for (const capture of report.captures) {
  const bytes = readFileSync(resolve(output, capture.file));
  require(bytes.subarray(0, 8).equals(Buffer.from([137, 80, 78, 71, 13, 10, 26, 10])), 'Invalid PNG: ' + capture.file);
  require(bytes.readUInt32BE(16) === 2048 && bytes.readUInt32BE(20) === 2048, 'Incorrect PNG dimensions');
  require(capture.orthographic && capture.passed && capture.foregroundFraction > .008, 'Invalid capture metadata');
  require(['x', 'y', 'z'].every((axis, i) => near(capture.directionFromTarget[axis], expectedDirections[capture.angle][i])), 'Incorrect named camera direction');
  files.add(hash(bytes));
}
require(files.size === 15, 'Unexpected identical images');
for (const category of ['head', 'body', 'assembled']) {
  const captures = report.captures.filter(c => c.category === category);
  require(captures.length === 3 && new Set(captures.map(c => c.angle)).size === 3, 'Missing category views');
  require(captures.every(c => near(c.orthographicSize, captures[0].orthographicSize) && ['x', 'y', 'z'].every(axis => near(c.target[axis], captures[0].target[axis]))), 'Category framing varies');
}
for (const part of report.parts) {
  require(['x', 'y', 'z'].every(axis => near(part.localPosition[axis], 0) && near(part.localScale[axis], 1)), 'Imported part placement/scale changed');
  if (part.name.startsWith('TS_Head_')) require(part.bones.length === 2 && part.bones.some(b => b.endsWith('/Bip001 Head')) && part.bones.some(b => b.endsWith('/Bip001 Spine')), 'Unexpected head skinning');
}
const packageLock = JSON.parse(readFileSync(resolve(project, 'Packages/packages-lock.json'), 'utf8'));
for (const source of report.sourceFiles) {
  let candidates = [resolve(project, source.path)];
  if (source.path.startsWith('Packages/') && !existsSync(candidates[0])) {
    const [, name, ...parts] = source.path.split('/');
    const cache = resolve(project, 'Library/PackageCache');
    const version = packageLock.dependencies[name]?.version;
    candidates = readdirSync(cache).filter(dir => dir.startsWith(name + '@'))
      .filter(dir => JSON.parse(readFileSync(resolve(cache, dir, 'package.json'), 'utf8')).version === version)
      .map(dir => resolve(cache, dir, ...parts));
  }
  require(candidates.some(file => existsSync(file) && hash(readFileSync(file)) === source.sha256), 'Source file changed: ' + source.path);
}
console.log(JSON.stringify({ passed: true, images: 15, resolution: '2048x2048', distinctImages: files.size, preservedSourceFiles: report.sourceFiles.length, fixedCategoryFraming: true }));
