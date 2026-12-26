export const repository = 'net2coder/BhuSurvey';
export const repoUrl = `https://github.com/${repository}`;
export const escapeHtml = value => String(value).replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
export const plain = value => value.replace(/\[([^\]]+)\]\([^)]+\)/g, '$1').replace(/[*`]/g, '').replace(/\r?\n/g, ' ').replace(/\s+/g, ' ').replace(/[—–]/g, ':').trim();
export function parseHistory(markdown) {
  return markdown.split(/^# /m).flatMap(section => {
    const [heading, ...body] = section.split(/\r?\n/);
    const match = heading.match(/^BhuSurvey (\d+\.\d+\.\d+)\s+[—–-]\s+(.+?)\s+[—–-]\s+(\d+ \w+ \d{4})$/);
    if (!match) return [];
    const text = body.join('\n').trim();
    const paragraphs = text.split(/\n\s*\n/);
    const bullets = [...text.matchAll(/^- (.*(?:\n[ \t]+.*)*)/gm)].map(m => plain(m[1]));
    return [{version:match[1], title:plain(match[2]), date:match[3], summary:plain(paragraphs[0]), bullets,
      tests:Number(text.match(/\*\*(\d+) application tests pass/)?.[1]) || null,
      sha256:text.match(/`([A-Fa-f0-9]{64})`/)?.[1]?.toUpperCase() || null}];
  });
}
export function safeAsset(asset, tag, extension) {
  if (!asset || !asset.name?.endsWith(extension) || asset.state !== 'uploaded') return null;
  const prefix=`${repoUrl}/releases/download/${encodeURIComponent(tag)}/`;
  if (!asset.browser_download_url?.startsWith(prefix)) return null;
  return {name:asset.name, url:asset.browser_download_url, bytes:asset.size, digest:asset.digest || null};
}
export function buildModel({project, readme, report, releases=[], tags=[], commit, now}) {
  const property = name => project.match(new RegExp(`<${name}>([^<]+)</${name}>`))?.[1];
  const version=property('ApplicationDisplayVersion');
  if (!/^\d+\.\d+\.\d+$/.test(version || '')) throw new Error('Invalid application version.');
  const history=parseHistory(report);
  const current=history.find(r=>r.version===version);
  if (!current) throw new Error(`No validation/release notes for ${version}.`);
  const publicReleases=releases.filter(r=>!r.draft && /^v\d+\.\d+\.\d+$/.test(r.tag_name));
  for(const item of history) {
    const release=publicReleases.find(r=>r.tag_name===`v${item.version}`);
    item.tag=tags.includes(`v${item.version}`) ? `v${item.version}` : null;
    item.apk=safeAsset(release?.assets?.find(a=>a.name===`BhuSurvey-${item.version}-Release.apk`),`v${item.version}`,'.apk');
    item.source=safeAsset(release?.assets?.find(a=>a.name===`BhuSurvey-${item.version}-Source.zip`),`v${item.version}`,'.zip');
    const intro=readme.split(/\r?\n\s*\r?\n/).find(p=>p.startsWith(`Version ${item.version} `));
    if(intro) item.summary=plain(intro.replace(/ See \[.*$/s,''));
    item.url=release?.html_url===`${repoUrl}/releases/tag/v${item.version}` ? release.html_url : item.tag ? `${repoUrl}/tree/${item.tag}` : `${repoUrl}/blob/main/TEST-RESULTS.md`;
  }
  return {repository,repoUrl,version,build:Number(property('ApplicationVersion')),minSdk:Number(property('SupportedOSPlatformVersion')),
    current,history,commit,generatedAt:now,description:'Offline CAD viewing, plot measurements and PDF conversion. Latest builds and release notes, in one place.'};
}
