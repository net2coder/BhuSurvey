using Android.Views;
using Android.Webkit;
using System.Text.Json;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private sealed record DesignScreen(string Id,string Title,bool Upcoming);
    private DesignScreen[]? designCatalog;
    private LinearLayout? previewHost;
    private WebView? designPreview;
    private readonly Stack<string> previewHistory=new();
    private DesignScreen[] DesignCatalog()
    {
        if(designCatalog!=null) return designCatalog;
        using var stream=Assets!.Open("design/catalog.json"); designCatalog=JsonSerializer.Deserialize<DesignScreen[]>(stream)??[]; return designCatalog;
    }
    private void ShowScreenGallery()
    {
        var panel=Panel(); panel.SetPadding(Dp(16),Dp(16),Dp(16),Dp(16));
        panel.AddView(Text("Original supplied design references are preserved here. Use the live app navigation for accounts, purchases, downloads and field tools. Reference data is illustrative.",13,theme.Muted),new LinearLayout.LayoutParams(-1,-2) { BottomMargin=Dp(12) });
        foreach(var screen in DesignCatalog())
        {
            var card=Card(0); card.AddView(SettingRow(screen.Title,"Open original design reference","Details",action:()=>ShowDesignPreview(screen.Id))); panel.AddView(card,new LinearLayout.LayoutParams(-1,-2) { BottomMargin=Dp(8) });
        }
        OpenPage("Screen Designs","40 references · complete design inventory",panel);
    }
    private void ShowDesignPreview(string id)
    {
        if(!DesignCatalog().Any(s=>s.Id==id)) return;
        if(previewHost==null)
        {
            previewHost=new LinearLayout(this) { Orientation=Orientation.Vertical }; previewHost.SetBackgroundColor(ink);
            var bar=new LinearLayout(this) { Orientation=Orientation.Horizontal }; bar.SetPadding(Dp(12),Dp(4),Dp(12),Dp(4)); bar.SetGravity(GravityFlags.CenterVertical);
            bar.AddView(RoundIcon("Back","Back from design preview",()=>CloseDesignPreview()),new LinearLayout.LayoutParams(Dp(44),Dp(48)));
            var label=Text("ORIGINAL DESIGN REFERENCE",11,heading:true); bar.AddView(label,new LinearLayout.LayoutParams(0,-2,1) { LeftMargin=Dp(8) }); bar.AddView(RoundIcon("Close","Close design preview",HideDesignPreview),new LinearLayout.LayoutParams(Dp(44),Dp(48))); previewHost.AddView(bar);
            var note=Text("Illustrative source design. Use live app screens for accounts, purchases and downloads.",11,theme.Muted); note.SetPadding(Dp(16),0,Dp(16),Dp(8)); previewHost.AddView(note);
            designPreview=new WebView(this); designPreview.SetBackgroundColor(ink);
            designPreview.Settings.JavaScriptEnabled=false;
            designPreview.Settings.DomStorageEnabled=false;
            designPreview.Settings.AllowFileAccess=false;
            designPreview.Settings.AllowContentAccess=false;
            designPreview.Settings.BlockNetworkLoads=true;
            designPreview.Settings.MixedContentMode=MixedContentHandling.NeverAllow;
            designPreview.Settings.SetSupportMultipleWindows(false);
            designPreview.Settings.TextZoom=(int)(100*(Resources?.Configuration?.FontScale??1));
            designPreview.ImportantForAutofill=ImportantForAutofill.NoExcludeDescendants;
            designPreview.SetWebViewClient(new DesignAssetClient(this));
            previewHost.AddView(designPreview,new LinearLayout.LayoutParams(-1,0,1));
            ((FrameLayout)root.Parent!).AddView(previewHost,new FrameLayout.LayoutParams(-1,-1));
        }
        if(previewHost.Visibility!=ViewStates.Visible) previewHistory.Clear();
        if(previewHistory.Count==0||previewHistory.Peek()!=id) previewHistory.Push(id);
        previewHost.Visibility=ViewStates.Visible;
        UpdateSurfaceAccessibility();
        designPreview!.LoadUrl(DesignUrl(id)); UpdateBackHandler();
    }
    private string DesignUrl(string id)=>"https://appassets.androidplatform.net/"+(theme.IsDark?"design-dark/":"design/")+id+".html";
    private void CloseDesignPreview()
    {
        if(previewHistory.Count>1) { previewHistory.Pop(); designPreview!.LoadUrl(DesignUrl(previewHistory.Peek())); }
        else HideDesignPreview();
    }
    private void HideDesignPreview()
    {
        if(previewHost!=null) previewHost.Visibility=ViewStates.Gone;
        UpdateSurfaceAccessibility();
        previewHistory.Clear(); UpdateBackHandler();
    }
    private void DisposeDesignPreview()
    {
        designPreview?.StopLoading(); designPreview?.Destroy(); designPreview?.Dispose(); designPreview=null;
    }
    private void UpdateSurfaceAccessibility()
    {
        if(root.Parent is not FrameLayout shell) return;
        View? active=null;
        for(int i=shell.ChildCount-1;i>=0;i--) { var child=shell.GetChildAt(i); if(child?.Visibility==ViewStates.Visible) { active=child; break; } }
        for(int i=0;i<shell.ChildCount;i++) { var child=shell.GetChildAt(i)!; child.ImportantForAccessibility=child==active?ImportantForAccessibility.Auto:ImportantForAccessibility.NoHideDescendants; }
    }
    private void OpenDesignRoute(string id)
    {
        var screen=DesignCatalog().FirstOrDefault(s=>s.Id==id); if(screen==null) return;
        if(screen.Upcoming) { ShowDesignPreview(id); return; }
        HideDesignPreview(); CloseAllPages();
        switch(id)
        {
            case "bhusurvey_drawings_hub": ShowHome(); return;
            case "bhusurvey_all_drawings_search": ShowHome(); ShowLibrary(false); return;
            case "bhusurvey_settings_preferences": ShowSettings(); return;
            case "bhusurvey_drawing_fonts_shx": ShowFonts(); return;
            case "bhusurvey_object_snap_options": ShowSnapSettings(); return;
        }
        if(canvas.Renderer==null) { Hint("Open a drawing to use this live screen"); PickFile(); return; }
        ShowWorkspace();
        switch(id)
        {
            case "cad_canvas_floating_dock_expanded_measure": StartMeasure(); break;
            case "cad_canvas_contextual_loading_layers": ShowLayers(); break;
            case "bhusurvey_drawing_tools": ShowWorkspaceMenu(); break;
            case "bhusurvey_drawing_diagnostics": ShowDrawingNotes(); break;
        }
    }
    private sealed class DesignAssetClient(MainActivity owner) : WebViewClient
    {
        public override bool ShouldOverrideUrlLoading(WebView? view,IWebResourceRequest? request)
        {
            var uri=request?.Url;
            if(uri?.Scheme=="bhu-preview"&&uri.Host=="screen") owner.OpenDesignRoute(uri.LastPathSegment??"");
            return true;
        }
        public override WebResourceResponse? ShouldInterceptRequest(WebView? view,IWebResourceRequest? request)
        {
            var uri=request?.Url;
            if(uri?.Scheme=="https"&&uri.Host=="appassets.androidplatform.net")
            {
                string path=uri.Path?.TrimStart('/')??"";
                bool design=(path.StartsWith("design/",StringComparison.Ordinal)||path.StartsWith("design-dark/",StringComparison.Ordinal))&&!path.Contains("..")&&path.Count(c=>c=='/')==1&&(path.EndsWith(".html")||path.EndsWith(".css"));
                bool font=path is "SchibstedGrotesk.ttf" or "RedditSans.ttf" or "SplineSansMono.ttf" or "MaterialSymbols.ttf";
                if(design||font)
                {
                    try { return new WebResourceResponse(font?"font/ttf":path.EndsWith(".css")?"text/css":"text/html","UTF-8",owner.Assets!.Open(path)); }
                    catch(IOException) { }
                }
            }
            return new WebResourceResponse("text/plain","UTF-8",new MemoryStream());
        }
    }
}
