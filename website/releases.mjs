// Shared by the static build and the browser. No credentials are shipped.
export const repository='net2coder/BhuSurvey';
export const repoUrl=`https://github.com/${repository}`;
export const escapeHtml=value=>String(value??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
export const plain=value=>String(value??'').replace(/\[([^\]]+)\]\([^)]+\)/g,'$1').replace(/[*`]/g,'').replace(/\r?\n/g,' ').replace(/\s+/g,' ').replace(/[—–]/g,':').trim();
export const compareVersions=(a,b)=>{const x=a.split('.').map(Number),y=b.split('.').map(Number);return y[0]-x[0]||y[1]-x[1]||y[2]-x[2];};
export function safeAsset(asset,tag,extension) {
  if(!asset||typeof asset.name!=='string'||!asset.name.endsWith(extension)||asset.state!=='uploaded'||!Number.isFinite(asset.size)||asset.size<=0)return null;
  const expected=`${repoUrl}/releases/download/${encodeURIComponent(tag)}/${encodeURIComponent(asset.name)}`;
  if(asset.browser_download_url!==expected)return null;
  return {name:asset.name,url:expected,bytes:asset.size,digest:/^sha256:[a-f\d]{64}$/i.test(asset.digest||'')?asset.digest:null};
}
export function mergeReleases(history,releases) {
  // A successful refresh is authoritative: removed/draft assets cannot leave stale downloads.
  const items=new Map(history.map(item=>[item.version,{...item,apk:null,source:null,published:false,sha256:null}]));
  for(const release of releases) {
    if(release.draft||typeof release.tag_name!=='string'||!Array.isArray(release.assets))continue;
    const tag=release.tag_name,match=tag.match(/^v(\d+\.\d+\.\d+)$/);
    const versions=match?[match[1]]:tag==='historical-builds'?release.assets.flatMap(a=>a.name?.match(/^BhuSurvey-(\d+\.\d+\.\d+)-Release\.apk$/)?.[1]||[]):[];
    for(const version of versions) {
      const old=items.get(version)||{};
      // A normal versioned release takes precedence over an archived copy.
      if(!match&&old.published&&!old.archived)continue;
      const apk=safeAsset(release.assets.find(a=>a.name===`BhuSurvey-${version}-Release.apk`),tag,'.apk');
      const source=safeAsset(release.assets.find(a=>a.name===`BhuSurvey-${version}-Source.zip`),tag,'.zip');
      const url=`${repoUrl}/releases/tag/${encodeURIComponent(tag)}`;
      const body=String(release.body||'');
      const title=plain(release.name||`BhuSurvey ${version}`).replace(new RegExp(`^BhuSurvey ${version.replaceAll('.','\\.')}\\s*[·:—–-]?\\s*`),'')||`BhuSurvey ${version}`;
      items.set(version,{...old,version,title:old.title||(match?title:'Archived evaluation build'),
        date:old.date||(release.published_at?new Date(release.published_at).toISOString().slice(0,10):''),
        summary:old.summary||(match?plain(body.split(/\n\s*\n/).find(p=>p.trim()&&!p.startsWith('#'))||''): 'Preserved APK and corresponding source from this version.'),
        bullets:old.bullets||[],tests:old.tests||null,tag:match?tag:null,url,apk,source,
        build:old.build||(match?Number(body.match(/^Build:\s*(\d+)\s*$/m)?.[1])||null:null),
        minSdk:old.minSdk||(match?Number(body.match(/^Min SDK:\s*(\d+)\s*$/m)?.[1])||null:null),
        sha256:apk?.digest?.slice(7).toUpperCase()||null,published:true,archived:!match,prerelease:!!release.prerelease});
    }
  }
  return [...items.values()].sort((a,b)=>compareVersions(a.version,b.version));
}
export const latestDownload=history=>history.find(item=>item.apk)||history[0];
export function sourceUrl(item) {return item.source?.url||(item.tag?`${repoUrl}/archive/refs/tags/${encodeURIComponent(item.tag)}.zip`:item.url||`${repoUrl}/blob/main/TEST-RESULTS.md`);}
export const sizeLabel=bytes=>`${(bytes/1_000_000).toFixed(1)} MB`;
export function androidLabel(sdk) {const version={26:'8.0',27:'8.1',28:'9',29:'10',30:'11',31:'12',32:'12L',33:'13',34:'14',35:'15',36:'16'}[sdk];return version?`Android ${version}+`:sdk?`Android API ${sdk}+`:'Android APK';}
export function downloadMarkup(item) {
  return item.apk?`<a id="download-apk" class="button primary" href="${escapeHtml(item.apk.url)}" aria-label="Download BhuSurvey ${escapeHtml(item.version)} APK">Download APK <span aria-hidden="true">↓</span></a>`:'<span class="button unavailable">APK not published yet</span>';
}
export function historyMarkup(history) {
  const e=escapeHtml,latest=latestDownload(history);
  return history.map(item=>`<article id="version-${e(item.version)}" class="release" data-search="${e(`${item.version} ${item.title} ${item.summary} ${item.bullets.join(' ')}`.toLowerCase())}">
    <div class="release-meta"><span class="version">v${e(item.version)}</span>${item===latest&&item.apk?'<span class="tag">Latest download</span>':''}<time>${e(item.date)}</time></div>
    <div class="release-body"><h3>${e(item.title)}</h3><p>${e(item.summary)}</p>
    <div class="release-links">${item.apk?`<a href="${e(item.apk.url)}" aria-label="Download BhuSurvey ${e(item.version)} APK">Download v${e(item.version)} · ${sizeLabel(item.apk.bytes)} ↓</a>`:'<span>APK not published</span>'}${item.source||item.tag?`<a href="${e(sourceUrl(item))}">Source ↗</a>`:''}</div>
    <details><summary>Validation &amp; details <span aria-hidden="true">+</span></summary><ul>${item.bullets.slice(0,6).map(b=>`<li>${e(b)}</li>`).join('')}</ul><a href="${e(item.url)}">${item.published?'Release files & notes':item.tag?'View this version':'Read archived notes'} ↗</a></details></div>
  </article>`).join('\n');
}
export async function fetchReleases({fetcher=fetch,headers={},signal}={}) {
  const releases=[];
  for(let page=1;page<=100;page++) {
    const response=await fetcher(`https://api.github.com/repos/${repository}/releases?per_page=100&page=${page}`,{headers:{Accept:'application/vnd.github+json',...headers},cache:'no-store',signal});
    if(!response.ok)throw new Error(`GitHub HTTP ${response.status}`);
    const batch=await response.json();if(!Array.isArray(batch))throw new Error('Invalid release response');
    releases.push(...batch);if(batch.length<100)return releases;
  }
  throw new Error('Release listing exceeded the supported page limit');
}
