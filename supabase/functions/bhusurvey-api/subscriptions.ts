import {ApiError,checkoutUrl,paymentStatus,type Row} from './logic.ts';
import {plans,planFor,membershipInfo,validateProviderPlan,verifiedInvoice} from './subscription-logic.ts';

type Services={env:(name:string)=>string;ready:()=>boolean;now:()=>number;
 rows:(table:string,params?:Row)=>Promise<Row[]>;rpc:(name:string,args:Row)=>Promise<any>;
 patch:(table:string,params:Row,data:Row)=>Promise<Row[]>;razor:(path:string,options?:RequestInit)=>Promise<Row>;
 body:(req:Request)=>Promise<Row>;json:(data:unknown,status?:number)=>Response;
 guestEnabled:()=>Promise<boolean>};
export type Account={id:string,email:string,token:string,guest:boolean};
const eq=(s:string)=>'eq.'+s;
const uuid=(s:unknown)=>typeof s==='string'&&/^[a-f0-9]{8}(-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i.test(s);

export function subscriptions(d:Services) {
 const ready=()=>d.ready()&&Boolean(d.env('RAZORPAY_PROFESSIONAL_PLAN_ID'));
 async function get(id:string,user?:string):Promise<Row> {
   const [m]=await d.rows('bhusurvey_membership_access',{id:eq(id),...(user?{user_id:eq(user)}:{}),limit:'1'});
   if(!m)throw new ApiError(404,'Subscription not found.');return m;
 }
 async function record(m:Row,c:Row):Promise<void> {
   await d.rpc('bhusurvey_record_charge',{p_member:m.id,p_payment:c.payment,p_start:c.start,p_end:c.end,p_refunded:c.refunded});
 }
 async function reconcile(m:Row):Promise<Row> {
   // If the provider accepted a create but the response was lost, find it by our
   // immutable reference. Never issue a second chargeable create on a retry.
   const kind=m.plan_id==='professional'?'subscriptions':'payment_links';
   for(let skip=0;skip<1000;skip+=100) {
     const page=await d.razor(`${kind}?count=100&skip=${skip}&from=${Math.max(0,m.created_at-60)}`);
     if(!Array.isArray(page.items))throw new ApiError(502,'Payment provider returned an invalid list.');
     const matches=page.items.filter((p:Row)=>kind==='subscriptions'?p.notes?.bhusurvey_membership===m.id:p.reference_id===m.id);
     if(matches.length>1)throw new ApiError(409,'More than one provider checkout matches. Contact support.');
     if(matches.length===1) {
       const p=matches[0];if(typeof p.id!=='string')throw new ApiError(502,'Invalid payment identifier.');
       await d.patch('bhusurvey_memberships',{id:eq(m.id),provider_id:'is.null'},{provider_id:p.id,provider_status:p.status,checkout_url:checkoutUrl(p.short_url)});return get(m.id);
     }
     if(page.items.length<100)break;
   }
   throw new ApiError(503,'Checkout confirmation is pending. Refresh later; do not make another payment. Contact support if it persists.');
 }
 async function refresh(member:Row):Promise<Row> {
   let m=member;if(!m.provider_id)m=await reconcile(m);
   const plan=planFor(m.plan_id)!;
   if(!plan.recurring) {
     const link=await d.razor('payment_links/'+encodeURIComponent(m.provider_id));
     const p=link.payments?.length===1&&link.payments[0].payment_id?await d.razor('payments/'+encodeURIComponent(link.payments[0].payment_id)):undefined;
     const status=paymentStatus({id:m.id,amount_paise:plan.pricePaise,currency:'INR'},link,p);
     if((status==='Paid'||status==='Refunded')&&p) {
       if(!Number.isSafeInteger(p.created_at)||p.created_at<m.created_at-60)throw new ApiError(502,'Invalid payment time.');
       await record(m,{payment:p.id,start:p.created_at,end:p.created_at+plan.hours!*3600,refunded:status==='Refunded'});
     }
     await d.patch('bhusurvey_memberships',{id:eq(m.id)},{provider_status:link.status});
   } else {
     const sub=await d.razor('subscriptions/'+encodeURIComponent(m.provider_id));
     if(sub.plan_id!==m.provider_plan_id||sub.notes?.bhusurvey_membership!==m.id||sub.quantity!==1)throw new ApiError(502,'Subscription does not match the purchase.');
     // Only recent invoices can grant current access. Refund webhooks additionally
     // verify the specific historical payment through the charge ledger.
     const invoices=await d.razor(`invoices?subscription_id=${encodeURIComponent(m.provider_id)}&count=100&from=${Math.max(0,d.now()-100*86400)}`);
     if(!Array.isArray(invoices.items)||invoices.items.length===100)throw new ApiError(503,'Subscription invoices need operator review.');
     for(const invoice of invoices.items) {
       if(invoice.subscription_id!==m.provider_id||invoice.status!=='paid'||!invoice.payment_id)continue;
       const payment=await d.razor('payments/'+encodeURIComponent(invoice.payment_id));
       const charge=verifiedInvoice(m,sub,invoice,payment);if(charge)await record(m,charge);
     }
     await d.patch('bhusurvey_memberships',{id:eq(m.id)},{provider_status:sub.status,...(['cancelled','completed'].includes(sub.status)?{cancel_at_cycle_end:true}:{})});
   }
   return get(m.id);
 }
 async function publicPlans():Promise<Response> {
   const available=ready();return d.json({plans,paymentsReady:available,guestReady:available&&await d.guestEnabled(),
     message:available?null:'Plans are listed below. Purchases are unavailable until the operator configures verified payments.'});
 }
 async function handle(req:Request,route:string,a:Account):Promise<Response> {
   if(req.method==='GET'&&route==='/api/subscriptions/me') {
     let purchases=await d.rows('bhusurvey_membership_access',{user_id:eq(a.id),order:'created_at.desc',limit:'100'});
     // Recover newly paid links and monthly renewals on restore, including missed webhooks.
     if(d.ready()) {
       for(const m of purchases.slice(0,5).filter(m=>m.status==='Pending'||m.plan_id==='professional'&& !['cancelled','completed','expired'].includes(m.provider_status)))await refresh(m);
       purchases=await d.rows('bhusurvey_membership_access',{user_id:eq(a.id),order:'created_at.desc',limit:'100'});
     }
     return d.json({active:purchases.find(m=>m.status==='Active')?membershipInfo(purchases.find(m=>m.status==='Active')!):null,
       purchases:purchases.map(membershipInfo),serverTime:d.now(),isGuest:a.guest,email:a.email||null});
   }
   if(req.method==='POST'&&route==='/api/subscriptions/checkout') {
     const b=await d.body(req),plan=planFor(b.planId);
     if(!plan||!uuid(b.requestId))throw new ApiError(400,'Choose a plan and use a valid request identifier.');
     if(a.guest&&!plan.guestAllowed)throw new ApiError(403,'Sign in with a verified account for Weekly or Professional.');
     if(!ready())throw new ApiError(503,'Subscription payments have not been configured by the operator.');
     const providerPlan=plan.recurring?d.env('RAZORPAY_PROFESSIONAL_PLAN_ID'):null;
     if(providerPlan)validateProviderPlan(await d.razor('plans/'+encodeURIComponent(providerPlan)));
     const result=await d.rpc('bhusurvey_begin_membership',{p_user:a.id,p_plan:plan.id,p_request:b.requestId});let m=result.membership;
     if(result.created) {
       if(providerPlan)await d.patch('bhusurvey_memberships',{id:eq(m.id)},{provider_plan_id:providerPlan});
       const p=await d.razor(plan.recurring?'subscriptions':'payment_links',{method:'POST',body:JSON.stringify(plan.recurring?
         {plan_id:providerPlan,total_count:120,quantity:1,customer_notify:true,expire_by:d.now()+86400,notes:{bhusurvey_membership:m.id}}:
         {amount:plan.pricePaise,currency:'INR',accept_partial:false,reference_id:m.id,description:'BhuSurvey '+plan.title,expire_by:d.now()+86400,notify:{sms:false,email:false},reminder_enable:false})});
       if(typeof p.id!=='string')throw new ApiError(502,'Payment provider returned an invalid identifier.');
       await d.patch('bhusurvey_memberships',{id:eq(m.id),provider_id:'is.null'},{provider_id:p.id,provider_status:p.status,checkout_url:checkoutUrl(p.short_url)});
     }
     m=await get(m.id,a.id);return d.json(membershipInfo(m));
   }
   if(req.method==='POST'&&route==='/api/subscriptions/allowance') {
     const b=await d.body(req);if(!/^[a-f0-9]{32}$/.test(b.deviceId??''))throw new ApiError(400,'Invalid device identifier.');
     const members=await d.rows('bhusurvey_membership_access',{user_id:eq(a.id),status:'eq.Active',limit:'5'});
     for(const m of members)await refresh(m);
     return d.json(await d.rpc('bhusurvey_allowance',{p_user:a.id,p_device:b.deviceId}));
   }
   const action=route.match(/^\/api\/subscriptions\/([a-f0-9]{32})\/(refresh|cancel)$/);
   if(req.method==='POST'&&action) {
     let m=await get(action[1],a.id);
     if(action[2]==='refresh')m=await refresh(m);
     else if(!m.cancel_at_cycle_end) {
       if(!m.provider_id)m=await reconcile(m);
       if(m.plan_id==='professional') {
         const provider=await d.razor('subscriptions/'+encodeURIComponent(m.provider_id));
         if(['cancelled','completed','expired'].includes(provider.status))await d.patch('bhusurvey_memberships',{id:eq(m.id)},{cancel_at_cycle_end:true,provider_status:provider.status});
         else {
           const s=await d.razor('subscriptions/'+encodeURIComponent(m.provider_id)+'/cancel',{method:'POST',body:JSON.stringify({cancel_at_cycle_end:m.status==='Active'})});
           await d.patch('bhusurvey_memberships',{id:eq(m.id)},{cancel_at_cycle_end:true,provider_status:s.status});
         }
       } else if(m.status==='Pending') {
         const existing=await d.razor('payment_links/'+encodeURIComponent(m.provider_id));
         if(existing.status==='paid')return d.json(membershipInfo(await refresh(m)));
         const p=['cancelled','expired'].includes(existing.status)?existing:await d.razor('payment_links/'+encodeURIComponent(m.provider_id)+'/cancel',{method:'POST'});
         await d.patch('bhusurvey_memberships',{id:eq(m.id)},{provider_status:p.status});
       } else throw new ApiError(409,'A paid pass does not renew. Contact support for refund requests.');
       m=await get(m.id);
     }
     return d.json(membershipInfo(m));
   }
   throw new ApiError(404,'Subscription route not found.');
 }
 async function webhook(payload:Row):Promise<void> {
   const provider=payload.payload?.subscription?.entity?.id??payload.payload?.payment_link?.entity?.id;
   if(typeof provider==='string'){const [m]=await d.rows('bhusurvey_memberships',{provider_id:eq(provider),limit:'1'});if(m)await refresh(m);}
   const paymentId=payload.payload?.payment?.entity?.id??payload.payload?.refund?.entity?.payment_id;
   if(typeof paymentId==='string') {
     const [c]=await d.rows('bhusurvey_charges',{payment_id:eq(paymentId),limit:'1'});
     if(c) {const p=await d.razor('payments/'+encodeURIComponent(paymentId));if(p.id===paymentId&&p.amount_refunded>0)await record(await get(c.membership_id),{payment:paymentId,start:c.starts_at,end:c.ends_at,refunded:true});}
   }
 }
 async function closeAccount(a:Account):Promise<void> {
   const memberships=await d.rows('bhusurvey_memberships',{user_id:eq(a.id),plan_id:'eq.professional',limit:'1000'});
   if(memberships.length===1000)throw new ApiError(409,'Contact support to close the account and its billing records.');
   for(let m of memberships) {
     if(['cancelled','completed','expired'].includes(m.provider_status))continue;
     if(!m.provider_id)m=await reconcile(m);
     const s=await d.razor('subscriptions/'+encodeURIComponent(m.provider_id));
     if(!['cancelled','completed','expired'].includes(s.status))await d.razor('subscriptions/'+encodeURIComponent(m.provider_id)+'/cancel',{method:'POST',body:JSON.stringify({cancel_at_cycle_end:false})});
   }
 }
 return {publicPlans,handle,webhook,closeAccount};
}
