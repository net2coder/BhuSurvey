using Android.Views;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private void AddSection(LinearLayout parent,View section,int gap=16) =>
        parent.AddView(section,new LinearLayout.LayoutParams(-1,-2) { TopMargin=parent.ChildCount==0?0:Dp(gap) });

    private LinearLayout InformationCard(string title,string value,string? detail=null,bool prominent=false)
    {
        var card=Card(prominent?20:16,prominent?theme.Raised:theme.Surface);
        card.AddView(Text(title,13,theme.Muted));
        var result=Text(value,prominent?26:16,mono:prominent,heading:!prominent); result.SetTextIsSelectable(true);
        card.AddView(result,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(8) });
        if(!string.IsNullOrWhiteSpace(detail)) card.AddView(Text(detail,13,theme.Muted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(8) });
        return card;
    }
    private void DetailRow(LinearLayout parent,string label,string value,bool mono=true)
    {
        if(parent.ChildCount>0) Divider(parent);
        var row=new LinearLayout(this) { Orientation=CompactControls?Orientation.Vertical:Orientation.Horizontal };
        row.SetPadding(Dp(16),Dp(14),Dp(16),Dp(14)); row.SetGravity(GravityFlags.CenterVertical);
        var caption=Text(label,13,theme.Muted); var content=Text(value,14,mono:mono); content.SetTextIsSelectable(true);
        if(CompactControls)
        {
            row.AddView(caption); row.AddView(content,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(6) });
        }
        else
        {
            row.AddView(caption,new LinearLayout.LayoutParams(0,-2,1) { RightMargin=Dp(16) });
            content.Gravity=GravityFlags.Right; row.AddView(content,new LinearLayout.LayoutParams(0,-2,1.4f));
        }
        parent.AddView(row);
    }
}
