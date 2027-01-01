using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using BhuSurvey.Android.UI;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private Typeface? monoFont;
    private FrameLayout pageHost=null!,workspaceFrame=null!;
    private LinearLayout workspaceControls=null!;
    private TextView snapBadge=null!;
    private readonly Stack<View> pageStack=new();
    private readonly Dictionary<View,CancellationTokenSource> pageLifetimes=[];

    private CancellationToken PageToken(View view)
    {
        for(View? parent=view;parent!=null;parent=parent.Parent as View)
            if(pageLifetimes.TryGetValue(parent,out var lifetime)) return lifetime.Token;
        return serviceLifetime.Token;
    }
    private void CancelPageWork(View page)
    {
        if(pageLifetimes.Remove(page,out var lifetime)) { lifetime.Cancel(); lifetime.Dispose(); }
    }

    private GradientDrawable Shape(Color color,float radius=20,bool border=false)
    {
        var shape=new GradientDrawable(); shape.SetColor(color); shape.SetCornerRadius(Dp(radius));
        if(border) shape.SetStroke(Dp(1),theme.Border); return shape;
    }
    private GradientDrawable BottomRound(Color color)
    {
        var shape=Shape(color,0,theme.IsDark); shape.SetCornerRadii([0,0,0,0,Dp(24),Dp(24),Dp(24),Dp(24)]); return shape;
    }
    private void CenterButtonContents(Button button)
    {
        var left=button.GetCompoundDrawables()?[0]; if(button.Width==0) return;
        float text=button.Paint!.MeasureText(button.Text??"");
        if(left==null) { if(text>button.Width-button.PaddingLeft-button.PaddingRight) button.SetPadding(Dp(4),button.PaddingTop,Dp(4),button.PaddingBottom); return; }
        int width=left.Bounds.Width()+(text>0?button.CompoundDrawablePadding+(int)Math.Ceiling(text):0);
        int padding=Math.Max(Dp(4),(button.Width-width)/2);
        if(button.PaddingLeft!=padding||button.PaddingRight!=padding) button.SetPadding(padding,button.PaddingTop,padding,button.PaddingBottom);
    }
    private bool CompactControls => (Resources?.Configuration?.ScreenWidthDp??360)<360||(Resources?.Configuration?.FontScale??1)>1.2;
    private LinearLayout Card(float padding=16,Color? color=null)
    {
        var card=new LinearLayout(this) { Orientation=Orientation.Vertical,Background=Shape(color??theme.Surface,theme.IsDark?16:20,true),ClipToOutline=true };
        card.SetPadding(Dp(padding),Dp(padding),Dp(padding),Dp(padding)); return card;
    }
    private TextView Text(string text,float size=14,Color? color=null,bool heading=false,bool mono=false)
    {
        var label=Label(text,size,color??paper); label.SetPadding(0,0,0,0); label.Typeface=mono?monoFont:heading?displayFont:bodyFont; label.SetLineSpacing(Dp(2),1); if(heading&&OperatingSystem.IsAndroidVersionAtLeast(28)) label.AccessibilityHeading=true; return label;
    }
    private TextView Pill(string text,Color? fill=null,Color? color=null,bool mono=false)
    {
        var label=Text(text,12,color??theme.OnMint,mono:mono); label.Background=Shape(fill??theme.Mint,99,theme.IsDark); label.SetPadding(Dp(10),Dp(4),Dp(10),Dp(4)); label.Gravity=GravityFlags.Center; return label;
    }
    private Button FilledButton(string text,Action? action=null)
    {
        var button=Button(text,action); button.Background=Shape(theme.Action,99); button.SetTextColor(theme.OnAction); button.Typeface=displayFont; return button;
    }
    private ImageView Icon(string name,Color? color=null)
    {
        var icon=new ImageView(this); icon.SetImageDrawable(new CadIcon(name,color??accent)); icon.ImportantForAccessibility=ImportantForAccessibility.No; return icon;
    }
    private Button RoundIcon(string name,string description,Action action,Color? fill=null,Color? color=null)
    {
        var button=IconButton(name,description,action); button.Background=Shape(fill??theme.Raised,99,fill==null); button.SetPadding(Dp(12),Dp(12),Dp(12),Dp(12));
        var drawable=new CadIcon(name,color??accent); drawable.SetBounds(0,0,Dp(20),Dp(20)); button.SetCompoundDrawables(drawable,null,null,null); return button;
    }
    private LinearLayout SectionHeading(string title,string? trailing=null,Action? action=null)
    {
        bool stacked=CompactControls&&trailing!=null;
        var row=new LinearLayout(this) { Orientation=stacked?Orientation.Vertical:Orientation.Horizontal };
        row.SetGravity(GravityFlags.CenterVertical); row.SetPadding(0,Dp(14),0,Dp(10)); row.SetMinimumHeight(Dp(48));
        row.AddView(Text(title,16,heading:true),stacked?new LinearLayout.LayoutParams(-1,-2):new LinearLayout.LayoutParams(0,-2,1));
        if(trailing!=null)
        {
            View more;
            if(action!=null) { var button=Button(trailing,action); button.TextSize=12; button.Background=null; more=button; }
            else more=Text(trailing,12,theme.Muted);
            row.AddView(more,new LinearLayout.LayoutParams(-2,-2) { LeftMargin=stacked?0:Dp(12),TopMargin=stacked?Dp(6):0 });
        }
        return row;
    }
    private LinearLayout SettingRow(string title,string detail,string icon,View? trailing=null,Action? action=null)
    {
        if(action==null&&trailing is Switch toggle) action=()=>toggle.Checked=!toggle.Checked;
        var row=new LinearLayout(this) { Orientation=Orientation.Horizontal }; row.SetGravity(GravityFlags.CenterVertical); row.SetPadding(Dp(12),Dp(12),Dp(12),Dp(12)); row.SetMinimumHeight(Dp(72));
        var emblem=new FrameLayout(this) { Background=Shape(theme.Mint,99) }; emblem.AddView(Icon(icon),new FrameLayout.LayoutParams(Dp(20),Dp(20),GravityFlags.Center)); row.AddView(emblem,new LinearLayout.LayoutParams(Dp(36),Dp(36)) { RightMargin=Dp(12) });
        var labels=new LinearLayout(this) { Orientation=Orientation.Vertical }; labels.AddView(Text(title,14,heading:true)); if(detail.Length>0) labels.AddView(Text(detail,12,theme.Muted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(3) }); row.AddView(labels,new LinearLayout.LayoutParams(0,-2,1) { RightMargin=trailing!=null?Dp(12):Dp(4) });
        if(trailing is TextView trailingText) trailingText.SetMaxWidth(Dp(120));
        if(trailing!=null) row.AddView(trailing,new LinearLayout.LayoutParams(-2,-2));
        else if(action!=null) row.AddView(Icon("Chevron"),new LinearLayout.LayoutParams(Dp(20),Dp(20)));
        if(action!=null) { row.Clickable=row.Focusable=true; row.ContentDescription=title; row.Click+=(_,_)=>action(); } return row;
    }
    private void Divider(LinearLayout parent)
    {
        var divider=new View(this); divider.SetBackgroundColor(theme.Border); parent.AddView(divider,new LinearLayout.LayoutParams(-1,Dp(1)));
    }
    private Switch Toggle(bool value,string description,Action<bool> changed)
    {
        var toggle=new Switch(this) { Checked=value,ContentDescription=description,ShowText=false }; toggle.SetMinimumHeight(Dp(48)); toggle.SetMinimumWidth(Dp(48));
        GradientDrawable Part(Color color,int width,int height) { var shape=Shape(color,99); shape.SetSize(Dp(width),Dp(height)); return shape; }
        var thumb=new StateListDrawable(); thumb.AddState([global::Android.Resource.Attribute.StateChecked],Part(theme.IsDark?theme.OnLime:theme.Lime,20,20)); thumb.AddState([],Part(theme.IsDark?theme.Muted:Color.White,20,20));
        var track=new StateListDrawable(); track.AddState([global::Android.Resource.Attribute.StateChecked],Part(theme.IsDark?theme.Lime:theme.Forest,42,24)); track.AddState([],Part(theme.Border,42,24));
        toggle.ThumbDrawable=thumb; toggle.TrackDrawable=track; toggle.SplitTrack=false; toggle.SwitchMinWidth=Dp(42);
        toggle.CheckedChange+=(_,e)=>changed(e.IsChecked); return toggle;
    }
    private AlertDialog ShowSheet(string title,string subtitle,View content,View? secondaryAction=null)
    {
        var panel=new LinearLayout(this) { Orientation=Orientation.Vertical }; panel.SetPadding(Dp(20),Dp(10),Dp(20),Dp(16));
        var handle=new View(this) { Background=Shape(theme.Border,99) }; panel.AddView(handle,new LinearLayout.LayoutParams(Dp(40),Dp(4)) { Gravity=GravityFlags.Center,BottomMargin=Dp(14) });
        var heading=new LinearLayout(this) { Orientation=Orientation.Horizontal }; heading.SetGravity(GravityFlags.CenterVertical);
        var labels=new LinearLayout(this) { Orientation=Orientation.Vertical }; labels.AddView(Text(title,20,heading:true)); if(subtitle.Length>0) labels.AddView(Text(subtitle,13,theme.Muted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(5) }); heading.AddView(labels,new LinearLayout.LayoutParams(0,-2,1));
        AlertDialog? dialog=null;
        heading.AddView(RoundIcon("Close","Close "+title,()=>dialog?.Dismiss()),new LinearLayout.LayoutParams(Dp(48),Dp(48)) { LeftMargin=Dp(12) });
        panel.AddView(heading,new LinearLayout.LayoutParams(-1,-2) { BottomMargin=Dp(20) });
        panel.AddView(content,new LinearLayout.LayoutParams(-1,-2));
        var footer=new LinearLayout(this) { Orientation=Orientation.Horizontal };
        if(secondaryAction!=null) footer.AddView(secondaryAction,new LinearLayout.LayoutParams(0,-2,1) { RightMargin=Dp(12) });
        var done=FilledButton("Done",()=>dialog?.Dismiss()); done.SetMinimumHeight(Dp(52)); footer.AddView(done,new LinearLayout.LayoutParams(0,-2,1));
        panel.AddView(footer,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(16) });
        dialog=ShowDialog(new AlertDialog.Builder(this)!.SetView(panel));
        return dialog;
    }
    private void OpenPage(string title,string subtitle,View content,View? bottom=null,View? headerAction=null)
    {
        CompletePageMotion();
        HideKeyboard();
        var page=new LinearLayout(this) { Orientation=Orientation.Vertical,Clickable=true }; page.SetBackgroundColor(ink);
        var header=new LinearLayout(this) { Orientation=Orientation.Horizontal,Background=BottomRound(theme.Header) }; header.SetPadding(Dp(16),Dp(12),Dp(16),Dp(20)); header.SetGravity(GravityFlags.CenterVertical);
        header.AddView(RoundIcon("Back","Back",ClosePage,theme.HeaderControl,theme.OnHeader),new LinearLayout.LayoutParams(Dp(48),Dp(48)) { RightMargin=Dp(12) });
        var titles=new LinearLayout(this) { Orientation=Orientation.Vertical }; titles.AddView(Text(title,18,theme.OnHeader,true)); if(subtitle.Length>0) titles.AddView(Text(subtitle,12,theme.HeaderMuted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(3) }); header.AddView(titles,new LinearLayout.LayoutParams(0,-2,1));if(headerAction!=null)header.AddView(headerAction,new LinearLayout.LayoutParams(-2,-2) {LeftMargin=Dp(8)}); page.AddView(header);
        var scroll=new ScrollView(this) { FillViewport=true }; scroll.SetClipToPadding(false); scroll.SetPadding(0,0,0,Dp(12)); scroll.AddView(ConstrainContent(content,content is AdaptiveGrid or SubscriptionLayout?1100:760)); page.AddView(scroll,new LinearLayout.LayoutParams(-1,0,1));
        if(bottom!=null)
        {
            var footer=new LinearLayout(this) { Orientation=Orientation.Vertical }; footer.SetBackgroundColor(theme.Surface); Divider(footer);
            bottom.SetMinimumHeight(Dp(52));
            footer.AddView(ConstrainContent(bottom,560),new LinearLayout.LayoutParams(-1,-2) { LeftMargin=Dp(16),RightMargin=Dp(16),TopMargin=Dp(12),BottomMargin=Dp(16) }); page.AddView(footer);
        }
        PrepareAccessibleControls(page);
        pageStack.TryPeek(out var previous);
        if(previous!=null) previous.ImportantForAccessibility=ImportantForAccessibility.NoHideDescendants;
        pageLifetimes[page]=CancellationTokenSource.CreateLinkedTokenSource(serviceLifetime.Token);
        pageStack.Push(page); pageHost.AddView(page,new FrameLayout.LayoutParams(-1,-1)); pageHost.Visibility=ViewStates.Visible;
        AnimatePage(page,true,()=> { if(previous!=null) previous.Visibility=ViewStates.Gone; });
        UpdateBackHandler(); UpdateSurfaceAccessibility();
    }
    private void ClosePage()
    {
        if(closingPage) return;
        CompletePageMotion();
        HideKeyboard();
        partitionRequest?.Cancel();
        if(!pageStack.TryPop(out var page)) return;
        CancelPageWork(page);
        PlotReportPageClosed(page);
        ConverterPageClosed(page);
        closingPage=true;
        if(pageStack.TryPeek(out var previous)) previous.Visibility=ViewStates.Visible;
        // The departing page still consumes touch until removal. Its controls and
        // the underlying page are excluded from accessibility during that interval.
        page.ImportantForAccessibility=ImportantForAccessibility.NoHideDescendants;
        void Disable(View view)
        {
            view.Enabled=false;
            if(view is ViewGroup group) for(int i=0;i<group.ChildCount;i++) Disable(group.GetChildAt(i)!);
        }
        Disable(page);
        AnimatePage(page,false,()=>
        {
            pageHost.RemoveView(page); page.Dispose(); closingPage=false;
            if(previous!=null) previous.ImportantForAccessibility=ImportantForAccessibility.Auto;
            else pageHost.Visibility=ViewStates.Gone;
            UpdateBackHandler(); UpdateSurfaceAccessibility();
        });
    }
    private void CloseAllPages()
    {
        CompletePageMotion(); partitionRequest?.Cancel();
        while(pageStack.TryPop(out var page)) { CancelPageWork(page); PlotReportPageClosed(page); ConverterPageClosed(page); pageHost.RemoveView(page); page.Dispose(); }
        pageHost.Visibility=ViewStates.Gone; UpdateBackHandler(); UpdateSurfaceAccessibility();
    }
    private LinearLayout BottomNavigation(string selected)
    {
        var dock=new LinearLayout(this) { Orientation=Orientation.Horizontal,Background=Shape(theme.Navigation,99,true),Elevation=Dp(2) }; dock.SetPadding(Dp(4),Dp(4),Dp(4),Dp(4));
        foreach(var (name,icon,action) in new (string,string,Action)[] { ("Drawings","Home",()=> { CloseAllPages(); ShowHome(); }),("Field","Map",ShowFieldTools),("Store","Store",ShowStore),("Account","Account",ShowAccount) })
        {
            bool active=name==selected; var button=Button(active&&!CompactControls?name.ToUpperInvariant():"",()=> { if(active) return; CloseAllPages(); action(); }); button.ContentDescription=name; button.Selected=active; button.TextSize=11; button.SetPadding(Dp(10),0,Dp(10),0); button.Background=active?Shape(theme.NavigationSelected,99):null; button.SetTextColor(active?theme.OnNavigationSelected:theme.OnNavigation); var glyph=new CadIcon(icon,active?theme.OnNavigationSelected:theme.OnNavigation); glyph.SetBounds(0,0,Dp(20),Dp(20)); button.SetCompoundDrawables(glyph,null,null,null); button.CompoundDrawablePadding=Dp(5); dock.AddView(button,new LinearLayout.LayoutParams(0,Dp(48),active?1.9f:1));
        } return dock;
    }
}
