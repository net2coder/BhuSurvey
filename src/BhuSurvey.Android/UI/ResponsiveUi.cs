using Android.Views;
using BhuSurvey.Android.UI;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private BoundedScrollView workspaceScroll=null!;
    private bool workspaceSidePanel;

    private ContentWidthLayout ConstrainContent(View content,int maximumDp=760)
    {
        var frame=new ContentWidthLayout(this,maximumDp);
        frame.AddView(content,new FrameLayout.LayoutParams(-1,-2));
        return frame;
    }

    private void UpdateWorkspaceLayout()
    {
        if(workspaceScroll==null||workspaceFrame.Width==0) return;
        float density=Resources!.DisplayMetrics!.Density;
        float width=workspaceFrame.Width/density,height=workspaceFrame.Height/density;
        bool expanded=measurementPanel?.Visibility==ViewStates.Visible&&!CompactMeasurement;
        workspaceSidePanel=expanded&&(width>=840||(width>=600&&height<480));
        int controlsWidth=Math.Min(workspaceFrame.Width-Dp(16),Dp(expanded?360:320));
        var controls=new FrameLayout.LayoutParams(controlsWidth,-2,workspaceSidePanel?GravityFlags.Right|GravityFlags.Bottom:GravityFlags.CenterHorizontal|GravityFlags.Bottom)
            { LeftMargin=Dp(8),RightMargin=Dp(8),BottomMargin=Dp(8),TopMargin=Dp(8) };
        workspaceScroll.HeightFraction=workspaceSidePanel?1:.6f;
        PlaceWorkspaceView(workspaceScroll,controls);
        var drawing=(FrameLayout.LayoutParams)canvas.LayoutParameters!;
        int right=workspaceSidePanel?controlsWidth+Dp(16):0;
        if(drawing.RightMargin!=right) { drawing.RightMargin=right; canvas.LayoutParameters=drawing; }
        bool shortWindow=CompactMeasurement&&height<400;
        if(workspaceSearch?.LayoutParameters is FrameLayout.LayoutParams search&&search.RightMargin!=Dp(8)+right)
        { search.RightMargin=Dp(8)+right; workspaceSearch.LayoutParameters=search; }
        if(compactFit!=null)
            PlaceWorkspaceView(compactFit,new FrameLayout.LayoutParams(Dp(48),Dp(48),GravityFlags.Top|GravityFlags.Right) { RightMargin=Dp(shortWindow?60:8)+right,TopMargin=Dp(shortWindow?8:60) });
        if(compactSummary!=null)
            PlaceWorkspaceView(compactSummary,new FrameLayout.LayoutParams(Math.Min(workspaceFrame.Width-right-Dp(shortWindow?124:72),Dp(560)),-2,GravityFlags.Top|GravityFlags.Left) { LeftMargin=Dp(8),TopMargin=Dp(8) });
        UpdateWorkspaceInsets();
    }

    private static void PlaceWorkspaceView(View view,FrameLayout.LayoutParams next)
    {
        if(view.LayoutParameters is FrameLayout.LayoutParams old&&old.Width==next.Width&&old.Height==next.Height&&old.Gravity==next.Gravity&&old.LeftMargin==next.LeftMargin&&old.RightMargin==next.RightMargin&&old.TopMargin==next.TopMargin&&old.BottomMargin==next.BottomMargin) return;
        view.LayoutParameters=next;
    }

    private void UpdateWorkspaceInsets()
    {
        if(workspaceScroll==null||compactSummary==null) return;
        int top=CompactMeasurement?Math.Max(Dp(workspaceFrame.Height<Dp(400)?56:108),compactSummary.Height+Dp(8)):Dp(56);
        if(drawingNoticeRow.LayoutParameters is FrameLayout.LayoutParams notice)
        {
            int width=Math.Min(workspaceFrame.Width-((FrameLayout.LayoutParams)canvas.LayoutParameters!).RightMargin-Dp(16),Dp(560));
            if(notice.TopMargin!=top+Dp(4)||notice.Width!=width)
            { notice.TopMargin=top+Dp(4); notice.Width=width; notice.LeftMargin=Dp(8); notice.RightMargin=Dp(8); drawingNoticeRow.LayoutParameters=notice; }
        }
        canvas.FitBottomInset=workspaceSidePanel?0:workspaceScroll.Height+Dp(16);
        canvas.FitTopInset=top+Dp(8)+(drawingNoticeRow.Visibility==ViewStates.Visible?drawingNoticeRow.Height+Dp(4):0);
    }

    private void PrepareAccessibleControls(View view)
    {
        if(view is Button button)
        {
            button.SetMinimumHeight(Dp(48)); button.SetMinHeight(Dp(48));
            if(button.LayoutParameters is { } lp)
            {
                if(lp.Width>0&&lp.Width<Dp(48)) lp.Width=Dp(48);
                // Let text buttons grow with Android font scaling instead of
                // clipping at a fixed 48/52 dp. Icon-only controls stay square.
                if(!string.IsNullOrEmpty(button.Text)&&lp.Height>0) lp.Height=-2;
                button.LayoutParameters=lp;
            }
        }
        else if(view is TextView text&&text.Clickable&&!text.IsTextSelectable)
        { text.SetMinimumHeight(Dp(48)); text.Focusable=true; }
        if(view is ViewGroup group)
            for(int i=0;i<group.ChildCount;i++) PrepareAccessibleControls(group.GetChildAt(i)!);
    }
}
