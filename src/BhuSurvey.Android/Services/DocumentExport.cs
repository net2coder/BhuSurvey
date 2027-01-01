using Android.Content;
using Android.Provider;

namespace BhuSurvey.Android.Services;

/// <summary>SAF exports only write a confirmed new document; app-owned originals stay intact.</summary>
internal static class DocumentExport
{
    public static Task Save(Context context,string path,global::Android.Net.Uri uri,CancellationToken token)=>Task.Run(async()=>
    {
        bool emptyDestination=false,completed=false;
        try
        {
            token.ThrowIfCancellationRequested();
            using(var source=File.OpenRead(path))
            {
                using(var existing=context.ContentResolver!.OpenFileDescriptor(uri,"r"))
                {
                    if(existing?.StatSize!=0) throw new IOException("The destination is not confirmed empty. Choose a new filename to avoid overwriting an existing file.");
                    emptyDestination=true;
                }
                using(var output=context.ContentResolver.OpenOutputStream(uri,"w")??throw new IOException("The document provider could not create the exported file."))
                {
                    await source.CopyToAsync(output,token);
                    await output.FlushAsync(token);
                }
            }
            // Closing a provider stream can still fail. Only now is success safe to report.
            completed=true;
        }
        finally
        {
            if(emptyDestination&&!completed)
                try { DocumentsContract.DeleteDocument(context.ContentResolver!,uri); }
                catch(Exception ex) { global::Android.Util.Log.Warn("BhuSurvey","Incomplete export cleanup: "+ex.Message); }
        }
    },token);
}
