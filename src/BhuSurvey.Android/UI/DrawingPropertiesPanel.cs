using BhuSurvey.Core.Scene;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private void ShowDrawingProperties()
    {
        if(canvas.Renderer is not { } renderer) return;
        var scene=renderer.Scene; var source=scene.Source; var units=source.Units; var panel=Panel();
        panel.SetPadding(Dp(16),Dp(20),Dp(16),Dp(24));
        void Item(string title,string value) => AddSection(panel,InformationCard(title,value));
        Item("Source file",$"{source.Format} · {source.Version}\n{source.ModelEntityCount:N0} model-space entities · {scene.Layers.Length} layers");
        Item("Original drawing units",units.Unit is { } u?$"{u.Label} · INSUNITS {u.Code}":units.InsUnits==0?"Unitless · INSUNITS 0":"Not specified or unreadable");
        if(units.ConfirmationReason!=null) panel.AddView(Label(units.ConfirmationReason,13,accent));
        Item("Measurement conversion",fileOptions.Confirmed?$"{fileOptions.Unit} · {fileOptions.InchesPerUnit:G12} inches per drawing unit\n{fileOptions.Origin} · calibration ×{fileOptions.Calibration:G12}":"Unconfirmed · choose units before measuring");
        Item("Source precision",$"LUNITS {source.HeaderValue("$LUNITS")??"not available"} · LUPREC {source.HeaderValue("$LUPREC")??"not available"}\nAUNITS {source.HeaderValue("$AUNITS")??"not available"} · AUPREC {source.HeaderValue("$AUPREC")??"not available"}\nBhuSurvey feet/inches display: nearest 1/16 inch. Source precision is retained; calculations use doubles.");
        Item("Measurement system",source.HeaderValue("$MEASUREMENT") is { } system?$"MEASUREMENT {system} · hatch/linetype convention, not a distance conversion":"Not exposed with verified source presence");
        var paperViews=source.Viewports.Where(v=>v.Id>1).ToArray();
        Item("Paper space and viewport scales",$"{source.Layouts.Length} layouts · {paperViews.Length} drawing viewports\n"+(paperViews.Length==0?"No drawing viewport ratio available":string.Join("\n",paperViews.Take(4).Select(v=>$"{v.Layout} / {v.Handle:X}: "+(v.PaperPerModelUnit is { } scale?$"{scale:G10} paper units per model unit":"ratio unavailable")))));
        var missing=renderer.FontResolutions.Count(f=>f.Missing);
        Item("Text styles",$"{scene.TextStyles.Length} original styles · {missing} missing or unsupported font references\n"+string.Join("\n",renderer.FontResolutions.Where(f=>f.Missing).Take(3).Select(f=>f.Reference.DisplayName)));
        Item("Coordinates",source.Geolocation.Length==0?"No supported geolocation object found. No CRS is assumed.":$"{source.Geolocation.Length} geolocation object(s) retained. See coordinate metadata below.");
        AddSection(panel,Text("Geometry coordinates stay unchanged. Screen zoom, measurement calibration, annotation ratios and plot settings are independent.",13,theme.Muted));
        panel.AddView(SectionHeading("Inspect drawing settings"));
        var actions=Card(0);
        void ActionRow(string title,string detail,string icon,Action action) { if(actions.ChildCount>0) Divider(actions); actions.AddView(SettingRow(title,detail,icon,action:action)); }
        ActionRow("Choose measurement units","Conversion & confirmation","Units",()=> { ClosePage(); ShowUnits(); });
        ActionRow("Text styles and font availability","Original font references","Fonts",()=> { ClosePage(); ShowFonts(); });
        ActionRow("Source header and coordinates","Source values & coordinate systems","Details",()=>ShowMetadataValues("Source header and coordinates",source.Header,source.CoordinateSystems.Concat(source.Geolocation).ToArray(),source.HeaderEvidence));
        ActionRow("Layouts, plot and annotation scales","Paper-space settings","Scale",()=>ShowMetadataValues("Layouts, plot and annotation scales",[],source.Layouts.Concat(source.AnnotationScales).Concat(source.AnnotativeObjects).ToArray(),"Source ratios are preserved separately. Paper-space rendering is not available."));
        ActionRow("Dimension and linetype settings","Dimensions, layers & line patterns","Layers",()=>ShowMetadataValues("Dimension and linetype settings",[],source.DimensionStyles.Concat(source.LineTypes).Concat(source.LayerSettings).ToArray(),"Dimension text scale and linetype scale never change measurement conversion. Linetype definitions are retained; the canvas currently draws continuous strokes."));
        ActionRow("Block and entity settings","Original insertion transforms","Details",()=>ShowMetadataValues("Block and entity settings",[],source.Blocks.Concat(source.Insertions).Concat(source.EntityOverrides).ToArray(),"Insertion transforms are applied once, as stored. No extra INSUNITS rescaling is applied to block geometry."));
        ActionRow("Reader diagnostics and limitations","Import notes","Details",()=>ShowMetadataValues("Reader diagnostics and limitations",[],[],string.Join("\n\n",source.Limitations.Concat(scene.Warnings))));
        // The existing detailed warning list remains available from this optional panel.
        ActionRow("Detailed geometry diagnostics","Entity counts & reader notes","Details",()=> { ClosePage(); ShowDrawingNotes(); });
        panel.AddView(actions);
        OpenPage("Drawing properties","Original units, scale & source metadata",panel,FilledButton("Done",ClosePage));
    }
    private void ShowMetadataValues(string title,SourceValue[] values,SourceObject[] objects,string note)
    {
        // Page large block/annotation inventories rather than allocating thousands of Android views.
        int page=0; const int pageSize=20;
        var panel=Panel(); var text=Text("",13); text.SetTextIsSelectable(true);
        Button previous=null!,next=null!;
        previous=Button("Previous",()=> { page--; Render(); }); next=Button("Next",()=> { page++; Render(); });
        var navigation=new LinearLayout(this); navigation.AddView(previous,new LinearLayout.LayoutParams(0,-2,1) { RightMargin=Dp(12) }); navigation.AddView(next,new LinearLayout.LayoutParams(0,-2,1));
        if(objects.Length>pageSize) panel.AddView(navigation);
        var details=Card(); details.AddView(text); AddSection(panel,details);
        void Render()
        {
            previous.Enabled=page>0; next.Enabled=(page+1)*pageSize<objects.Length;
            text.Text=note+"\n\n"+(page==0?string.Join("\n",values.Select(v=>$"{v.Name}: {v.Value}"))+"\n\n":"")+
                string.Join("\n\n",objects.Skip(page*pageSize).Take(pageSize).Select(o=>$"{o.Type} · {o.Name} · {o.Handle:X}\n"+string.Join("\n",o.Values.Select(v=>$"{v.Name}: {v.Value}"))+
                (o.RawDxf.Length==0?"":"\nOriginal DXF groups:\n"+string.Join("\n",o.RawDxf.Select(v=>$"{v.Name}: {v.Value}")))))+
                (objects.Length>pageSize?$"\n\nPage {page+1} of {(objects.Length+pageSize-1)/pageSize}":"");
        }
        Render(); OpenPage(title,"Original drawing values",panel,FilledButton("Done",ClosePage));
    }
}
