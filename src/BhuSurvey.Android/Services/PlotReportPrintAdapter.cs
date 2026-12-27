using Android.OS;
using Android.Print;
using BhuSurvey.Core.Field;
using BhuSurvey.Rendering;
using SkiaSharp;

namespace BhuSurvey.Android.Services;

internal sealed class PlotReportPrintAdapter(PlotReport report,byte[] fontBytes):PrintDocumentAdapter
{
    public override void OnLayout(PrintAttributes? oldAttributes,PrintAttributes? newAttributes,CancellationSignal? cancellationSignal,LayoutResultCallback? callback,Bundle? extras)
    {
        if(cancellationSignal?.IsCanceled==true){callback?.OnLayoutCancelled();return;}
        var info=new PrintDocumentInfo.Builder(report.Filename)!.SetContentType(PrintContentType.Document)!.SetPageCount(PlotReportPdf.PageCount(report))!.Build()!;
        callback?.OnLayoutFinished(info,true);
    }
    private sealed class Cancel(CancellationTokenSource source):Java.Lang.Object,CancellationSignal.IOnCancelListener
    { public void OnCancel()=>source.Cancel(); }
    public override async void OnWrite(PageRange[]? pages,ParcelFileDescriptor? destination,CancellationSignal? cancellationSignal,WriteResultCallback? callback)
    {
        using var cancel=new CancellationTokenSource();using var listener=new Cancel(cancel);
        cancellationSignal?.SetOnCancelListener(listener);
        try
        {
            if(destination==null)throw new IOException("The print destination is unavailable.");
            var ranges=pages??[PageRange.AllPages!];
            bool Include(int index)=>ranges.Any(r=>index>=r.Start&&index<=r.End);
            await Task.Run(()=>
            {
                using var fontData=SKData.CreateCopy(fontBytes);using var font=SKTypeface.FromData(fontData);
                using var output=new FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle((IntPtr)destination.Fd,false),FileAccess.Write);
                PlotReportPdf.Write(output,report,font,cancel.Token,Include);
            },cancel.Token);
            callback?.OnWriteFinished(ranges);
        }
        catch(System.OperationCanceledException){callback?.OnWriteCancelled();}
        catch(Exception){callback?.OnWriteFailed("The report could not be printed. Retry or save the PDF.");}
        finally{cancellationSignal?.SetOnCancelListener(null);}
    }
}
