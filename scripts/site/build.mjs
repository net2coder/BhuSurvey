import { readFile, writeFile, mkdir, cp } from 'node:fs/promises';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import path from 'node:path';
import { buildModel, escapeHtml as e, repoUrl, repository } from './model.mjs';
import {fetchReleases,androidLabel,sizeLabel,sourceUrl,historyMarkup,downloadMarkup} from '../../website/releases.mjs';
const root=fileURLToPath(new URL('../../',import.meta.url));
const output=path.resolve(root,process.env.SITE_OUTPUT || 'artifacts/site');
if(output===root || !output.startsWith(path.join(root,'artifacts')+path.sep)) throw new Error('Site output must be inside artifacts/.');
const read=p=>readFile(path.join(root,p),'utf8');
let releases=[];
if(!process.argv.includes('--offline')) {
  try {
    releases=await fetchReleases({headers:process.env.GITHUB_TOKEN?{Authorization:`Bearer ${process.env.GITHUB_TOKEN}`}:{},signal:AbortSignal.timeout(30000)});
  } catch(error) {
    if(process.env.GITHUB_ACTIONS) throw error;
    console.warn('Release lookup unavailable; download links will be omitted. Use the repository source links or rebuild when online.');
  }
}
const git=(...args)=>execFileSync('git',args,{cwd:root,encoding:'utf8'}).trim();
const data=buildModel({project:await read('src/BhuSurvey.Android/BhuSurvey.Android.csproj'),readme:await read('README.md'),report:await read('TEST-RESULTS.md'),releases,tags:git('tag','--list').split('\n'),commit:git('rev-parse','HEAD'),now:new Date().toISOString()});
const latest=data.latest;
const options=data.history.map(item=>`<option value="${e(item.version)}"${item.version===latest.version?' selected':''}>v${e(item.version)}${item.version===latest.version&&item.apk?' · Latest':''}${!item.apk?' · Not published':''}</option>`).join('');
const values={VERSION:e(latest.version),BUILD:latest.build?` · Build ${e(latest.build)}`:'',ANDROID:e(androidLabel(latest.minSdk)),PLATFORM:e(androidLabel(data.minSdk)),DATE:e(latest.date),TITLE:e(latest.title),DESCRIPTION:e(data.description),DOWNLOAD:downloadMarkup(latest),
  SIZE:latest.apk?sizeLabel(latest.apk.bytes):'Awaiting release asset',TESTS:latest.tests?`${e(latest.tests)} tests passed`:'See validation report',
  SOURCE:e(sourceUrl(latest)),SELECTOR:options,TAG:latest.apk?'Latest download':'Not yet published',
  HASH:latest.sha256?e(latest.sha256):'Checksum not available',HASH_CONTROL:`<button id="copy-hash" class="text-button" type="button"${latest.sha256?'':' hidden'}>Copy SHA-256</button>`,
  HISTORY:historyMarkup(data.history),COUNT:data.history.length,COMMIT:e(data.commit.slice(0,7)),REPO:repoUrl,
  DATA:JSON.stringify(data).replace(/</g,'\\u003c').replace(/\u2028/g,'\\u2028').replace(/\u2029/g,'\\u2029'),
  GENERATED:e(new Intl.DateTimeFormat('en-GB',{dateStyle:'medium',timeZone:'UTC'}).format(new Date(data.generatedAt)))};
let html=await read('website/index.html');
html=html.replace(/\{\{([A-Z_]+)\}\}/g,(_,key)=>{if(!(key in values)) throw new Error(`Unknown template ${key}`);return values[key];});
await mkdir(output,{recursive:true});
for(const file of ['styles.css','app.js','releases.mjs','404.html']) await cp(path.join(root,'website',file),path.join(output,file));
await cp(path.join(root,'website/assets'),path.join(output,'assets'),{recursive:true});
await writeFile(path.join(output,'index.html'),html);
await writeFile(path.join(output,'data.json'),JSON.stringify(data,null,2)+'\n');
await writeFile(path.join(output,'.nojekyll'),'');
console.log(`Built ${data.history.length} versions; app ${data.version}; APK ${latest.apk?'available':'unpublished'}. Output: ${output}`);
