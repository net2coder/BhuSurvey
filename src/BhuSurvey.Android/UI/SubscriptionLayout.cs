using Android.Content;
using Android.Views;

namespace BhuSurvey.Android.UI;

// Mobile: intro, plans, comparison. Tablet: intro/comparison beside plans.
internal sealed class SubscriptionLayout(Context context) : ViewGroup(context)
{
    private bool wide;private int leftWidth,rightWidth,gap;
    protected override void OnMeasure(int widthMeasureSpec,int heightMeasureSpec)
    {
        float density=Resources?.DisplayMetrics?.Density??1,font=Resources?.Configuration?.FontScale??1;
        int width=MeasureSpec.GetSize(widthMeasureSpec),available=Math.Max(1,width-PaddingLeft-PaddingRight);gap=(int)(20*density);
        wide=available/density>=720*Math.Max(1,font/1.2f);leftWidth=wide?(available-gap)/2:available;rightWidth=wide?available-gap-leftWidth:available;
        for(int i=0;i<ChildCount;i++)GetChildAt(i)!.Measure(MeasureSpec.MakeMeasureSpec(i==1?rightWidth:leftWidth,MeasureSpecMode.Exactly),MeasureSpec.MakeMeasureSpec(0,MeasureSpecMode.Unspecified));
        int height=ChildCount<3?0:wide?Math.Max(GetChildAt(1)!.MeasuredHeight,GetChildAt(0)!.MeasuredHeight+gap+GetChildAt(2)!.MeasuredHeight):Enumerable.Range(0,3).Sum(i=>GetChildAt(i)!.MeasuredHeight)+gap*2;
        SetMeasuredDimension(ResolveSize(width,widthMeasureSpec),ResolveSize(PaddingTop+PaddingBottom+height,heightMeasureSpec));
    }
    protected override void OnLayout(bool changed,int l,int t,int r,int b)
    {
        int y=PaddingTop;
        for(int i=0;i<ChildCount;i++)
        {
            var child=GetChildAt(i)!;int x=PaddingLeft;
            if(wide&&i==1){x+=leftWidth+gap;child.Layout(x,PaddingTop,x+rightWidth,PaddingTop+child.MeasuredHeight);continue;}
            child.Layout(x,y,x+leftWidth,y+child.MeasuredHeight);y+=child.MeasuredHeight+gap;
        }
    }
}
