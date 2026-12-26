using Android.Graphics.Drawables;
using Android.Views;
using BhuSurvey.Android.UI;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private BackAction? toolBack;
    private bool backRegistered;
    private readonly HashSet<AlertDialog> visibleDialogs=[];
    private sealed class BackAction(Action action) : Java.Lang.Object,global::Android.Window.IOnBackInvokedCallback { public void OnBackInvoked()=>action(); }
    private void UpdateBackHandler()
    {
        if(!OperatingSystem.IsAndroidVersionAtLeast(33)) return;
        bool needed=!homeVisible||libraryVisible||pageStack.Count>0||previewHost?.Visibility==ViewStates.Visible||loadingPanel?.Visibility==ViewStates.Visible;
        toolBack??=new BackAction(HandleBack);
        if(needed&&!backRegistered) { OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(0,toolBack); backRegistered=true; }
        else if(!needed&&backRegistered) { OnBackInvokedDispatcher.UnregisterOnBackInvokedCallback(toolBack); backRegistered=false; }
    }
    public override void OnBackPressed()
    {
        if(loading!=null||!homeVisible||libraryVisible||pageStack.Count>0||previewHost?.Visibility==ViewStates.Visible) { HandleBack(); return; }
        if(!OperatingSystem.IsAndroidVersionAtLeast(33)) base.OnBackPressed(); else Finish();
    }
    private void HandleBack()
    {
        if(closingPage) return;
        if(loading!=null) { loading.Cancel(); loadingTitle.Text="Cancelling…"; }
        else if(loadingPanel?.Visibility==ViewStates.Visible) HideLoading();
        else if(previewHost?.Visibility==ViewStates.Visible) CloseDesignPreview();
        else if(pageStack.Count>0) ClosePage();
        else if(drawingSearchControls!=null) ClearDrawingSearch();
        else if(fieldCanvasActions!=null) { ClearFieldCanvas(); canvas.AreaPickMode=false; canvas.Invalidate(); ShowFieldTools(); }
        else if(homeVisible&&libraryVisible) CloseLibrary();
        else if(!homeVisible&&measurementPanel.Visibility==ViewStates.Visible) { if(measurementExpanded&&!calibrating) SetMeasurementExpanded(false); else FinishMeasure(); }
        else ShowHome();
    }
    private Drawable ControlBackground(bool selected)
    {
        var shape=Shape(selected?theme.Selected:theme.Raised,99,theme.IsDark&&!selected);
        return new RippleDrawable(global::Android.Content.Res.ColorStateList.ValueOf(global::Android.Graphics.Color.Argb(40,theme.Accent.R,theme.Accent.G,theme.Accent.B)),shape,null);
    }
    private void SelectControl(Button button,bool selected) { button.Selected=selected; button.Background=ControlBackground(selected); button.SetTextColor(selected?theme.OnSelected:paper); }
    private void SetIcon(Button button,string name,bool top=false)
    {
        var icon=new CadIcon(name,accent); icon.SetBounds(0,0,Dp(22),Dp(22)); button.CompoundDrawablePadding=Dp(top?2:12);
        button.SetCompoundDrawables(top?null:icon,top?icon:null,null,null); button.TooltipText=button.ContentDescription;
    }
    private Button IconButton(string icon,string label,Action action)
    {
        var button=Button("",action); button.ContentDescription=label; button.TooltipText=label; button.SetPadding(Dp(13),Dp(13),Dp(13),Dp(13)); SetIcon(button,icon); return button;
    }
    private AlertDialog ShowDialog(AlertDialog.Builder? builder)
    {
        var dialog=builder!.Create()!;
        dialog.Window?.SetWindowAnimations(MotionEnabled?Resource.Style.SheetMotion:0);
        dialog.Show(); StyleDialog(dialog); return dialog;
    }
    private void StyleDialog(AlertDialog dialog)
    {
        if(dialog.Window is not { } window) return;
        window.SetSoftInputMode(SoftInput.AdjustResize);
        visibleDialogs.Add(dialog);
        dialog.DismissEvent+=(_,_)=>visibleDialogs.Remove(dialog);
        window.SetWindowAnimations(MotionEnabled?Resource.Style.SheetMotion:0);
        // Dialogs own a window; they do not inherit the activity's system-bar icon mode.
        window.AddFlags(WindowManagerFlags.DrawsSystemBarBackgrounds);
        window.ClearFlags(WindowManagerFlags.TranslucentStatus|WindowManagerFlags.TranslucentNavigation);
        if(OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            int bars=(int)(WindowInsetsControllerAppearance.LightStatusBars|WindowInsetsControllerAppearance.LightNavigationBars);
            window.InsetsController?.SetSystemBarsAppearance(theme.IsDark?0:bars,bars);
        }
        else
        {
            var bars=SystemUiFlags.LightStatusBar|SystemUiFlags.LightNavigationBar;
            window.DecorView.SystemUiFlags=(window.DecorView.SystemUiFlags&~bars)|(theme.IsDark?0:bars);
        }
        var background=Shape(theme.Surface,24,theme.IsDark); window.SetBackgroundDrawable(background);
        window.SetGravity(GravityFlags.Bottom|GravityFlags.CenterHorizontal);
        var attributes=window.Attributes!; attributes.Y=Dp(8); attributes.DimAmount=.12f; window.Attributes=attributes;
        if(!theme.IsDark&&Window?.DecorView is { } decor)
        {
            // Android forces light status icons over a system dim layer. Draw the same
            // subtle backdrop in the activity so its white header keeps dark icons.
            window.ClearFlags(WindowManagerFlags.DimBehind);
            var scrim=new ColorDrawable(global::Android.Graphics.Color.Argb(31,0,0,0));
            scrim.SetBounds(0,0,decor.Width,decor.Height); decor.Overlay!.Add(scrim);
            dialog.DismissEvent+=(_,_)=> { decor.Overlay?.Remove(scrim); scrim.Dispose(); };
        }
        ResizeDialog(dialog);
        // Custom form content must scroll when landscape, enlarged fonts or the
        // keyboard leave less room than the form needs. Native dialog actions
        // remain outside this scroll region.
        var custom=window.DecorView.FindViewById<ViewGroup>(global::Android.Resource.Id.Custom);
        if(custom?.ChildCount==1&&custom.GetChildAt(0) is { } body&&body is not ScrollView)
        {
            custom.RemoveView(body);
            var scroll=new BoundedScrollView(this) { HeightFraction=.82f,FillViewport=false };
            scroll.AddView(body); custom.AddView(scroll,new ViewGroup.LayoutParams(-1,-2));
        }
        PrepareAccessibleControls(window.DecorView);
        void Fonts(View v)
        {
            if(v is TextView t && t.Typeface==null) t.Typeface=bodyFont;
            if(v is Button b) { b.SetAllCaps(false); b.StateListAnimator=null; }
            if(v is ViewGroup group) for(int i=0;i<group.ChildCount;i++) Fonts(group.GetChildAt(i)!);
        }
        Fonts(window.DecorView);
    }
    private void ResizeDialog(AlertDialog dialog)
    {
        int width=OperatingSystem.IsAndroidVersionAtLeast(30)?WindowManager!.CurrentWindowMetrics.Bounds.Width():Resources!.DisplayMetrics!.WidthPixels;
        dialog.Window?.SetLayout(Math.Min(Math.Max(Dp(240),width-Dp(16)),Dp(560)),ViewGroup.LayoutParams.WrapContent);
    }
    private void ShowWorkspaceMenu()
    {
        var panel=Card(0,theme.Soft); AlertDialog? sheet=null;
        void Row(string title,string icon,Action action,string? value=null)
        {
            if(panel.ChildCount>0) Divider(panel);
            panel.AddView(SettingRow(title,"",icon,value==null?null:Pill(value,mono:true),()=> { sheet?.Dismiss(); action(); }));
        }
        if(canvas.Renderer!=null) { Row("Find plot / khesra","Search",ShowDrawingSearch); Row("Drawing units","Units",ShowUnits,fileOptions.Confirmed?fileOptions.Unit:"Confirm"); Row("Reference scale","Scale",StartScale,$"×{fileOptions.Calibration:0.######}"); }
        Row("Drawing fonts","Fonts",ShowFonts);
        Row(canvas.Dark?"Switch to light canvas":"Switch to dark canvas","Background",()=> { canvas.Dark=!canvas.Dark; preferences.SetBool("darkCanvas",canvas.Dark); canvas.InvalidateDrawing(); });
        Row("Settings","Settings",ShowSettings);
        Row("PDF to DWG Converter","Open",ShowPdfConverter);
        Row("Field Toolkit","Map",ShowFieldTools);
        if(canvas.Renderer!=null) Row("Drawing details & diagnostics","Details",()=>ShowDrawingNotes());
        sheet=ShowSheet("Drawing Tools","Units, scale, fonts & diagnostics",panel);
    }
    private void ShowLoading(string title,string detail)
    {
        loadingOverlay.Visibility=ViewStates.Visible;
        loadingTitle.Text=title; loadingDetail.Text=detail; Reveal(loadingPanel); foreach(var b in toolbar.Values) { b.Enabled=false; b.Alpha=.35f; }
        UpdateBackHandler(); UpdateSurfaceAccessibility();
    }
    private void ReportLoading(CancellationTokenSource request,string title,string detail) => RunOnUiThread(()=> { if(!destroyed&&loading==request&&!request.IsCancellationRequested) { loadingTitle.Text=title; loadingDetail.Text=detail; } });
    private void HideLoading() { loadingPanel.Visibility=loadingOverlay.Visibility=ViewStates.Gone; UpdateToolbar(); UpdateSurfaceAccessibility(); ResumePendingFieldSelection(); }
    private void DismissDrawingNotice()
    {
        drawingNoticeDismissed=true;
        drawingNoticeRow.Visibility=ViewStates.Gone;
        UpdateWorkspaceInsets();
    }
    private void UpdateDrawingNotice()
    {
        var scene=canvas.Renderer?.Scene;
        int missing=canvas.Renderer?.VisibleMissingFontCount??0;
        drawingNotice.Text=scene?.Primitives.Length==0?"No visible model-space geometry · View details":$"{missing} missing font{(missing==1?"":"s")} · Review drawing fonts";
        drawingNoticeRow.Visibility=!drawingNoticeDismissed&&(missing>0||scene?.Primitives.Length==0)?ViewStates.Visible:ViewStates.Gone;
        UpdateWorkspaceInsets();
    }
}
