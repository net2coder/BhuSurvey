import { readFile, writeFile, mkdir, cp } from 'node:fs/promises';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { buildModel, escapeHtml as e, repoUrl, repository } from './model.mjs';
const root=fileURLToPath(new URL('../../',import.meta.url));
const output=path.resolve(root,process.env.SITE_OUTPUT || 'artifacts/site');
if(output===root || !output.startsWith(path.join(root,'artifacts')+path.sep)) throw new Error('Site output must be inside artifacts/.');
const read=p=>readFile(path.join(root,p),'utf8');
let releases=[];
if(!process.argv.includes('--offline')) {
  try {
    const response=await fetch(`https://api.github.com/repos/${repository}/releases?per_page=100`,{headers:{Accept:'application/vnd.github+json',...(process.env.GITHUB_TOKEN?{Authorization:`Bearer ${process.env.GITHUB_TOKEN}`}:{})},signal:AbortSignal.timeout(15000)});
    if(!response.ok) throw new Error(`GitHub HTTP ${response.status}`);
    releases=await response.json();
  } catch(error) {
    if(process.env.GITHUB_ACTIONS) throw error;
    console.warn('Release lookup unavailable; download links will be omitted. Use the repository source links or rebuild when online.');
  }
}
const git=(...args)=>execFileSync('git',args,{cwd:root,encoding:'utf8'}).trim();
const data=buildModel({project:await read('src/BhuSurvey.Android/BhuSurvey.Android.csproj'),readme:await read('README.md'),report:await read('TEST-RESULTS.md'),releases,tags:git('tag','--list').split('\n'),commit:git('rev-parse','HEAD'),now:new Date().toISOString()});
const latest=data.current;
const androidVersion={26:'8.0',27:'8.1',28:'9',29:'10',30:'11',31:'12',32:'12L',33:'13',34:'14',35:'15',36:'16'}[data.minSdk];
const androidLabel=androidVersion?`Android ${androidVersion}+`:`Android API ${data.minSdk}+`;
const bytes=n=>`${(n/1_000_000).toFixed(1)} MB`;
const history=data.history.map((release,index)=>`<article class="release" data-search="${e(`${release.version} ${release.title} ${release.summary} ${release.bullets.join(' ')}`.toLowerCase())}">
  <div class="release-meta"><span class="version">v${e(release.version)}</span>${index===0?'<span class="tag">Current</span>':''}<time>${e(release.date)}</time></div>
  <div class="release-body"><h3>${e(release.title)}</h3><p>${e(release.summary)}</p>
  <details><summary>Validation &amp; details <span aria-hidden="true">+</span></summary><ul>${release.bullets.slice(0,6).map(b=>`<li>${e(b)}</li>`).join('')}</ul><a href="${e(release.url)}">${release.tag?'View this version':'Read archived notes'} <span aria-hidden="true">↗</span></a></details></div>
</article>`).join('\n');
const downloads=latest.apk ? `<a class="button primary" href="${e(latest.apk.url)}">Download APK <span aria-hidden="true">↓</span></a>` : '<span class="button unavailable">APK not published yet</span>';
const values={VERSION:e(data.version),BUILD:e(data.build),ANDROID:e(androidLabel),DATE:e(latest.date),TITLE:e(latest.title),DESCRIPTION:e(data.description),DOWNLOAD:downloads,
  SIZE:latest.apk?bytes(latest.apk.bytes):'Awaiting release asset',TESTS:latest.tests?`${e(latest.tests)} tests passed`:'See validation report',
  SOURCE:latest.source?.url || `${repoUrl}/archive/refs/${latest.tag?'tags/'+latest.tag:'heads/main'}.zip`,
  HASH:latest.sha256?e(latest.sha256):'Not recorded in the validation report',HASH_CONTROL:latest.sha256?'<button id="copy-hash" class="text-button" type="button">Copy SHA-256</button>':'',
  HISTORY:history,COUNT:data.history.length,COMMIT:e(data.commit.slice(0,7)),REPO:repoUrl,
  GENERATED:e(new Intl.DateTimeFormat('en-GB',{dateStyle:'medium',timeZone:'UTC'}).format(new Date(data.generatedAt)))};
let html=await read('website/index.html');
html=html.replace(/\{\{([A-Z_]+)\}\}/g,(_,key)=>{if(!(key in values)) throw new Error(`Unknown template ${key}`);return values[key];});
await mkdir(output,{recursive:true});
for(const file of ['styles.css','app.js','404.html']) await cp(path.join(root,'website',file),path.join(output,file));
await cp(path.join(root,'website/assets'),path.join(output,'assets'),{recursive:true});
await writeFile(path.join(output,'index.html'),html);
await writeFile(path.join(output,'data.json'),JSON.stringify(data,null,2)+'\n');
await writeFile(path.join(output,'.nojekyll'),'');
console.log(`Built ${data.history.length} versions; app ${data.version}; APK ${latest.apk?'available':'unpublished'}. Output: ${output}`);
