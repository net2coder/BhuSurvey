// Verify local design-reference routes and shared CSS without requiring a browser.
import { readFileSync, existsSync } from 'node:fs';
import { resolve, dirname, relative, sep } from 'node:path';
import { fileURLToPath } from 'node:url';
import { createHash } from 'node:crypto';
import assert from 'node:assert/strict';

const root=resolve(dirname(fileURLToPath(import.meta.url)), '../src/BhuSurvey.Android/Assets');
const catalog=JSON.parse(readFileSync(resolve(root,'design/catalog.json'),'utf8'));
const checked=new Set();
function localFile(owner,url) {
  const file=resolve(dirname(owner),decodeURIComponent(url.split(/[?#]/)[0]));
  const name=relative(root,file);
  assert(!name.startsWith('..'+sep)&&name!=='..',`Asset leaves local root: ${url}`);
  assert(existsSync(file),`Missing local asset: ${name}`);
  return file;
}
function expandCss(file,stack=[]) {
  assert(!stack.includes(file),'Cyclic CSS import');
  checked.add(file);
  const source=readFileSync(file,'utf8');
  for(const [,url] of source.matchAll(/url\(["']?([^"')]+)["']?\)/g))
    if(!url.startsWith('data:')) localFile(file,url);
  return source.replace(/@import url\("([^"]+)"\);\n/g,(_,url)=>expandCss(localFile(file,url),[...stack,file]));
}
let pages=0;
for(const theme of ['design','design-dark']) for(const {Id} of catalog) {
  const file=resolve(root,theme,Id+'.html'), html=readFileSync(file,'utf8');
  for(const [,url] of html.matchAll(/(?:href|src)="([^"]+)"/g)) {
    if(/^(?:#|data:|bhu-preview:|https?:|mailto:)/.test(url)) continue;
    const asset=localFile(file,url);
    if(asset.endsWith('.css')) expandCss(asset);
  }
  pages++;
}
// Optional pre-cleanup hashes prove expanded CSS is byte-identical, including
// cascade order, declarations, comments, fonts, and media rules.
if(process.argv[2]) {
  const {proof}=JSON.parse(readFileSync(process.argv[2],'utf8'));
  for(const {file,sha256} of proof)
    assert.equal(createHash('sha256').update(expandCss(resolve(root,file))).digest('hex'),sha256,file);
  console.log(`PASS: ${proof.length} expanded stylesheets match their pre-cleanup SHA-256.`);
}
console.log(`PASS: ${pages} light/dark reference routes and ${checked.size} CSS files resolve locally.`);
