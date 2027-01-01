-- Run with a database administrator. Every fixture is rolled back; no real payment.
begin;
do $$
declare u uuid:=gen_random_uuid(); guest uuid:=gen_random_uuid(); m jsonb; repeated jsonb; a jsonb;
 t bigint:=floor(extract(epoch from now()))::bigint; mid text; pid text:=replace(gen_random_uuid()::text,'-',''); denied boolean:=false;
begin
 insert into auth.users(id,email,email_confirmed_at,is_anonymous) values(u,'billing-qa-'||u::text||'@example.invalid',now(),false),(guest,null,null,true);
 m:=public.bhusurvey_begin_membership(guest,'day',gen_random_uuid());mid:=m->'membership'->>'id';
 repeated:=public.bhusurvey_begin_membership(guest,'day',gen_random_uuid());
 if repeated->>'created'<>'false' or repeated->'membership'->>'id'<>mid then raise exception 'Retry made another checkout';end if;
 begin perform public.bhusurvey_begin_membership(guest,'professional',gen_random_uuid());exception when raise_exception then denied:=true;end;
 if not denied then raise exception 'Guest recurring plan was accepted';end if;
 update public.bhusurvey_memberships set provider_id='qa_'||mid,provider_status='paid' where id=mid;
 perform public.bhusurvey_record_charge(mid,'pay_'||mid,t,t+86400,false);
 a:=public.bhusurvey_allowance(guest,repeat('a',32));if (a->>'reservedReports')::int<>3 then raise exception 'Day quota mismatch';end if;
 a:=public.bhusurvey_allowance(guest,repeat('b',32));if (a->>'reservedReports')::int<>0 then raise exception 'Second device duplicated quota';end if;
 a:=public.bhusurvey_allowance(guest,repeat('a',32));if (a->>'reservedReports')::int<>3 then raise exception 'Restore lost original lease';end if;
 perform public.bhusurvey_record_charge(mid,'pay_'||mid,t,t+86400,true);
 perform public.bhusurvey_record_charge(mid,'pay_'||mid,t,t+86400,false);
 if (select status from public.bhusurvey_membership_access where id=mid)<>'Refunded' then raise exception 'Refund regressed';end if;
 m:=public.bhusurvey_begin_membership(u,'weekly',gen_random_uuid());mid:=m->'membership'->>'id';
 update public.bhusurvey_memberships set provider_id='qa_'||mid,provider_status='paid' where id=mid;
 perform public.bhusurvey_record_charge(mid,'pay_'||mid,t,t+604800,false);
 a:=public.bhusurvey_allowance(u,repeat('a',32));if (a->>'reservedReports')::int<>25 or not (a->>'pdfConversion')::boolean then raise exception 'Weekly benefits mismatch';end if;
 perform public.bhusurvey_record_charge(mid,'pay_'||mid,t,t+604800,true);
 m:=public.bhusurvey_begin_membership(u,'professional',gen_random_uuid());mid:=m->'membership'->>'id';
 update public.bhusurvey_memberships set provider_id='qa_'||mid,provider_status='active' where id=mid;
 perform public.bhusurvey_record_charge(mid,'pay_'||mid,t,t+2592000,false);
 a:=public.bhusurvey_allowance(u,repeat('a',32));if a->>'reportLimit' is not null or (a->>'mapDiscountPercent')::int<>50 then raise exception 'Professional benefits mismatch';end if;
 insert into public.bhusurvey_products(id,title,category,price_paise,file_name,storage_path,size,sha256,published)
 values(pid,'Transaction-only fixture','map',101,'fixture.dwg','qa/fixture.dwg',1,repeat('0',64),true);
 a:=public.bhusurvey_create_order(u,pid,gen_random_uuid(),true);
 if (a->'order'->>'amount_paise')::int<>51 then raise exception 'Map discount not applied in transaction';end if;
 update public.bhusurvey_memberships set cancel_at_cycle_end=true,provider_status='cancelled' where id=mid;
 if (select status from public.bhusurvey_membership_access where id=mid)<>'Active' then raise exception 'Cancellation removed paid time';end if;
 perform public.bhusurvey_record_charge(mid,'pay_future_'||mid,t+2592000,t+5184000,false);
 if (select starts_at from public.bhusurvey_membership_access where id=mid)<>t then raise exception 'Future invoice hid current access';end if;
 if has_table_privilege('authenticated','public.bhusurvey_memberships','INSERT') or has_function_privilege('anon','public.bhusurvey_allowance(uuid,text)','EXECUTE') then raise exception 'Client can grant entitlements';end if;
end $$;
rollback;
