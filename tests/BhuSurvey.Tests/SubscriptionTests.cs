using BhuSurvey.Contracts;

namespace BhuSurvey.Tests;

public class SubscriptionTests
{
    private static ReportAllowance Lease(string plan="day",long end=87400)=>new("member",plan,"user","device",1000,end,plan=="professional"?null:3,plan=="professional"?0:3,plan!="day",plan=="professional"?50:0,1000);
    [Fact] public void ApprovedPlansHaveIndependentBenefits()
    {
        Assert.Equal(5000,SubscriptionPlans.Day.PricePaise);Assert.Equal(3,SubscriptionPlans.Day.ReportLimit);
        Assert.True(SubscriptionPlans.Day.GuestAllowed);Assert.False(SubscriptionPlans.Day.PdfConversion);
        Assert.Equal(10000,SubscriptionPlans.Weekly.PricePaise);Assert.Equal(25,SubscriptionPlans.Weekly.ReportLimit);Assert.Equal(168,SubscriptionPlans.Weekly.Hours);
        Assert.False(SubscriptionPlans.Weekly.Recurring);Assert.False(SubscriptionPlans.Weekly.GuestAllowed);
        Assert.Equal(25000,SubscriptionPlans.Professional.PricePaise);Assert.Null(SubscriptionPlans.Professional.ReportLimit);
        Assert.True(SubscriptionPlans.Professional.Recurring);Assert.Equal(50,SubscriptionPlans.Professional.MapDiscountPercent);
    }
    [Fact] public void OfflineTimeUsesMonotonicClockDespiteSmallWallClockDrift()
    {
        var cache=new OfflineMembership(Lease(),9000,4000,1,1000);
        Assert.Equal(1060,cache.CurrentTime(8990,64000,1));Assert.Equal(1120,cache.CurrentTime(9120,64000,1));
    }
    [Fact] public void RebootAndRollbackRequireOnlineVerification()
    {
        var cache=new OfflineMembership(Lease(),9000,4000,2,1000);
        Assert.Null(cache.CurrentTime(9001,5000,3));Assert.Null(cache.CurrentTime(9001,3999,2));Assert.Null(cache.CurrentTime(8939,5000,2));
        Assert.False(cache.ActiveAt(null));
    }
    [Fact] public void ExpiryIsExclusiveAndHighWaterTimeCannotReverse()
    {
        var cache=new OfflineMembership(Lease(end:1100),9000,4000,1,1100);
        Assert.False(cache.ActiveAt(cache.CurrentTime(9000,4000,1)));
        Assert.True(cache.ActiveAt(1099));Assert.False(cache.ActiveAt(1100));Assert.False(cache.ActiveAt(999));
    }
    [Fact] public void RestoringSamePaidPeriodCannotResetConsumedReports()
    {
        var a=new OfflineMembership(Lease(),9000,4000,1,1000);
        var restored=a with {WallTime=9100,ElapsedMilliseconds=104000};
        Assert.Equal(a.UsageKey,restored.UsageKey);Assert.Equal(1,restored.RemainingReports(2));Assert.Equal(0,restored.RemainingReports(4));
        var elsewhere=a with {Allowance=a.Allowance with {ReservedReports=0}};Assert.Equal(0,elsewhere.RemainingReports(0));
    }
    [Fact] public void ProfessionalHasUnlimitedReportsOnlyWithinPaidPeriod()
    {
        var cache=new OfflineMembership(Lease("professional"),9000,4000,1,1000);
        Assert.Equal(int.MaxValue,cache.RemainingReports(10000));Assert.False(cache.ActiveAt(cache.Allowance.EndsAt));
    }
}
