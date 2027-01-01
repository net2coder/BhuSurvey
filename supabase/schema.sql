-- Additive BhuSurvey service schema. Mobile clients only call the authenticated
-- Edge Function; catalogue files and all commerce writes remain server-owned.
create schema if not exists bhusurvey_private;
revoke all on schema bhusurvey_private from public, anon, authenticated;
grant usage on schema bhusurvey_private to service_role;

create table public.bhusurvey_products (
  id text primary key check (id ~ '^[a-f0-9]{32}$'),
  title text not null check (length(title) between 1 and 200),
  description text not null default '' check (length(description)<=12000),
  category text not null check (category in ('map','report','bantwara','plan')),
  location text not null default '', price_paise bigint not null check (price_paise between 0 and 100000000),
  currency text not null default 'INR' check (currency='INR'),
  file_name text not null default '', storage_path text not null default '',
  size bigint not null default 0, sha256 text not null default '', verification text not null default '',
  plan_days integer check (plan_days between 1 and 3650), offer_ends_at bigint,
  included_product_ids text[] not null default '{}', published boolean not null default false,
  constraint valid_resource check (
    (category='plan' and plan_days is not null and cardinality(included_product_ids) between 1 and 100 and size=0 and storage_path='') or
    (category<>'plan' and plan_days is null and cardinality(included_product_ids)=0 and size between 1 and 536870912 and
     sha256 ~ '^[A-Fa-f0-9]{64}$' and file_name ~* '\.(dwg|dxf|html|csv)$' and
     storage_path ~ '^[A-Za-z0-9][A-Za-z0-9/_-]*\.(dwg|dxf|html|csv)$'))
);
create index bhusurvey_products_catalogue on public.bhusurvey_products(title,id) where published;

create table public.bhusurvey_orders (
  id text primary key default replace(gen_random_uuid()::text,'-',''),
  user_id uuid not null references auth.users(id) on delete cascade,
  request_id uuid not null, product_id text not null references public.bhusurvey_products(id),
  title text not null, amount_paise bigint not null check (amount_paise>=0), currency text not null check(currency='INR'),
  status text not null default 'Pending' check(status in ('Pending','Paid','Refunded','Cancelled','Expired')),
  provider_id text unique, checkout_url text,
  created_at bigint not null default extract(epoch from now())::bigint,
  paid_at bigint, expires_at bigint, plan_days integer,
  included_product_ids text[] not null default '{}',
  unique(user_id,request_id)
);
create index bhusurvey_orders_user_created on public.bhusurvey_orders(user_id,created_at desc);
create index bhusurvey_orders_product on public.bhusurvey_orders(product_id);
create index bhusurvey_orders_access on public.bhusurvey_orders(user_id,product_id,expires_at) where status='Paid';
create table public.bhusurvey_notices (
  id text primary key default replace(gen_random_uuid()::text,'-',''),
  user_id uuid not null references auth.users(id) on delete cascade,
  event_id text not null, title text not null, message text not null,
  created_at bigint not null default extract(epoch from now())::bigint, read boolean not null default false,
  unique(user_id,event_id)
);
create index bhusurvey_notices_user_created on public.bhusurvey_notices(user_id,created_at desc);
create table public.bhusurvey_rate_limits (
  user_id uuid not null references auth.users(id) on delete cascade,
  minute bigint not null, count integer not null check(count>0), primary key(user_id,minute)
);
create index bhusurvey_rate_limits_expiry on public.bhusurvey_rate_limits(minute);

alter table public.bhusurvey_products enable row level security;
alter table public.bhusurvey_orders enable row level security;
alter table public.bhusurvey_notices enable row level security;
alter table public.bhusurvey_rate_limits enable row level security;
revoke all on public.bhusurvey_products,public.bhusurvey_orders,public.bhusurvey_notices,public.bhusurvey_rate_limits from anon,authenticated;
grant all on public.bhusurvey_products,public.bhusurvey_orders,public.bhusurvey_notices,public.bhusurvey_rate_limits to service_role;
-- Explicit service policies also document the access model for advisors. No client write policy.
create policy service_only on public.bhusurvey_products to service_role using(true) with check(true);
create policy service_only on public.bhusurvey_orders to service_role using(true) with check(true);
create policy service_only on public.bhusurvey_notices to service_role using(true) with check(true);
create policy service_only on public.bhusurvey_rate_limits to service_role using(true) with check(true);

-- Auth.getUser verifies the JWT. This private lookup additionally rejects revoked
-- sessions immediately, rather than accepting a logged-out JWT until expiry.
create function bhusurvey_private.session_active(p_user uuid,p_session uuid) returns boolean
language sql stable security definer set search_path='' as $$
  select exists(select 1 from auth.sessions s join auth.users u on u.id=s.user_id
    where s.id=p_session and s.user_id=p_user and u.email_confirmed_at is not null
    and (s.not_after is null or s.not_after>now()) and (u.banned_until is null or u.banned_until<now()));
$$;
revoke all on function bhusurvey_private.session_active(uuid,uuid) from public,anon,authenticated;
grant execute on function bhusurvey_private.session_active(uuid,uuid) to service_role;
create function public.bhusurvey_session_active(p_user uuid,p_session uuid) returns boolean
language sql stable security invoker set search_path='' as $$
  select bhusurvey_private.session_active(p_user,p_session);
$$;

create function public.bhusurvey_rate_limit(p_user uuid) returns boolean
language plpgsql security invoker set search_path='' as $$
declare m bigint:=floor(extract(epoch from now())/60); n integer;
begin
  delete from public.bhusurvey_rate_limits where minute<m-10;
  insert into public.bhusurvey_rate_limits values(p_user,m,1)
    on conflict(user_id,minute) do update set count=public.bhusurvey_rate_limits.count+1 returning count into n;
  return n<=120;
end $$;

create function public.bhusurvey_create_order(p_user uuid,p_product text,p_request uuid,p_payments_ready boolean) returns jsonb
language plpgsql security invoker set search_path='' as $$
declare p public.bhusurvey_products; o public.bhusurvey_orders; t bigint:=extract(epoch from now())::bigint;
begin
  -- Serialize per account across all function instances and make retries idempotent.
  perform pg_advisory_xact_lock(hashtextextended(p_user::text,0));
  select * into o from public.bhusurvey_orders where user_id=p_user and request_id=p_request;
  if found then return jsonb_build_object('order',to_jsonb(o),'created',false); end if;
  select * into p from public.bhusurvey_products where id=p_product and published;
  if not found then raise exception 'Resource not found' using errcode='P0002'; end if;
  if p.offer_ends_at is not null and p.offer_ends_at<=t then raise exception 'This offer has expired'; end if;
  if exists(select 1 from public.bhusurvey_orders where user_id=p_user and status='Paid' and
    (expires_at is null or expires_at>t) and (product_id=p.id or p.id=any(included_product_ids))) then
    raise exception 'This resource is already in your library'; end if;
  if p.plan_days is not null and (select count(distinct id) from public.bhusurvey_products where id=any(p.included_product_ids) and published and plan_days is null)<>cardinality(p.included_product_ids) then
    raise exception 'Some plan resources are no longer available'; end if;
  if p.price_paise>0 and not p_payments_ready then raise exception 'Payments are not configured'; end if;
  insert into public.bhusurvey_orders(user_id,request_id,product_id,title,amount_paise,currency,plan_days,included_product_ids,status,paid_at,expires_at)
    values(p_user,p_request,p.id,p.title,p.price_paise,p.currency,p.plan_days,p.included_product_ids,
      case when p.price_paise=0 then 'Paid' else 'Pending' end,
      case when p.price_paise=0 then t end,case when p.price_paise=0 and p.plan_days is not null then t+p.plan_days*86400::bigint end)
    returning * into o;
  if o.status='Paid' then insert into public.bhusurvey_notices(user_id,event_id,title,message)
    values(p_user,o.id||':Paid','Resource added',o.title||' is now available in your library.'); end if;
  return jsonb_build_object('order',to_jsonb(o),'created',true);
end $$;

create function public.bhusurvey_apply_payment(p_order text,p_status text) returns jsonb
language plpgsql security invoker set search_path='' as $$
declare o public.bhusurvey_orders; t bigint:=extract(epoch from now())::bigint;
begin
  if p_status not in ('Pending','Paid','Refunded','Cancelled','Expired') then raise exception 'Invalid payment state'; end if;
  select * into o from public.bhusurvey_orders where id=p_order for update;
  if not found then raise exception 'Order not found' using errcode='P0002'; end if;
  if o.status='Refunded' or o.status=p_status or (o.status='Paid' and p_status<>'Refunded') then return to_jsonb(o); end if;
  update public.bhusurvey_orders set status=p_status,
    paid_at=case when p_status='Paid' then coalesce(paid_at,t) else paid_at end,
    expires_at=case when p_status='Paid' and paid_at is null and plan_days is not null then t+plan_days*86400::bigint else expires_at end
    where id=p_order returning * into o;
  insert into public.bhusurvey_notices(user_id,event_id,title,message)
    values(o.user_id,o.id||':'||p_status,case when p_status='Paid' then 'Resource unlocked' else 'Order updated' end,o.title||': '||p_status||'.')
    on conflict(user_id,event_id) do nothing;
  return to_jsonb(o);
end $$;

revoke all on function public.bhusurvey_session_active(uuid,uuid),public.bhusurvey_rate_limit(uuid),
  public.bhusurvey_create_order(uuid,text,uuid,boolean),public.bhusurvey_apply_payment(text,text) from public,anon,authenticated;
grant execute on function public.bhusurvey_session_active(uuid,uuid),public.bhusurvey_rate_limit(uuid),
  public.bhusurvey_create_order(uuid,text,uuid,boolean),public.bhusurvey_apply_payment(text,text) to service_role;

insert into storage.buckets(id,name,public,file_size_limit,allowed_mime_types)
  values('bhusurvey-resources','bhusurvey-resources',false,536870912,
    array['application/octet-stream','application/acad','application/dwg','application/dxf','image/vnd.dwg','image/vnd.dxf','text/html','text/csv']);
-- No anon/authenticated storage policies: the service checks ownership before streaming.
