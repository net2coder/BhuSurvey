using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using BhuSurvey.Core.Field;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;
using BhuSurvey.Parser;
using CSMath;

internal static class PlotReportProof
{
    public static void Run()
    {
        const string directory="artifacts/plot-report-audit";
        Directory.CreateDirectory(directory);
        var doc=new CadDocument();doc.Header.InsUnits=ACadSharp.Types.Units.UnitsType.Feet;
        doc.ModelSpace.Units=ACadSharp.Types.Units.UnitsType.Feet;
        var outline=new LwPolyline {IsClosed=true};
        foreach(var p in new[]{new XY(0,0),new XY(100,0),new XY(100,80),new XY(0,80)})outline.Vertices.Add(new(p.X,p.Y));
        doc.Entities.Add(outline);doc.Entities.Add(new Line(new XYZ(25,0,0),new XYZ(25,80,0)));
        var full=new LwPolyline {IsClosed=true};
        foreach(var p in new[]{new XY(120,0),new XY(170,0),new XY(170,80),new XY(120,80)})full.Vertices.Add(new(p.X,p.Y));
        doc.Entities.Add(full);
        var style=new TextStyle("Plot numbers") {Filename="Barlow-Regular.ttf"};
        doc.Entities.Add(new TextEntity("355") {InsertPoint=new XYZ(10,40,0),Height=2,Style=style});
        doc.Entities.Add(new TextEntity("356") {InsertPoint=new XYZ(140,40,0),Height=2,Style=style});
        string path=Path.Combine(directory,"Report-reference.dwg");DwgWriter.Write(path,doc);
        var scene=CadFileLoader.Load(path);var detected=new AreaDetector(scene,[true]).Detect(new(12,40)).Boundary!;
        var resolved=ReportSelection.Resolve(scene,detected,[],false);
        var report=PlotReport.Create("Report-reference.dwg","355",resolved.Parent,resolved.Portion,new DrawingMeasurementSettings("ft",12,1,true),scene.Source);
        if(report.OriginalArea!=8000||report.SelectedArea!=2000||report.RemainingArea!=6000)throw new InvalidOperationException("DWG report reference failed.");
        Console.WriteLine("Report-reference.dwg: plot 355 selected 2000 ft² / original 8000 ft² / remainder 6000 ft²; full plot 356 is 4000 ft².");
    }
}
