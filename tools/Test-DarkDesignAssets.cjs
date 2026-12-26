const fs=require('fs'),path=require('path');
const {chromium}=require('C:/Users/ASUS/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
(async()=>{
 const assets=path.resolve(__dirname,'../src/BhuSurvey.Android/Assets'),out=path.resolve(__dirname,'../artifacts/dark-theme-previews');fs.mkdirSync(out,{recursive:true});
 const catalog=JSON.parse(fs.readFileSync(path.join(assets,'design/catalog.json'),'utf8'));
 const browser=await chromium.launch({headless:true,executablePath:'C:/Users/ASUS/AppData/Local/ms-playwright/chromium_headless_shell-1248/chrome-headless-shell-win64/chrome-headless-shell.exe'});
 const context=await browser.newContext({viewport:{width:390,height:884},javaScriptEnabled:false});
 let external=[];
 await context.route('**/*',async route=>{const u=new URL(route.request().url());if(u.host!=='appassets.androidplatform.net'){external.push(u.href);return route.abort();}const file=path.resolve(assets,'.'+u.pathname);if(!file.startsWith(assets+path.sep)||!fs.existsSync(file))throw Error('Invalid asset '+u.pathname);await route.fulfill({path:file,contentType:file.endsWith('.css')?'text/css':file.endsWith('.ttf')?'font/ttf':'text/html'});});
 const page=await context.newPage();
 for(const screen of catalog){
  const html=fs.readFileSync(path.join(assets,'design-dark',screen.Id+'.html'),'utf8');
  if(/<script|<iframe|\son\w+=/i.test(html))throw Error('Executable markup in '+screen.Id);
  await page.goto('https://appassets.androidplatform.net/design-dark/'+screen.Id+'.html',{waitUntil:'networkidle'});
  const data=await page.evaluate(async()=>{await document.fonts.ready;return {width:document.documentElement.scrollWidth,inputs:[...document.querySelectorAll('input,select,textarea')].filter(x=>!x.disabled).length,icons:document.fonts.check('20px "Material Symbols Outlined"'),fonts:document.fonts.check('16px "Schibsted Grotesk"'),links:[...document.querySelectorAll('a[href]')].map(a=>a.href)};});
  if(data.width>390||data.inputs||!data.icons||!data.fonts)throw Error(JSON.stringify({screen:screen.Id,...data}));
  for(const link of data.links){const id=link.split('/').pop();if(!catalog.some(s=>s.Id===id))throw Error('Unmapped link '+link);}
  await page.screenshot({path:path.join(out,screen.Id+'.png'),fullPage:true});
  for(const width of [320,600]) {
   await page.setViewportSize({width,height:884});
   const actual=await page.evaluate(()=>document.documentElement.scrollWidth);
   if(actual>width)throw Error(screen.Id+' overflows '+width+'dp: '+actual);
  }
  await page.setViewportSize({width:390,height:884});
  await page.emulateMedia({colorScheme:'dark'});
  const background=await page.evaluate(()=>getComputedStyle(document.body).backgroundColor);
  const expected=screen.Id==='bhusurvey_premium_onboarding'?'rgb(23, 27, 30)':'rgb(11, 13, 14)';
  if(background!==expected)throw Error(screen.Id+' incorrect reference background '+background);
  await page.screenshot({path:path.join(out,screen.Id+'-dark.png'),fullPage:true});
  await page.emulateMedia({colorScheme:'light'});
  console.log('PASS: '+screen.Id+' · offline assets, fonts, safe navigation, disabled inputs, responsive width');
 }
 if(external.length)throw Error('External requests: '+external.join(','));
 console.log('PASS: all 40 supplied dark screens; zero external requests');await browser.close();
})();
