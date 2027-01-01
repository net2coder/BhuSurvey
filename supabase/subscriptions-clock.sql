alter table public.bhusurvey_memberships alter column created_at set default floor(extract(epoch from now()))::bigint;
create or replace function public.bhusurvey_allowance(p_user uuid,p_device text) returns jsonb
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
