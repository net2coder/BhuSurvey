using Android.Content;
using Android.Views;

namespace BhuSurvey.Android.UI;

// Measure against the window allocated to this view, including split-screen and
// rotation. Reflow the existing views so form values and scroll state survive.
internal sealed class ContentWidthLayout(Context context, int maximumDp = 760) : FrameLayout(context)
{
    protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
    {
        int width=MeasureSpec.GetSize(widthMeasureSpec);
        int maximum=(int)(maximumDp*(Resources?.DisplayMetrics?.Density??1));
        int side=Math.Max(0,(width-maximum)/2);
        if(PaddingLeft!=side) SetPadding(side,0,side,0);
        base.OnMeasure(widthMeasureSpec,heightMeasureSpec);
    }
}

internal sealed class AdaptiveGrid(Context context) : ViewGroup(context)
{
    public int MinimumColumnWidthDp {get;set;}=314;
    public int MaximumColumns {get;set;}=2;
    public int GapDp {get;set;}=12;
    public bool StretchRows {get;set;}
    private int columns=1,cellWidth,gap;
    private readonly List<int> rowHeights=[];
    protected override void OnMeasure(int widthMeasureSpec,int heightMeasureSpec)
    {
        float density=Resources?.DisplayMetrics?.Density??1;
        float fontScale=Resources?.Configuration?.FontScale??1;
        int width=MeasureSpec.GetSize(widthMeasureSpec);
        gap=(int)(GapDp*density);
        int available=Math.Max(0,width-PaddingLeft-PaddingRight);
        float minimum=MinimumColumnWidthDp*Math.Max(1,fontScale/1.2f);
        columns=Math.Clamp((int)((available/density+GapDp)/(minimum+GapDp)),1,MaximumColumns);
        cellWidth=Math.Max(1,(available-gap*(columns-1))/columns);
        rowHeights.Clear(); int count=0;
        for(int i=0;i<ChildCount;i++)
        {
            var child=GetChildAt(i)!; if(child.Visibility==ViewStates.Gone) continue;
            child.Measure(MeasureSpec.MakeMeasureSpec(cellWidth,MeasureSpecMode.Exactly),MeasureSpec.MakeMeasureSpec(0,MeasureSpecMode.Unspecified));
            if(count%columns==0) rowHeights.Add(0);
            rowHeights[^1]=Math.Max(rowHeights[^1],child.MeasuredHeight); count++;
        }
        int height=PaddingTop+PaddingBottom+rowHeights.Sum()+gap*Math.Max(0,rowHeights.Count-1);
        if(StretchRows)
        {
            count=0;
            for(int i=0;i<ChildCount;i++)
            {
                var child=GetChildAt(i)!;if(child.Visibility==ViewStates.Gone)continue;
                child.Measure(MeasureSpec.MakeMeasureSpec(cellWidth,MeasureSpecMode.Exactly),MeasureSpec.MakeMeasureSpec(rowHeights[count/columns],MeasureSpecMode.Exactly));count++;
            }
        }
        SetMeasuredDimension(ResolveSize(width,widthMeasureSpec),ResolveSize(height,heightMeasureSpec));
    }
    protected override void OnLayout(bool changed,int left,int top,int right,int bottom)
    {
        int x=PaddingLeft,y=PaddingTop,count=0;
        for(int i=0;i<ChildCount;i++)
        {
            var child=GetChildAt(i)!; if(child.Visibility==ViewStates.Gone) continue;
            child.Layout(x,y,x+cellWidth,y+child.MeasuredHeight); count++;
            if(count%columns==0) {y+=rowHeights[count/columns-1]+gap;x=PaddingLeft;} else x+=cellWidth+gap;
        }
    }
}

internal sealed class BoundedScrollView(Context context) : ScrollView(context)
{
    public float HeightFraction {get;set;}=.6f;
    protected override void OnMeasure(int widthMeasureSpec,int heightMeasureSpec)
    {
        if(MeasureSpec.GetMode(heightMeasureSpec)!=MeasureSpecMode.Unspecified)
            heightMeasureSpec=MeasureSpec.MakeMeasureSpec(Math.Max(1,(int)(MeasureSpec.GetSize(heightMeasureSpec)*HeightFraction)),MeasureSpecMode.AtMost);
        base.OnMeasure(widthMeasureSpec,heightMeasureSpec);
    }
}

internal sealed class AdaptivePreviewFrame(Context context,int preferredDp) : FrameLayout(context)
{
    private ScrollView? viewport;
    protected override void OnAttachedToWindow()
    {
        base.OnAttachedToWindow();
        for(var parent=Parent;parent!=null;parent=parent.Parent)
            if(parent is ScrollView scroll) { viewport=scroll; viewport.LayoutChange+=ViewportChanged; break; }
    }
    protected override void OnDetachedFromWindow()
    {
        if(viewport!=null) viewport.LayoutChange-=ViewportChanged;
        viewport=null;
        base.OnDetachedFromWindow();
    }
    private void ViewportChanged(object? sender,View.LayoutChangeEventArgs e)
    {
        if(e.Bottom-e.Top!=e.OldBottom-e.OldTop) RequestLayout();
    }
    protected override void OnMeasure(int widthMeasureSpec,int heightMeasureSpec)
    {
        float density=Resources?.DisplayMetrics?.Density??1;
        bool visible=Enumerable.Range(0,ChildCount).Any(i=>GetChildAt(i)!.Visibility!=ViewStates.Gone);
        int windowHeight=Resources?.Configuration?.ScreenHeightDp??640;
        int height=visible?(int)(Math.Min(preferredDp,Math.Max(120,windowHeight*.4f))*density):0;
        // The drawing consumes drags for panning. Keep part of the actual scroll
        // viewport available for page scrolling, even with a tall header/footer,
        // enlarged text, the keyboard, or a short landscape/split-screen window.
        if(viewport is { Height: > 0 })
            height=Math.Min(height,Math.Max(1,(int)((viewport.Height-viewport.PaddingTop-viewport.PaddingBottom)*.65f)));
        base.OnMeasure(widthMeasureSpec,MeasureSpec.MakeMeasureSpec(height,MeasureSpecMode.Exactly));
    }
}
