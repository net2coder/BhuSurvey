using Android.Content;
using Android.OS;
using Android.Provider;
using BhuSurvey.Contracts;
using System.Text.Json;

namespace BhuSurvey.Android.Services;

/// <summary>Encrypted, device-bound offline allowances. No client response grants payment access.</summary>
internal sealed class SubscriptionVault(Context context)
{
    private sealed record State(string DeviceId,OfflineMembership? Active,Dictionary<string,int> Used,Dictionary<string,string> Pending);
    // Activity recreation can overlap cancellation of an old report with a new
    // screen. All instances must serialize access to the same atomic record.
    private static readonly object gate=new();
    private string FileName=>Path.Combine(context.FilesDir!.AbsolutePath,"subscription-usage.sealed");
    private int Boot=>Settings.Global.GetInt(context.ContentResolver,"boot_count",0);
    private static long Now=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    private State Load()
    {
        if(!File.Exists(FileName))return new(Guid.NewGuid().ToString("N"),null,[],[]);
        // Never replace corrupt counters with a fresh allowance. Recovery needs the server.
        try {return JsonSerializer.Deserialize<State>(TokenVault.Unseal(File.ReadAllBytes(FileName)))??throw new IOException("Empty subscription record.");}
        catch(Exception e) when(e is JsonException or Java.Lang.Exception){throw new IOException("Subscription storage could not be verified. Contact support before reinstalling.",e);}
    }
    private void Save(State value)
    {
        var bytes=TokenVault.Seal(JsonSerializer.SerializeToUtf8Bytes(value));string temporary=FileName+".tmp";
        using(var output=new FileStream(temporary,FileMode.Create,FileAccess.Write,FileShare.None)){output.Write(bytes);output.Flush(true);}
        File.Move(temporary,FileName,true);
    }
    public string DeviceId {get {lock(gate){var value=Load();if(!File.Exists(FileName))Save(value);return value.DeviceId;}}}
    public void Update(ReportAllowance allowance,string? account)
    {
        lock(gate)
        {
            var value=Load();var plan=SubscriptionPlans.Find(allowance.PlanId);
            if(plan==null||allowance.UserId!=account||allowance.DeviceId!=value.DeviceId||allowance.EndsAt<=allowance.ServerTime||allowance.StartsAt>allowance.ServerTime||allowance.ReservedReports<0||allowance.ReportLimit!=plan.ReportLimit||allowance.PdfConversion!=plan.PdfConversion||allowance.MapDiscountPercent!=plan.MapDiscountPercent||allowance.ReservedReports>(plan.ReportLimit??0))throw new IOException("The service returned an invalid subscription allowance.");
            Save(value with {Active=new(allowance,Now,SystemClock.ElapsedRealtime(),Boot,allowance.ServerTime)});
        }
    }
    public (ReportAllowance Allowance,int Remaining)? Access(string? account)
    {
        lock(gate)
        {
            var state=Load();var active=state.Active;if(active==null||active.Allowance.UserId!=account)return null;
            var time=active.CurrentTime(Now,SystemClock.ElapsedRealtime(),Boot);if(!active.ActiveAt(time))return null;
            Save(state with {Active=active with {LastObservedTime=time!.Value}});
            return(active.Allowance,active.RemainingReports(state.Used.GetValueOrDefault(active.UsageKey)));
        }
    }
    public string ReserveReport(string? account)
    {
        lock(gate)
        {
            if(Access(account) is not {Remaining:>0})throw new InvalidOperationException("No offline report allowance remains. Refresh your subscription or choose a plan.");
            var state=Load();string key=state.Active!.UsageKey,id=Guid.NewGuid().ToString("N");
            if(state.Active.Allowance.ReportLimit!=null)state.Used[key]=checked(state.Used.GetValueOrDefault(key)+1);
            state.Pending[id]=key;Save(state);return id;
        }
    }
    public void FinishReport(string id,bool success)
    {
        lock(gate)
        {
            var state=Load();if(!state.Pending.Remove(id,out string? key))return;
            if(!success&&state.Used.TryGetValue(key,out int used)&&used>0)state.Used[key]=used-1;
            Save(state);
        }
    }
    public void Invalidate(){lock(gate){var state=Load();Save(state with {Active=null});}}
}
