using Android.App.Job;
using Android.Content;
using Android.Content.PM;
using BhuSurvey.Contracts;

namespace BhuSurvey.Android.Services;

public static class NotificationUpdates
{
    public const int JobId=5401;
    public static void Schedule(Context context,bool enabled)
    {
        var jobs=(JobScheduler)context.GetSystemService(Context.JobSchedulerService)!;jobs.Cancel(JobId);if(!enabled)return;
        var component=new ComponentName(context,Java.Lang.Class.FromType(typeof(StoreNotificationJob)));
        var job=new JobInfo.Builder(JobId,component)!.SetRequiredNetworkType(NetworkType.Any)!.SetPeriodic(60*60*1000)!.SetBackoffCriteria(15*60*1000,BackoffPolicy.Exponential)!.Build();jobs.Schedule(job!);
    }
    public static bool Permitted(Context context)=>!OperatingSystem.IsAndroidVersionAtLeast(33)||context.CheckSelfPermission("android.permission.POST_NOTIFICATIONS")==Permission.Granted;
    public static void Show(Context context,string id,string title,string message)
    {
        if(!Permitted(context))return;var manager=(NotificationManager)context.GetSystemService(Context.NotificationService)!;
        manager.CreateNotificationChannel(new NotificationChannel("account-updates","Account & resource updates",NotificationImportance.Default) {Description="Updates checked periodically from your BhuSurvey service."});
        var intent=new Intent(context,typeof(MainActivity));intent.PutExtra("showNotifications",true);intent.AddFlags(ActivityFlags.SingleTop|ActivityFlags.ClearTop);
        var pending=PendingIntent.GetActivity(context,0,intent,PendingIntentFlags.Immutable|PendingIntentFlags.UpdateCurrent);
        using var builder=new Notification.Builder(context,"account-updates");builder.SetSmallIcon(Resource.Drawable.ic_notification)!.SetContentTitle(title)!.SetContentText(message)!.SetStyle(new Notification.BigTextStyle()!.BigText(message))!.SetContentIntent(pending)!.SetAutoCancel(true)!.SetVisibility(NotificationVisibility.Private);
        manager.Notify(id,0,builder.Build());
    }
    public static async Task Fetch(Context context,CancellationToken token)
    {
        var prefs=new LocalPreferences(context);string endpoint=prefs.GetString("store.endpoint",SupabaseConnection.ProjectUrl);if(!prefs.GetBool("service.notifications",false)||endpoint.Length==0||!Permitted(context))return;
        try {StoreClient.ValidateEndpoint(endpoint);}catch(ArgumentException){return;}
        using var client=new StoreClient(context,endpoint);if(!client.SignedIn)return;var items=await client.Get<NoticeInfo[]>("/api/notifications",true,token);
        var seen=prefs.GetString("notifications.seen","").Split(',',StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        foreach(var item in items.Where(n=>!n.Read&&!seen.Contains(n.Id)).OrderBy(n=>n.CreatedAt).TakeLast(5)) {Show(context,item.Id,item.Title,item.Message);seen.Add(item.Id);}
        prefs.SetString("notifications.seen",string.Join(',',items.Select(n=>n.Id).Where(seen.Contains).Take(100)));
    }
}
[Service(Name="app.bhusurvey.viewer.StoreNotificationJob",Exported=false,Permission="android.permission.BIND_JOB_SERVICE")]
public sealed class StoreNotificationJob:JobService
{
    private CancellationTokenSource? request;
    public override bool OnStartJob(JobParameters? parameters)
    {
        request?.Cancel();var cancel=new CancellationTokenSource(TimeSpan.FromMinutes(2));request=cancel;
        _=Task.Run(async()=> {bool retry=false;try{await NotificationUpdates.Fetch(this,cancel.Token);}catch(Exception){retry=!cancel.IsCancellationRequested;}finally{if(!cancel.IsCancellationRequested)JobFinished(parameters,retry);if(request==cancel)request=null;cancel.Dispose();}});return true;
    }
    public override bool OnStopJob(JobParameters? parameters) {request?.Cancel();request=null;return true;}
}
