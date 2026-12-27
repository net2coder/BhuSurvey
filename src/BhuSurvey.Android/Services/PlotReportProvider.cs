using Android.Content;
using Android.Database;
using Android.OS;
using Android.Provider;

namespace BhuSurvey.Android.Services;

/// <summary>Read-only, per-URI sharing of generated reports. Never exposes the cache directory.</summary>
[ContentProvider(new[]{"app.bhusurvey.viewer.plotreports"},Exported=false,GrantUriPermissions=true)]
public sealed class PlotReportProvider : ContentProvider
{
    public override bool OnCreate()=>true;
    public static string PathFor(Context context,string id)
    {
        if(!Guid.TryParseExact(id,"N",out _))throw new Java.Lang.SecurityException("Invalid report identifier.");
        return System.IO.Path.Combine(context.CacheDir!.AbsolutePath,"plot-report-"+id+".pdf");
    }
    public static global::Android.Net.Uri UriFor(string id,string name)=>new global::Android.Net.Uri.Builder()!.Scheme("content")!.Authority("app.bhusurvey.viewer.plotreports")!.AppendPath(id)!.AppendPath(name)!.Build()!;
    public override string GetType(global::Android.Net.Uri uri)=>"application/pdf";
    private static string Id(global::Android.Net.Uri uri)=>uri.PathSegments is {Count:2} parts?parts[0]:throw new Java.Lang.SecurityException("Invalid report URI.");
    public override ParcelFileDescriptor? OpenFile(global::Android.Net.Uri uri,string mode)
    {
        if(mode!="r")throw new Java.Lang.SecurityException("Reports are read-only.");
        return ParcelFileDescriptor.Open(new Java.IO.File(PathFor(Context!,Id(uri))),ParcelFileMode.ReadOnly);
    }
    public override ICursor? Query(global::Android.Net.Uri uri,string[]? projection,string? selection,string[]? selectionArgs,string? sortOrder)
    {
        var file=new FileInfo(PathFor(Context!,Id(uri)));
        var columns=projection??[IOpenableColumns.DisplayName,IOpenableColumns.Size];var cursor=new MatrixCursor(columns);
        var row=cursor.NewRow()!;
        foreach(string column in columns)row.Add(column==IOpenableColumns.DisplayName?(Java.Lang.Object?)new Java.Lang.String(uri.LastPathSegment??"Plot_Report.pdf"):column==IOpenableColumns.Size?Java.Lang.Long.ValueOf(file.Length):null);
        return cursor;
    }
    public override global::Android.Net.Uri? Insert(global::Android.Net.Uri uri,ContentValues? values)=>throw new Java.Lang.SecurityException("Read-only.");
    public override int Delete(global::Android.Net.Uri uri,string? selection,string[]? selectionArgs)=>throw new Java.Lang.SecurityException("Read-only.");
    public override int Update(global::Android.Net.Uri uri,ContentValues? values,string? selection,string[]? selectionArgs)=>throw new Java.Lang.SecurityException("Read-only.");
}
