export class ApiError extends Error {
  status: number;
  constructor(status: number, message: string) { super(message); this.status=status; }
}
export type Row = Record<string, any>;
export const productInfo = (p: Row) => ({ id:p.id,title:p.title,description:p.description,category:p.category,location:p.location,
  pricePaise:p.price_paise,currency:p.currency,fileName:p.file_name,size:p.size,sha256:p.sha256,verification:p.verification,
  planDays:p.plan_days,offerEndsAt:p.offer_ends_at,includedProductIds:p.included_product_ids });
export const orderInfo = (o: Row) => ({ id:o.id,productId:o.product_id,title:o.title,amountPaise:o.amount_paise,currency:o.currency,
  status:o.status,checkoutUrl:o.checkout_url,createdAt:o.created_at,expiresAt:o.expires_at });
export const active = (o: Row, now: number) => o.status==='Paid' && (o.expires_at===null || o.expires_at>now);
export const owns = (o: Row, id: string, now: number) => active(o,now) && (o.product_id===id || o.included_product_ids.includes(id));
export function paymentStatus(order: Row, link: Row, payment?: Row): string {
  if (link.reference_id!==order.id || link.amount!==order.amount_paise || link.currency!==order.currency)
    throw new ApiError(502,'Payment details do not match this order.');
  if (link.status==='paid') {
    if (link.amount_paid!==link.amount || !payment || link.payments?.length!==1 || link.payments[0].payment_id!==payment.id)
      return 'Pending';
    if (payment.currency!==order.currency || payment.amount!==order.amount_paise) return 'Pending';
    if (payment.amount_refunded>0) return 'Refunded';
    return payment.status==='captured' ? 'Paid' : 'Pending';
  }
  return ({cancelled:'Cancelled',expired:'Expired'} as Row)[link.status] ?? 'Pending';
}
export function checkoutUrl(value: unknown): string {
  let u: URL; try { u=new URL(String(value)); } catch { throw new ApiError(502,'Invalid checkout URL.'); }
  if(u.protocol!=='https:' || u.username || u.password || !(u.hostname==='rzp.io' || u.hostname==='razorpay.com' || u.hostname.endsWith('.razorpay.com')))
    throw new ApiError(502,'Invalid checkout URL.');
  return u.href;
}
export function sessionId(token: string): string {
  // Only called AFTER Auth.getUser has verified this exact bearer token.
  try {
    const part=token.split('.')[1]; const p=JSON.parse(atob(part.replace(/-/g,'+').replace(/_/g,'/')));
    if(typeof p.session_id==='string' && /^[a-f0-9-]{36}$/i.test(p.session_id)) return p.session_id;
  } catch { /* Handled as an invalid session. */ }
  throw new ApiError(401,'Your session has expired. Sign in again.');
}
export function boundedSkip(value: string | null): number {
  const n=Number(value??0); return Number.isFinite(n)?Math.min(100000,Math.max(0,Math.trunc(n))):0;
}
