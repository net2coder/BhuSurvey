using System.Globalization;
using System.Text.Json;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Header;
using ACadSharp.Tables;
using ACadSharp.Types.Units;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;
using BhuSurvey.Parser;
using CSMath;

internal static class MetadataProof
{
    public static void Fixtures()
    {
        Directory.CreateDirectory("artifacts/metadata-fixtures");
        foreach(var (name,code) in new[] {("Feet",2),("Metres",6),("Millimetres",4),("Unitless",0),("Conflict",2)})
        {
            var doc=new CadDocument(); doc.Header.InsUnits=(UnitsType)code; doc.ModelSpace.Units=(UnitsType)(name=="Conflict"?6:code);
            doc.Header.LinearUnitPrecision=6; doc.Header.AngularUnitPrecision=4; doc.Header.MeasurementUnits=(MeasurementUnits)(code==2?0:1); doc.Header.LineTypeScale=7;
            var plot=new LwPolyline {IsClosed=true}; foreach(var p in new[] {new XY(0,0),new XY(10.5,0),new XY(10.5,4),new XY(0,4)}) plot.Vertices.Add(new(p.X,p.Y)); doc.Entities.Add(plot);
            var font=new TextStyle("Survey labels") {Filename="Barlow-Regular.ttf"}; doc.TextStyles.Add(font);
            doc.Entities.Add(new TextEntity(name+" · source units") {Style=font,InsertPoint=new XYZ(0,5,0),Height=.25});
            if(!doc.PaperSpace.Viewports.Any()) doc.PaperSpace.Entities.Add(new ACadSharp.Entities.Viewport {Width=297,Height=210,ViewHeight=210});
            doc.PaperSpace.Entities.Add(new ACadSharp.Entities.Viewport {Center=new XYZ(70,70,0),Width=60,Height=40,ViewHeight=4000,ViewCenter=new XY(5.25,2)});
            doc.PaperSpace.Layout.NumeratorScale=1; doc.PaperSpace.Layout.DenominatorScale=250;
            DxfWriter.Write($"artifacts/metadata-fixtures/Seed-{name}.dxf",doc,false);
        }
        Console.WriteLine("Five explicit unit/ambiguity fixtures written.");
    }
    public static void Verify(string folder)
    {
        var rows=new List<object>();
        foreach(var (name,code) in new[] {("Feet",2),("Metres",6),("Millimetres",4)})
        {
            string path=Path.Combine(folder,$"AutoCAD-{name}.dwg"); var scene=CadFileLoader.Load(path);
            var settings=DrawingMeasurementSettings.Resolve(scene.Source.Units,null);
            if(!settings.Confirmed||scene.Source.Units.InsUnits!=code) throw new Exception(name+" units did not match AutoCAD.");
            var report=File.ReadAllLines(Path.Combine(folder,$"AutoCAD-{name}-reference.txt")).Select(line=>line.Split('=',2)).Where(pair=>pair.Length==2).ToDictionary(p=>p[0],p=>p[1]);
            double expectedLength=double.Parse(report["DISTANCE"],CultureInfo.InvariantCulture),expectedArea=double.Parse(report["AREA"],CultureInfo.InvariantCulture);
            var first=scene.Primitives.First(p=>p.TextData==null); double distance=BhuSurvey.Core.Geometry.Vec2.Distance(first.Points[0],first.Points[1]);
            var boundary=new AreaDetector(scene,scene.Layers.Select(l=>l.Visible).ToArray()).Detect(new(5,2)).Boundary??throw new Exception("Missing plot boundary.");
            if(Math.Abs(distance-expectedLength)>1e-9||Math.Abs(boundary.SquareDrawingUnits-expectedArea)>1e-9) throw new Exception("Geometry differs from AutoCAD.");
            var viewport=scene.Source.Viewports.Single(v=>v.Id==2);
            if(viewport.PaperPerModelUnit is not { } ratio||Math.Abs(ratio-double.Parse(report["VIEWPORT"],CultureInfo.InvariantCulture))>1e-12) throw new Exception("Viewport ratio differs from AutoCAD.");
            double inches=distance*settings.InchesPerUnit;
            rows.Add(new {name,code,distance,area=boundary.SquareDrawingUnits,inches,squareInches=AreaUnits.SquareInches(boundary.SquareDrawingUnits,settings.InchesPerUnit,1),formatted=UnitService.FormatFeetInches(inches),viewport=ratio,precision=scene.Source.HeaderValue("$LUPREC"),measurement=scene.Source.HeaderValue("$MEASUREMENT"),sourceCoordinates=first.Points,cadReference=report});
        }
        File.WriteAllText("artifacts/metadata-cad-proof.json",JsonSerializer.Serialize(rows,new JsonSerializerOptions {WriteIndented=true}));
        Console.WriteLine("PASS: AutoCAD feet, metres and millimetres agree for source coordinates, distance, area and viewport ratio.");
    }
}
