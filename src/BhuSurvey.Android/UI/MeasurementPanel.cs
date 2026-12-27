using Android.Views;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private readonly MeasurementChain measurement=new();
    private LinearLayout measurementPanel=null!,measureTabs=null!,measureHeader=null!,fallbackRow=null!;
    private TextView measureTitle=null!,measureValue=null!,measureDetails=null!;
    private Button distanceTab=null!,areaTab=null!,finishButton=null!,undoButton=null!,areaUnitButton=null!;
    private bool areaMode,manualArea,areaBusy,areaPickFailed;
    private readonly List<Vec2> areaPoints=[];
    private AreaBoundary? areaBoundary;
    private string areaMessage="Tap inside a closed plot",areaDisplayUnit="kadi";
    private CancellationTokenSource? areaRequest;
    private AreaDetector? areaDetector;
    private DrawingScene? areaScene;
    private string areaLayerKey="";
    private bool areaUnitExplicit;
    private ToolSnapshot? restoredTool;
    private sealed record ToolSnapshot(bool Area,bool Manual,bool Panel,string Unit,bool UnitExplicit,string Message,Vec2[] Corners,AreaBoundary? Boundary,PlotMeasurementSeed[]? Plots=null,string MultiUnit="ft",Vec2? AutoPick=null,AreaLabelAnchor? Label=null,bool Expanded=false);
    private string CaptureToolState() => System.Text.Json.JsonSerializer.Serialize(new ToolSnapshot(areaMode,manualArea,measurementPanel.Visibility==ViewStates.Visible,areaDisplayUnit,areaUnitExplicit,areaMessage,areaPoints.ToArray(),areaBoundary?.Rings.Sum(r=>r.Length)<=2_000?areaBoundary:null,multiPlotEnabled?pendingMultiPlotSeeds??multiPlots?.Capture():null,multiPlotUnit,lastAutoAreaPoint,singleAreaAnchor,measurementExpanded));
    private void RestoreToolState(string? value)
    {
        if(string.IsNullOrEmpty(value)) return;
        try { restoredTool=System.Text.Json.JsonSerializer.Deserialize<ToolSnapshot>(value); } catch(System.Text.Json.JsonException) { }
    }
    private void CreateMeasurementPanel()
    {
        measurement.AutoAreaOnClosure=preferences.GetBool(AutoAreaClosurePreference,false);
        multiPlotEnabled=preferences.GetBool(MultiPlotPreference,false);
        measurementPanel=Card(8); measurementPanel.Visibility=ViewStates.Gone; measurementPanel.Clickable=true; measurementPanel.Elevation=Dp(5);
        measureTabs=new LinearLayout(this) { Orientation=Orientation.Horizontal,Background=Shape(theme.Raised,99,true) }; measureTabs.SetPadding(Dp(4),Dp(4),Dp(4),Dp(4));
        distanceTab=Button("Distance",()=>SelectMeasureMode(false)); SetIcon(distanceTab,"Distance");
        areaTab=Button("Area · Auto",()=>SelectMeasureMode(true)); areaTab.ContentDescription="Area [AUTO]"; areaTab.TextSize=12; SetIcon(areaTab,"Area");
        foreach(var tab in new[] { distanceTab,areaTab }) { tab.SetPadding(Dp(8),0,Dp(8),0); tab.CompoundDrawablePadding=Dp(8); }
        measureTabs.AddView(distanceTab,new LinearLayout.LayoutParams(0,Dp(48),1) { RightMargin=Dp(4) }); measureTabs.AddView(areaTab,new LinearLayout.LayoutParams(0,Dp(48),1));
        measureHeader=new LinearLayout(this) { Orientation=Orientation.Horizontal }; measureHeader.SetGravity(GravityFlags.CenterVertical); measureHeader.AddView(measureTabs,new LinearLayout.LayoutParams(0,-2,1)); measureHeader.AddView(RoundIcon("Collapse","Collapse measurement",()=>SetMeasurementExpanded(false)),new LinearLayout.LayoutParams(Dp(48),Dp(48)) { LeftMargin=Dp(4) }); measurementPanel.AddView(measureHeader);
        var resultRow=new LinearLayout(this) { Orientation=Orientation.Horizontal,Background=Shape(theme.Raised,16,true) }; resultRow.SetGravity(GravityFlags.CenterVertical); resultRow.SetPadding(Dp(4),0,Dp(4),0);
        var result=new LinearLayout(this) { Orientation=Orientation.Vertical };
        measureTitle=Label("DISTANCE",10,theme.Muted); measureTitle.LetterSpacing=.06f; result.AddView(measureTitle);
        measureValue=Label("Place the first point",24,paper); measureValue.Typeface=monoFont; measureValue.SetPadding(Dp(8),0,Dp(8),0); result.AddView(measureValue);
        resultRow.AddView(result,new LinearLayout.LayoutParams(0,-2,1));
        areaUnitButton=Button("kadi²",ShowAreaUnits); areaUnitButton.TextSize=12; areaUnitButton.Typeface=monoFont; areaUnitButton.Visibility=ViewStates.Gone; resultRow.AddView(areaUnitButton,new LinearLayout.LayoutParams(Dp(60),Dp(48))); measurementPanel.AddView(resultRow,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(4) });
        measureValue.Click+=(_,_)=>ShowMeasurementDetails(); measureValue.ContentDescription=measureValue.Text+". Tap for precise values.";
        measureValue.AccessibilityLiveRegion=AccessibilityLiveRegion.Polite;
        measureValue.TextChanged+=(_,_)=>measureValue.ContentDescription=measureValue.Text+". Tap for precise values.";
        measureDetails=Label("Aim above your finger · release to place",12,theme.Muted); measurementPanel.AddView(measureDetails);
        fallbackRow=new LinearLayout(this) { Orientation=Orientation.Horizontal,Visibility=ViewStates.Gone };
        var manual=Button("Select corners manually",BeginManualArea); SetIcon(manual,"Manual"); fallbackRow.AddView(manual,new LinearLayout.LayoutParams(-1,Dp(48))); measurementPanel.AddView(fallbackRow);
        var actions=new LinearLayout(this) { Orientation=Orientation.Horizontal,BaselineAligned=false }; actions.SetGravity(GravityFlags.CenterVertical);
        undoButton=IconButton("Undo","Undo point",UndoMeasurement); actions.AddView(undoButton,new LinearLayout.LayoutParams(Dp(48),Dp(48)) { RightMargin=Dp(4) });
        resetMeasureButton=IconButton("Reset","Reset measurement",ResetMeasurement); actions.AddView(resetMeasureButton,new LinearLayout.LayoutParams(Dp(48),Dp(48)) { RightMargin=Dp(4) });
        clearPlotsButton=Button("Clear All",ClearMultiPlots); clearPlotsButton.ContentDescription="Clear all plot measurements"; clearPlotsButton.Visibility=ViewStates.Gone; clearPlotsButton.TextSize=12;
        actions.AddView(clearPlotsButton,new LinearLayout.LayoutParams(0,-2,1) { RightMargin=Dp(4) });
        cancelMeasureButton=Button("Cancel",CancelMeasure); actions.AddView(cancelMeasureButton,new LinearLayout.LayoutParams(0,-2,1) { RightMargin=Dp(4) });
        finishButton=FilledButton("Finish",CompleteMeasurement); actions.AddView(finishButton,new LinearLayout.LayoutParams(0,-2,1));
        measurementPanel.AddView(actions); workspaceControls.AddView(measurementPanel); canvas.MeasurePoints=measurement.Points;
    }
    private void StartMeasure()
    {
        if(!HasDrawing()) return;
        ClearDrawingSearch();
        if(!fileOptions.Confirmed) { ShowUnits(); return; }
        if(calibrating) CancelReference();
        ClearFieldCanvas();
        measurementExpanded=false;
        Reveal(measurementPanel); measureHeader.Visibility=ViewStates.Visible; SelectMeasureMode(areaMode); UpdateToolbar();
    }
    private void SelectMeasureMode(bool area)
    {
        CancelAreaWork(); areaMode=area; canvas.AreaPickMode=area&&!manualArea; canvas.PointMode=!area||manualArea&&areaBoundary==null;
        canvas.MeasurePoints=area?(manualArea?areaPoints:[]):measurement.Points;
        canvas.AreaBoundary=area?areaBoundary:null;
        SelectMeasureTab(distanceTab,!area); SelectMeasureTab(areaTab,area); UpdateMeasurement();
        if(UseMultiPlots&&pendingMultiPlotSeeds!=null) RestoreMultiPlots();
    }
    private void SelectMeasureTab(Button tab,bool selected)
    {
        tab.Background=selected?Shape(theme.Action,99):null; tab.SetTextColor(selected?theme.OnAction:paper);
        if(CompactControls) { tab.SetCompoundDrawables(null,null,null,null); tab.SetPadding(Dp(4),0,Dp(4),0); tab.TextSize=12; return; }
        var icon=new UI.CadIcon(tab==areaTab?"Area":"Distance",selected?theme.OnAction:accent); icon.SetBounds(0,0,Dp(18),Dp(18)); tab.SetCompoundDrawables(icon,null,null,null);
    }
    private void FinishMeasure()
    {
        captureFieldPlot=false;
        if(calibrating) CancelReference(); CancelAreaWork(); canvas.PointMode=canvas.AreaPickMode=false;
        measurementPanel.Visibility=ViewStates.Gone; RefreshClosureOverlay(); RefreshMultiPlotOverlay(); canvas.Invalidate(); UpdateToolbar();
    }
    private void CancelMeasure()
    {
        if(calibrating) { CancelReference(); return; }
        if(areaMode) { if(UseMultiPlots) ReleaseMultiPlots(); areaPoints.Clear(); areaBoundary=null; manualArea=false; canvas.AreaBoundary=null; canvas.MeasurePoints=[]; }
        else { measurement.Clear(); canvas.MeasurePoints=measurement.Points; }
        UpdateMeasurement(); FinishMeasure();
    }
    private void CompleteMeasurement()
    {
        if(calibrating) return;
        if(areaMode&&manualArea&&areaBoundary==null)
        {
            var result=AreaDetector.Manual(areaPoints); areaMessage=result.Message; areaBoundary=result.Boundary;
            if(result.Success) { canvas.PointMode=false; canvas.AreaBoundary=areaBoundary; if(captureFieldPlot) { captureFieldPlot=false; ShowSavePlot(areaBoundary!); } }
            UpdateMeasurement(); return;
        }
        FinishMeasure();
    }
    private void UndoMeasurement()
    {
        if(calibrating) { if(reference.Count>0) reference.RemoveAt(reference.Count-1); UpdateReference(); return; }
        if(areaMode) { if(areaPoints.Count>0) areaPoints.RemoveAt(areaPoints.Count-1); areaBoundary=canvas.AreaBoundary=null; canvas.PointMode=manualArea; }
        else measurement.Undo(); UpdateMeasurement();
    }
    private void ResetMeasurement()
    {
        if(calibrating) { BeginReference(); return; }
        if(UseMultiPlots) { ClearMultiPlots(); return; }
        if(areaMode) { CancelAreaWork(); areaBoundary=canvas.AreaBoundary=null; areaPoints.Clear(); manualArea=false; areaMessage="Tap inside a closed plot"; canvas.AreaPickMode=true; canvas.PointMode=false; canvas.MeasurePoints=[]; }
        else { measurement.Clear(); canvas.PointMode=true; } UpdateMeasurement();
    }
    private void BeginManualArea()
    {
        CancelAreaWork(); manualArea=true; areaPoints.Clear(); areaBoundary=canvas.AreaBoundary=null; canvas.AreaPickMode=false; canvas.PointMode=true; canvas.MeasurePoints=areaPoints;
        areaMessage="Select corners in order, then close the boundary"; UpdateMeasurement();
    }
    private void PlacePoint(Vec2 point,SnapKind kind)
    {
        if(calibrating)
        {
            if(reference.Count>0&&Vec2.Distance(reference[^1],point)<1e-10) { Hint("Choose a different reference point"); return; }
            reference.Add(point); UpdateReference(); if(reference.Count==2) EnterReferenceDistance(); return;
        }
        if(areaMode)
        {
            if(!manualArea||areaBoundary!=null) return;
            if(areaPoints.Count>0&&Vec2.Distance(areaPoints[^1],point)<1e-10) { Hint("Choose a different corner"); return; }
            if(areaPoints.Count>=1000) { Hint("The manual boundary limit is 1,000 corners"); return; }
            areaPoints.Add(point); areaMessage=$"{areaPoints.Count} corners · release to add · two fingers to pan";
        }
        else if(!measurement.Add(point)) Hint("Choose a different point");
        UpdateMeasurement();
    }
    private void UpdateMeasurement()
    {
        RefreshClosureOverlay();
        RefreshMultiPlotOverlay();
        if(calibrating) { UpdateReference(); return; }
        measureValue.TextSize=(areaMode?areaBoundary==null:measurement.Segments.Count==0)?15:20;
        areaUnitButton.Visibility=areaMode?ViewStates.Visible:ViewStates.Gone; areaUnitButton.Text=AreaUnits.Symbol(ActiveAreaUnit);
        fallbackRow.Visibility=areaMode&&!manualArea&&!areaBusy&&(areaBoundary==null||UseMultiPlots&&areaPickFailed)&&areaMessage!="Tap inside a closed plot"?ViewStates.Visible:ViewStates.Gone;
        undoButton.Enabled=areaMode?manualArea&&areaPoints.Count>0:measurement.Points.Count>0; undoButton.Alpha=undoButton.Enabled?1:.35f;
        finishButton.Text=areaMode&&manualArea&&areaBoundary==null?"Close plot":"Finish";
        finishButton.Enabled=!areaBusy&&(areaMode?(areaBoundary!=null||manualArea&&areaPoints.Count>=3):measurement.Segments.Count>0); finishButton.Alpha=finishButton.Enabled?1:.35f;
        if(areaMode)
        {
            measureTitle.Text=manualArea?"MANUAL BOUNDARY":areaBoundary!=null?"VERIFIED BOUNDARY":"SELECT PLOT";
            measureValue.Text=areaBusy?"Checking boundary…":areaBoundary==null?(manualArea?$"{areaPoints.Count} corners selected":"Tap inside a plot"):FormatArea(false);
            measureDetails.Text=areaBusy?"Checking intersections and closure. Cancel is available.":areaMessage=="Tap inside a closed plot"?"Drag to pan · pinch to zoom":areaMessage;
            if(UseMultiPlots&&!areaBusy)
            {
                int count=multiPlots?.Plots.Count??0;
                measureTitle.Text="AREA · MULTI-PLOT"; measureValue.Text=count==0?"Tap inside a plot":$"{count} plot{(count==1?"":"s")} selected";
                measureValue.TextSize=18;
                measureDetails.Text=(areaMessage!="Tap inside a closed plot"?areaMessage+"\n":"")+"Areas are labeled inside plots · Tap a measured plot to remove it";
            }
        }
        else if(measurement.Segments.Count==0)
        {
            measureTitle.Text=$"DISTANCE · {fileOptions.Unit.ToUpperInvariant()} DRAWING";
            measureValue.Text=measurement.Points.Count==0?"Place the first point":"Place the next point";
            measureDetails.Text="Aim above your finger · release to place · two fingers to pan";
        }
        else
        {
            var s=measurement.Segments[^1]; measureTitle.Text=measurement.Segments.Count==1?"DISTANCE · FEET + INCHES":$"SEGMENT {measurement.Segments.Count} · TOTAL {UnitService.FormatFeetInches(measurement.TotalInches)}";
            measureValue.Text=UnitService.FormatFeetInches(s.Inches);
            measureDetails.Text=$"{s.Inches/7.92:0.###} kadi · dX {UnitService.FormatFeetInches(s.DxInches)}  ·  dY {UnitService.FormatFeetInches(s.DyInches)}  ·  {s.AngleDegrees:0.##}°";
        }
        AppendClosureSummary(); UpdateMeasurementAnnotations(); UpdateCompactMeasurement(); canvas.Invalidate();
    }
    private string FormatArea(bool withUnit=true)
    {
        try { var value=AreaUnits.Convert(AreaUnits.SquareInches(areaBoundary!.SquareDrawingUnits,fileOptions.InchesPerUnit,fileOptions.Calibration),ActiveAreaUnit,fileOptions.InchesPerUnit); return withUnit?AreaUnits.Format(value,ActiveAreaUnit):value.ToString("N2",System.Globalization.CultureInfo.InvariantCulture); }
        catch(ArgumentOutOfRangeException) { return "Area exceeds unit range"; }
    }
    private void ShowAreaUnits()
    {
        string[] names=["kadi","ft","m","in","mm","custom"];
        ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Area display unit")!.SetSingleChoiceItems(names.Select(AreaUnits.Symbol).ToArray(),Array.IndexOf(names,ActiveAreaUnit),(_,e)=> { if(UseMultiPlots) multiPlotUnit=names[e.Which]; else { areaDisplayUnit=names[e.Which]; areaUnitExplicit=true; } UpdateMeasurement(); })!.SetPositiveButton("Done",(_,_)=>{}));
    }
    private void ShowMeasurementDetails()
    {
        if(UseMultiPlots&&multiPlots?.Plots.Count>0) { ShowMultiPlotDetails(); return; }
        var panel=new LinearLayout(this) { Orientation=Orientation.Vertical };
        string exact,subtitle;
        View? save=null; AlertDialog? sheet=null;
        if(areaMode&&areaBoundary!=null)
        {
            if(FormatArea()=="Area exceeds unit range") { Hint("Choose a smaller unit scale to inspect this area."); return; }
            double squareInches=AreaUnits.SquareInches(areaBoundary.SquareDrawingUnits,fileOptions.InchesPerUnit,fileOptions.Calibration);
            subtitle="Area · verified boundary";
            AddSection(panel,InformationCard("Measured area",FormatArea(),$"{areaBoundary.Holes} enclosed holes excluded",true));
            var metrics=Card(0); DetailRow(metrics,"Square inches",UnitService.FormatDecimal(squareInches)+" in²");
            DetailRow(metrics,"Reference scale",$"×{UnitService.FormatDecimal(fileOptions.Calibration,6)}");
            AddSection(panel,metrics);
            AddSection(panel,Text(areaMessage+"\nThe reference scale is squared for area calculations.",13,theme.Muted));
            exact=FormattableString.Invariant($"Area: {AreaUnits.Convert(squareInches,ActiveAreaUnit,fileOptions.InchesPerUnit):R} {AreaUnits.Symbol(ActiveAreaUnit)}\n\n{squareInches:R} in²\n\nReference scale ×{fileOptions.Calibration:R}");
            var boundary=areaBoundary;
            save=Button("Save plot",()=> { sheet?.Dismiss(); ShowSavePlot(boundary); });
        }
        else if(!areaMode&&measurement.Segments.Count>0)
        {
            var s=measurement.Segments[^1]; subtitle=$"Distance · segment {measurement.Segments.Count}";
            AddSection(panel,InformationCard("Current segment",UnitService.FormatFeetInches(s.Inches),UnitService.FormatKadi(s.Inches),true));
            AddSection(panel,InformationCard("Chain total",UnitService.FormatFeetInches(measurement.TotalInches),$"{UnitService.FormatKadi(measurement.TotalInches)} · {measurement.Segments.Count} segment{(measurement.Segments.Count==1?"":"s")}"));
            var metrics=Card(0);
            DetailRow(metrics,"Distance",UnitService.FormatDecimal(s.Inches)+" in");
            DetailRow(metrics,"dX · horizontal",UnitService.FormatDecimal(s.DxInches)+" in");
            DetailRow(metrics,"dY · vertical",UnitService.FormatDecimal(s.DyInches)+" in");
            DetailRow(metrics,"Angle",UnitService.FormatDecimal(Math.Round(s.AngleDegrees,2,MidpointRounding.AwayFromZero)%360,2)+"°");
            AddSection(panel,metrics);
            AddSection(panel,Text("Angle is counterclockwise from drawing +X. Signed dX and dY follow the order of your points.",13,theme.Muted));
            exact=FormattableString.Invariant($"Segment: {s.Inches:R} in\n\nChain: {measurement.TotalInches:R} in\n\ndX: {s.DxInches:R} in\n\ndY: {s.DyInches:R} in\n\nAngle: {s.AngleDegrees:R}°");
            AddClosureDetails(panel,ref exact,()=>sheet?.Dismiss());
            if(measurement.AutoAreaOnClosure) AddSection(panel,Button("Edit measurement points",()=> { sheet?.Dismiss(); ShowMeasurementPointEditor(); }));
        }
        else return;
        if(areaMode&&areaBoundary!=null||!areaMode&&measurement.AutoAreaOnClosure&&measurement.ClosedRegions.Count>0)
            AddSection(panel,Button("Plot Report (PDF)",()=> {sheet?.Dismiss();GeneratePlotReport();}));
        AddSection(panel,Text("Feet and inches round to 1/16 inch. Decimal values are rounded for display; calculations retain full precision.",13,theme.Muted));
        var precision=Card(); precision.AddView(Text("Full precision",13,theme.Muted));
        var raw=Text(exact,13,mono:true); raw.SetTextIsSelectable(true);
        precision.AddView(raw,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(12) }); precision.Visibility=ViewStates.Gone;
        Button? expand=null;
        expand=Button("Show full precision",()=>
        {
            bool visible=precision.Visibility!=ViewStates.Visible;
            precision.Visibility=visible?ViewStates.Visible:ViewStates.Gone;
            expand!.Text=expand.ContentDescription=visible?"Hide full precision":"Show full precision";
        });
        AddSection(panel,expand); AddSection(panel,precision,12);
        sheet=ShowSheet("Measurement details",subtitle,panel,save);
    }
    private async void DetectArea(Vec2 point)
    {
        if(fieldSidePick!=null) { fieldSidePick(point); return; }
        if(PickReportPortion(point))return;
        if(!areaMode||manualArea||canvas.Renderer==null||loading!=null) return;
        if(UseMultiPlots&&pendingMultiPlotSeeds!=null) { RestoreMultiPlots(); return; }
        bool retain=UseMultiPlots;
        CancelAreaWork(); var request=new CancellationTokenSource(); areaRequest=request; areaBusy=true; areaPickFailed=false; if(!retain) areaBoundary=canvas.AreaBoundary=null; UpdateMeasurement();
        var scene=canvas.Renderer.Scene; var visible=scene.Layers.Select(l=>l.Visible).ToArray(); string layerKey=string.Concat(visible.Select(v=>v?'1':'0'));
        var cached=areaScene==scene&&areaLayerKey==layerKey?areaDetector:null;
        try
        {
            var result=await Task.Run(()=> { var detector=cached??new AreaDetector(scene,visible,request.Token); return (Detector:detector,Result:retain?detector.DetectRetained(point,request.Token):detector.DetectLabeled(point,request.Token)); },request.Token);
            if(destroyed||request.IsCancellationRequested||areaRequest!=request||canvas.Renderer?.Scene!=scene) return;
            areaDetector=result.Detector; areaScene=scene; areaLayerKey=layerKey; areaBoundary=result.Result.Boundary; canvas.AreaBoundary=areaBoundary; areaMessage=result.Result.Message; areaPickFailed=!result.Result.Success;
            SetSingleAreaAnchor(areaBoundary,result.Result.Label);
            if(retain)
            {
                if(multiPlots?.Detector!=result.Detector) multiPlots=new(result.Detector);
                bool selected=multiPlots.Toggle(point,result.Result);
                areaBoundary=multiPlots.Plots.LastOrDefault()?.Boundary;
                lastAutoAreaPoint=multiPlots.Plots.LastOrDefault()?.Seed.Point;
                if(result.Result.Success) areaMessage=selected?"Tap inside a closed plot":"Plot deselected";
            }
            else lastAutoAreaPoint=result.Result.Success?point:null;
            if(areaBoundary!=null&&captureFieldPlot) { captureFieldPlot=false; ShowSavePlot(areaBoundary); }
        }
        catch(OperationCanceledException) { }
        catch(Exception ex) { global::Android.Util.Log.Error("BhuSurvey","Area detection failed: "+ex); if(!destroyed&&areaRequest==request) { areaPickFailed=true; areaMessage="This boundary could not be verified. Retry or select corners manually."; } }
        finally { if(areaRequest==request) { areaRequest=null; areaBusy=false; if(!destroyed) UpdateMeasurement(); } request.Dispose(); }
    }
    private void CancelAreaWork() { areaRequest?.Cancel(); areaRequest=null; areaBusy=false; }
    private void InvalidateArea()
    {
        ReleaseMultiPlots(); lastAutoAreaPoint=null;
        CancelAreaWork(); areaDetector=null; areaScene=null; areaBoundary=canvas.AreaBoundary=null;
        if(areaMode&&!manualArea) areaMessage="Tap inside a closed plot";
        UpdateMeasurement();
    }
    partial void OnDrawingOpened()
    {
        ClearFieldCanvas(); captureFieldPlot=false;
        ReleaseMultiPlots(); lastAutoAreaPoint=null; multiPlotUnit="ft";
        CancelReference(); measurement.Clear(); areaMode=manualArea=false; areaPoints.Clear(); areaDetector=null; areaScene=null; areaBoundary=canvas.AreaBoundary=null;
        areaMessage="Tap inside a closed plot"; fileOptions=DrawingMeasurementSettings.Resolve(canvas.Renderer!.Scene.Source.Units,preferences.LoadFile(settingsKey)); areaDisplayUnit=fileOptions.Confirmed?fileOptions.Unit:"kadi"; areaUnitExplicit=false;
        measurement.SetConversion(fileOptions.InchesPerUnit,fileOptions.Calibration); FinishMeasure(); UpdateScaleLabel();
        if(restoring)
        {
            if(restoredPoints!=null) for(int i=0;i+1<restoredPoints.Length;i+=2) measurement.Add(new(restoredPoints[i],restoredPoints[i+1]));
            if(restoredCamera is { Length:3 }) { canvas.Camera.Zoom(restoredCamera[2]/canvas.Camera.PixelsPerUnit,new(canvas.Width/2d,canvas.Height/2d)); canvas.Camera.Center=new(restoredCamera[0],restoredCamera[1]); }
            if(restoredTool is { } tool)
            {
                areaMode=tool.Area; manualArea=tool.Manual; areaDisplayUnit=tool.Unit; areaUnitExplicit=tool.UnitExplicit; areaMessage=tool.Message;
                multiPlotUnit=tool.MultiUnit; lastAutoAreaPoint=tool.AutoPick;
                if(multiPlotEnabled) pendingMultiPlotSeeds=tool.Plots;
                areaPoints.AddRange(tool.Corners); areaBoundary=tool.Boundary; canvas.AreaBoundary=areaMode?areaBoundary:null;
                SetSingleAreaAnchor(areaBoundary,tool.Label);
                if(areaMode&&!manualArea&&areaBoundary==null) areaMessage="Tap inside a closed plot";
                if(tool.Panel&&fileOptions.Confirmed) StartMeasure(); else { canvas.MeasurePoints=areaMode?(manualArea?areaPoints:[]):measurement.Points; canvas.Invalidate(); }
                SetMeasurementExpanded(tool.Expanded);
                restoredTool=null;
            }
            restoring=false; restoredPoints=restoredCamera=null;
        }
        RefreshClosureOverlay(); RefreshMultiPlotOverlay(); UpdateMeasurementAnnotations(); canvas.Invalidate();
        if(pendingMultiPlotSeeds!=null) RestoreMultiPlots();
        if(!fileOptions.Confirmed) ShowUnits();
    }
}
