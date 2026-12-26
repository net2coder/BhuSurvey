using Android.Graphics;

using Android.Views;

using BhuSurvey.Core.Tools;



namespace BhuSurvey.Android;



public partial class MainActivity

{

    private LinearLayout Panel()

    {

        var panel=new LinearLayout(this) { Orientation=Orientation.Vertical }; panel.SetPadding(Dp(16),Dp(10),Dp(16),Dp(10)); return panel;

    }

    private void ShowLayers()

    {

        if(!HasDrawing()) return;

        var panel=new LinearLayout(this) { Orientation=Orientation.Vertical };

        var controls=new LinearLayout(this) { Orientation=Orientation.Horizontal,Background=Shape(theme.Soft,99,true) }; controls.SetPadding(Dp(4),Dp(4),Dp(4),Dp(4));

        var checks=new List<CheckBox>(); bool batching=false;

        void SetAll(bool value) { batching=true; foreach(var check in checks) check.Checked=value; batching=false; InvalidateArea(); canvas.InvalidateDrawing(); }

        controls.AddView(FilledButton("Show all",()=>SetAll(true)),new LinearLayout.LayoutParams(0,Dp(48),1));

        controls.AddView(Button("Hide all",()=>SetAll(false)),new LinearLayout.LayoutParams(0,Dp(48),1)); panel.AddView(controls);

        var list=Card(0,theme.Soft); var scene=canvas.Renderer!.Scene;

        var counts=scene.Primitives.GroupBy(p=>p.Layer).ToDictionary(g=>g.Key,g=>g.Count());

        for(int i=0;i<scene.Layers.Length;i++)

        {

            var layer=scene.Layers[i]; if(i>0) Divider(list);

            var row=new LinearLayout(this) { Orientation=Orientation.Horizontal }; row.SetGravity(GravityFlags.CenterVertical); row.SetPadding(Dp(12),Dp(8),Dp(12),Dp(8));

            var swatch=new View(this) { Background=Shape(new Color((int)layer.Color),99,true) }; row.AddView(swatch,new LinearLayout.LayoutParams(Dp(10),Dp(10)) { RightMargin=Dp(12) });

            var labels=new LinearLayout(this) { Orientation=Orientation.Vertical }; labels.AddView(Text(layer.Name,14)); labels.AddView(Text($"{counts.GetValueOrDefault(i):N0} geometry items",12,theme.Muted,mono:true)); row.AddView(labels,new LinearLayout.LayoutParams(0,-2,1));

            var check=new CheckBox(this) { Checked=layer.Visible,ContentDescription=layer.Name }; check.SetMinHeight(Dp(48)); check.ButtonTintList=global::Android.Content.Res.ColorStateList.ValueOf(accent);

            check.CheckedChange+=(_,e)=> { layer.Visible=e.IsChecked; if(!batching) { InvalidateArea(); canvas.InvalidateDrawing(); } }; checks.Add(check); row.AddView(check,new LinearLayout.LayoutParams(Dp(48),Dp(48))); list.AddView(row);

        }

        panel.AddView(list,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(12) });

        ShowSheet("Drawing Layers",$"{checks.Count} layers · {fileLabel.Text}",panel);

    }

    private void ShowSettings()

    {

        var panel=new LinearLayout(this) { Orientation=Orientation.Vertical }; var settings=Card(0,theme.Soft); AlertDialog? sheet=null;

        settings.AddView(SettingRow("Object snap options",$"{System.Numerics.BitOperations.PopCount((uint)canvas.SnapTypes)} active","Snap",action:()=> { sheet?.Dismiss(); ShowSnapSettings(); })); Divider(settings);

        settings.AddView(SettingRow("Drawing fonts","","Fonts",action:()=> { sheet?.Dismiss(); ShowFonts(); })); Divider(settings);

        settings.AddView(SettingRow("Dark canvas","","Background",Toggle(canvas.Dark,"Dark canvas",value=> { canvas.Dark=value; preferences.SetBool("darkCanvas",value); canvas.InvalidateDrawing(); })));

        Divider(settings);

        var thickness=Pill($"×{canvas.Thickness:0.0}",mono:true); settings.AddView(SettingRow("Line thickness","","Settings",thickness));

        var slider=new SeekBar(this) { Max=35,Progress=(int)((canvas.Thickness-.5f)*10),ContentDescription="Line thickness from half to four times" }; slider.ProgressTintList=global::Android.Content.Res.ColorStateList.ValueOf(accent); slider.ThumbTintList=global::Android.Content.Res.ColorStateList.ValueOf(theme.Action);

        slider.ProgressChanged+=(_,e)=> { canvas.Thickness=.5f+e.Progress/10f; thickness.Text=$"×{canvas.Thickness:0.0}"; preferences.SetFloat("thickness",canvas.Thickness); canvas.InvalidateDrawing(); }; settings.AddView(slider,new LinearLayout.LayoutParams(-1,Dp(44)) { LeftMargin=Dp(8),RightMargin=Dp(8) }); panel.AddView(settings);

        var note=Card(12,theme.Soft); note.AddView(Text("Appearance follows your system theme.\nAnimations follow your device’s motion settings.",12,theme.Muted)); panel.AddView(note,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(12) });

        panel.AddView(SettingRow("Field Toolkit","Plot calculations, divisions and reports","Map",action:()=> { sheet?.Dismiss(); ShowFieldTools(); }));

        panel.AddView(SettingRow("Advanced Settings","Optional measurement behavior","Settings",action:()=> { sheet?.Dismiss(); ShowAdvancedSettings(); }));

        panel.AddView(SettingRow("PDF to DWG Converter","PDF vectors & scans · offline conversion","Open",action:()=> {sheet?.Dismiss();ShowPdfConverter();}));
        panel.AddView(SettingRow("Online services","Server, account & catalogue","Store",action:()=> {sheet?.Dismiss();ShowServiceSetup();}));
        panel.AddView(SettingRow("Notifications","Optional account updates","Notification",action:()=> {sheet?.Dismiss();ShowNotifications();}));
        panel.AddView(SettingRow("Developer & Help","Workflows, capabilities and privacy","Details",action:()=> {sheet?.Dismiss();ShowHelp();}));
        var footer=new LinearLayout(this) { Orientation=Orientation.Vertical }; footer.AddView(Text("BhuSurvey "+PackageManager!.GetPackageInfo(PackageName!,0)!.VersionName,12,theme.Muted)); var licenses=Button("Open-source licenses",()=> { sheet?.Dismiss(); ShowLicenses(); }); licenses.TextSize=12; licenses.Background=null; footer.AddView(licenses); panel.AddView(footer);

        sheet=ShowSheet("Settings","CAD snap, line weight & system",panel);

    }

    private void ShowSnapSettings()

    {

        var panel=new LinearLayout(this) { Orientation=Orientation.Vertical }; var list=Card(0,theme.Soft);


        var options=new[] { (SnapKind.Endpoint,"Endpoint","Parcel corners & line ends"),(SnapKind.Midpoint,"Midpoint","Center of boundary edges"),(SnapKind.Intersection,"Intersection","Where survey lines cross"),(SnapKind.Nearest,"Nearest","Closest point on a straight edge"),(SnapKind.Center,"Center","Arcs & circles") };

        foreach(var (kind,title,detail) in options)

        {

            if(list.ChildCount>0) Divider(list);

            var toggle=Toggle((canvas.SnapTypes&kind)!=0,title,value=> { canvas.SnapTypes=value?canvas.SnapTypes|kind:canvas.SnapTypes&~kind; preferences.SetFloat("snapTypes",(int)canvas.SnapTypes); canvas.Invalidate(); }); list.AddView(SettingRow(title,detail,title,toggle));

        }

        Divider(list); list.AddView(SettingRow("Perpendicular","From the last placed point to a straight segment","Perpendicular",Toggle((canvas.SnapTypes&SnapKind.Perpendicular)!=0,"Perpendicular snap",on=> { canvas.SnapTypes=on?canvas.SnapTypes|SnapKind.Perpendicular:canvas.SnapTypes&~SnapKind.Perpendicular; preferences.SetFloat("snapTypes",(int)canvas.SnapTypes); canvas.Invalidate(); })));

        panel.AddView(list);

        ShowSheet("Object Snap Options","Precision snapping for measure",panel);

    }

    private void ShowDrawingNotes(bool thenUnits=false)

    {

        if(canvas.Renderer==null) return; var scene=canvas.Renderer.Scene;

        var panel=Panel(); panel.SetPadding(Dp(16),Dp(16),Dp(16),Dp(16));

        void Stats(string label1,string value1,string label2,string value2)

        {

            var row=new LinearLayout(this); foreach(var (label,value) in new[]{(label1,value1),(label2,value2)}) { var card=Card(); card.AddView(Text(label,11,theme.Muted)); card.AddView(Text(value,18,mono:true),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(6) }); row.AddView(card,new LinearLayout.LayoutParams(0,-2,1) { RightMargin=Dp(6),BottomMargin=Dp(12) }); } panel.AddView(row);

        }

        Stats("FORMAT",scene.Source.Format,"GEOMETRY",scene.Primitives.Length.ToString("N0")); Stats("LAYERS",$"{scene.Layers.Count(l=>l.Visible)} active","REF. SCALE",$"×{fileOptions.Calibration:0.######}");

        panel.AddView(SectionHeading("Coordinate & File Metadata")); var metadata=Card(0);

        void Value(string key,string value) { if(metadata.ChildCount>0) Divider(metadata); var row=new LinearLayout(this); row.SetPadding(Dp(16),Dp(14),Dp(16),Dp(14)); row.AddView(Text(key,12,theme.Muted),new LinearLayout.LayoutParams(0,-2,1)); row.AddView(Text(value,12,mono:true),new LinearLayout.LayoutParams(0,-2,1)); metadata.AddView(row); }

        Value("Drawing version",scene.Source.Version); Value("Survey unit",fileOptions.Confirmed?fileOptions.Unit:"Unconfirmed"); Value("Extents",$"{scene.Bounds.Width:0.##} × {scene.Bounds.Height:0.##}"); Value("Font references",canvas.Renderer.FontResolutions.Count.ToString()); panel.AddView(metadata);

        panel.AddView(SectionHeading("Layer Breakdown")); var layers=Card(0); var counts=scene.Primitives.GroupBy(p=>p.Layer).ToDictionary(g=>g.Key,g=>g.Count());

        for(int i=0;i<scene.Layers.Length;i++) { if(i>0) Divider(layers); var row=new LinearLayout(this); row.SetPadding(Dp(16),Dp(14),Dp(16),Dp(14)); row.AddView(Text(scene.Layers[i].Name,13),new LinearLayout.LayoutParams(0,-2,1)); row.AddView(Text($"{counts.GetValueOrDefault(i):N0} items",12,theme.Muted,mono:true)); layers.AddView(row); } panel.AddView(layers);

        panel.AddView(SectionHeading("Reader & Font Diagnostics"));

        string notes=scene.Warnings.Count==0?"No unsupported entities reported.":string.Join("\n\n",scene.Warnings);

        if(scene.Snaps?.HasDeferredIntersections==true) notes+="\n\nDense intersections are checked near the crosshair.";

        var missing=canvas.Renderer.FontResolutions.Where(r=>r.Missing).ToArray();

        if(missing.Length>0) notes+="\n\n"+string.Join("\n",missing.Select(r=>$"{r.Reference.DisplayName}: "+(r.Suppressed?"unavailable; original text retained":"missing; approximate preview")));

        var diagnostics=Card(); var text=Text(notes,13,theme.Muted); text.SetTextIsSelectable(true); diagnostics.AddView(text); panel.AddView(diagnostics);

        panel.AddView(Button("Drawing fonts",ShowFonts),new LinearLayout.LayoutParams(-1,Dp(48)) { TopMargin=Dp(12) }); panel.AddView(Button("Drawing properties",ShowDrawingProperties),new LinearLayout.LayoutParams(-1,Dp(48)) { TopMargin=Dp(4) });

        OpenPage(fileLabel.Text??"Drawing","Drawing details & diagnostics",panel,FilledButton(thenUnits?"Choose units":"Return to Canvas",()=> { CloseAllPages(); if(thenUnits) ShowUnits(); }));

    }

    private void ShowLicenses()

    {

        var panel=Panel();

        foreach(string name in Assets!.List("licenses")??[])

            panel.AddView(Button(name.Replace(".txt",""),()=>

            {

                using var input=Assets.Open("licenses/"+name); using var reader=new StreamReader(input);

                var scroll=new ScrollView(this); var text=Label(reader.ReadToEnd(),13,paper); text.SetTextIsSelectable(true); scroll.AddView(text);

                ShowDialog(new AlertDialog.Builder(this)!.SetTitle(name.Replace(".txt",""))!.SetView(scroll)!.SetPositiveButton("Done",(_,_)=>{}));

            }),new LinearLayout.LayoutParams(-1,Dp(48)));

        var list=new ScrollView(this); list.AddView(panel);

        ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Open-source licenses")!.SetView(list)!.SetPositiveButton("Done",(_,_)=>{}));

    }

}



