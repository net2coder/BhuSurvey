using System.Diagnostics;
using System.Text.Json;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using BhuSurvey.Core.Scene;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
using CSMath;

internal static class SearchProof
{
    public static void Fixture()
    {
        var doc=new CadDocument(); doc.Header.InsUnits=ACadSharp.Types.Units.UnitsType.Feet;
        var font=new TextStyle("English") {Filename="Barlow-Regular.ttf"};
        var hindi=new TextStyle("Hindi") {Filename="K010.TTF"};
        var block=new BlockRecord("plot labels"); block.Entities.Add(new TextEntity("42") {Height=3,Style=font});
        var outer=new BlockRecord("nested plot"); outer.Entities.Add(new Insert(block) {XScale=1.2,YScale=1.2});
        doc.Entities.Add(new Insert(outer) {InsertPoint=new XYZ(10,10,0)});
        doc.Entities.Add(new Insert(outer) {InsertPoint=new XYZ(110,110,0)});
        doc.Entities.Add(new Insert(outer) {InsertPoint=new XYZ(200,10,0),Layer=new Layer("Hidden plots") {IsOn=false}});
        doc.Entities.Add(new MText(@"{\H42;142}") {InsertPoint=new XYZ(150,150,0),Height=1,Style=font});
        doc.Entities.Add(new TextEntity("42/1") {InsertPoint=new XYZ(50,50,0),Height=3,Style=font});
        doc.Entities.Add(new TextEntity("esjk uke") {InsertPoint=new XYZ(10,90,0),Height=8,Style=hindi});
        doc.Entities.Add(new MText(@"English {\fKruti Dev 010|b0|i0;esjk uke}\PPlot 126") {InsertPoint=new XYZ(10,70,0),Height=4,Style=font,RectangleWidth=80});
        DxfWriter.Write("artifacts/Plot-search.dxf",doc,false);
    }
    public static void Verify(string path)
    {
        var scene=CadFileLoader.Load(path);
        using var renderer=new SceneRenderer(scene,[new("src/BhuSurvey.Android/Assets/KrutiDev010.ttf","KrutiDev010.ttf",true),new("src/BhuSurvey.Android/Assets/Barlow-Regular.ttf","Barlow-Regular.ttf",true)]);
        var timer=Stopwatch.StartNew(); var matches=renderer.TextSearch.Find("42",DrawingSearchMode.PlotNumber,scene.IsVisible); double ms=timer.Elapsed.TotalMilliseconds;
        var legacy=renderer.FontResolutions.Where(f=>FontReference.IsKruti010(f.Reference.FileName)||FontReference.IsKruti010(f.Reference.FamilyName)).ToArray();
        Console.WriteLine(JsonSerializer.Serialize(new {file=Path.GetFileName(path),primitives=scene.Primitives.Length,indexedLabels=renderer.TextSearch.Count,exact42=matches.Length,searchMs=ms,bundledKrutiReferences=legacy.Count(r=>r.Source=="Bundled"&&!r.Missing),unresolvedKrutiReferences=legacy.Count(r=>r.Missing),sourceUnchanged=scene.Primitives.Where(p=>p.TextData!=null).All(p=>p.Text==p.TextData!.RawValue)}));
        if(legacy.Any(r=>r.Missing)||matches.Any(m=>m.Bounds.IsEmpty)) throw new Exception("Font/search proof failed");
    }
}
