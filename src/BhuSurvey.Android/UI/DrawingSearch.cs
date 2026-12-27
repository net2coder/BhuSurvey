using Android.Views.InputMethods;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Geometry;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private LinearLayout? drawingSearchControls;
    private string drawingSearchQuery="";
    private DrawingSearchMode drawingSearchMode=DrawingSearchMode.PlotNumber;
    private void ClearDrawingSearch()
    {
        reportSearchMatch=null;
        if(drawingSearchControls!=null) { workspaceControls.RemoveView(drawingSearchControls); drawingSearchControls=null; }
        if(canvas!=null) { canvas.SearchHighlight=null; canvas.Invalidate(); }
    }
    private void ShowDrawingSearch()
    {
        if(!HasDrawing()) return;
        var renderer=canvas.Renderer!; var panel=FieldPanel();
        panel.AddView(Text(fileLabel.Text??"Current drawing",18,heading:true));
        panel.AddView(Text($"{renderer.TextSearch.Count:N0} text annotations indexed · original coordinates",12,theme.Muted));
        var input=FieldInput(panel,"Plot / khesra number",drawingSearchQuery); input.ImeOptions=ImeAction.Search;
        var modes=new LinearLayout(this) { Orientation=Orientation.Horizontal };
        var number=Button("Exact number"); var text=Button("Text contains");
        void Select(DrawingSearchMode mode) { drawingSearchMode=mode; SelectControl(number,mode==DrawingSearchMode.PlotNumber); SelectControl(text,mode==DrawingSearchMode.Annotation); }
        number.Click+=(_,_)=>Select(DrawingSearchMode.PlotNumber); text.Click+=(_,_)=>Select(DrawingSearchMode.Annotation);
        modes.AddView(number,new LinearLayout.LayoutParams(0,Dp(48),1)); modes.AddView(text,new LinearLayout.LayoutParams(0,Dp(48),1) {LeftMargin=Dp(8)}); panel.AddView(modes,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)}); Select(drawingSearchMode);
        var hidden=new CheckBox(this) { Text="Include hidden layers",Typeface=bodyFont,TextSize=14 }; hidden.SetTextColor(paper); hidden.ButtonTintList=global::Android.Content.Res.ColorStateList.ValueOf(accent); panel.AddView(hidden);
        panel.AddView(Text("Find 42, 42/1 or ४२. Exact number keeps 42 separate from 142 and 42/1. Results are drawing labels; a plot boundary is not inferred.",12,theme.Muted));
        var results=new LinearLayout(this) {Orientation=Orientation.Vertical};
        void Search()
        {
            string query=(input.Text??"").Trim(); drawingSearchQuery=query;
            results.RemoveAllViews(); if(query.Length==0) { Hint("Enter a plot or khesra number"); return; }
            if(query.Length>256) { Hint("Use a shorter search (up to 256 characters)"); return; }
            ((InputMethodManager)GetSystemService(InputMethodService)!).HideSoftInputFromWindow(input.WindowToken,HideSoftInputFlags.None); input.ClearFocus();
            bool includeHidden=hidden.Checked; var mode=drawingSearchMode;
            var all=renderer.TextSearch.Find(query,mode); var matches=all.Where(m=>includeHidden||renderer.Scene.IsVisible(m.Primitive)).ToArray();
            int hiddenCount=all.Count(m=>!renderer.Scene.IsVisible(m.Primitive));
            results.AddView(SectionHeading($"{matches.Length:N0} matches",hiddenCount>0?$"{hiddenCount} on hidden layers":"In this drawing"));
            if(matches.Length==0) { results.AddView(Text("No matching labels. Try Text contains, include hidden layers, or check that the number exists as CAD text rather than outlines or an image.",14,theme.Muted)); return; }
            int shown=0; Button? more=null;
            void Page()
            {
                if(more!=null) results.RemoveView(more);
                int end=Math.Min(shown+40,matches.Length);
                for(int i=shown;i<end;i++) {
                    int selected=i; var match=matches[i]; var p=match.Primitive;
                    bool legacy=p.TextData?.Runs.Any(r=>r.Font.IsLegacy)==true||p.TextData?.Font.IsLegacy==true;
                    string title=mode==DrawingSearchMode.PlotNumber?$"Plot / khesra {query}":legacy?"Legacy text annotation":match.Text.Replace('\n',' ');
                    if(title.Length>90) title=title[..87]+"…";
                    string detail=$"{i+1} · Layer {renderer.Scene.Layers[p.Layer].Name} · {p.TextData?.EntityType??"TEXT"}";
                    if(!renderer.Scene.IsVisible(p)) detail+=" · hidden; tap to reveal";
                    results.AddView(SettingRow(title,detail,"Search",action:()=> {
                        if(canvas.Renderer!=renderer) { Hint("The drawing changed. Search it again."); return; }
                        CloseAllPages(); ShowWorkspace(); FinishMeasure(); ClearFieldCanvas(); ClearDrawingSearch();
                        drawingSearchControls=Card(6);
                        var summary=Text("",12,heading:true); summary.SetMaxLines(2); drawingSearchControls.AddView(summary);
                        var actions=new LinearLayout(this) { Orientation=Orientation.Horizontal }; int current=selected;
                        void Locate(int index)
                        {
                            current=(index+matches.Length)%matches.Length; var active=matches[current]; var primitive=active.Primitive;
                            reportSearchMatch=active;
                            if(!renderer.Scene.IsVisible(primitive)&&includeHidden) {
                                renderer.Scene.Layers[primitive.Layer].Visible=true; foreach(int ancestor in primitive.AncestorLayers) renderer.Scene.Layers[ancestor].Visible=true; if(multiPlotEnabled) InvalidateArea(); canvas.InvalidateDrawing(); Hint("Matching layer revealed");
                            }
                            summary.Text=$"{current+1} of {matches.Length} · {query}";
                            if(!renderer.Scene.IsVisible(primitive)) { canvas.SearchHighlight=null; Hint("This result is now on a hidden layer"); canvas.Invalidate(); return; }
                            var b=active.Bounds.IsEmpty?Box.Around(primitive.Points[0],1):active.Bounds;
                            canvas.SearchHighlight=b;
                            double margin=Math.Max(Math.Max(b.Width,b.Height)*2,Math.Max(renderer.Scene.Bounds.Width,renderer.Scene.Bounds.Height)/1000);
                            canvas.Post(()=> { if(canvas.Renderer==renderer&&drawingSearchControls!=null) canvas.Fit(b.Expand(Math.Max(margin,1e-6))); });
                        }
                        var previous=Button(CompactControls?"Prev":"Previous",()=>Locate(current-1)); previous.ContentDescription="Previous";
                        var next=Button("Next",()=>Locate(current+1)); previous.Enabled=next.Enabled=matches.Length>1;
                        actions.AddView(previous,new LinearLayout.LayoutParams(0,Dp(48),1)); actions.AddView(next,new LinearLayout.LayoutParams(0,Dp(48),1));
                        actions.AddView(RoundIcon("Search","Search another plot / khesra",ShowDrawingSearch),new LinearLayout.LayoutParams(Dp(48),Dp(48)));
                        actions.AddView(RoundIcon("Close","Close drawing search",ClearDrawingSearch),new LinearLayout.LayoutParams(Dp(48),Dp(48)));
                        drawingSearchControls.AddView(actions); workspaceControls.AddView(drawingSearchControls,0); Locate(selected); UpdateBackHandler();
                    }));
                }
                shown=end;
                if(shown<matches.Length) { more=Button($"Show more ({shown} of {matches.Length})",Page); results.AddView(more); }
            }
            Page();
        }
        FieldAction(panel,"Search this drawing",Search,true); input.EditorAction+=(_,e)=> { if(e.ActionId==ImeAction.Search) { Search(); e.Handled=true; } };
        panel.AddView(results,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)});
        panel.AddView(Text("Legacy Hindi searches use the original stored characters. Digits are matched across English and Devanagari without changing drawing text.",12,theme.Muted));
        OpenPage("Find Plot / Khesra","Search inside the open DWG / DXF",panel);
    }
}
