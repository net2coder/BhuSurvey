import {ApiError,active,boundedSkip,checkoutUrl,orderInfo,owns,paymentStatus,productInfo,sessionId,type Row} from './logic.ts';
import {subscriptions,type Account} from './subscriptions.ts';
import {mapPrice} from './subscription-logic.ts';

const env=(name: string)=>Deno.env.get(name)??'';
function key(modern: string,legacy: string): string {
  const value=env(modern); if(value) return JSON.parse(value).default??'';
  return env(legacy);
}
const base=env('SUPABASE_URL');
const secret=key('SUPABASE_SECRET_KEYS','SUPABASE_SERVICE_ROLE_KEY');
const publishable=key('SUPABASE_PUBLISHABLE_KEYS','SUPABASE_ANON_KEY');
const paymentReady=()=>Boolean(env('RAZORPAY_KEY_ID')&&env('RAZORPAY_KEY_SECRET')&&env('RAZORPAY_WEBHOOK_SECRET'));
const headers={'Content-Type':'application/json','Cache-Control':'no-store','X-Content-Type-Options':'nosniff'};
const json=(data: unknown,status=200)=>new Response(JSON.stringify(data),{status,headers});
const empty=()=>new Response(null,{status:204,headers});
const now=()=>Math.floor(Date.now()/1000);
const eq=(value: string)=>`eq.${value}`;
const path=(name: string,params: Row={})=>`/rest/v1/${name}?${new URLSearchParams(params)}`;

async function remote(route: string,options: RequestInit={},admin=true): Promise<Response> {
  const h=new Headers(options.headers);h.set('apikey',admin?secret:publishable);
  if(admin&&!secret.startsWith('sb_secret_')&&!h.has('Authorization'))h.set('Authorization','Bearer '+secret);
  if(options.body)h.set('Content-Type','application/json');
  const response=await fetch(base+route,{...options,headers:h,signal:AbortSignal.timeout(25000),redirect:'error'});
  if(!response.ok) {
    let detail: Row={}; try {detail=await response.json();}catch{/* Don't expose raw provider errors. */}
    if(response.status===401||response.status===403) throw new ApiError(response.status,'Your session has expired or does not have access.');
    if(response.status===429) throw new ApiError(429,'Too many requests. Please wait and retry.');
    if(detail.code==='P0002') throw new ApiError(404,'Resource not found.');
    if(detail.code==='P0001') throw new ApiError(409,detail.message);
    console.warn('Supabase operation failed',response.status,detail.code??'');
    throw new ApiError(503,'The service could not complete this request. Retry later.');
  }
  return response;
}
async function rows(name: string,params: Row={}): Promise<Row[]> {return (await remote(path(name,params))).json();}
async function rpc(name: string,args: Row): Promise<any> {return (await remote('/rest/v1/rpc/'+name,{method:'POST',body:JSON.stringify(args)})).json();}
async function patch(name: string,params: Row,data: Row): Promise<Row[]> {
  return (await remote(path(name,params),{method:'PATCH',headers:{Prefer:'return=representation'},body:JSON.stringify(data)})).json();
}
async function readBytes(req: Request,limit: number): Promise<ArrayBuffer> {
  if(Number(req.headers.get('content-length')??0)>limit)throw new ApiError(413,'Request is too large.');
  // Bound streamed requests as well as declared Content-Length.
  const reader=req.body?.getReader();if(!reader)throw new ApiError(400,'A JSON request is required.');
  const chunks: Uint8Array[]=[];let total=0;
  try {while(true){const r=await reader.read();if(r.done)break;total+=r.value.length;if(total>limit){await reader.cancel();throw new ApiError(413,'Request is too large.');}chunks.push(r.value);}}
  finally {reader.releaseLock();}
  const data=new Uint8Array(total);let offset=0;for(const c of chunks){data.set(c,offset);offset+=c.length;}
  return data.buffer;
}
async function body(req: Request): Promise<Row> {
  const data=await readBytes(req,16384);
  try {const value=JSON.parse(new TextDecoder().decode(data));if(value&&typeof value==='object'&&!Array.isArray(value))return value;}catch{}
  throw new ApiError(400,'Invalid JSON request.');
}
async function user(req: Request,subscription=false): Promise<Account> {
  const authorization=req.headers.get('Authorization')??'';
  if(!authorization.startsWith('Bearer '))throw new ApiError(401,'Sign in to use your store account.');
  const token=authorization.slice(7);
  let u: Row;
  try {u=await (await remote('/auth/v1/user',{headers:{Authorization:authorization}},false)).json();}
  catch(error){if(error instanceof ApiError&&(error.status===401||error.status===403))throw new ApiError(401,'Your session has expired. Sign in again.');throw error;}
  if(!u.id || !(u.email_confirmed_at||subscription&&u.is_anonymous===true) || !await rpc(subscription?'bhusurvey_subscription_session':'bhusurvey_session_active',{p_user:u.id,p_session:sessionId(token)}))
    throw new ApiError(401,'Confirm your email and sign in again.');
  if(!await rpc('bhusurvey_rate_limit',{p_user:u.id}))throw new ApiError(429,'Too many requests. Please wait a minute.');
  return {id:u.id,email:u.email??'',token,guest:u.is_anonymous===true};
}
async function razor(route: string,options: RequestInit={}): Promise<Row> {
  if(!paymentReady())throw new ApiError(503,'Payments have not been configured by the operator.');
  const response=await fetch('https://api.razorpay.com/v1/'+route,{...options,headers:{
    Authorization:'Basic '+btoa(env('RAZORPAY_KEY_ID')+':'+env('RAZORPAY_KEY_SECRET')),'Content-Type':'application/json'},
    signal:AbortSignal.timeout(20000),redirect:'error'});
  if(!response.ok)throw new ApiError(503,'Payment provider unavailable. Refresh this order later.');
  return response.json();
}
async function refresh(o: Row): Promise<Row> {
  if(o.amount_paise===0||!o.provider_id||o.status==='Refunded')return o;
  const link=await razor('payment_links/'+encodeURIComponent(o.provider_id));
  let payment: Row|undefined;
  if(link.status==='paid'&&link.payments?.length===1&&link.payments[0].payment_id)
    payment=await razor('payments/'+encodeURIComponent(link.payments[0].payment_id));
  const status=paymentStatus(o,link,payment);
  if(o.status==='Paid'&&status!=='Paid'&&status!=='Refunded')
    throw new ApiError(503,'The provider could not reconfirm this payment. Retry later.');
  return rpc('bhusurvey_apply_payment',{p_order:o.id,p_status:status});
}
async function webhook(req: Request): Promise<Response> {
  if(!paymentReady())throw new ApiError(503,'Payments are not configured.');
  const signature=req.headers.get('X-Razorpay-Signature')??'';
  if(!/^[0-9a-f]{64}$/i.test(signature))throw new ApiError(401,'Invalid webhook signature.');
  const buffer=await readBytes(req,1024*1024);
  const key=await crypto.subtle.importKey('raw',new TextEncoder().encode(env('RAZORPAY_WEBHOOK_SECRET')),{name:'HMAC',hash:'SHA-256'},false,['verify']);
  const bytes=Uint8Array.from(signature.match(/../g)!,b=>parseInt(b,16));
  if(!await crypto.subtle.verify('HMAC',key,bytes,buffer))throw new ApiError(401,'Invalid webhook signature.');
  let payload: Row;try{payload=JSON.parse(new TextDecoder().decode(buffer));}catch{throw new ApiError(400,'Invalid webhook JSON.');}
  const id=payload.payload?.payment_link?.entity?.id;
  if(typeof id==='string'){const [o]=await rows('bhusurvey_orders',{provider_id:eq(id),limit:'1'});if(o)await refresh(o);}
  await membershipApi.webhook(payload);
  return json({received:true});
}

const membershipApi=subscriptions({env,ready:paymentReady,now,rows,rpc,patch,razor,body,json,
  guestEnabled:async()=>{const settings=await (await remote('/auth/v1/settings',{},false)).json();return settings.external?.anonymous_users===true||settings.anonymous_users_enabled===true;}});
async function catalogueProduct(req:Request):Promise<(p:Row)=>Row> {
  let professional=false;
  if(req.headers.has('Authorization')) {
    const a=await user(req,true);
    professional=(await rows('bhusurvey_membership_access',{user_id:eq(a.id),status:'eq.Active',plan_id:'eq.professional',limit:'1'})).length>0;
  }
  return p=>({...productInfo(p),pricePaise:mapPrice(p.price_paise,p.category,professional),listPricePaise:professional&&p.category==='map'?p.price_paise:null});
}

export async function handler(req: Request): Promise<Response> {
  try {
    const url=new URL(req.url);const route=url.pathname.replace(/^\/functions\/v1\/bhusurvey-api|^\/bhusurvey-api/,'');
    const method=req.method;
    if(method==='POST'&&route==='/webhooks/razorpay')return await webhook(req);
    if(!publishable||!secret||!base)throw new ApiError(503,'Service configuration is incomplete.');
    if(req.headers.get('apikey')!==publishable)throw new ApiError(401,'A valid application key is required.');
    if(method==='GET'&&route==='/api/subscriptions/plans')return await membershipApi.publicPlans();
    if(route.startsWith('/api/subscriptions/'))return await membershipApi.handle(req,route,await user(req,true));
    if(method==='GET'&&route==='/api/config')return json({name:'BhuSurvey',accountsReady:true,paymentsReady:paymentReady(),
      termsUrl:env('OPERATOR_TERMS_URL')||null,privacyUrl:env('OPERATOR_PRIVACY_URL')||null,supportEmail:env('OPERATOR_SUPPORT_EMAIL')||null,development:false});
    if(method==='GET'&&route==='/api/catalogue') {
      const params: Row={published:'eq.true',order:'title.asc,id.asc',limit:'100',offset:String(boundedSkip(url.searchParams.get('skip')))};
      const q=(url.searchParams.get('q')??'').trim().slice(0,200).replace(/[\\%_*(),".]/g,' ');
      if(q)params.or=`(title.ilike.*${q}*,location.ilike.*${q}*)`;
      const category=url.searchParams.get('category');if(category)params.category=eq(category);
      const present=await catalogueProduct(req);return json((await rows('bhusurvey_products',params)).map(present));
    }
    const productRoute=route.match(/^\/api\/products\/([a-f0-9]{32})(\/contents)?$/);
    if(method==='GET'&&productRoute) {
      const [p]=await rows('bhusurvey_products',{id:eq(productRoute[1]),published:'eq.true',limit:'1'});
      if(!p)throw new ApiError(404,'Resource not found.');
      if(!productRoute[2])return json((await catalogueProduct(req))(p));
      if(!p.plan_days)throw new ApiError(404,'Plan not found.');
      return json((await rows('bhusurvey_products',{id:`in.(${p.included_product_ids.join(',')})`,published:'eq.true',plan_days:'is.null',order:'title.asc'})).map(productInfo));
    }
    if(!route.startsWith('/api/'))throw new ApiError(404,'Route not found.');
    const account=await user(req,route==='/api/logout'||route==='/api/account'||route==='/api/me'||route.startsWith('/api/notifications'));
    if(method==='POST'&&route==='/api/logout') {
      await remote('/auth/v1/logout?scope=global',{method:'POST',headers:{Authorization:'Bearer '+account.token}},false);return empty();
    }
    if(method==='DELETE'&&route==='/api/account') {
      await membershipApi.closeAccount(account);
      await remote('/auth/v1/logout?scope=global',{method:'POST',headers:{Authorization:'Bearer '+account.token}},false);
      await remote('/auth/v1/admin/users/'+account.id,{method:'DELETE'});return empty();
    }
    if(method==='GET'&&route==='/api/me') {
      const orders=await rows('bhusurvey_orders',{user_id:eq(account.id),order:'created_at.desc',limit:'200'});
      // Active access is fetched independently of the recent-order page.
      const access=await rows('bhusurvey_orders',{user_id:eq(account.id),status:'eq.Paid',or:`(expires_at.is.null,expires_at.gt.${now()})`,limit:'1000'});
      if(access.length===1000)throw new ApiError(503,'This library exceeds the current access-query limit. Contact support.');
      const ids=[...new Set(access.flatMap(o=>[o.product_id,...o.included_product_ids]))];
      const products: Row[]=[];for(let i=0;i<ids.length;i+=100)products.push(...await rows('bhusurvey_products',{id:`in.(${ids.slice(i,i+100).join(',')})`,limit:'100'}));
      const resources=products.map(p=>{const matches=access.filter(o=>owns(o,p.id,now()));return {product:productInfo(p),expiresAt:matches.some(o=>o.expires_at===null)?null:Math.max(...matches.map(o=>o.expires_at))};});
      return json({email:account.email,resources,orders:orders.map(orderInfo)});
    }
    if(method==='POST'&&route==='/api/orders') {
      const b=await body(req);if(!/^[a-f0-9]{32}$/.test(b.productId??'')||!/^[a-f0-9]{8}(-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i.test(b.requestId??''))
        throw new ApiError(400,'Choose a resource and use a unique request identifier.');
      const result=await rpc('bhusurvey_create_order',{p_user:account.id,p_product:b.productId,p_request:b.requestId,p_payments_ready:paymentReady()});
      let o=result.order;
      if(result.created&&o.amount_paise>0) {
        const payment=await razor('payment_links',{method:'POST',body:JSON.stringify({amount:o.amount_paise,currency:o.currency,accept_partial:false,reference_id:o.id,
          description:o.title,expire_by:now()+86400,notify:{sms:false,email:false},reminder_enable:false})});
        if(typeof payment.id!=='string')throw new ApiError(502,'Payment provider returned an invalid identifier.');
        [o]=await patch('bhusurvey_orders',{id:eq(o.id),provider_id:'is.null'},{provider_id:payment.id,checkout_url:checkoutUrl(payment.short_url)});
      }
      return json(orderInfo(o));
    }
    const orderRoute=route.match(/^\/api\/orders\/([a-f0-9]{32})\/refresh$/);
    if(method==='POST'&&orderRoute) {
      const [o]=await rows('bhusurvey_orders',{id:eq(orderRoute[1]),user_id:eq(account.id),limit:'1'});
      if(!o)throw new ApiError(404,'Order not found.');return json(orderInfo(await refresh(o)));
    }
    const download=route.match(/^\/api\/resources\/([a-f0-9]{32})\/download$/);
    if(method==='GET'&&download) {
      const id=download[1];const orders=await rows('bhusurvey_orders',{user_id:eq(account.id),status:'eq.Paid',or:`(product_id.eq.${id},included_product_ids.cs.{${id}})`,order:'paid_at.desc',limit:'1000'});
      let permitted=false;for(const candidate of orders.filter(o=>owns(o,id,now())))if(owns(await refresh(candidate),id,now())){permitted=true;break;}
      if(!permitted)throw new ApiError(403,'This account does not have active access to the resource.');
      const [p]=await rows('bhusurvey_products',{id:eq(id),plan_days:'is.null',limit:'1'});if(!p)throw new ApiError(404,'Resource not found.');
      const signed=await (await remote('/storage/v1/object/sign/bhusurvey-resources/'+p.storage_path.split('/').map(encodeURIComponent).join('/'),
        {method:'POST',body:JSON.stringify({expiresIn:120})})).json();
      const location=new URL(signed.signedURL,base+'/storage/v1/');
      // Storage returns a path beginning /object/sign, relative to its API mount.
      if(location.pathname.startsWith('/object/sign/'))location.pathname='/storage/v1'+location.pathname;
      if(location.origin!==new URL(base).origin||!location.pathname.startsWith('/storage/v1/object/sign/bhusurvey-resources/'))
        throw new ApiError(503,'Storage returned an invalid download address.');
      return new Response(null,{status:307,headers:{Location:location.href,'Cache-Control':'no-store'}});
    }
    if(method==='GET'&&route==='/api/notifications')return json((await rows('bhusurvey_notices',{user_id:eq(account.id),order:'created_at.desc',limit:'100'}))
      .map(n=>({id:n.id,title:n.title,message:n.message,createdAt:n.created_at,read:n.read})));
    const notice=route.match(/^\/api\/notifications\/([a-f0-9]{32})\/read$/);
    if(method==='POST'&&notice){await patch('bhusurvey_notices',{id:eq(notice[1]),user_id:eq(account.id)},{read:true});return empty();}
    throw new ApiError(404,'Route not found.');
  }catch(error){
    if(error instanceof ApiError)return json({message:error.message},error.status);
    console.warn('BhuSurvey request failed',error instanceof Error?error.name:'unknown');
    return json({message:'The service could not complete this request. Retry later.'},503);
  }
}
Deno.serve(handler);
