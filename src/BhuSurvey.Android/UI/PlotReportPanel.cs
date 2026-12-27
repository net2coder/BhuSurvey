using Android.Content;
using Android.Graphics;
using Android.Print;
using Android.Views;
using BhuSurvey.Android.Services;
using BhuSurvey.Android.UI;
using BhuSurvey.Core.Field;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Rendering;
using SkiaSharp;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private const int PlotPdfSaveRequest=108;
    private SavedPlot? reportFieldPlot;
    private AreaBoundary? reportFieldPortion;
    private DrawingTextMatch? reportSearchMatch;
    private View? plotReportPage;
    private PdfPageView? plotPdfImage;
    private Bitmap? plotPdfBitmap;
    private CancellationTokenSource? plotReportRequest;
    private int plotPreviewGeneration;
    private bool plotPdfSaving;
    private CancellationTokenSource? reportPortionPick;

    private void GeneratePlotReport()=>GeneratePlotReportFor(null);
    private void GeneratePlotReportFor(AreaBoundary? designated,bool measured=false)
    {
        if(!HasDrawing())return;
        if(areaBusy||calibrating||reportPortionPick!=null){Hint("Finish selecting the boundary or calibration before generating a report.");return;}
        if(!fileOptions.Confirmed){ShowUnits();return;}
        var scene=canvas.Renderer!.Scene; var options=fileOptions;string drawing=fileLabel.Text??"Drawing",key=settingsKey;
        var saved=designated==null?reportFieldPlot:null;var portion=reportFieldPortion;var search=designated==null?reportSearchMatch:null;
        AreaBoundary? selected=designated??saved?.Boundary ?? (areaMode?areaBoundary:null);
        bool requireParent=designated!=null?measured:areaMode&&manualArea;
        if(designated==null&&saved==null&&search==null&&!areaMode&&measurement.AutoAreaOnClosure)
        {selected=measurement.ClosedRegions.LastOrDefault()?.Boundary;requireParent=true;}
        if(saved==null&&search==null&&selected==null){ReportSelectionNotice();return;}
        var visibility=scene.Layers.Select(l=>l.Visible).ToArray();
        var panel=FieldPanel();var status=Text("Checking the selected boundary…",14,theme.Muted);panel.AddView(status);
        var progress=new ProgressBar(this) {Indeterminate=true,ContentDescription="Generating plot report"};panel.AddView(progress);
        var content=new LinearLayout(this){Orientation=Orientation.Vertical};panel.AddView(content);
        OpenPage("Plot Report (PDF)","Current selection · generated offline",panel);
        plotReportPage=pageStack.Peek();var page=plotReportPage;
        var request=CancellationTokenSource.CreateLinkedTokenSource(PageToken(panel));plotReportRequest=request;
        string id=Guid.NewGuid().ToString("N"),path=PlotReportProvider.PathFor(this,id);
        _=Generate();
        async Task Generate()
        {
            try
            {
                var result=await Task.Run(()=>
                {
                    var token=request.Token;token.ThrowIfCancellationRequested();
                    var records=Plots.Read().Where(p=>p.DrawingKey==key).ToArray();
                    AreaBoundary parent;AreaBoundary? child;string number="";
                    if(saved!=null)
                    {
                        (parent,child,number)=ReportSelection.ResolveSaved(saved,portion,records,token);
                    }
                    else
                    {
                        if(search!=null)
                        {
                            if(!scene.IsVisible(search.Primitive))throw new ArgumentException("The searched plot is on a hidden layer. Reveal it and select it again.");
                            var detector=new AreaDetector(scene,visibility,token);
                            var detection=detector.Detect(search.Bounds.IsEmpty?search.Primitive.Points[0]:search.Bounds.Center,token);
                            selected=detection.Boundary??throw new ArgumentException(detection.Message);
                        }
                        if(selected==null)throw new ArgumentException("Select a closed plot first.");
                        (parent,child)=ReportSelection.Resolve(scene,selected,records.Where(p=>!p.ApproximateBoundary&&p.ParentId==null).Select(p=>p.Boundary),requireParent,token);
                    }
                    var report=PlotReport.Create(drawing,number,parent,child,options,scene.Source,token:token);
                    if(number.Length==0)
                    {
                        var ids=new List<int>();scene.Index.Query(parent.Bounds,ids);
                        var numbers=ids.Select(i=>scene.Primitives[i]).Where(p=>p.Kind==PrimitiveKind.Text&&scene.IsVisible(p))
                            .Select(p=>(Text:p.TextData is {Runs.Length:>0} t?string.Concat(t.Runs.Select(r=>r.Value)):p.Text,Point:p.Bounds.IsEmpty?p.Points[0]:p.Bounds.Center))
                            .Where(p=>PlotTextLayout.IsPlotNumber(p.Text)&&report.Original.Contains(p.Point,false)).Select(p=>p.Text.Trim()).Distinct().ToArray();
                        number=numbers.Length==1?numbers[0]:"";
                        if(search!=null&&PlotTextLayout.IsPlotNumber(search.Text)&&report.Original.Contains(search.Bounds.Center,false))number=search.Text.Trim();
                        report=report with {PlotNumber=number};
                    }
                    using var fontInput=Assets!.Open("NotoSansDevanagari.ttf");using var bytes=new MemoryStream();fontInput.CopyTo(bytes);byte[] fontBytes=bytes.ToArray();
                    using var fontData=SKData.CreateCopy(fontBytes);using var font=SKTypeface.FromData(fontData);
                    using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    {PlotReportPdf.Write(output,report,font,token);output.Flush(true);}
                    token.ThrowIfCancellationRequested();
                    return (Report:report,Font:fontBytes);
                },request.Token);
                if(destroyed||request.IsCancellationRequested||plotReportPage!=page||canvas.Renderer?.Scene!=scene){TryRemoveConversionTemp(path);return;}
                status.Text=result.Report.Type+" · "+(result.Report.PlotNumber.Length>0?"Plot "+result.Report.PlotNumber:"Plot number not identified");
                progress.Visibility=ViewStates.Gone;
                ShowPlotPdfPreview(content,result.Report,result.Font,id,path,page,PageToken(content));
            }
            catch(OperationCanceledException){TryRemoveConversionTemp(path);}
            catch(Exception ex)
            {
                TryRemoveConversionTemp(path);
                if(!destroyed&&plotReportPage==page){progress.Visibility=ViewStates.Gone;status.Text=ex is ArgumentException or InvalidOperationException?ex.Message:"The PDF could not be generated. Check available storage and retry.";FieldAction(content,"Return to drawing",ClosePage);}
                global::Android.Util.Log.Warn("BhuSurvey","Plot report: "+ex.Message);
            }
            finally{if(plotReportRequest==request)plotReportRequest=null;request.Dispose();}
        }
    }
    private void ReportSelectionNotice()
    {
        var panel=Panel();panel.AddView(Text("Select a closed plot or portion, then tap Plot Report (PDF).",14,theme.Muted));
        AlertDialog? notice=null;
        notice=ShowSheet("Select a plot","No report generated",panel,Button("Dismiss",()=>notice?.Dismiss()));
    }
    private void ShowPlotPdfPreview(LinearLayout panel,PlotReport report,byte[] font,string id,string path,View page,CancellationToken token,string? suggestedName=null)
    {
        var filename=FieldInput(panel,"PDF filename",suggestedName??report.Filename);
        plotPdfImage=new PdfPageView(this);var image=plotPdfImage;
        var frame=new AdaptivePreviewFrame(this,420);frame.AddView(image,new FrameLayout.LayoutParams(-1,-1));panel.AddView(frame,new LinearLayout.LayoutParams(-1,-2){TopMargin=Dp(12)});
        var controls=new LinearLayout(this){Orientation=Orientation.Horizontal};var pageLabel=Text("",12,theme.Muted);int current=0,count=PlotReportPdf.PageCount(report);
        var previous=Button("Previous");var next=Button("Next");
        controls.AddView(previous,new LinearLayout.LayoutParams(0,Dp(48),1));controls.AddView(Button("Fit page",image.Fit),new LinearLayout.LayoutParams(0,Dp(48),1));controls.AddView(next,new LinearLayout.LayoutParams(0,Dp(48),1));panel.AddView(controls);panel.AddView(pageLabel);
        async Task Render(int index)
        {
            int generation=++plotPreviewGeneration;current=index;previous.Enabled=next.Enabled=false;pageLabel.Text=$"Loading page {current+1} of {count}…";
            try
            {
                var preview=await Task.Run(()=>PdfPreview.Render(path,token,index),token);
                if(destroyed||token.IsCancellationRequested||plotReportPage!=page||generation!=plotPreviewGeneration){preview.Bitmap.Dispose();return;}
                image.SetPage(preview.Bitmap);plotPdfBitmap?.Dispose();plotPdfBitmap=preview.Bitmap;
                pageLabel.Text=$"Page {index+1} of {count} · pinch to zoom";
            }
            catch(OperationCanceledException){}
            catch(Exception){if(!destroyed&&plotReportPage==page)pageLabel.Text="Preview unavailable. Save or open the generated PDF below.";}
            finally{if(!destroyed&&plotReportPage==page&&generation==plotPreviewGeneration){previous.Enabled=current>0;next.Enabled=current<count-1;previous.Alpha=previous.Enabled?1:.4f;next.Alpha=next.Enabled?1:.4f;}}
        }
        previous.Click+=(_,_)=>_=Render(Math.Max(0,current-1));next.Click+=(_,_)=>_=Render(Math.Min(count-1,current+1));
        bool updating=false;var draftDetails=report.Details;
        FieldAction(panel,"Report details (optional)",()=>
        {
            if(updating){Hint("The report is updating.");return;}
            EditPlotReportDetails(draftDetails,async details=>
            {
                if(updating||token.IsCancellationRequested)return;
                updating=true;draftDetails=details;pageLabel.Text="Updating report…";
                string nextId=Guid.NewGuid().ToString("N"),nextPath=PlotReportProvider.PathFor(this,nextId);
                var updated=report with {Details=details};string name=filename.Text??report.Filename;
                try
                {
                    await Task.Run(()=>
                    {
                        using var data=SKData.CreateCopy(font);using var face=SKTypeface.FromData(data);
                        using var output=new FileStream(nextPath,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                        PlotReportPdf.Write(output,updated,face,token);output.Flush(true);
                    },token);
                    if(destroyed||token.IsCancellationRequested||plotReportPage!=page){TryRemoveConversionTemp(nextPath);return;}
                    plotPreviewGeneration++;if(image.Parent is ViewGroup group)group.RemoveView(image);image.Dispose();plotPdfBitmap?.Dispose();plotPdfBitmap=null;plotPdfImage=null;
                    panel.RemoveAllViews();ShowPlotPdfPreview(panel,updated,font,nextId,nextPath,page,token,name);
                }
                catch(OperationCanceledException){TryRemoveConversionTemp(nextPath);}
                catch(Exception ex)
                {
                    TryRemoveConversionTemp(nextPath);
                    if(!destroyed&&plotReportPage==page){pageLabel.Text="Report unchanged. "+(ex is ArgumentException?ex.Message:"Unable to update; retry.");Hint(pageLabel.Text);}
                }
                finally{updating=false;}
            });
        });
        string Name()
        {
            string name=(filename.Text??"").Trim();
            if(name.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase))name=name[..^4];
            if(name.Length is 0 or >150 || name.Any(c=>char.IsControl(c)||"/\\:*?\"<>|".Contains(c))||name is "." or "..")
                throw new ArgumentException("Enter a filename up to 150 characters without slashes or special path characters.");
            return name+".pdf";
        }
        void External(bool share)
        {
            if(updating){Hint("Wait for the updated report.");return;}
            try
            {
                var uri=PlotReportProvider.UriFor(id,Name());var intent=new Intent(share?Intent.ActionSend:Intent.ActionView);
                intent.SetType("application/pdf");intent.AddFlags(ActivityFlags.GrantReadUriPermission);
                intent.ClipData=ClipData.NewRawUri("Plot report",uri);
                if(share)intent.PutExtra(Intent.ExtraStream,uri);else intent.SetDataAndType(uri,"application/pdf");
                StartActivity(share?Intent.CreateChooser(intent,"Share plot report"):intent);
            }
            catch(ActivityNotFoundException){Hint("No compatible PDF app is installed. Use the preview or save the PDF.");}
            catch(ArgumentException ex){filename.Error=ex.Message;}
        }
        FieldAction(panel,"Save PDF",()=>
        {
            if(updating){Hint("Wait for the updated report.");return;}
            if(plotPdfSaving){Hint("Finish the current save first.");return;}
            try
            {
                var intent=new Intent(Intent.ActionCreateDocument);intent.AddCategory(Intent.CategoryOpenable);intent.SetType("application/pdf");intent.PutExtra(Intent.ExtraTitle,Name());
                preferences.SetString("report.pdf.pending",path);plotPdfSaving=true;StartActivityForResult(intent,PlotPdfSaveRequest);
            }
            catch(ArgumentException ex){filename.Error=ex.Message;}
            catch(ActivityNotFoundException){plotPdfSaving=false;preferences.SetString("report.pdf.pending","");Hint("No document picker is available.");}
        },true);
        FieldAction(panel,"Share PDF",()=>External(true));FieldAction(panel,"Open in PDF app",()=>External(false));
        FieldAction(panel,"Print",()=>
        {
            if(updating){Hint("Wait for the updated report.");return;}
            try
            {
                var manager=(PrintManager?)GetSystemService(PrintService)??throw new InvalidOperationException("Print services are unavailable.");
                manager.Print(Name(),new PlotReportPrintAdapter(report,font),new PrintAttributes.Builder()!.SetMediaSize(PrintAttributes.MediaSize.IsoA4!)!.SetMinMargins(PrintAttributes.Margins.NoMargins!)!.Build());
            }
            catch(ArgumentException ex){filename.Error=ex.Message;}
            catch(Exception ex){Hint("Printing could not start. "+ex.Message);}
        });
        panel.AddView(Text(report.North.Evidence,12,theme.Muted),new LinearLayout.LayoutParams(-1,-2){TopMargin=Dp(12)});
        FieldAction(panel,"Return to drawing",ClosePage);
        _=Render(0);
    }
    private async Task SavePlotPdf(global::Android.Net.Uri uri)
    {
        string path=preferences.GetString("report.pdf.pending");
        bool emptyDestination=false,completed=false;
        try
        {
            string root=CacheDir!.AbsolutePath+System.IO.Path.DirectorySeparatorChar;
            if(!path.StartsWith(root,StringComparison.Ordinal)||!System.IO.Path.GetFileName(path).StartsWith("plot-report-",StringComparison.Ordinal)||!File.Exists(path))throw new IOException("The generated report is unavailable. Generate it again.");
            await Task.Run(async()=>
            {
                using(var existing=ContentResolver!.OpenFileDescriptor(uri,"r"))
                {
                    if(existing?.StatSize!=0)throw new IOException("The destination is not confirmed empty. Choose a new filename to avoid overwriting a report.");
                    emptyDestination=true;
                }
                using var source=File.OpenRead(path);using var output=ContentResolver!.OpenOutputStream(uri,"w")??throw new IOException("The document provider cannot save this PDF.");
                await source.CopyToAsync(output,serviceLifetime.Token);await output.FlushAsync(serviceLifetime.Token);
                completed=true;
            },serviceLifetime.Token);
            if(!destroyed)Hint("PDF saved");
        }
        catch(OperationCanceledException){}
        catch(Exception ex){if(!destroyed)Hint("PDF not saved. "+ex.Message);}
        finally
        {
            if(emptyDestination&&!completed)
                try {await Task.Run(()=>global::Android.Provider.DocumentsContract.DeleteDocument(ContentResolver!,uri));}
                catch(Exception ex){global::Android.Util.Log.Warn("BhuSurvey","Incomplete report cleanup: "+ex.Message);}
            plotPdfSaving=false;preferences.SetString("report.pdf.pending","");
        }
    }
    private void PlotReportPageClosed(View page)
    {
        if(page!=plotReportPage)return;
        plotReportRequest?.Cancel();plotReportPage=null;plotPreviewGeneration++;
        if(plotPdfImage?.Parent is ViewGroup group)group.RemoveView(plotPdfImage);
        plotPdfImage?.Dispose();plotPdfImage=null;plotPdfBitmap?.Dispose();plotPdfBitmap=null;
        // Shared URIs remain readable after leaving preview. Old generated reports expire later.
        try
        {
            foreach(string file in Directory.EnumerateFiles(CacheDir!.AbsolutePath,"plot-report-*.pdf"))
                try {if(File.GetLastWriteTimeUtc(file)<DateTime.UtcNow.AddDays(-2))File.Delete(file);}catch(IOException){}
        }
        catch(IOException ex){global::Android.Util.Log.Warn("BhuSurvey","Report cache cleanup: "+ex.Message);}
    }
    private bool PickReportPortion(Vec2 point)
    {
        if(reportFieldPlot is not {} plot||plot.Partition is not {} partition)return false;
        reportPortionPick?.Cancel();
        var request=CancellationTokenSource.CreateLinkedTokenSource(serviceLifetime.Token);reportPortionPick=request;
        _=Pick();
        return true;
        async Task Pick()
        {
            try
            {
                var matches=await Task.Run(()=>partition.Parts.SelectMany(p=>p.Pieces).Where(b=>!partition.Approximate&&new ReportRegion(b,request.Token).Contains(point,false)).ToArray(),request.Token);
                if(destroyed||request.IsCancellationRequested||reportFieldPlot!=plot)return;
                if(matches.Length!=1){Hint("Tap inside one exact allocated portion, away from its boundary.");return;}
                reportFieldPortion=ReferenceEquals(reportFieldPortion,matches[0])?null:matches[0];
                canvas.AreaBoundary=reportFieldPortion??plot.Boundary;canvas.Invalidate();
                Hint(reportFieldPortion==null?"Full plot selected for PDF":"Selected portion ready for PDF");
            }
            catch(OperationCanceledException){}
            catch(ArgumentException ex){if(!destroyed&&!request.IsCancellationRequested)Hint(ex.Message);}
            catch(Exception ex){global::Android.Util.Log.Warn("BhuSurvey","Report portion selection: "+ex.Message);if(!destroyed&&!request.IsCancellationRequested)Hint("This portion could not be verified. Select it again.");}
            finally{if(reportPortionPick==request)reportPortionPick=null;request.Dispose();}
        }
    }
}
