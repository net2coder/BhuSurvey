import {ApiError,type Row} from './logic.ts';

export const plans=[
  {id:'professional',title:'Professional',pricePaise:25000,hours:null,reportLimit:null,pdfConversion:true,mapDiscountPercent:50,recurring:true,guestAllowed:false},
  {id:'day',title:'Day Pass',pricePaise:5000,hours:24,reportLimit:3,pdfConversion:false,mapDiscountPercent:0,recurring:false,guestAllowed:true},
  {id:'weekly',title:'Weekly Pass',pricePaise:10000,hours:168,reportLimit:25,pdfConversion:true,mapDiscountPercent:0,recurring:false,guestAllowed:false},
] as const;
export const planFor=(id:string)=>plans.find(p=>p.id===id);
export const membershipInfo=(m:Row)=>({id:m.id,planId:m.plan_id,status:m.status,startsAt:m.starts_at,endsAt:m.ends_at,
  checkoutUrl:m.checkout_url,cancelAtCycleEnd:m.cancel_at_cycle_end,providerStatus:m.provider_status});
export function validateProviderPlan(p:Row):void {
  if(p.period!=='monthly'||p.interval!==1||p.item?.amount!==25000||p.item?.currency!=='INR')
    throw new ApiError(503,'The operator must configure the ₹250 monthly INR plan.');
}
export function verifiedInvoice(m:Row,s:Row,i:Row,p:Row):Row|null {
  if(s.id!==m.provider_id||s.plan_id!==m.provider_plan_id||s.quantity!==1||s.notes?.bhusurvey_membership!==m.id)
    throw new ApiError(502,'The subscription does not match this purchase.');
  // Authorization charges and provider state changes are not paid billing periods.
  if(i.subscription_id!==s.id||i.status!=='paid'||i.amount!==25000||i.amount_paid!==25000||i.amount_due!==0||i.currency!=='INR'||i.payment_id!==p.id||i.order_id!==p.order_id||!i.order_id)return null;
  if(p.amount!==25000||p.currency!=='INR'||!['captured','refunded'].includes(p.status))return null;
  if(!Number.isSafeInteger(i.billing_start)||!Number.isSafeInteger(i.billing_end)||i.billing_start<=0||i.billing_end<=i.billing_start||i.billing_end-i.billing_start>32*86400)return null;
  return {payment:p.id,start:i.billing_start,end:i.billing_end,refunded:p.amount_refunded>0||p.status==='refunded'};
}
export function mapPrice(price:number,category:string,professional:boolean):number {
  if(!Number.isSafeInteger(price)||price<0)throw new ApiError(502,'Invalid catalogue price.');
  return professional&&category==='map'?Math.ceil(price/2):price;
}
