using System.Globalization;
using System.Text;
using Android.Content;
using Android.Text;
using Android.Views;
using BhuSurvey.Core.Field;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private bool captureFieldPlot;
    private bool pendingFieldSelection;
    private Action<Vec2>? fieldSidePick;
    private LinearLayout? fieldCanvasActions;
    private CancellationTokenSource? partitionRequest;
    private PlotStore Plots=>new(FilesDir!.AbsolutePath);
    private LinearLayout FieldPanel() { var p=Panel(); p.SetPadding(Dp(16),Dp(16),Dp(16),Dp(24)); return p; }
    private void FieldAction(LinearLayout panel,string text,Action action,bool primary=false)
        =>panel.AddView(primary?FilledButton(text,action):Button(text,action),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(10) });
    private EditText FieldInput(LinearLayout panel,string label,string value="",bool number=false,bool multiline=false)
    {
        panel.AddView(Text(label,12,theme.Muted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(14) });
        var input=new EditText(this) { Text=value,Hint=label,ContentDescription=label,Typeface=bodyFont,TextSize=16,InputType=number?InputTypes.ClassNumber|InputTypes.NumberFlagDecimal|InputTypes.NumberFlagSigned:InputTypes.ClassText|(multiline?InputTypes.TextFlagMultiLine:0) };
        input.SetTextColor(paper); input.SetHintTextColor(theme.Muted); input.Background=Shape(theme.Soft,12,true); input.SetPadding(Dp(12),Dp(12),Dp(12),Dp(12)); input.SetMinHeight(Dp(52));
        if(multiline) input.SetMaxLines(10); else { input.SetSingleLine(true); input.ImeOptions=global::Android.Views.InputMethods.ImeAction.Done; input.EditorAction+=(_,e)=> { if(e.ActionId==global::Android.Views.InputMethods.ImeAction.Done) { HideKeyboard(); e.Handled=true; } }; }
        panel.AddView(input,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(5) }); return input;
    }
    private void FieldFailure(Exception ex)=>ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Check the field calculation")!.SetMessage(ex.Message)!.SetPositiveButton("Close",(_,_)=>{}));
    private SavedPlot[] ReadPlots()
    {
        try { return Plots.Read(); } catch(Exception ex) { FieldFailure(ex); return []; }
    }
    private static string PlotArea(SavedPlot plot,double? drawn=null)=>AreaUnits.Format(AreaUnits.SquareInches(drawn??plot.Boundary.SquareDrawingUnits,plot.InchesPerUnit,plot.Calibration)/144,"ft");
    private void ShowFieldTools()
    {
        var panel=FieldPanel(); var hero=Card(20,theme.HeroSurface); hero.AddView(Text("From boundary\nto allocation.",26,theme.OnHero,true)); hero.AddView(Text("Measure, divide and document your plots.\nSaved privately on this device.",13,theme.HeroMuted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(10) }); panel.AddView(hero);
        var grid=new UI.AdaptiveGrid(this); grid.SetPadding(0,Dp(12),0,0);
        foreach(var (title,detail,icon,action) in new (string,string,string,Action)[] {
            ("PDF to DWG Converter","PDF vectors & scans · offline conversion","Open",ShowPdfConverter),
            ("Plot Calculator","Select a boundary or calculate from dimensions","Calculator",ShowPlotCalculator),
            ("Part-Wise Plotting","Equal parts, shares or area from a selected side","Area",()=>ShowSavedPlots("Part-Wise Plotting",true)),
            ("Bantwara","Name beneficiaries and allocate their shares","Bantwara",()=>ShowSavedPlots("Bantwara",true)),
            ("Reports","Saved boundaries, allocations and HTML / CSV export","Report",()=>ShowSavedPlots("Reports")),
            ("Find Plot","Search drawing text and saved plot names","Search",ShowFindPlot) })
        { var card=Card(0); card.AddView(SettingRow(title,detail,icon,action:action)); grid.AddView(card); }
        panel.AddView(grid,new LinearLayout.LayoutParams(-1,-2));
        OpenPage("Field Toolkit","Original coordinates · local calculations",panel,BottomNavigation("Field"));
    }
    private void ShowPlotCalculator()
    {
        var panel=FieldPanel(); panel.AddView(Text("Use the drawing boundary",22,heading:true)); panel.AddView(Text("Tap inside a closed plot, or select its corners. Units must be confirmed before saving.",14,theme.Muted));
        FieldAction(panel,"Select plot in drawing",()=>BeginFieldSelection(),true);
        if(areaBoundary!=null&&canvas.Renderer!=null&&fileOptions.Confirmed) FieldAction(panel,"Save current measured boundary",()=>ShowSavePlot(areaBoundary));
        panel.AddView(SectionHeading("Calculate from dimensions"),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(24) });
        panel.AddView(Text("Enter real lengths, for example 10' 6\", 25 kadi or 126 (inches). This calculation does not create drawing geometry.",13,theme.Muted));
        var length=FieldInput(panel,"Length / base"); var width=FieldInput(panel,"Width / perpendicular height");
        var triangular=Toggle(false,"Triangle (half base × height)",_=>{}); panel.AddView(SettingRow("Triangle","Otherwise calculate a rectangle","Area",triangular));
        var result=Text("",22,heading:true); FieldAction(panel,"Calculate area",()=> {
            try { if(!UnitService.TryParse(length.Text,out double a,out string error)||!UnitService.TryParse(width.Text,out double b,out error)) throw new ArgumentException(error); if(a<=0||b<=0) throw new ArgumentException("Enter two positive lengths."); double inches=a*b*(triangular.Checked?.5:1); if(!double.IsFinite(inches)) throw new ArgumentException("Dimensions are too large."); result.Text=$"{inches/144:N2} ft²\n{inches/(7.92*7.92):N2} kadi²\n{inches/Math.Pow(1000/25.4,2):N2} m²"; } catch(Exception ex) { FieldFailure(ex); }
        }); panel.AddView(result,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(16) }); OpenPage("Plot Calculator","Boundary measurements & area",panel);
    }
    private void BeginFieldSelection()
    {
        if(canvas.Renderer==null) { pendingFieldSelection=true; PickFile(); return; } if(!fileOptions.Confirmed) { pendingFieldSelection=true; ShowUnits(); return; }
        pendingFieldSelection=false;
        CloseAllPages(); ShowWorkspace(); ClearFieldCanvas(); StartMeasure(); SelectMeasureMode(true); captureFieldPlot=true; ResetMeasurement(); Hint("Tap inside the plot. Save follows a verified boundary.");
    }
    private void ResumePendingFieldSelection()
    {
        if(pendingFieldSelection&&loading==null&&canvas.Renderer!=null&&fileOptions.Confirmed) BeginFieldSelection();
    }
    private void ShowSavePlot(AreaBoundary boundary,SavedPlot? existing=null)
    {
        if(!fileOptions.Confirmed&&existing==null) { ShowUnits(); return; }
        var panel=FieldPanel(); var name=FieldInput(panel,"Plot name / number",existing?.Name??""); var notes=FieldInput(panel,"Notes",existing?.Notes??"",multiline:true);
        panel.AddView(Text($"{boundary.SquareDrawingUnits:N4} drawing units² · {boundary.Holes} holes excluded\nCoordinates, unit and calibration are stored with this record.",13,theme.Muted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(16) });
        OpenPage(existing==null?"Save Plot":"Edit Plot","Local field record",panel,FilledButton("Save plot",()=> {
            try {
                var plot=existing==null?new SavedPlot(Guid.NewGuid().ToString("N"),settingsKey,fileLabel.Text??"Drawing",(name.Text??"").Trim(),notes.Text??"",boundary,fileOptions.InchesPerUnit,fileOptions.Calibration,fileOptions.Unit,DateTimeOffset.UtcNow):existing with {Name=(name.Text??"").Trim(),Notes=notes.Text??""};
                Plots.Put(plot); captureFieldPlot=false; FinishMeasure(); ClosePage(); ShowPlotRecord(plot);
            } catch(Exception ex) { FieldFailure(ex); }
        }));
    }
    private void ShowSavedPlots(string title,bool divide=false)
    {
        var panel=FieldPanel(); var all=ReadPlots(); var search=FieldInput(panel,"Search saved plots"); var list=new LinearLayout(this) { Orientation=Orientation.Vertical }; panel.AddView(list);
        void Populate() {
            list.RemoveAllViews(); var found=all.Where(p=>p.Name.Contains(search.Text??"",StringComparison.OrdinalIgnoreCase)||p.DrawingName.Contains(search.Text??"",StringComparison.OrdinalIgnoreCase)).ToArray();
            list.AddView(Text(found.Length==0?"No saved plots yet. Select a boundary to begin.":$"{found.Length} saved plots",13,theme.Muted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(16),BottomMargin=Dp(8) });
            foreach(var plot in found.Take(100)) { var c=Card(0); c.AddView(SettingRow(plot.Name,$"{PlotArea(plot)} · {plot.DrawingName}","Area",action:()=> { if(divide) ShowDivision(plot); else ShowPlotRecord(plot); })); list.AddView(c,new LinearLayout.LayoutParams(-1,-2) { BottomMargin=Dp(8) }); }
            if(found.Length>100) list.AddView(Text("Showing the first 100. Refine your search.",12,theme.Muted));
        }
        search.TextChanged+=(_,_)=>Populate(); Populate(); OpenPage(title,divide?"Choose a saved boundary":"Your local field library",panel,FilledButton("Select a new plot",BeginFieldSelection));
    }
    private void ShowPlotRecord(SavedPlot plot)
    {
        var panel=FieldPanel(); var hero=Card(20,theme.HeroSurface); hero.AddView(Text(plot.Name,24,theme.OnHero,true)); hero.AddView(Text(PlotArea(plot),28,theme.HeroAccent,mono:true),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(12) }); panel.AddView(hero);
        panel.AddView(Text($"{plot.DrawingName}\n{plot.Unit} · scale ×{plot.Calibration:0.########}\nSaved {plot.SavedAt.ToLocalTime():g}\n{plot.Notes}",14,theme.Muted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(16) });
        if(plot.Partition is {} partition) {
            panel.AddView(SectionHeading($"{partition.Parts.Length} allocated parts")); if(partition.Approximate) panel.AddView(Text("Approximate subdivision: curved edges use the tessellated outline.",13,theme.Error));
            foreach(var part in partition.Parts) { var c=Card(); c.AddView(Text(part.Name,16,heading:true)); c.AddView(Text($"{PlotArea(plot,part.Area)} · share {part.Share:0.####} · {part.Pieces.Length} piece(s)",13,theme.Muted)); FieldAction(c,"Work on "+part.Name,()=>SaveAllocatedPart(plot,part)); panel.AddView(c,new LinearLayout.LayoutParams(-1,-2) { BottomMargin=Dp(8) }); }
        }
        FieldAction(panel,"View on drawing",()=>ShowPlotOnDrawing(plot)); FieldAction(panel,"Divide / Bantwara",()=>ShowDivision(plot),true);
        FieldAction(panel,"Export HTML report",()=>ExportPlot(plot,false)); FieldAction(panel,"Export CSV report",()=>ExportPlot(plot,true)); FieldAction(panel,"Edit plot details",()=>ShowSavePlot(plot.Boundary,plot));
        FieldAction(panel,"Delete saved record",()=>ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Delete this saved plot?")!.SetMessage("The source drawing is unchanged. Export any report you need before deleting.")!.SetNegativeButton("Keep",(_,_)=>{})!.SetPositiveButton("Delete",(_,_)=> { try { Plots.Delete(plot.Id); CloseAllPages(); ShowSavedPlots("Reports"); } catch(Exception ex) { FieldFailure(ex); } })));
        OpenPage("Plot Record","Boundary, allocation & reports",panel);
    }
    private void SaveAllocatedPart(SavedPlot parent,PlotPart part)
    {
        void Save(int piece) {
            try {
                string name=parent.Name+" / "+part.Name+(part.Pieces.Length>1?$" / piece {piece+1}":""); if(name.Length>100)name=name[..100]; bool approximate=parent.ApproximateBoundary||parent.Partition?.Approximate==true;
                var plot=new SavedPlot(Guid.NewGuid().ToString("N"),parent.DrawingKey,parent.DrawingName,name,"Allocated from "+parent.Name,part.Pieces[piece] with {HasCurves=approximate},parent.InchesPerUnit,parent.Calibration,parent.Unit,DateTimeOffset.UtcNow,ApproximateBoundary:approximate) {ParentId=parent.Id};Plots.Put(plot);ShowPlotRecord(plot);
            } catch(Exception ex) {FieldFailure(ex);}
        }
        if(part.Pieces.Length==1) {Save(0);return;}
        ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Choose a connected piece")!.SetItems(part.Pieces.Select((b,i)=>$"Piece {i+1} · {PlotArea(parent,b.SquareDrawingUnits)}").ToArray(),(_,e)=>Save(e.Which))!.SetNegativeButton("Cancel",(_,_)=>{}));
    }
    private sealed class DivisionDraft { public int Method,Side; public string Count="2",Shares="",Direction="0",Required="",Unit="ft"; public bool Approximate; }
    private void ShowDivision(SavedPlot plot,DivisionDraft? draft=null)
    {
        draft??=new(); var d=draft; var panel=FieldPanel(); panel.AddView(Text(plot.Name,24,heading:true)); panel.AddView(Text(PlotArea(plot),18,theme.Accent,mono:true));
        var modes=new RadioGroup(this); string[] names=["Equal areas","Named shares (Bantwara)","Required area from a side"];
        for(int i=0;i<names.Length;i++) { var r=new RadioButton(this) {Id=2100+i,Text=names[i],Typeface=bodyFont}; r.SetMinHeight(Dp(48)); modes.AddView(r); } modes.Check(2100+d.Method); panel.AddView(modes);
        var count=FieldInput(panel,"Number of equal parts",d.Count,true); var shares=FieldInput(panel,"One name = share per line",d.Shares,multiline:true); shares.Hint="Anita = 1\nSunil = 2";
        var direction=FieldInput(panel,"Direction in degrees (0 = east, 90 = north)",d.Direction,true);
        var required=FieldInput(panel,"Required area",d.Required,true); var units=new Spinner(this); string[] areaUnits=["ft","m","kadi","in","mm"]; units.Adapter=new ArrayAdapter<string>(this,global::Android.Resource.Layout.SimpleSpinnerDropDownItem,areaUnits.Select(AreaUnits.Symbol).ToArray()); units.SetSelection(Math.Max(0,Array.IndexOf(areaUnits,d.Unit))); units.ContentDescription="Required area unit"; panel.AddView(units,new LinearLayout.LayoutParams(-1,Dp(52)));
        var side=FieldInput(panel,"Outer boundary side number (starts at 1)",(d.Side+1).ToString(),true);
        void Capture() { d.Method=modes.CheckedRadioButtonId-2100; d.Count=count.Text??""; d.Shares=shares.Text??""; d.Direction=direction.Text??""; d.Required=required.Text??""; d.Unit=areaUnits[units.SelectedItemPosition]; if(int.TryParse(side.Text,out int n)) d.Side=n-1; }
        FieldAction(panel,"Pick starting side on drawing",()=> { Capture(); BeginSideSelection(plot,d); });
        var approx=Toggle(d.Approximate,"Allow tessellated curved-edge approximation",v=>d.Approximate=v); panel.AddView(SettingRow("Curved boundary approximation","Required only when curved edges are present. Reports label the approximation.","Area",approx));
        var status=Text("Parts advance in the selected direction; cut lines are perpendicular to it. A concave plot may create multiple pieces for one beneficiary.",13,theme.Muted); panel.AddView(status,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(16) });
        void Refresh() { int m=modes.CheckedRadioButtonId-2100; void Show(EditText e,bool visible) { e.Visibility=visible?ViewStates.Visible:ViewStates.Gone; int index=panel.IndexOfChild(e); panel.GetChildAt(index-1)!.Visibility=e.Visibility; } Show(count,m==0); Show(shares,m==1); Show(direction,m!=2); Show(required,m==2); Show(side,m==2); units.Visibility=m==2?ViewStates.Visible:ViewStates.Gone; }
        modes.CheckedChange+=(_,_)=>Refresh(); Refresh();
        var run=FilledButton("Calculate division"); run.Click+=async(_,_)=> {
            Capture(); if(partitionRequest!=null) return;
            var lifetime=PageToken(panel);
            var request=CancellationTokenSource.CreateLinkedTokenSource(lifetime); partitionRequest=request; run.Enabled=false;
            try {
                status.Text="Checking boundary and solving area cuts…";
                double Number(string value)=>double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out double n)&&double.IsFinite(n)?n:throw new ArgumentException("Enter a valid finite number.");
                Beneficiary[] beneficiaries=[]; double degrees=0,drawnArea=0;
                if(d.Method==0) { if(!int.TryParse(d.Count,out int n)||n<2||n>50) throw new ArgumentException("Use 2–50 equal parts."); beneficiaries=Enumerable.Range(1,n).Select(i=>new Beneficiary("Part "+i,1)).ToArray(); }
                if(d.Method==1) beneficiaries=PlotWork.ParseShares(d.Shares);
                if(d.Method!=2) degrees=Number(d.Direction); else { if(!int.TryParse(side.Text,out int index)) throw new ArgumentException("Choose a side number."); d.Side=index-1; double unit=DrawingUnitDetection.InchesForName(d.Unit); drawnArea=Number(d.Required)*unit*unit/Math.Pow(plot.InchesPerUnit*plot.Calibration,2); }
                bool fromSide=d.Method==2,approximation=d.Approximate; int startingSide=d.Side;
                var result=await Task.Run(()=>fromSide?PlotWork.TakeAreaFromSide(plot.Boundary,startingSide,drawnArea,allowApproximation:approximation,token:request.Token):PlotWork.Partition(plot.Boundary,beneficiaries,degrees,approximation,request.Token),request.Token);
                if(destroyed||request.IsCancellationRequested) return; var saved=plot with {Partition=result}; Plots.Put(saved); ClosePage(); ShowPlotRecord(saved);
            } catch(OperationCanceledException) { if(!destroyed&&!lifetime.IsCancellationRequested) status.Text="Calculation cancelled."; } catch(Exception ex) { if(!destroyed&&!lifetime.IsCancellationRequested) { status.Text="Check your entries and retry."; FieldFailure(ex); } }
            finally { if(partitionRequest==request) partitionRequest=null; request.Dispose(); if(!destroyed&&!lifetime.IsCancellationRequested) run.Enabled=true; }
        };
        FieldAction(panel,"Cancel calculation",()=>partitionRequest?.Cancel()); OpenPage("Divide Plot",$"{plot.Boundary.Rings[0].Length} outer sides · original coordinates",panel,run);
    }
    private void ClearFieldCanvas()
    {
        reportFieldPlot=null;reportFieldPortion=null;
        reportPortionPick?.Cancel();
        fieldSidePick=null; canvas.NumberBoundarySides=false; canvas.PartitionBoundaries=[];
        if(fieldCanvasActions!=null) { workspaceControls.RemoveView(fieldCanvasActions); fieldCanvasActions.Dispose(); fieldCanvasActions=null; }
    }
    private bool ShowPlotOnDrawing(SavedPlot plot)
    {
        if(canvas.Renderer==null||settingsKey!=plot.DrawingKey) { Hint($"Open {plot.DrawingName} to view this plot on its source drawing."); return false; }
        ClearDrawingSearch();
        CloseAllPages(); ShowWorkspace(); FinishMeasure(); ClearFieldCanvas(); canvas.DetectedPlots=[]; canvas.AreaBoundary=plot.Boundary; canvas.MeasurePoints=[];
        reportFieldPlot=plot;canvas.AreaPickMode=plot.Partition!=null;
        canvas.PartitionBoundaries=plot.Partition?.Parts.SelectMany((p,i)=>p.Pieces.Select(b=>(b,(i+1).ToString()))).ToArray()??[]; canvas.Fit(plot.Boundary.Bounds);
        if(plot.Partition!=null)Hint("Tap an allocated portion for a partial PDF. Tap it again to report the full plot.");
        fieldCanvasActions=new LinearLayout(this) {Orientation=Orientation.Horizontal}; fieldCanvasActions.AddView(FilledButton("Back to plot record",()=> { ClearFieldCanvas(); canvas.AreaPickMode=false; canvas.Invalidate(); ShowPlotRecord(plot); }),new LinearLayout.LayoutParams(-1,Dp(48))); workspaceControls.AddView(fieldCanvasActions,0); return true;
    }
    private void BeginSideSelection(SavedPlot plot,DivisionDraft draft)
    {
        if(!ShowPlotOnDrawing(plot)) return; canvas.PartitionBoundaries=[]; canvas.NumberBoundarySides=true; canvas.AreaPickMode=true; canvas.Invalidate(); Hint("Tap an outer boundary side to start the area cut.");
        fieldSidePick=point=> {
            var ring=plot.Boundary.Rings[0]; var nearest=Enumerable.Range(0,ring.Length).Select(i=>(Index:i,Distance:Vec2.Distance(point,new Segment(ring[i],ring[(i+1)%ring.Length],0).Nearest(point)))).MinBy(p=>p.Distance);
            if(nearest.Distance*canvas.Camera.PixelsPerUnit>Dp(32)) { Hint("Tap closer to a numbered boundary side."); return; }
            draft.Method=2; draft.Side=nearest.Index; ClearFieldCanvas(); canvas.AreaPickMode=false; canvas.Invalidate(); ShowDivision(plot,draft);
        };
    }
    private void ShowFindPlot()
    {
        var panel=FieldPanel();
        if(canvas.Renderer!=null) FieldAction(panel,"Search plot / khesra in open drawing",ShowDrawingSearch,true);
        else panel.AddView(Text("Open a DWG or DXF to search its plot / khesra annotations.",14,theme.Muted));
        var input=FieldInput(panel,"Saved plot name or number"); var result=new LinearLayout(this) {Orientation=Orientation.Vertical};
        FieldAction(panel,"Find saved plot",()=> {
            result.RemoveAllViews(); string q=(input.Text??"").Trim(); if(q.Length==0) { Hint("Enter a plot reference"); return; }
            var matches=ReadPlots().Where(p=>p.Name.Contains(q,StringComparison.OrdinalIgnoreCase)).ToArray();
            foreach(var plot in matches) result.AddView(SettingRow(plot.Name,plot.DrawingName,"Area",action:()=>ShowPlotRecord(plot)));
            result.AddView(Text(matches.Length==0?"No matching saved plots.":$"{matches.Length} saved plots.",13,theme.Muted));
        }); panel.AddView(result); OpenPage("Find Plot","Drawing annotations & saved plot records",panel);
    }
    private bool reportPreparing;
    private async void ExportPlot(SavedPlot plot,bool csv)
    {
        if(reportPreparing) return; reportPreparing=true;
        try {
            string extension=csv?"csv":"html"; string path=System.IO.Path.Combine(CacheDir!.AbsolutePath,"pending-plot-report."+extension);
            await Task.Run(()=>File.WriteAllText(path,csv?PlotWork.ReportCsv(plot):PlotWork.ReportHtml(plot),new UTF8Encoding(csv)),serviceLifetime.Token);
            if(destroyed) return; preferences.SetString("report.pending",path);
            var intent=new Intent(Intent.ActionCreateDocument); intent.AddCategory(Intent.CategoryOpenable); intent.SetType(csv?"text/csv":"text/html"); intent.PutExtra(Intent.ExtraTitle,"BhuSurvey-plot-"+plot.Id[..8]+"."+extension); StartActivityForResult(intent,103);
        } catch(OperationCanceledException) { }
        catch(Exception ex) { if(!destroyed) FieldFailure(ex); }
        finally { reportPreparing=false; }
    }
    private async Task WritePlotReport(global::Android.Net.Uri uri)
    {
        try { await Services.DocumentExport.Save(this,preferences.GetString("report.pending"),uri,serviceLifetime.Token); if(!destroyed) Hint("File exported"); }
        catch(OperationCanceledException) { }
        catch(Exception ex) { if(!destroyed) FieldFailure(ex); }
        finally { preferences.SetString("report.pending",""); }
    }
}
