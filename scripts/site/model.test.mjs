import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { buildModel,parseHistory,safeAsset,escapeHtml,repoUrl } from './model.mjs';
import {mergeReleases,latestDownload,historyMarkup,fetchReleases,sourceUrl} from '../../website/releases.mjs';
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

const published=(version,tag=`v${version}`)=>({tag_name:tag,draft:false,prerelease:true,name:`BhuSurvey ${version} · New tools`,published_at:'2026-12-27T00:00:00Z',body:'Offline tools.\n\nBuild: 25\nMin SDK: 26',assets:[{...asset,name:`BhuSurvey-${version}-Release.apk`,browser_download_url:`${repoUrl}/releases/download/${tag}/BhuSurvey-${version}-Release.apk`,digest:'sha256:'+'b'.repeat(64)}]});

test('an unpublished source version never hides the latest downloadable release',()=>{
  const data=buildModel({...inputs,project:actualProject,releases:[published('1.8.1')]});
  assert.equal(data.latest.version,'1.8.1');assert.equal(data.current.apk,null);
});
test('new releases appear without local notes or a site rebuild, ordered numerically',()=>{
  // Freeze the saved snapshot at 1.8.1 even after newer versions gain real notes.
  const items=mergeReleases([buildModel(inputs).current],[published('1.9.1'),published('1.10.0'),published('1.8.1')]);
  assert.equal(latestDownload(items).version,'1.10.0');
  const item=items.find(r=>r.version==='1.10.0');assert.equal(item.title,'New tools');assert.equal(item.build,25);assert.equal(item.minSdk,26);
  assert.equal(item.sha256,'B'.repeat(64));assert.ok(historyMarkup(items).includes('Download v1.10.0'));
});
test('every archived version uses its own APK and matching source',()=>{
  const archive=published('1.4.1','historical-builds');
  archive.assets.push({...asset,name:'BhuSurvey-1.4.1-Source.zip',browser_download_url:`repo`});
  archive.assets[1].browser_download_url=`${repoUrl}/releases/download/historical-builds/BhuSurvey-1.4.1-Source.zip`;
  const item=mergeReleases([], [archive])[0];assert.equal(item.version,'1.4.1');assert.equal(item.tag,null);
  assert.equal(sourceUrl(item),archive.assets[1].browser_download_url);
  assert.ok(item.apk.url.includes('/historical-builds/BhuSurvey-1.4.1-Release.apk'));
});
test('deleted and draft assets disappear after a successful refresh',()=>{
  const old=mergeReleases([], [published('1.9.1')]);assert.ok(old[0].apk);
  assert.equal(mergeReleases(old,[])[0].apk,null);
  assert.equal(mergeReleases(old,[{...published('1.9.1'),draft:true}])[0].sha256,null);
});
test('checksum follows the selected asset, never another version or an old report',()=>{
  const data=buildModel({...inputs,releases:[published('1.8.1')]});assert.equal(data.current.sha256,'B'.repeat(64));
  assert.equal(mergeReleases(data.history,[{...published('1.8.1'),assets:[asset]}]).find(r=>r.version==='1.8.1').sha256,null);
});
test('untrusted release titles and summaries are rendered as text',()=>{
  const item=published('2.0.0');item.name='<img src=x onerror=alert(1)>';item.body='</script><script>alert(1)</script>';
  const html=historyMarkup(mergeReleases([], [item]));assert.ok(!html.includes('<script>'));assert.ok(!html.includes('<img src=x'));assert.ok(html.includes('&lt;script&gt;'));
});
test('assets require exact repository, tag, filename and positive size',()=>{
  assert.equal(safeAsset({...asset,browser_download_url:asset.browser_download_url+'?redirect=1'},'v1.8.1','.apk'),null);
  assert.equal(safeAsset({...asset,size:0},'v1.8.1','.apk'),null);
  assert.equal(safeAsset({...asset,name:'BhuSurvey-9.9.9-Release.apk'},'v1.8.1','.apk'),null);
});
test('release lookup follows pagination instead of silently losing older versions',async()=>{
  const calls=[];const releases=await fetchReleases({fetcher:async url=>{calls.push(url);return {ok:true,json:async()=>calls.length===1?Array.from({length:100},()=>published('1.8.1')):[published('1.4.1')]};}});
  assert.equal(releases.length,101);assert.ok(calls[1].endsWith('&page=2'));
});
test('a failed later page rejects the refresh so the saved snapshot stays intact',async()=>{
  let count=0;await assert.rejects(fetchReleases({fetcher:async()=>++count===1?{ok:true,json:async()=>Array(100).fill(published('1.8.1'))}:{ok:false,status:403}}),/HTTP 403/);
});
