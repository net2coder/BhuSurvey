namespace BhuSurvey.Contracts;

public sealed record SubscriptionPlan(string Id,string Title,long PricePaise,int? Hours,int? ReportLimit,bool PdfConversion,int MapDiscountPercent,bool Recurring,bool GuestAllowed);
public static class SubscriptionPlans
{
    public static readonly SubscriptionPlan Day=new("day","Day Pass",5000,24,3,false,0,false,true);
    public static readonly SubscriptionPlan Weekly=new("weekly","Weekly Pass",10000,168,25,true,0,false,false);
    public static readonly SubscriptionPlan Professional=new("professional","Professional",25000,null,null,true,50,true,false);
    public static SubscriptionPlan[] All=>[Professional,Day,Weekly];
    public static SubscriptionPlan? Find(string id)=>All.FirstOrDefault(p=>p.Id==id);
}
public sealed record SubscriptionCatalogue(SubscriptionPlan[] Plans,bool PaymentsReady,bool GuestReady,string? Message);
public sealed record Membership(string Id,string PlanId,string Status,long? StartsAt,long? EndsAt,string? CheckoutUrl,bool CancelAtCycleEnd,string? ProviderStatus);
public sealed record MembershipState(Membership? Active,Membership[] Purchases,long ServerTime,bool IsGuest,string? Email);
public sealed record MembershipCheckout(string PlanId,string RequestId);
public sealed record ReportAllowance(string MembershipId,string PlanId,string UserId,string DeviceId,long StartsAt,long EndsAt,int? ReportLimit,int ReservedReports,bool PdfConversion,int MapDiscountPercent,long ServerTime);
public sealed record AllowanceRequest(string DeviceId);

// Pure state rules shared by the device cache and regression tests. No drawing data.
public sealed record OfflineMembership(ReportAllowance Allowance,long WallTime,long ElapsedMilliseconds,int BootCount,long LastObservedTime)
{
    public long? CurrentTime(long wallTime,long elapsedMilliseconds,int bootCount)
    {
        if(bootCount!=BootCount||elapsedMilliseconds<ElapsedMilliseconds||wallTime<WallTime-60)return null;
        long monotonic=Allowance.ServerTime+(elapsedMilliseconds-ElapsedMilliseconds)/1000;
        return Math.Max(LastObservedTime,Math.Max(monotonic,Allowance.ServerTime+Math.Max(0,wallTime-WallTime)));
    }
    public bool ActiveAt(long? time)=>time is {} t&&t>=Allowance.StartsAt&&t<Allowance.EndsAt;
    public string UsageKey=>Allowance.MembershipId+":"+Allowance.StartsAt;
    public int RemainingReports(int used)=>Allowance.ReportLimit==null?int.MaxValue:Math.Max(0,Allowance.ReservedReports-Math.Max(0,used));
}
