using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.Provider;
using Android.Views;
using BhuSurvey.Android.UI;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
using AColor = Android.Graphics.Color;

namespace BhuSurvey.Android;

[Activity(Name="app.bhusurvey.viewer.MainActivity",Label="BhuSurvey",MainLauncher=true,Exported=true,ConfigurationChanges=ConfigChanges.Orientation|ConfigChanges.ScreenSize|ConfigChanges.UiMode,WindowSoftInputMode=SoftInput.AdjustResize)]
public partial class MainActivity : Activity
{
    private DrawingView canvas=null!;
    private TextView fileLabel=null!,status=null!,scaleLabel=null!;
    private LinearLayout root=null!;
    private CancellationTokenSource? loading;
    private string fileKey="";
    private string settingsKey="";
    private bool destroyed;
    private ThemeTokens theme=null!;
    private LinearLayout loadingPanel=null!;
    private TextView loadingTitle=null!,loadingDetail=null!;
    private Button drawingNotice=null!;
    private LinearLayout drawingNoticeRow=null!;
    private bool drawingNoticeDismissed;
    private bool awaitingFirstFrame;
    private AColor ink=AColor.Rgb(18,27,28),paper=AColor.Rgb(240,235,221),accent=AColor.Rgb(229,185,109);
    private bool systemDark;
    private double[]? restoredPoints,restoredCamera;
    private string? restoringDocument,restoringTool;
    private bool restoring;
    private readonly SemaphoreSlim importGate=new(1,1);
    private int openUriGeneration;
    private readonly Dictionary<string,Button> toolbar=[];
    private Typeface? bodyFont,displayFont;
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        preferences=new Services.LocalPreferences(this);
        recents=Core.Library.RecentDrawings.Deserialize(preferences.GetString("recentDrawings","[]"));
        systemDark=(Resources!.Configuration!.UiMode & global::Android.Content.Res.UiMode.NightMask)==global::Android.Content.Res.UiMode.NightYes;
        theme=ThemeTokens.For(systemDark); ink=theme.Background; paper=theme.Text; accent=theme.Accent;
        bodyFont=new Typeface.Builder(Assets!,"RedditSans.ttf").SetFontVariationSettings("'wght' 400")!.Build();
        displayFont=new Typeface.Builder(Assets!,"SchibstedGrotesk.ttf").SetFontVariationSettings("'wght' 600")!.Build();
        monoFont=new Typeface.Builder(Assets!,"SplineSansMono.ttf").SetFontVariationSettings("'wght' 500")!.Build();
        CadIcon.Initialize(Assets!);
        drawingNoticeDismissed=savedInstanceState?.GetBoolean("drawingNoticeDismissed",false)??false;
        BuildUi();
        var recovery=RecoverConvertedDrawingLibrary();
        homePosition=savedInstanceState?.GetInt("homeScroll",0)??0; homeScroll.Post(()=>homeScroll.ScrollTo(0,homePosition));
        // A new Open-with request must recheck the bytes, even when a provider
        // reuses the same URI for an updated file. Recreation resumes our copy.
        bool newDocument=savedInstanceState==null&&Intent?.Action==Intent.ActionView&&Intent.Data!=null;
        if(!newDocument&&savedInstanceState?.GetBoolean("converter",false)==true) { ShowPdfConverter(); }
        else if(savedInstanceState?.GetString("document") is { Length:>0 } document && !savedInstanceState.GetBoolean("home"))
        {
            restoring=true; restoringDocument=document; restoringTool=savedInstanceState.GetString("tool");
            restoredPoints=savedInstanceState.GetDoubleArray("points"); restoredCamera=savedInstanceState.GetDoubleArray("camera"); RestoreToolState(restoringTool);
            if(document=="sample:field-sketch") OpenSample(); else _=OpenUri(global::Android.Net.Uri.Parse(document)!);
        }
        else if(savedInstanceState==null && Intent?.Action==Intent.ActionView && Intent.Data!=null) _=OpenUri(Intent.Data);
        else if(savedInstanceState==null&&Intent?.GetBooleanExtra("showNotifications",false)==true) ShowNotifications();
        else if(savedInstanceState==null&&recents.Items.Count==0&&!preferences.GetBool("onboarding.complete",false)) _=OnboardAfterRecovery(recovery);
        Services.NotificationUpdates.Schedule(this,preferences.GetBool("service.notifications",false)&&ServiceConfigured);
    }
    private async Task OnboardAfterRecovery(Task recovery)
    {
        await recovery;
        if(!destroyed&&homeVisible&&pageStack.Count==0&&recents.Items.Count==0&&!preferences.GetBool("onboarding.complete",false)) ShowOnboarding();
    }
    protected override void OnNewIntent(Intent? intent) { base.OnNewIntent(intent); if(intent!=null)Intent=intent; if(intent?.Action==Intent.ActionView && intent.Data!=null) _=OpenUri(intent.Data); else if(intent?.GetBooleanExtra("showNotifications",false)==true) ShowNotifications(); }
    private int Dp(float value)=>(int)(value*(Resources?.DisplayMetrics?.Density??1)+.5f);
    private TextView Label(string text,float size,AColor color)
    {
        var view=new TextView(this) { Text=text,TextSize=size,Typeface=bodyFont }; view.SetTextColor(color); view.SetPadding(Dp(8),Dp(4),Dp(8),Dp(4)); return view;
    }
    private Button Button(string text,Action? click=null)
    {
        var button=new Button(this) { Text=text,TextSize=14,Typeface=displayFont,StateListAnimator=null,Gravity=GravityFlags.Center }; button.SetAllCaps(false); button.SetTextColor(accent); button.SetSingleLine(false); button.SetMaxLines(3);
        button.SetPadding(Dp(12),0,Dp(12),0); button.SetMinWidth(0); button.SetMinimumWidth(0);
        button.Background=ControlBackground(false);
        button.SetMinHeight(Dp(48)); button.SetMinimumHeight(Dp(48)); if(click!=null) button.Click+=(_,_)=>click(); button.LayoutChange+=(_,_)=>CenterButtonContents(button); return button;
    }
    private void BuildUi()
    {
        root=new LinearLayout(this) { Orientation=Orientation.Vertical }; root.SetBackgroundColor(ink);
        var shell=new FrameLayout(this); shell.SetOnApplyWindowInsetsListener(new SafeInsets()); shell.SetBackgroundColor(theme.Header);
        var header=new LinearLayout(this) { Orientation=Orientation.Horizontal }; header.SetBackgroundColor(theme.Header); header.SetGravity(GravityFlags.CenterVertical); header.SetPadding(Dp(8),0,Dp(8),0);
        header.AddView(RoundIcon("Home","Home · recent drawings",ShowHome,theme.HeaderControl,theme.OnHeader),new LinearLayout.LayoutParams(Dp(44),Dp(48)));
        var names=new LinearLayout(this) { Orientation=Orientation.Vertical }; names.SetGravity(GravityFlags.CenterVertical);
        fileLabel=Label("BhuSurvey",16,theme.OnHeader); fileLabel.Typeface=displayFont; fileLabel.SetSingleLine(true); fileLabel.Ellipsize=global::Android.Text.TextUtils.TruncateAt.Middle;
        fileLabel.SetPadding(Dp(8),0,Dp(4),0); names.AddView(fileLabel);
        header.AddView(names,new LinearLayout.LayoutParams(0,Dp(48),1));
        scaleLabel=Label("",11,theme.OnHeader); scaleLabel.Typeface=monoFont; scaleLabel.Background=Shape(theme.HeaderControl,99); scaleLabel.SetPadding(Dp(10),Dp(4),Dp(10),Dp(4)); scaleLabel.Gravity=GravityFlags.Center; scaleLabel.SetMinHeight(Dp(44)); scaleLabel.SetMinWidth(Dp(56)); scaleLabel.Click+=(_,_)=>ShowUnits(); scaleLabel.ContentDescription="Drawing units and active reference scale";
        header.AddView(scaleLabel,new LinearLayout.LayoutParams(-2,-2) { RightMargin=Dp(6) }); header.AddView(RoundIcon("More","Drawing tools and settings",ShowWorkspaceMenu,theme.HeaderControl,theme.OnHeader),new LinearLayout.LayoutParams(Dp(44),Dp(48))); root.AddView(header);
        if(theme.IsDark) Divider(root);
        workspaceFrame=new FrameLayout(this); canvas=new DrawingView(this); canvas.PointPlaced+=PlacePoint; workspaceFrame.AddView(canvas,new FrameLayout.LayoutParams(-1,-1));
        canvas.AreaTapped+=DetectArea; canvas.FrameReady+=()=> { if(awaitingFirstFrame) { awaitingFirstFrame=false; HideLoading(); } };
        canvas.RenderFailed+=()=> { if(awaitingFirstFrame) { awaitingFirstFrame=false; HideLoading(); Error("The drawing preview could not be rendered. Try reopening the file or hiding complex layers."); } };
        canvas.Dark=preferences.GetBool("darkCanvas",systemDark); canvas.SnapEnabled=preferences.GetBool("snap",true); canvas.SnapTypes=(Core.Tools.SnapKind)(int)preferences.GetFloat("snapTypes",31); canvas.Thickness=Math.Clamp(preferences.GetFloat("thickness",1),.5f,4);
        snapBadge=Pill("Snap · On",theme.Surface,theme.Accent,true); snapBadge.Click+=(_,_)=>ShowSnapSettings(); snapBadge.SetMinHeight(Dp(44)); workspaceFrame.AddView(snapBadge,new FrameLayout.LayoutParams(-2,-2,GravityFlags.Top|GravityFlags.Left) { LeftMargin=Dp(16),TopMargin=Dp(8) });
        workspaceSearch=RoundIcon("Search","Find plot / khesra in drawing",ShowDrawingSearch,theme.Surface);
        workspaceFrame.AddView(workspaceSearch,new FrameLayout.LayoutParams(Dp(48),Dp(48),GravityFlags.Top|GravityFlags.Right) { RightMargin=Dp(8),TopMargin=Dp(8) });
        compactFit=RoundIcon("Fit","Fit",()=>canvas.Fit(),theme.Surface);
        workspaceFrame.AddView(compactFit,new FrameLayout.LayoutParams(Dp(48),Dp(48),GravityFlags.Top|GravityFlags.Right) { RightMargin=Dp(8),TopMargin=Dp(60) });
        drawingNoticeRow=new LinearLayout(this) { Orientation=Orientation.Horizontal,Visibility=ViewStates.Gone };
        drawingNoticeRow.SetGravity(GravityFlags.CenterVertical);
        drawingNotice=Button("",()=> { if(canvas.Renderer?.Scene.Primitives.Length==0) ShowDrawingNotes(); else ShowFonts(); }); drawingNotice.TextSize=11; drawingNotice.SetMaxLines(2); drawingNotice.Ellipsize=global::Android.Text.TextUtils.TruncateAt.End;
        drawingNoticeRow.AddView(drawingNotice,new LinearLayout.LayoutParams(0,-2,1) { RightMargin=Dp(8) });
        drawingNoticeRow.AddView(RoundIcon("Close","Dismiss drawing notification",DismissDrawingNotice,theme.Raised),new LinearLayout.LayoutParams(Dp(48),Dp(48)));
        workspaceFrame.AddView(drawingNoticeRow,new FrameLayout.LayoutParams(-1,-2,GravityFlags.Top) { LeftMargin=Dp(16),RightMargin=Dp(16),TopMargin=Dp(56) });
        root.AddView(workspaceFrame,new LinearLayout.LayoutParams(-1,0,1));
        workspaceControls=new LinearLayout(this) { Orientation=Orientation.Vertical };
        workspaceScroll=new BoundedScrollView(this) { FillViewport=false }; workspaceScroll.AddView(workspaceControls);
        workspaceFrame.AddView(workspaceScroll,new FrameLayout.LayoutParams(-1,-2,GravityFlags.Bottom|GravityFlags.CenterHorizontal) { LeftMargin=Dp(16),RightMargin=Dp(16),BottomMargin=Dp(12) });
        workspaceScroll.LayoutChange+=(_,_)=>UpdateWorkspaceInsets();
        drawingNoticeRow.LayoutChange+=(_,_)=>UpdateWorkspaceInsets();
        workspaceFrame.LayoutChange+=(_,e)=> { if(e.Right-e.Left!=e.OldRight-e.OldLeft||e.Bottom-e.Top!=e.OldBottom-e.OldTop) UpdateWorkspaceLayout(); };
        CreateMeasurementPanel();
        CreateCompactMeasurement();
        status=Label("",12,theme.Muted); // Legacy status sink; contextual instructions live in the measurement panel.
        var tools=new LinearLayout(this) { Orientation=Orientation.Horizontal,Background=Shape(theme.Navigation,99,true),Elevation=Dp(3) }; tools.SetPadding(Dp(2),Dp(2),Dp(2),Dp(2)); workspaceToolbar=tools;
        var actions=new (string,Action)[] { ("Plot Report (PDF)",GeneratePlotReport),("Layers",ShowLayers),("Measure",StartMeasure),("Snap",ToggleSnap),("Fit",()=>canvas.Fit()) };
        foreach(var (name,action) in actions) { var button=Button("",action); button.ContentDescription=name; button.TextSize=10; button.SetPadding(Dp(10),0,Dp(10),0); toolbar[name]=button; tools.AddView(button,new LinearLayout.LayoutParams(0,Dp(48),1)); }
        toolbar["Snap"].LongClick+=(_,_)=>ShowSnapSettings(); UpdateToolbar(); workspaceControls.AddView(tools,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(4) });
        shell.AddView(root,new FrameLayout.LayoutParams(-1,-1));
        BuildHome(shell);
        pageHost=new FrameLayout(this) { Visibility=ViewStates.Gone,Clickable=true }; shell.AddView(pageHost,new FrameLayout.LayoutParams(-1,-1));
        loadingPanel=Card(); loadingPanel.Elevation=Dp(6); loadingPanel.Clickable=true; loadingPanel.Visibility=ViewStates.Gone;
        loadingTitle=Text("Opening drawing",16,heading:true); loadingPanel.AddView(loadingTitle);
        loadingDetail=Text("Reading local file…",12,theme.Muted); loadingPanel.AddView(loadingDetail,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(4),BottomMargin=Dp(8) });
        var progress=new ProgressBar(this,null,global::Android.Resource.Attribute.ProgressBarStyleHorizontal) { Indeterminate=true,ContentDescription="Drawing import in progress" }; progress.IndeterminateTintList=global::Android.Content.Res.ColorStateList.ValueOf(theme.Accent); loadingPanel.AddView(progress,new LinearLayout.LayoutParams(-1,Dp(6)));
        loadingPanel.AddView(Button("Cancel import",()=> { loading?.Cancel(); loadingTitle.Text="Cancelling…"; if(loading==null) HideLoading(); }),new LinearLayout.LayoutParams(-1,Dp(48)) { TopMargin=Dp(4) });
        loadingOverlay=new FrameLayout(this) { Visibility=ViewStates.Gone,Clickable=true }; loadingOverlay.SetBackgroundColor(AColor.Argb(28,0,0,0));
        loadingOverlay.AddView(loadingPanel,new FrameLayout.LayoutParams(-1,-2,GravityFlags.Top) { LeftMargin=Dp(16),RightMargin=Dp(16),TopMargin=Dp(72) }); shell.AddView(loadingOverlay,new FrameLayout.LayoutParams(-1,-1));
        SetContentView(shell); ShowHome();
        PrepareAccessibleControls(shell);
    }
    private void PickFile()
    {
        if(loading!=null) { loading.Cancel(); status.Text="Cancelling import…"; return; }
        var intent=new Intent(Intent.ActionOpenDocument); intent.SetType("*/*"); intent.AddCategory(Intent.CategoryOpenable);
        intent.PutExtra(Intent.ExtraLocalOnly,true);
        string initial=locateIdentity is { } locating?recents.Find(locating)?.Uri??"":preferences.GetString("lastDrawingUri");
        if(initial.StartsWith("content:",StringComparison.Ordinal)) intent.PutExtra(DocumentsContract.ExtraInitialUri,global::Android.Net.Uri.Parse(initial));
        intent.AddFlags(ActivityFlags.GrantReadUriPermission|ActivityFlags.GrantPersistableUriPermission); StartActivityForResult(intent,101);
    }
    protected override void OnActivityResult(int requestCode,Result resultCode,Intent? data)
    {
        base.OnActivityResult(requestCode,resultCode,data);
        if(requestCode==PdfPickerRequest) {
            if(resultCode==Result.Ok&&data?.Data is {} pdf) {
                try { ContentResolver!.TakePersistableUriPermission(pdf,ActivityFlags.GrantReadUriPermission); } catch(Java.Lang.SecurityException) { }
                _=SelectConversionPdf(pdf);
            }
            return;
        }

        if(requestCode==103) { if(resultCode==Result.Ok&&data?.Data!=null) _=WritePlotReport(data.Data); else preferences.SetString("report.pending",""); return; }
        if(requestCode==PlotPdfSaveRequest) { if(resultCode==Result.Ok&&data?.Data is {} reportUri)_=SavePlotPdf(reportUri);else{plotPdfSaving=false;preferences.SetString("report.pdf.pending","");}return; }
        if(requestCode==ConvertedCopyRequest) { if(resultCode==Result.Ok&&data?.Data!=null) _=SaveConvertedCopy(data.Data); else preferences.SetString("converter.export", ""); return; }
        if(requestCode==101&&resultCode!=Result.Ok) { locateIdentity=null; pendingFieldSelection=false; }
        if(requestCode==FontPicker && resultCode==Result.Ok && data?.Data!=null) { _=ImportFont(data.Data); return; }
        if(requestCode==101 && resultCode==Result.Ok && data?.Data!=null)
        {
            try { ContentResolver!.TakePersistableUriPermission(data.Data,data.Flags&ActivityFlags.GrantReadUriPermission); } catch(Java.Lang.SecurityException) { }
            string? reconnect=locateIdentity; locateIdentity=null;
            _=OpenUri(data.Data,reconnect);
        }
    }
    private async Task OpenUri(global::Android.Net.Uri uri,string? reconnect=null)
    {
        try {await OpenUriCore(uri,reconnect);}
        catch(Exception e){global::Android.Util.Log.Error("BhuSurvey",e.ToString());if(!destroyed)Error("The document could not be opened. "+e.Message);}
    }
    private async Task OpenUriCore(global::Android.Net.Uri uri,string? reconnect=null)
    {
        if(uri.Scheme is not ("content" or "file")) { Error("Open a local DWG, DXF or PDF using the system file picker."); return; }
        int generation=++openUriGeneration;
        var metadata=await Task.Run(()=> {
            string name=DocumentName(uri);
            string? path=DocumentSourcePath(uri);
            return (Name:name,Path:path);
        });
        if(destroyed||generation!=openUriGeneration) return;
        string name=Core.Library.DocumentLocation.LeafName(metadata.Name); sourcePaths[uri.ToString()!]=metadata.Path;
        if(IsPdf(uri,name)) {if(!destroyed&&generation==openUriGeneration)await SelectConversionPdf(uri,name);return;}
        if(destroyed||generation!=openUriGeneration)return;
        
        string? ownedRasterDirectory=null;
        if(uri.Scheme=="file"&&uri.Path is { } localPath)
        {
            string ownedRoot=System.IO.Path.Combine(FilesDir!.AbsolutePath,"pdf-imports")+System.IO.Path.DirectorySeparatorChar;
            string? directory=System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(localPath));
            // Only legacy session subfolders have raster attachments/PDF paint
            // semantics. New flat DWGs use ordinary CAD foreground colors.
            if(directory?.StartsWith(ownedRoot,StringComparison.Ordinal)==true)
            {
                ownedRasterDirectory=directory;
            }
        }
        if(System.IO.Path.GetExtension(name).ToLowerInvariant() is not (".dwg" or ".dxf")&&metadata.Path is { } source&&System.IO.Path.GetExtension(source).ToLowerInvariant() is ".dwg" or ".dxf") name=Core.Library.DocumentLocation.LeafName(source);
        await LoadDrawing(name,uri.ToString()!,async(path,token)=>
        {
            using var input=ContentResolver!.OpenInputStream(uri)??throw new IOException("The document provider did not return a file.");
            using var output=File.Create(path); var buffer=new byte[81920]; long total=0; int read;
            while((read=await input.ReadAsync(buffer,token))>0) { total+=read; if(total>512L*1024*1024) throw new DrawingReadException("This file exceeds the 512 MB phone import limit."); await output.WriteAsync(buffer.AsMemory(0,read),token); }
        },reconnect,rasterDirectory:ownedRasterDirectory);
    }
    private async Task LoadDrawing(string name,string key,Func<string,CancellationToken,Task> copy,string? reconnect=null,string? rasterDirectory=null,bool addRecent=true)
    {
        openUriGeneration++;
        SaveWorkspace();
        loading?.Cancel(); var request=new CancellationTokenSource(); loading=request;
        CancelAreaWork(); ClearDrawingSearch(); FinishMeasure(); awaitingFirstFrame=false; ShowLoading("Opening drawing",name);
        string path=System.IO.Path.Combine(CacheDir!.AbsolutePath,"bhu-"+Guid.NewGuid()+".cad");
        try
        {
            var imported=await Task.Run(async()=>
            {
                await importGate.WaitAsync(request.Token);
                try
                {
                    await copy(path,request.Token); ReportLoading(request,"Reading drawing","Preparing geometry…");
                    string format=DrawingFileFormat.Detect(path);
                    if(format.Length==0) throw new DrawingReadException("This file does not contain a recognizable DWG or DXF drawing. Select the original CAD file with the system picker.");
                    name=DrawingFileFormat.DisplayName(name,format);
                    // File managers and SAF can issue different URIs for identical bytes.
                    // A local content fingerprint keeps units/calibration stable across both routes.
                    string fingerprint;
                    using(var input=File.OpenRead(path)) fingerprint="sha256:"+Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(input,request.Token));
                    var scene=CadFileLoader.Load(path,request.Token,rasterDirectory); request.Token.ThrowIfCancellationRequested(); ReportLoading(request,"Preparing view","Resolving drawing fonts…");
                    var result=new SceneRenderer(scene,DrawingFontFiles());
                    DrawingPreview? preview=null;
                    try { preview=CreateDrawingPreview(result); } catch(Exception ex) { global::Android.Util.Log.Warn("BhuSurvey","Preview unavailable: "+ex.Message); }
                    return (Renderer:result,Fingerprint:fingerprint,Preview:preview);
                }
                finally { importGate.Release(); }
            },request.Token);
            var renderer=imported.Renderer;
            if(destroyed||request.IsCancellationRequested) { renderer.Dispose(); return; }
            // Keep dismissal through activity recreation, but show relevant notices
            // when the user explicitly opens or reopens a drawing.
            if(!restoring||key!=restoringDocument) drawingNoticeDismissed=false;
            fileKey=key; settingsKey=imported.Fingerprint; awaitingFirstFrame=true; loadingTitle.Text="Drawing view"; loadingDetail.Text="Rendering first frame…";
            RestoreRecentWorkspace(key,imported.Fingerprint,renderer,reconnect);
            CloseAllPages(); ShowWorkspace(); canvas.SetScene(renderer); fileLabel.Text=name; fileLabel.ContentDescription=name;
            UpdateDrawingNotice();
            OnDrawingOpened();
            if(!addRecent)return;
            string identity=DocumentIdentity(key);
            // Keep all previously granted routes; a revoked or temporary URI can fall
            // back to a working picker grant without asking for storage permission.
            foreach(var alias in recents.Items.Where(x=>x.Uri==key&&x.Identity!=identity).ToArray()) { recents.Remove(alias.Identity); RemovePreview(alias.Id); }
            var recent=recents.Open(identity,key,name,DateTimeOffset.UtcNow); recents.SetSourcePath(identity,sourcePaths.GetValueOrDefault(key)); recents.SetFingerprint(identity,imported.Fingerprint); checkedDocuments.Remove(identity); PersistRecents();
            if(HasPersistentRead(key)) preferences.SetString("lastDrawingUri",key);
            if(imported.Preview!=null) _=SavePreview(recent.Id,imported.Preview);
        }
        catch(System.OperationCanceledException) { if(!destroyed&&loading==request) { restoring=false; restoredTool=null; restoredPoints=restoredCamera=null; locateIdentity=null; Hint("Import cancelled"); } }
        catch(Exception e) { if(!destroyed&&loading==request) { restoring=false; restoredTool=null; restoredPoints=restoredCamera=null; if(recents.Find(DocumentIdentity(key)) is { } recent && e is not DrawingReadException) { recents.MarkUnavailable(recent.Identity); PersistRecents(); RenderHome(); ShowUnavailable(recent); } else Error(e is DrawingReadException?e.Message:"This file could not be opened. Check that it is stored on the device and try again."); } }
        finally { try { File.Delete(path); } catch(IOException) { } if(loading==request) { loading=null; if(!destroyed) { if(!awaitingFirstFrame) HideLoading(); if(pendingMultiPlotSeeds!=null) RestoreMultiPlots(); } } request.Dispose(); }
    }
    private async void OpenSample() => await LoadDrawing("Field-sketch.dxf","sample:field-sketch",async(path,token)=> { using var input=Assets!.Open("Field-sketch.dxf"); using var output=File.Create(path); await input.CopyToAsync(output,token); });
    private void Error(string message) => ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Drawing unavailable")!.SetMessage(message)!.SetPositiveButton("Try another file",(_,_)=>PickFile())!.SetNegativeButton("Close",(_,_)=>{}));
    private void Hint(string message) => Toast.MakeText(this,message,ToastLength.Short)!.Show();
    private bool HasDrawing() { if(canvas.Renderer!=null) return true; Hint("Open a drawing first"); return false; }
    partial void OnDrawingOpened();
    private void ToggleSnap() { canvas.SnapEnabled=!canvas.SnapEnabled; preferences.SetBool("snap",canvas.SnapEnabled); UpdateToolbar(); Hint(canvas.SnapEnabled?"Snap on · hold for options":"Snap off"); canvas.Invalidate(); }
    private void UpdateToolbar()
    {
        bool measuring=measurementPanel?.Visibility==ViewStates.Visible;
        foreach(var (name,button) in toolbar)
        {
            bool enabled=loadingPanel?.Visibility!=ViewStates.Visible&&(name=="Open"||canvas.Renderer!=null); button.Enabled=enabled; button.Alpha=enabled?1:.35f;
            bool active=name=="Measure"?measuring:name=="Snap"&&!measuring&&canvas.SnapEnabled;
            button.Text=""; button.Background=active?Shape(theme.NavigationSelected,99):null; button.SetTextColor(theme.OnNavigationSelected); button.ContentDescription=name; if(name=="Plot Report (PDF)")button.TooltipText=name;
            var icon=new CadIcon(name,active?theme.OnNavigationSelected:theme.OnNavigation); icon.SetBounds(0,0,Dp(20),Dp(20)); button.SetCompoundDrawables(icon,null,null,null); button.CompoundDrawablePadding=Dp(4);
            if(button.LayoutParameters is LinearLayout.LayoutParams lp&&lp.Weight!=1) { lp.Weight=1; button.LayoutParameters=lp; }
        }
        if(snapBadge!=null) { snapBadge.Text=canvas.SnapEnabled?"● Snap · On":"Snap · Off"; snapBadge.ContentDescription="Object snap options"; }
        UpdateCompactMeasurement();
        UpdateBackHandler();
    }
    protected override void OnSaveInstanceState(Bundle outState)
    {
        // A second configuration change can arrive while the restored document
        // is still loading. Preserve the incoming state until its renderer is ready.
        bool resuming=restoring&&canvas.Renderer==null&&restoringDocument!=null;
        SaveWorkspace(); outState.PutBoolean("converter",converterPage!=null||convertedPage!=null); outState.PutBoolean("home",!resuming&&homeVisible); outState.PutInt("homeScroll",homeScroll.ScrollY);
        outState.PutString("document",resuming?restoringDocument:fileKey);
        outState.PutBoolean("drawingNoticeDismissed",drawingNoticeDismissed);
        outState.PutString("tool",resuming?restoringTool:CaptureToolState());
        outState.PutDoubleArray("points",resuming?restoredPoints:measurement.Points.SelectMany(p=>new[] { p.X,p.Y }).ToArray());
        outState.PutDoubleArray("camera",resuming?restoredCamera:[canvas.Camera.Center.X,canvas.Camera.Center.Y,canvas.Camera.PixelsPerUnit]); base.OnSaveInstanceState(outState);
    }
    protected override void OnPause() { SaveWorkspace(); base.OnPause(); }
    public override void OnConfigurationChanged(global::Android.Content.Res.Configuration newConfig)
    {
        base.OnConfigurationChanged(newConfig);
        bool dark=(newConfig.UiMode & global::Android.Content.Res.UiMode.NightMask)==global::Android.Content.Res.UiMode.NightYes;
        if(dark!=systemDark) Recreate();
        else { UpdateWorkspaceLayout(); UpdateToolbar(); UpdateScaleLabel(); foreach(var dialog in visibleDialogs.ToArray()) ResizeDialog(dialog); if(measurementPanel.Visibility==ViewStates.Visible&&!calibrating) { SelectMeasureTab(distanceTab,!areaMode); SelectMeasureTab(areaTab,areaMode); } }
    }
    protected override void OnDestroy() { destroyed=true; if(plotReportPage is {} reportPage) PlotReportPageClosed(reportPage); reportPortionPick?.Cancel(); CompletePageMotion(); foreach(var page in pageLifetimes.Keys.ToArray()) CancelPageWork(page); serviceLifetime.Cancel(); downloadRequest?.Cancel(); store?.Dispose(); subscriptionStore?.Dispose(); partitionRequest?.Cancel(); homeGeneration++; loading?.Cancel(); CancelAreaWork(); ReleaseMultiPlots(); DisposeConverter(); DisposeHomePreviews(); DisposeDesignPreview(); if(OperatingSystem.IsAndroidVersionAtLeast(33)&&backRegistered&&toolBack!=null) OnBackInvokedDispatcher.UnregisterOnBackInvokedCallback(toolBack); toolBack?.Dispose(); canvas.Dispose(); bodyFont?.Dispose(); displayFont?.Dispose(); monoFont?.Dispose(); base.OnDestroy(); }
    private sealed class SafeInsets : Java.Lang.Object,View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View? view,WindowInsets? insets)
        {
            if(view!=null && insets!=null)
            {
                if(OperatingSystem.IsAndroidVersionAtLeast(30)) { var i=insets.GetInsets(WindowInsets.Type.SystemBars()|WindowInsets.Type.DisplayCutout()|WindowInsets.Type.Ime()); view.SetPadding(i.Left,i.Top,i.Right,i.Bottom); }
                else { view.SetPadding(insets.SystemWindowInsetLeft,insets.SystemWindowInsetTop,insets.SystemWindowInsetRight,insets.SystemWindowInsetBottom); }
            }
            return insets!;
        }
    }
}
