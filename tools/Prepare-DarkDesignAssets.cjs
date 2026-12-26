// Compile the owner's dark references to inert, offline HTML/CSS and capture every screen.
// Tailwind is a development-only compiler; no JavaScript or CDN dependency ships in the APK.
const fs=require('fs'),path=require('path');
const {pathToFileURL}=require('url');
const {chromium}=require('C:/Users/ASUS/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
const project=path.resolve(__dirname,'..'),assets=path.join(project,'src/BhuSurvey.Android/Assets');
const root=process.argv[2]||path.resolve(project,'../design-reference-dark/stitch_bhusurvey_premium_ui_redesign');
const out=path.join(assets,'design-dark'),shots=path.join(project,'artifacts/dark-theme-references');
const catalog=JSON.parse(fs.readFileSync(path.join(assets,'design/catalog.json'),'utf8'));
const icons=JSON.parse(fs.readFileSync(path.resolve(project,'../design-reference/icon-codepoints.json'),'utf8'));
const aliases={DrawingsHub:'bhusurvey_drawings_hub',AllDrawings:'bhusurvey_all_drawings_search',CadCanvasCollapsed:'cad_canvas_floating_dock_collapsed',CadCanvasMeasure:'cad_canvas_floating_dock_expanded_measure',CadCanvasLoading:'cad_canvas_contextual_loading_layers',DrawingTools:'bhusurvey_drawing_tools',CadSettings:'bhusurvey_settings_preferences',SnapOptions:'bhusurvey_object_snap_options',DrawingFonts:'bhusurvey_drawing_fonts_shx',DrawingDiagnostics:'bhusurvey_drawing_diagnostics',DeveloperContact:'bhusurvey_developer_help',Features:'bhusurvey_field_capabilities',TermsAndConditions:'bhusurvey_terms_conditions',Notifications:'bhusurvey_notifications',UserAccount:'bhusurvey_user_account_usage',Onboarding:'bhusurvey_onboarding',OnboardingFieldPreview:'bhusurvey_onboarding_field_preview',OnboardingPremium:'bhusurvey_premium_onboarding',PremiumPlans:'bhusurvey_field_pro_plans',PremiumOffer:'bhusurvey_one_time_offer',PremiumUnlocked:'bhusurvey_field_pro_unlocked',Login:'bhusurvey_sign_in',Signup:'bhusurvey_create_account',ForgotPassword:'bhusurvey_reset_password',VerifyOtp:'bhusurvey_verify_code',StoreLanding:'mouza_store_home',LocationSelect:'mouza_store_location_search',MouzaProfile:'mouza_store_dumri_kalan',MapsCatalogue:'mouza_store_maps_catalogue',ProductCard:'mouza_store_resource_product_card',MapDetail:'mouza_store_map_preview_details',VerificationDetails:'mouza_store_verification_record',CheckoutSheet:'mouza_store_checkout_payment',DownloadImport:'mouza_store_download_import',MyDownloads:'mouza_store_my_downloads',ReportsCatalogue:'mouza_store_report_layouts',ReportPreview:'mouza_store_report_preview',BantwaraCatalogue:'mouza_store_bantwara_layouts',BantwaraPreview:'mouza_store_bantwara_preview'};
const fonts=`@font-face{font-family:'Schibsted Grotesk';src:url('../SchibstedGrotesk.ttf');font-weight:400 900}@font-face{font-family:'Reddit Sans';src:url('../RedditSans.ttf');font-weight:300 900}@font-face{font-family:'Spline Sans Mono';src:url('../SplineSansMono.ttf');font-weight:300 700}@font-face{font-family:'Material Symbols Outlined';src:url('../MaterialSymbols.ttf')}.material-symbols-outlined{font-family:'Material Symbols Outlined'!important}`;
(async()=>{
 fs.mkdirSync(out,{recursive:true});fs.mkdirSync(shots,{recursive:true});
 const browser=await chromium.launch({headless:true,executablePath:'C:/Users/ASUS/AppData/Local/ms-playwright/chromium_headless_shell-1248/chrome-headless-shell-win64/chrome-headless-shell.exe'});
 try {
  const context=await browser.newContext({viewport:{width:390,height:884}});
  await context.route('**/*',async route=>{
   const url=new URL(route.request().url());
   if(url.protocol==='file:')return route.continue();
   if(url.hostname==='cdn.tailwindcss.com')return route.fulfill({path:path.join(project,'artifacts/dark-theme-tailwind.js'),contentType:'text/javascript'});
   if(url.hostname==='fonts.googleapis.com')return route.fulfill({body:'',contentType:'text/css'});
   return route.abort();
  });
  const page=await context.newPage(),inventory=[];
  for(const entry of catalog){
   const name=entry.Id+'_dark',file=path.join(root,name,'code.html');
   if(!fs.existsSync(file))throw Error('Missing reference '+name);
   await page.goto(pathToFileURL(file).href,{waitUntil:'networkidle'});
   await page.addStyleTag({content:fonts.replaceAll("url('../",`url('${pathToFileURL(assets+'/').href}`)});
   await page.evaluate(async icons=>{
    document.querySelectorAll('.material-symbols-outlined').forEach(e=>{
     const name=e.textContent.trim();
     // The reference uses "spark", which is not a Material Symbols glyph.
     if(name==='spark'){e.innerHTML='<svg viewBox="0 0 24 24" width="1em" height="1em" aria-hidden="true"><path d="M12 2 15 9 22 12 15 15 12 22 9 15 2 12 9 9Z" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linejoin="round"/></svg>';return;}
     if(!icons[name])throw Error('Missing symbol '+name);e.textContent=String.fromCodePoint(icons[name]);
    });
    await document.fonts.ready;
   },icons);
   await page.screenshot({path:path.join(shots,name+'.png'),fullPage:true});
   const data=await page.evaluate(({aliases,fonts})=>{
    const details={title:document.title,text:document.body.innerText,background:getComputedStyle(document.body).backgroundColor,headers:[...document.querySelectorAll('h1,h2,h3')].map(x=>x.innerText),links:[...document.querySelectorAll('a')].map(x=>({text:x.innerText,href:x.getAttribute('href')}))};
    const css=[...document.querySelectorAll('style')].map(s=>s.textContent).filter(s=>!s.includes('@font-face')).join('\n');
    document.querySelectorAll('script,link,style,iframe').forEach(e=>e.remove());
    document.querySelectorAll('*').forEach(e=>{for(const a of [...e.attributes])if(a.name.startsWith('on'))e.removeAttribute(a.name);});
    document.querySelectorAll('input,select,textarea,button').forEach(e=>{e.disabled=true;e.setAttribute('aria-disabled','true');e.setAttribute('title','Illustrative design reference');if(e.tagName==='INPUT')e.value='';});
    document.querySelectorAll('a').forEach(a=>{
     const old=a.getAttribute('href')||'',target=aliases[(old.split('/').pop()||'').replace('.html','')];
     a.removeAttribute('target');
     if(target)a.href='bhu-preview://screen/'+target;
     else {a.removeAttribute('href');a.setAttribute('aria-disabled','true');}
    });
    document.querySelectorAll('img').forEach(e=>{if(!e.src.startsWith('data:image/'))e.remove();});
    document.querySelectorAll('[data-stitch-vh]').forEach(e=>{e.style.minHeight='100vh';e.style.height='auto';});
    return {details,css,body:document.body.outerHTML};
   },{aliases,fonts});
   const expected=entry.Id==='bhusurvey_premium_onboarding'?'rgb(23, 27, 30)':'rgb(11, 13, 14)';
   if(data.details.background!==expected)throw Error('Unexpected source background '+name+': '+data.details.background);
   fs.writeFileSync(path.join(out,entry.Id+'.css'),data.css+'\n'+fonts+"\nhtml{color-scheme:dark}[aria-disabled=true]{cursor:default}a[aria-disabled=true]{pointer-events:none}body>div{max-width:560px!important}@media(prefers-reduced-motion:reduce){*{transition:none!important;animation:none!important}}");
   fs.writeFileSync(path.join(out,entry.Id+'.html'),`<!doctype html><html lang="en" class="dark"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta http-equiv="Content-Security-Policy" content="default-src 'none';style-src 'self' 'unsafe-inline';font-src 'self';img-src data:;script-src 'none';form-action 'none';connect-src 'none';frame-src 'none'"><title>${data.details.title}</title><link rel="stylesheet" href="${entry.Id}.css"></head>${data.body}</html>`);
   inventory.push({id:entry.Id,...data.details});console.log('Compiled and captured '+name);
  }
  fs.writeFileSync(path.join(shots,'inventory.json'),JSON.stringify(inventory,null,2));
  console.log('PASS: all '+inventory.length+' supplied dark screens compiled and captured');
 } finally {await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
