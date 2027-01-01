import {test} from 'node:test';
import assert from 'node:assert/strict';
const environment={SUPABASE_URL:'https://qa.supabase.co',SUPABASE_PUBLISHABLE_KEYS:'{"default":"sb_publishable_test"}',SUPABASE_SECRET_KEYS:'{"default":"sb_secret_test"}'};
globalThis.Deno={env:{get:name=>environment[name]},serve:()=>{}};
const {handler}=await import('../functions/bhusurvey-api/index.ts');
const request=(route,token)=>new Request('https://qa.supabase.co/functions/v1/bhusurvey-api'+route,{headers:{apikey:'sb_publishable_test',...(token?{Authorization:'Bearer '+token}:{})}});
test('signed-out Auth 403 becomes 401 so Android can refresh or clear its session',async()=>{
  const previous=globalThis.fetch;
  globalThis.fetch=async()=>new Response('{"msg":"Session from JWT does not exist"}',{status:403});
  try {const response=await handler(request('/api/me','revoked'));assert.equal(response.status,401);}
  finally {globalThis.fetch=previous;}
});
test('missing user bearer cannot reach privileged RPCs',async()=>{
  const previous=globalThis.fetch;let calls=0;globalThis.fetch=async()=>{calls++;throw Error('Unexpected network call');};
  try {assert.equal((await handler(request('/api/me'))).status,401);assert.equal(calls,0);}
  finally {globalThis.fetch=previous;}
});
test('application key alone never authorizes an account request',async()=>{
  const previous=globalThis.fetch;
  globalThis.fetch=async()=>new Response('{"msg":"Invalid JWT"}',{status:401});
  try {assert.equal((await handler(request('/api/me','sb_publishable_test'))).status,401);}
  finally {globalThis.fetch=previous;}
});
test('verified guest session can read its notifications without a nonexistent confirmation email',async()=>{
  const previous=globalThis.fetch;const token='e30.'+btoa(JSON.stringify({session_id:'00000000-0000-0000-0000-000000000001'}))+'.signature';
  globalThis.fetch=async url=>{
    const path=new URL(url).pathname;
    if(path==='/auth/v1/user')return Response.json({id:'guest',is_anonymous:true});
    if(path==='/rest/v1/rpc/bhusurvey_subscription_session'||path==='/rest/v1/rpc/bhusurvey_rate_limit')return Response.json(true);
    if(path==='/rest/v1/bhusurvey_notices')return Response.json([]);
    throw Error('Unexpected route '+path);
  };
  try {assert.equal((await handler(request('/api/notifications',token))).status,200);}
  finally {globalThis.fetch=previous;}
});
