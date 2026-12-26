// Development-only compiler. The APK loads the resulting local assets with JavaScript disabled.
const fs=require('fs'),path=require('path');
const {pathToFileURL}=require('url');
const {chromium}=require('C:/Users/ASUS/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');
const root=path.resolve(__dirname,'../../design-reference');
const output=path.resolve(__dirname,'../src/BhuSurvey.Android/Assets/design');
const aliases={
 'DrawingsHub':'bhusurvey_drawings_hub','AllDrawings':'bhusurvey_all_drawings_search',
 'CadCanvasCollapsed':'cad_canvas_floating_dock_collapsed','CadCanvasMeasure':'cad_canvas_floating_dock_expanded_measure','CadCanvasLoading':'cad_canvas_contextual_loading_layers',
 'DrawingTools':'bhusurvey_drawing_tools','CadSettings':'bhusurvey_settings_preferences','SnapOptions':'bhusurvey_object_snap_options','DrawingFonts':'bhusurvey_drawing_fonts_shx','DrawingDiagnostics':'bhusurvey_drawing_diagnostics',
 'DeveloperContact':'bhusurvey_developer_help','Features':'bhusurvey_field_capabilities','TermsAndConditions':'bhusurvey_terms_conditions','Notifications':'bhusurvey_notifications',
 'UserAccount':'bhusurvey_user_account_usage','OnboardingPremium':'bhusurvey_premium_onboarding','PremiumPlans':'bhusurvey_field_pro_plans','PremiumOffer':'bhusurvey_one_time_offer','PremiumUnlocked':'bhusurvey_field_pro_unlocked',
 'Login':'bhusurvey_sign_in','Signup':'bhusurvey_create_account','ForgotPassword':'bhusurvey_reset_password','VerifyOtp':'bhusurvey_verify_code',
 'StoreLanding':'mouza_store_home','LocationSelect':'mouza_store_location_search','MouzaProfile':'mouza_store_dumri_kalan','MapsCatalogue':'mouza_store_maps_catalogue','ProductCard':'mouza_store_resource_product_card','MapDetail':'mouza_store_map_preview_details','VerificationDetails':'mouza_store_verification_record','CheckoutSheet':'mouza_store_checkout_payment','DownloadImport':'mouza_store_download_import','MyDownloads':'mouza_store_my_downloads','ReportsCatalogue':'mouza_store_report_layouts','ReportPreview':'mouza_store_report_preview','BantwaraCatalogue':'mouza_store_bantwara_layouts','BantwaraPreview':'mouza_store_bantwara_preview'
};
(async()=>{
 fs.mkdirSync(output,{recursive:true});
 const browser=await chromium.launch({headless:true,executablePath:'C:/Users/ASUS/AppData/Local/ms-playwright/chromium_headless_shell-1248/chrome-headless-shell-win64/chrome-headless-shell.exe'});
 const page=await browser.newPage({viewport:{width:390,height:884}}),catalog=[];
 const icons=JSON.parse(fs.readFileSync(path.join(root,'icon-codepoints.json'),'utf8'));
 for(const name of fs.readdirSync(path.join(root,'stitch_bhusurvey_premium_ui_redesign'))){
  const file=path.join(root,'stitch_bhusurvey_premium_ui_redesign',name,'code.html');if(!fs.existsSync(file))continue;
  await page.goto(pathToFileURL(file).href,{waitUntil:'networkidle'});
  const result=await page.evaluate(({name,aliases,icons})=>{
   const css=[...document.querySelectorAll('style')].map(s=>s.textContent).join('\n');
   document.querySelectorAll('script,link,style,iframe').forEach(e=>e.remove());
   document.querySelectorAll('*').forEach(e=>{for(const a of [...e.attributes])if(a.name.startsWith('on'))e.removeAttribute(a.name);});
   document.querySelectorAll('.material-symbols-outlined').forEach(e=>{const n=e.textContent.trim();if(icons[n])e.textContent=String.fromCodePoint(icons[n]);});
   document.querySelectorAll('input,select,textarea,button').forEach(e=>{e.disabled=true;e.setAttribute('aria-disabled','true');e.setAttribute('title','Upcoming feature — design preview');if(e.tagName==='INPUT'&&['password','email','text','tel','number'].includes(e.type)){e.value='';e.placeholder=e.type==='password'?'Password · upcoming':e.placeholder||'Upcoming';}});
   document.querySelectorAll('a').forEach(a=>{
    const old=a.getAttribute('href')||'',target=aliases[(old.split('/').pop()||'').replace('.html','')];
    const label=a.innerText.replace(/\s+/g,' ').trim();
    a.removeAttribute('target');
    const transaction=/Start Free Trial|Pay ₹|Verify & Continue|Accept & Continue|Send Reset Code|^Sign In$|Create Account|Sign up with Google|Continue with Google/.test(label);
    const resourceOpen=(name.startsWith('mouza_')&&(/Open In BhuSurvey|^Open$|Proceed to Download/.test(label)));
    if(transaction||resourceOpen||!target){a.removeAttribute('href');a.setAttribute('aria-disabled','true');a.setAttribute('title','Upcoming feature — no action is performed');}
    else {a.href='bhu-preview://screen/'+target;if(/Buy Now/.test(label)) a.setAttribute('aria-label','Preview upcoming checkout');}
   });
   document.querySelectorAll('img').forEach(e=>{if(!e.src.startsWith('data:image/'))e.remove();});
   // Reference viewport is a design canvas, not a hard phone-height constraint.
   document.querySelectorAll('[data-stitch-vh]').forEach(e=>{e.style.minHeight='100vh';e.style.height='auto';});
   const title=document.title;
   return {css,body:document.body.outerHTML,title};
  },{name,aliases,icons});
  const css=result.css+`\n@font-face{font-family:'Schibsted Grotesk';src:url('../SchibstedGrotesk.ttf');font-weight:400 900}@font-face{font-family:'Reddit Sans';src:url('../RedditSans.ttf');font-weight:300 900}@font-face{font-family:'Spline Sans Mono';src:url('../SplineSansMono.ttf');font-weight:300 700}@font-face{font-family:'Material Symbols Outlined';src:url('../MaterialSymbols.ttf')} .material-symbols-outlined{font-family:'Material Symbols Outlined'!important} [aria-disabled=true]{cursor:default} input:disabled{opacity:.65} a[aria-disabled=true]{pointer-events:none} body>div{max-width:560px!important} html{color-scheme:light dark} @media(prefers-color-scheme:dark){body,.bg-surface{background-color:#0f1b15!important;color:#ecf6ef}.bg-surface-container-lowest,.bg-white{background-color:#16271e!important}.bg-surface-container-low{background-color:#1d3026!important}.bg-surface-container{background-color:#243d2e!important}.text-on-surface{color:#ecf6ef!important}.text-on-surface-variant,.text-outline{color:#abc2b4!important}.border-outline-variant{border-color:#31483c!important}.bg-secondary-container{background-color:#274935!important}.text-primary,.text-on-secondary-container{color:#8ae85c!important}} @media(prefers-reduced-motion:reduce){*{transition:none!important;animation:none!important}}`;
  fs.writeFileSync(path.join(output,name+'.css'),css);
  fs.writeFileSync(path.join(output,name+'.html'),`<!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><meta http-equiv="Content-Security-Policy" content="default-src 'none';style-src 'self' 'unsafe-inline';font-src 'self';img-src data:;script-src 'none';form-action 'none';connect-src 'none';frame-src 'none'"><title>${result.title}</title><link rel="stylesheet" href="${name}.css"></head>${result.body}</html>`);
  catalog.push({Id:name,Title:result.title.replace(/^BhuSurvey\s*[—-]\s*/,''),Upcoming:!['bhusurvey_drawings_hub','bhusurvey_all_drawings_search','cad_canvas_floating_dock_collapsed','cad_canvas_floating_dock_expanded_measure','cad_canvas_contextual_loading_layers','bhusurvey_drawing_tools','bhusurvey_settings_preferences','bhusurvey_object_snap_options','bhusurvey_drawing_fonts_shx','bhusurvey_drawing_diagnostics'].includes(name)});
  console.log('Compiled '+name);
 }
 fs.writeFileSync(path.join(output,'catalog.json'),JSON.stringify(catalog,null,2));await browser.close();
})();
