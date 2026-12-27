import {repository,repoUrl,plain,mergeReleases,latestDownload} from '../../website/releases.mjs';
export {repository,repoUrl,plain,escapeHtml,safeAsset} from '../../website/releases.mjs';
export function parseHistory(markdown) {
  return markdown.split(/^# /m).flatMap(section => {
    const [heading, ...body] = section.split(/\r?\n/);
    const match = heading.match(/^BhuSurvey (\d+\.\d+\.\d+)\s+[—–-]\s+(.+?)\s+[—–-]\s+(\d+ \w+ \d{4})$/);
    if (!match) return [];
    const text = body.join('\n').trim();
    const paragraphs = text.split(/\n\s*\n/);
    const bullets = [...text.matchAll(/^- (.*(?:\n[ \t]+.*)*)/gm)].map(m => plain(m[1]));
    return [{version:match[1], title:plain(match[2]), date:match[3], summary:plain(paragraphs[0]), bullets,
      build:Number(text.replace(/\*/g,'').match(/Version \d+\.\d+\.\d+ \((\d+)\)|Version code (\d+)/)?.slice(1).find(Boolean))||null,
      tests:Number(text.match(/\*\*(\d+) application tests pass/)?.[1]) || null,
      sha256:text.match(/`([A-Fa-f0-9]{64})`/)?.[1]?.toUpperCase() || null}];
  });
}
export function buildModel({project, readme, report, releases=[], tags=[], commit, now}) {
  const property = name => project.match(new RegExp(`<${name}>([^<]+)</${name}>`))?.[1];
  const version=property('ApplicationDisplayVersion');
  if (!/^\d+\.\d+\.\d+$/.test(version || '')) throw new Error('Invalid application version.');
  const history=parseHistory(report);
  if (!history.some(r=>r.version===version)) throw new Error(`No validation/release notes for ${version}.`);
  for(const item of history) {
    item.tag=tags.includes(`v${item.version}`) ? `v${item.version}` : null;
    if(item.version===version){item.build=Number(property('ApplicationVersion'));item.minSdk=Number(property('SupportedOSPlatformVersion'));}
    const intro=readme.split(/\r?\n\s*\r?\n/).find(p=>p.startsWith(`Version ${item.version} `));
    if(intro) item.summary=plain(intro.replace(/ See \[.*$/s,''));
    item.url=item.tag ? `${repoUrl}/tree/${item.tag}` : `${repoUrl}/blob/main/TEST-RESULTS.md`;
  }
  const merged=mergeReleases(history,releases);
  return {repository,repoUrl,version,build:Number(property('ApplicationVersion')),minSdk:Number(property('SupportedOSPlatformVersion')),
    current:merged.find(r=>r.version===version),latest:latestDownload(merged),history:merged,commit,generatedAt:now,description:'Offline CAD viewing, plot measurements and PDF conversion. Latest builds and release notes, in one place.'};
}
