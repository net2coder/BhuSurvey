-- Additive migration after schema.sql. No changes to CAD files or existing orders.
create table public.bhusurvey_memberships (
  id text primary key default replace(gen_random_uuid()::text,'-',''),
  user_id uuid not null references auth.users(id) on delete cascade,
  request_id uuid not null, plan_id text not null check(plan_id in ('day','weekly','professional')),
  amount_paise integer not null check(amount_paise in (5000,10000,25000)),
  provider_id text unique, provider_plan_id text, checkout_url text,
  provider_status text not null default 'creating', cancel_at_cycle_end boolean not null default false,
  created_at bigint not null default floor(extract(epoch from now()))::bigint,
  unique(user_id,request_id),
  check((plan_id='day' and amount_paise=5000) or (plan_id='weekly' and amount_paise=10000) or (plan_id='professional' and amount_paise=25000))
);
create index bhusurvey_memberships_user on public.bhusurvey_memberships(user_id,created_at desc);
create table public.bhusurvey_charges (
  payment_id text primary key, membership_id text not null references public.bhusurvey_memberships(id) on delete cascade,
  starts_at bigint not null, ends_at bigint not null check(ends_at>starts_at), refunded boolean not null default false
);
create index bhusurvey_charges_member on public.bhusurvey_charges(membership_id,starts_at desc);
create table public.bhusurvey_report_leases (
  membership_id text not null references public.bhusurvey_memberships(id) on delete cascade,
  starts_at bigint not null, device_id text not null check(device_id ~ '^[a-f0-9]{32}$'),
  reports integer not null check(reports>=0), primary key(membership_id,starts_at,device_id)
);
alter table public.bhusurvey_memberships enable row level security;
alter table public.bhusurvey_charges enable row level security;
alter table public.bhusurvey_report_leases enable row level security;
revoke all on public.bhusurvey_memberships,public.bhusurvey_charges,public.bhusurvey_report_leases from public,anon,authenticated;
grant all on public.bhusurvey_memberships,public.bhusurvey_charges,public.bhusurvey_report_leases to service_role;
create policy service_only on public.bhusurvey_memberships to service_role using(true) with check(true);
create policy service_only on public.bhusurvey_charges to service_role using(true) with check(true);
create policy service_only on public.bhusurvey_report_leases to service_role using(true) with check(true);

-- Trusted Auth session lookup for guest Day Passes; normal store APIs still require confirmed email.
create function bhusurvey_private.subscription_session(p_user uuid,p_session uuid) returns boolean
language sql stable security definer set search_path='' as $$
 select exists(select 1 from auth.sessions s join auth.users u on u.id=s.user_id where s.id=p_session and s.user_id=p_user
 and (u.is_anonymous or u.email_confirmed_at is not null) and (s.not_after is null or s.not_after>now()) and (u.banned_until is null or u.banned_until<now()));
$$;
create function public.bhusurvey_subscription_session(p_user uuid,p_session uuid) returns boolean
language sql stable security invoker set search_path='' as $$select bhusurvey_private.subscription_session(p_user,p_session);$$;

create view public.bhusurvey_membership_access with(security_invoker=true) as
 select m.*,c.starts_at,c.ends_at,
 case when c.refunded then 'Refunded'
 when c.starts_at<=extract(epoch from now()) and c.ends_at>extract(epoch from now()) then 'Active'
 when c.ends_at is not null then 'Expired'
 when m.provider_status in ('cancelled','completed','expired') then 'Cancelled'
 else 'Pending' end as status
 from public.bhusurvey_memberships m left join lateral
 (select * from public.bhusurvey_charges c where c.membership_id=m.id
 order by case when starts_at<=extract(epoch from now()) and ends_at>extract(epoch from now()) then 0 else 1 end,starts_at desc limit 1) c on true;
revoke all on public.bhusurvey_membership_access from public,anon,authenticated;
grant select on public.bhusurvey_membership_access to service_role;

create function public.bhusurvey_begin_membership(p_user uuid,p_plan text,p_request uuid) returns jsonb
language plpgsql security definer set search_path='' as $$
declare m public.bhusurvey_memberships; guest boolean;
begin
 perform pg_advisory_xact_lock(hashtextextended(p_user::text,0));
 select is_anonymous into guest from auth.users where id=p_user;
 if p_plan not in ('day','weekly','professional') or guest and p_plan<>'day' then raise exception 'Sign in with a verified account for this plan'; end if;
 select * into m from public.bhusurvey_memberships where user_id=p_user and request_id=p_request;
 if found then
   if m.plan_id<>p_plan then raise exception 'This request already belongs to another plan'; end if;
   return jsonb_build_object('membership',to_jsonb(m),'created',false);
 end if;
 if exists(select 1 from public.bhusurvey_membership_access where user_id=p_user and status='Active') then raise exception 'An active plan already exists. View your current subscription'; end if;
 select m1.* into m from public.bhusurvey_memberships m1 join public.bhusurvey_membership_access a on a.id=m1.id
 where m1.user_id=p_user and (a.status='Pending' or (m1.plan_id='professional' and m1.provider_status in ('active','pending','halted','authenticated') and not m1.cancel_at_cycle_end)) order by m1.created_at desc limit 1;
 if found then
   if m.plan_id<>p_plan then raise exception 'Finish or cancel the existing checkout before choosing another plan'; end if;
   return jsonb_build_object('membership',to_jsonb(m),'created',false);
 end if;
 insert into public.bhusurvey_memberships(user_id,request_id,plan_id,amount_paise)
 values(p_user,p_request,p_plan,case p_plan when 'day' then 5000 when 'weekly' then 10000 else 25000 end) returning * into m;
 return jsonb_build_object('membership',to_jsonb(m),'created',true);
end $$;

create function public.bhusurvey_record_charge(p_member text,p_payment text,p_start bigint,p_end bigint,p_refunded boolean) returns void
language plpgsql security invoker set search_path='' as $$
declare c public.bhusurvey_charges; m public.bhusurvey_memberships;
begin
 select * into m from public.bhusurvey_memberships where id=p_member for update;
 if not found or m.provider_id is null then raise exception 'Subscription is not ready'; end if;
 if p_end<=p_start or p_start<=0 or
   (m.plan_id='day' and p_end-p_start<>86400) or (m.plan_id='weekly' and p_end-p_start<>604800) or
   (m.plan_id='professional' and p_end-p_start>2764800) then raise exception 'Invalid billing period'; end if;
 select * into c from public.bhusurvey_charges where payment_id=p_payment;
 if found and (c.membership_id<>p_member or c.starts_at<>p_start or c.ends_at<>p_end) then raise exception 'Payment already belongs to another period'; end if;
 if m.plan_id<>'professional' and exists(select 1 from public.bhusurvey_charges where membership_id=p_member and payment_id<>p_payment) then raise exception 'Pass already has a payment'; end if;
 insert into public.bhusurvey_charges values(p_payment,p_member,p_start,p_end,p_refunded)
 on conflict(payment_id) do update set refunded=public.bhusurvey_charges.refunded or excluded.refunded;
end $$;

create function public.bhusurvey_allowance(p_user uuid,p_device text) returns jsonb
language plpgsql security invoker set search_path='' as $$
declare a record; quota integer; reserved integer; consumed integer; t bigint:=floor(extract(epoch from now()))::bigint;
begin
 perform pg_advisory_xact_lock(hashtextextended(p_user::text,0));
 if p_device !~ '^[a-f0-9]{32}$' then raise exception 'Invalid device identifier'; end if;
 select * into a from public.bhusurvey_membership_access where user_id=p_user and status='Active'
 order by case plan_id when 'professional' then 3 when 'weekly' then 2 else 1 end desc limit 1;
 if not found then raise exception 'No active paid subscription'; end if;
 quota:=case a.plan_id when 'day' then 3 when 'weekly' then 25 else null end;
 select reports into reserved from public.bhusurvey_report_leases where membership_id=a.id and starts_at=a.starts_at and device_id=p_device;
 if not found then
   select coalesce(sum(reports),0) into consumed from public.bhusurvey_report_leases where membership_id=a.id and starts_at=a.starts_at;
   reserved:=case when quota is null then 0 else greatest(0,quota-consumed) end;
   insert into public.bhusurvey_report_leases values(a.id,a.starts_at,p_device,reserved);
 end if;
 return jsonb_build_object('membershipId',a.id,'planId',a.plan_id,'userId',p_user,'deviceId',p_device,'startsAt',a.starts_at,'endsAt',a.ends_at,
 'reportLimit',quota,'reservedReports',reserved,'pdfConversion',a.plan_id<>'day','mapDiscountPercent',case when a.plan_id='professional' then 50 else 0 end,'serverTime',t);
end $$;

-- Apply map discount in the existing order transaction, never to client-supplied prices.
create function bhusurvey_private.subscription_map_price() returns trigger
language plpgsql security invoker set search_path='' as $$
begin
 if new.amount_paise>0 and exists(select 1 from public.bhusurvey_products where id=new.product_id and category='map') and
 exists(select 1 from public.bhusurvey_membership_access where user_id=new.user_id and plan_id='professional' and status='Active') then
   new.amount_paise:=(new.amount_paise+1)/2;
 end if;
 return new;
end $$;
create trigger subscription_map_price before insert on public.bhusurvey_orders for each row execute function bhusurvey_private.subscription_map_price();

revoke all on function bhusurvey_private.subscription_session(uuid,uuid),bhusurvey_private.subscription_map_price(),
 public.bhusurvey_subscription_session(uuid,uuid),public.bhusurvey_begin_membership(uuid,text,uuid),
 public.bhusurvey_record_charge(text,text,bigint,bigint,boolean),public.bhusurvey_allowance(uuid,text) from public,anon,authenticated;
grant execute on function bhusurvey_private.subscription_session(uuid,uuid),bhusurvey_private.subscription_map_price(),
 public.bhusurvey_subscription_session(uuid,uuid),public.bhusurvey_begin_membership(uuid,text,uuid),
 public.bhusurvey_record_charge(text,text,bigint,bigint,boolean),public.bhusurvey_allowance(uuid,text) to service_role;
