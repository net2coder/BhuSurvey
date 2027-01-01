import {test} from 'node:test';
import assert from 'node:assert/strict';
import {paymentStatus,owns,checkoutUrl,productInfo,orderInfo,boundedSkip} from '../functions/bhusurvey-api/logic.ts';
const order={id:'order',amount_paise:12000,currency:'INR',status:'Paid',expires_at:null,product_id:'one',included_product_ids:['two']};
const link={reference_id:'order',amount:12000,amount_paid:12000,currency:'INR',status:'paid',payments:[{payment_id:'pay_1'}]};
const payment={id:'pay_1',amount:12000,amount_refunded:0,currency:'INR',status:'captured'};
test('only captured full payment matching the order grants access',()=>{
  assert.equal(paymentStatus(order,link,payment),'Paid');
  assert.equal(paymentStatus(order,link,{...payment,status:'authorized'}),'Pending');
  assert.equal(paymentStatus(order,{...link,amount_paid:500},payment),'Pending');
  assert.equal(paymentStatus(order,link,{...payment,amount:500}),'Pending');
  assert.equal(paymentStatus(order,link,undefined),'Pending');
  assert.throws(()=>paymentStatus(order,{...link,reference_id:'other'},payment));
});
test('refund removes access and unmatched payment IDs never grant it',()=>{
  assert.equal(paymentStatus(order,link,{...payment,amount_refunded:1}),'Refunded');
  assert.equal(paymentStatus(order,link,{...payment,id:'other'}),'Pending');
});
test('plans, expiry and refund are independently checked for each resource',()=>{
  assert.ok(owns(order,'two',100));assert.ok(!owns(order,'three',100));
  assert.ok(!owns({...order,status:'Refunded'},'one',100));
  assert.ok(!owns({...order,expires_at:100},'one',100));
  assert.ok(owns({...order,expires_at:101},'one',100));
});
test('checkout only permits HTTPS Razorpay destinations',()=>{
  assert.equal(checkoutUrl('https://rzp.io/i/checkout'),'https://rzp.io/i/checkout');
  for(const url of ['http://rzp.io/i/a','https://razorpay.com.evil.example/x','https://user:password@rzp.io/a','javascript:alert(1)'])assert.throws(()=>checkoutUrl(url));
});
test('API contract hides file storage paths, user IDs and provider IDs',()=>{
  assert.ok(!('storage_path' in productInfo({storage_path:'private'})));
  assert.ok(!('user_id' in orderInfo({user_id:'private'})));
  assert.ok(!('provider_id' in orderInfo({provider_id:'private'})));
});
test('pagination rejects nonfinite values and caps resource use',()=>{
  assert.equal(boundedSkip('Infinity'),0);assert.equal(boundedSkip('-1'),0);assert.equal(boundedSkip('100000000'),100000);assert.equal(boundedSkip('2.9'),2);
});
