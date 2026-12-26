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
const releases=[...document.querySelectorAll('.release')];
function filterReleases() {
  const query=search.value.trim().toLocaleLowerCase();let count=0;
  for(const release of releases){release.hidden=!release.dataset.search.includes(query);if(!release.hidden)count++;}
  document.querySelector('#result-count').textContent=`${count} ${count===1?'version':'versions'}`;
  document.querySelector('#no-results').hidden=count!==0;
}
search.addEventListener('input',filterReleases);
document.querySelector('#clear-search').addEventListener('click',()=>{search.value='';filterReleases();search.focus();});
document.querySelector('#copy-hash')?.addEventListener('click',async()=>{
  const value=document.querySelector('#apk-hash');const status=document.querySelector('#copy-status');
  try {await navigator.clipboard.writeText(value.textContent);status.textContent='SHA-256 copied.';}
  catch {const range=document.createRange();range.selectNodeContents(value);const selection=window.getSelection();selection.removeAllRanges();selection.addRange(range);value.focus();status.textContent='Checksum selected. Use your device’s copy command.';}
});
