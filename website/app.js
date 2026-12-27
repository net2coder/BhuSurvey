import {fetchReleases,mergeReleases,latestDownload,historyMarkup,downloadMarkup,sourceUrl,sizeLabel,androidLabel} from './releases.mjs';

const root=document.documentElement;
const toggle=document.querySelector('#theme-toggle');
function applyTheme(theme) {
  root.dataset.theme=theme;
  toggle.setAttribute('aria-label',`Switch to ${theme==='dark'?'light':'dark'} theme`);
  toggle.setAttribute('aria-pressed',String(theme==='light'));
}
try {const saved=localStorage.getItem('bhusurvey-site-theme');if(saved==='light'||saved==='dark') applyTheme(saved);} catch {}
toggle.addEventListener('click',()=>{const theme=root.dataset.theme==='dark'?'light':'dark';applyTheme(theme);try{localStorage.setItem('bhusurvey-site-theme',theme);}catch{}});
const search=document.querySelector('#release-search');
function filterReleases() {
  const query=search.value.trim().toLocaleLowerCase();let count=0;
  for(const release of document.querySelectorAll('.release')){release.hidden=!release.dataset.search.includes(query);if(!release.hidden)count++;}
  document.querySelector('#result-count').textContent=`${count} ${count===1?'version':'versions'}`;
  document.querySelector('#no-results').hidden=count!==0;
}
search.addEventListener('input',filterReleases);
document.querySelector('#clear-search').addEventListener('click',()=>{search.value='';filterReleases();search.focus();});
document.querySelector('#selected-notes').addEventListener('click',()=>{search.value='';filterReleases();});

async function refreshReleases() {
  if(busy)return;busy=true;lastAttempt=Date.now();
  const status=document.querySelector('#release-sync'),button=document.querySelector('#refresh-releases');
  button.disabled=true;status.textContent='Checking for new releases…';
  try {
    const releases=await fetchReleases({signal:AbortSignal.timeout(20000)});
    history=mergeReleases(snapshot.history,releases);
    updateOptions();
    document.querySelector('#history').innerHTML=historyMarkup(history);filterReleases();
    if(!userSelected||!history.some(r=>r.version===selected))selected=history.some(r=>r.version===requested)?requested:latestDownload(history).version;
    showVersion(selected);
    const latest=latestDownload(history);document.querySelector('#latest-tests').textContent=latest.tests?`${latest.tests} tests passed`:'See release validation';
    const count=history.filter(r=>r.apk).length;
    status.textContent=`Up to date · ${count} downloadable ${count===1?'version':'versions'}`;
  } catch {
    status.textContent='Live update unavailable. Showing the saved release list; downloads remain available.';
  } finally {busy=false;button.disabled=false;}
}
document.querySelector('#refresh-releases').addEventListener('click',refreshReleases);
// No polling or background timer. Recheck only when a visitor returns after five minutes.
document.addEventListener('visibilitychange',()=>{if(!document.hidden&&Date.now()-lastAttempt>300000)void refreshReleases();});
document.querySelector('#copy-hash')?.addEventListener('click',async()=>{
  const value=document.querySelector('#apk-hash');const status=document.querySelector('#copy-status');
  try {await navigator.clipboard.writeText(value.textContent);status.textContent='SHA-256 copied.';}
  catch {const range=document.createRange();range.selectNodeContents(value);const selection=window.getSelection();selection.removeAllRanges();selection.addRange(range);value.focus();status.textContent='Checksum selected. Use your device’s copy command.';}
});

const snapshot=JSON.parse(document.querySelector('#release-data').textContent);
let history=snapshot.history;
const selector=document.querySelector('#version-select');
const requested=new URL(location.href).searchParams.get('version');
let selected=history.some(r=>r.version===requested)?requested:latestDownload(history).version;
let userSelected=history.some(r=>r.version===requested),busy=false,lastAttempt=0;
document.querySelector('#version-controls').hidden=false;
document.querySelector('#release-refresh').hidden=false;
function showVersion(version) {
  const item=history.find(r=>r.version===version);if(!item)return;
  selected=version;selector.value=version;
  document.querySelector('#selected-version').textContent=`v${version}`;
  document.querySelector('#selected-tag').textContent=!item.apk?'Not yet published':item.version===latestDownload(history).version?'Latest download':'Previous version';
  document.querySelector('#selected-title').textContent=`${item.title} · Evaluation build`;
  document.querySelector('#selected-download').innerHTML=downloadMarkup(item);
  const source=document.querySelector('#selected-source');source.href=sourceUrl(item);
  source.innerHTML=`${item.source||item.tag?'Source code':'Release information'} <span aria-hidden="true">↗</span>`;
  document.querySelector('#selected-meta').textContent=`${androidLabel(item.minSdk)} · ${item.apk?sizeLabel(item.apk.bytes):'Awaiting release asset'}${item.build?` · Build ${item.build}`:''}`;
  document.querySelector('#apk-hash').textContent=item.sha256||'Checksum not available';
  document.querySelector('#copy-hash').hidden=!item.sha256;
  document.querySelector('#copy-status').textContent='';
  const notes=document.querySelector('#selected-notes');notes.href=`#version-${version}`;notes.textContent=`Changes in v${version} ↓`;
}
function updateOptions() {
  selector.replaceChildren(...history.map(item=>{
    const option=document.createElement('option');option.value=item.version;
    option.textContent=`v${item.version}${item.version===latestDownload(history).version&&item.apk?' · Latest':''}${!item.apk?' · Not published':''}`;
    return option;
  }));
}
selector.addEventListener('change',()=>{
  userSelected=true;showVersion(selector.value);
  const url=new URL(location.href);url.searchParams.set('version',selected);window.history.replaceState(null,'',url);
});
showVersion(selected);
void refreshReleases();
