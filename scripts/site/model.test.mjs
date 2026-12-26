import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { buildModel,parseHistory,safeAsset,escapeHtml,repoUrl } from './model.mjs';
const root=new URL('../../',import.meta.url);
const read=p=>readFileSync(new URL(p,root),'utf8');
const actualProject=read('src/BhuSurvey.Android/BhuSurvey.Android.csproj');
const inputs={project:actualProject.replace(/<ApplicationDisplayVersion>[^<]+/, '<ApplicationDisplayVersion>1.8.1').replace(/<ApplicationVersion>[^<]+/,'<ApplicationVersion>23'),readme:read('README.md'),report:read('TEST-RESULTS.md'),tags:['v1.8.1','v1.8.0'],commit:'a'.repeat(40),now:'2026-12-26T00:00:00Z'};
const asset={name:'BhuSurvey-1.8.1-Release.apk',state:'uploaded',size:58503347,browser_download_url:`${repoUrl}/releases/download/v1.8.1/BhuSurvey-1.8.1-Release.apk`};
test('real repository notes produce current build and historical entries',()=>{
  const data=buildModel(inputs);
  assert.equal(data.version,'1.8.1');assert.equal(data.build,23);assert.equal(data.current.tests,276);
  assert.ok(data.history.length>=8);assert.ok(data.history.some(r=>r.version==='1.4.1'));
  assert.equal(data.history.find(r=>r.version==='1.7.0').tag,null);assert.equal(data.current.apk,null);
});
test('the current project version has corresponding notes as the repository evolves',()=>{
  const data=buildModel({...inputs,project:actualProject});
  assert.equal(data.version,actualProject.match(/<ApplicationDisplayVersion>([^<]+)/)[1]);
  assert.equal(data.current.version,data.version);
});
test('only published, completed assets from this repository are downloadable',()=>{
  const draft={tag_name:'v1.8.1',draft:true,prerelease:true,assets:[asset]};
  assert.equal(buildModel({...inputs,releases:[draft]}).current.apk,null);
  assert.equal(buildModel({...inputs,releases:[{...draft,draft:false}]}).current.apk.bytes,58503347);
  assert.equal(safeAsset({...asset,browser_download_url:'https://example.com/app.apk'},'v1.8.1','.apk'),null);
  assert.equal(safeAsset({...asset,state:'new'},'v1.8.1','.apk'),null);
});
test('unknown versions do not silently receive stale release information',()=>{
  assert.throws(()=>buildModel({...inputs,project:inputs.project.replace('1.8.1','9.9.9')}),/No validation/);
});
test('content is escaped and historical non-version sections are excluded',()=>{
  assert.equal(escapeHtml('<script>"&'), '&lt;script&gt;&quot;&amp;');
  assert.equal(parseHistory('# Historical performance\ntext').length,0);
  assert.equal(parseHistory('# BhuSurvey 2.0.0 — <script> — 1 January 2027\n\nVersion 2.0.0 adds **tools**.')[0].title,'<script>');
});
