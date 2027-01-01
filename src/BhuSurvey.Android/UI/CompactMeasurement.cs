using Android.Views;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private bool measurementExpanded;
    private LinearLayout workspaceToolbar=null!,compactMeasureDock=null!;
    private Button compactSummary=null!,compactMode=null!,compactUndo=null!,compactFinish=null!;
    private Button workspaceSearch=null!,compactFit=null!;
    private bool CompactMeasurement => measurementPanel.Visibility==ViewStates.Visible&&!measurementExpanded&&!calibrating;

    private void CreateCompactMeasurement()
    {
        compactSummary=Button("",()=> {
            bool hasResult=areaMode?(UseMultiPlots?multiPlots?.Plots.Count>0:areaBoundary!=null):measurement.Segments.Count>0;
            if(areaMode&&areaPickFailed||!hasResult) SetMeasurementExpanded(true); else ShowMeasurementDetails();
        }); compactSummary.TextSize=12;
        compactSummary.Typeface=monoFont; compactSummary.Gravity=GravityFlags.CenterVertical|GravityFlags.Left;
        compactSummary.AccessibilityLiveRegion=AccessibilityLiveRegion.Polite;
        compactSummary.SetMaxLines(2); compactSummary.Ellipsize=global::Android.Text.TextUtils.TruncateAt.End;
        compactSummary.Background=Shape(theme.Surface,16,true); compactSummary.SetTextColor(paper);
        workspaceFrame.AddView(compactSummary,new FrameLayout.LayoutParams(-1,-2,GravityFlags.Top|GravityFlags.Left));
        compactSummary.LayoutChange+=(_,_)=>UpdateWorkspaceInsets();
        compactMeasureDock=new LinearLayout(this) { Orientation=Orientation.Horizontal,BaselineAligned=false,Background=Shape(theme.Navigation,99,true),Elevation=Dp(3) };
        compactMeasureDock.SetPadding(Dp(4),Dp(2),Dp(4),Dp(2)); compactMeasureDock.SetGravity(GravityFlags.CenterVertical);
        compactMode=Button("Distance",()=>SetMeasurementExpanded(true)); compactMode.TextSize=12; compactMode.ContentDescription="Expand measurement controls";
        compactMeasureDock.AddView(compactMode,new LinearLayout.LayoutParams(0,-2,1));
        compactUndo=IconButton("Undo","Undo point",()=> { if(UseMultiPlots) ClearMultiPlots(); else UndoMeasurement(); });
        compactMeasureDock.AddView(compactUndo,new LinearLayout.LayoutParams(Dp(48),Dp(48)));
        compactMeasureDock.AddView(IconButton("More","Expand measurement controls",()=>SetMeasurementExpanded(true)),new LinearLayout.LayoutParams(Dp(48),Dp(48)));
        compactFinish=IconButton("Close","Finish measurement",CompleteMeasurement);
        compactMeasureDock.AddView(compactFinish,new LinearLayout.LayoutParams(Dp(48),Dp(48)));
        workspaceControls.AddView(compactMeasureDock);
    }

    private void SetMeasurementExpanded(bool expanded)
    {
        measurementExpanded=expanded;
        UpdateCompactMeasurement();
        workspaceScroll.Post(()=>workspaceScroll.ScrollTo(0,0));
    }

    private void UpdateCompactMeasurement()
    {
        if(compactMeasureDock==null||workspaceToolbar==null) return;
        bool compact=CompactMeasurement;
        // The panel remains the authoritative active-tool state. Its children
        // collapse, preserving measurement data and the existing back workflow.
        for(int i=0;i<measurementPanel.ChildCount;i++)
        {
            var child=measurementPanel.GetChildAt(i)!;
            if(child==fallbackRow) child.Visibility=!compact&&areaMode&&!manualArea&&!areaBusy&&(areaBoundary==null||UseMultiPlots&&areaPickFailed)&&areaMessage!="Tap inside a closed plot"?ViewStates.Visible:ViewStates.Gone;
            else if(child==measureHeader) child.Visibility=compact||calibrating?ViewStates.Gone:ViewStates.Visible;
            else child.Visibility=compact?ViewStates.Gone:ViewStates.Visible;
        }
        measurementPanel.SetPadding(compact?0:Dp(8),compact?0:Dp(8),compact?0:Dp(8),compact?0:Dp(8));
        compactMeasureDock.Visibility=compactSummary.Visibility=compact?ViewStates.Visible:ViewStates.Gone;
        workspaceToolbar.Visibility=compact?ViewStates.Gone:ViewStates.Visible;
        snapBadge.Visibility=compact?ViewStates.Gone:ViewStates.Visible;
        compactFit.Visibility=compact?ViewStates.Visible:ViewStates.Gone;
        compactMode.Text=areaMode?"Area · Auto":"Distance";
        if(areaMode&&manualArea) compactMode.Text="Area · Manual";
        SetIcon(compactMode,areaMode?"Area":"Distance");
        compactUndo.ContentDescription=UseMultiPlots?"Clear all plot measurements":"Undo point";
        SetIcon(compactUndo,UseMultiPlots?"Reset":"Undo");
        compactUndo.Enabled=UseMultiPlots?clearPlotsButton.Enabled:undoButton.Enabled; compactUndo.Alpha=compactUndo.Enabled?1:.35f;
        compactFinish.ContentDescription=areaMode&&manualArea&&areaBoundary==null?"Close plot":"Finish measurement";
        compactFinish.Enabled=!areaBusy&&(!areaMode||!manualArea||areaBoundary!=null||areaPoints.Count>=3); compactFinish.Alpha=compactFinish.Enabled?1:.35f;
        string detail=areaMode?(areaBusy?"Checking boundary…":areaPickFailed?"Boundary unavailable · expand for options":UseMultiPlots?"Tap a measured plot to remove it":areaBoundary!=null?"Tap for precise area and plot tools":"Tap inside a closed plot"):
            measurement.Segments.Count>0?$"Total {UnitService.FormatFeetInches(measurement.TotalInches)} · {measurement.Segments.Count} segment(s)":"Aim above your finger · release to place";
        string value=areaMode&&!UseMultiPlots&&areaBoundary!=null&&!areaBusy?FormatArea():measureValue.Text??"";
        compactSummary.Text=value+"\n"+detail;
        compactSummary.ContentDescription=value+". "+detail+". Tap for precise values.";
        compactSummary.Clickable=true;
        UpdateWorkspaceLayout();
    }
}
