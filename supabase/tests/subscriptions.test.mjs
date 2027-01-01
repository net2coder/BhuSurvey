import {test} from 'node:test';
import assert from 'node:assert/strict';
import {plans,planFor,validateProviderPlan,verifiedInvoice,mapPrice,membershipInfo} from '../functions/bhusurvey-api/subscription-logic.ts';
import {subscriptions} from '../functions/bhusurvey-api/subscriptions.ts';
const member={id:'a'.repeat(32),plan_id:'professional',provider_id:'sub_1',provider_plan_id:'plan_1'};
const sub={id:'sub_1',plan_id:'plan_1',quantity:1,notes:{bhusurvey_membership:member.id}};
const invoice={subscription_id:'sub_1',status:'paid',amount:25000,amount_paid:25000,amount_due:0,currency:'INR',payment_id:'pay_1',order_id:'order_1',billing_start:1000,billing_end:2593000};
const payment={id:'pay_1',order_id:'order_1',amount:25000,currency:'INR',status:'captured',amount_refunded:0};
test('approved prices, limits and discounts match the mobile contract',()=>{
 assert.equal(plans.length,3);assert.equal(planFor('day').pricePaise,5000);assert.equal(planFor('day').reportLimit,3);assert.equal(planFor('day').pdfConversion,false);
 assert.equal(planFor('weekly').reportLimit,25);assert.equal(planFor('weekly').hours,168);assert.equal(planFor('professional').pricePaise,25000);assert.equal(planFor('professional').mapDiscountPercent,50);
});
test('only correct monthly provider plan is accepted',()=>{
 const p={period:'monthly',interval:1,item:{amount:25000,currency:'INR'}};validateProviderPlan(p);
 for(const change of [{period:'yearly'},{interval:2},{item:{amount:2500,currency:'INR'}},{item:{amount:25000,currency:'USD'}}])assert.throws(()=>validateProviderPlan({...p,...change}));
});
test('recurring access requires a captured invoice for exactly this subscription and billing period',()=>{
 assert.deepEqual(verifiedInvoice(member,sub,invoice,payment),{payment:'pay_1',start:1000,end:2593000,refunded:false});
 for(const changes of [{status:'authorized'},{amount:100},{currency:'USD'},{id:'pay_other'},{order_id:'different'}])assert.equal(verifiedInvoice(member,sub,invoice,{...payment,...changes}),null);
 for(const changes of [{subscription_id:'different'},{amount_paid:0},{amount_due:100},{status:'issued'},{billing_start:null},{billing_end:1000},{billing_end:1000+33*86400}])assert.equal(verifiedInvoice(member,sub,{...invoice,...changes},payment),null);
 assert.throws(()=>verifiedInvoice(member,{...sub,quantity:2},invoice,payment));assert.throws(()=>verifiedInvoice(member,{...sub,notes:{}},invoice,payment));
});
test('partial and complete refunds revoke that paid period',()=>{
 assert.equal(verifiedInvoice(member,sub,invoice,{...payment,amount_refunded:1}).refunded,true);
 assert.equal(verifiedInvoice(member,sub,invoice,{...payment,status:'refunded',amount_refunded:25000}).refunded,true);
});
test('discount uses integer paise and only applies to maps',()=>{
 assert.equal(mapPrice(101,'map',true),51);assert.equal(mapPrice(101,'report',true),101);assert.equal(mapPrice(101,'map',false),101);assert.equal(mapPrice(0,'map',true),0);assert.throws(()=>mapPrice(10.1,'map',true));
});
const account={id:'user',email:'',token:'test',guest:true};
function service(overrides={}) {
 return subscriptions({env:()=>'',ready:()=>false,now:()=>1000,rows:async()=>[],rpc:async()=>{throw Error('Unexpected privileged write');},patch:async()=>{throw Error('Unexpected mutation');},razor:async()=>{throw Error('Unexpected provider call');},body:r=>r.json(),json:d=>Response.json(d),guestEnabled:async()=>false,...overrides});
}
test('unconfigured merchant exposes approved plans with purchasing disabled',async()=>{
 const r=await service().publicPlans();const c=await r.json();assert.equal(c.paymentsReady,false);assert.equal(c.guestReady,false);assert.equal(c.plans.length,3);
});
test('guest cannot create weekly or recurring plans; no provider or database write occurs',async()=>{
 for(const planId of ['weekly','professional'])await assert.rejects(()=>service().handle(new Request('https://example.test',{method:'POST',body:JSON.stringify({planId,requestId:crypto.randomUUID()})}),'/api/subscriptions/checkout',account),e=>e.status===403);
});
test('unconfigured payment cannot grant a Day Pass',async()=>{
 await assert.rejects(()=>service().handle(new Request('https://example.test',{method:'POST',body:JSON.stringify({planId:'day',requestId:crypto.randomUUID()})}),'/api/subscriptions/checkout',account),e=>e.status===503);
});
test('pending checkout retry returns existing purchase without another provider create',async()=>{
 const m={...member,plan_id:'day',status:'Pending'};let creates=0;
 const api=service({env:()=> 'configured',ready:()=>true,rows:async()=>[m],rpc:async()=>({created:false,membership:m}),razor:async()=>{creates++;throw Error('Double charge');}});
 const response=await api.handle(new Request('https://example.test',{method:'POST',body:JSON.stringify({planId:'day',requestId:crypto.randomUUID()})}),'/api/subscriptions/checkout',account);
 assert.equal((await response.json()).id,m.id);assert.equal(creates,0);
});
test('subscription response hides payment-provider and account identifiers',()=>{
 const info=membershipInfo({...member,user_id:'private'});assert.equal(info.provider_id,undefined);assert.equal(info.user_id,undefined);assert.equal(info.id,member.id);
});
test('account deletion stops if recurring billing cannot be cancelled',async()=>{
 await assert.rejects(()=>service({rows:async()=>[{...member,provider_status:'active'}]}).closeAccount(account),/Unexpected provider call/);
});
test('cancellation retry reconciles an already-cancelled mandate without another cancel',async()=>{
 const m={...member,user_id:'user',status:'Active',provider_status:'active',cancel_at_cycle_end:false};let posts=0;
 const api=service({rows:async()=>[m],patch:async(_table,_params,data)=>{Object.assign(m,data);return [m];},razor:async(_path,options)=>{if(options?.method==='POST')posts++;return {status:'cancelled'};}});
 const r=await api.handle(new Request('https://example.test',{method:'POST'}),'/api/subscriptions/'+m.id+'/cancel',account);
 assert.equal((await r.json()).cancelAtCycleEnd,true);assert.equal(posts,0);
});
