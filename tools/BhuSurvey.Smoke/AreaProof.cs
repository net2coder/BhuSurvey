using System.Diagnostics;
using System.Text.Json;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Parser;
using CSMath;

internal static class AreaProof
{
    public static void Fixture()
    {
        var doc=new CadDocument();
        void Box(double x,double y,double w,double h)
        {
            var poly=new LwPolyline { IsClosed=true };
            foreach(var p in new[] { new XY(x,y),new XY(x+w,y),new XY(x+w,y+h),new XY(x,y+h) }) poly.Vertices.Add(new LwPolyline.Vertex(p.X,p.Y));
            doc.Entities.Add(poly);
        }
        Box(0,0,100,60); Box(10,15,10,10);
        doc.Entities.Add(new Line(new XYZ(40,0,0),new XYZ(40,60,0)));
        doc.Entities.Add(new Circle { Center=new XYZ(150,30,0),Radius=20 });
        doc.Entities.Add(new Line(new XYZ(200,0,0),new XYZ(240,0,0)));
        doc.Entities.Add(new Line(new XYZ(240,0,0),new XYZ(240,60,0)));
        doc.Entities.Add(new Line(new XYZ(240,60,0),new XYZ(200,60,0)));
        doc.Entities.Add(new Line(new XYZ(200,60,0),new XYZ(200,2,0)));
        var font=new TextStyle("Labels") { Filename="Barlow-Regular.ttf" };
        foreach(var (label,x,y) in new[] { ("A: 2300 / hole: 100",0d,75d),("B: 3600",45d,65d),("C: circle",130d,75d),("D: open boundary",195d,75d) })
            doc.Entities.Add(new TextEntity(label) { InsertPoint=new XYZ(x,y,0),Height=3,Style=font });
        var block=new BlockRecord("Plot block");
        block.Entities.Add(new Line(new XYZ(0,0,0),new XYZ(10,0,0))); block.Entities.Add(new Line(new XYZ(10,0,0),new XYZ(10,10,0)));
        block.Entities.Add(new Line(new XYZ(10,10,0),new XYZ(0,10,0))); block.Entities.Add(new Line(new XYZ(0,10,0),new XYZ(0,0,0)));
        doc.Entities.Add(new Insert(block) { InsertPoint=new XYZ(0,110,0),XScale=3,YScale=2 });
        doc.Entities.Add(new TextEntity("E: block 600") { InsertPoint=new XYZ(0,140,0),Height=3,Style=font });
        DxfWriter.Write("artifacts/Area-workflow.dxf",doc,false);
    }
    public static void Run(string path)
    {
        var scene=CadFileLoader.Load(path); var watch=Stopwatch.StartNew();
        var detector=new AreaDetector(scene,scene.Layers.Select(l=>l.Visible).ToArray()); double preparationMs=watch.Elapsed.TotalMilliseconds;
        var successes=new List<object>(); var failures=new Dictionary<string,int>(); var points=new List<Vec2>();
        if(Path.GetFileName(path)=="Area-workflow.dxf") points.AddRange([new(5,5),new(15,20),new(50,30),new(150,30),new(220,30),new(10,120)]);
        else for(int y=1;y<24;y++) for(int x=1;x<16;x++) points.Add(new(scene.Bounds.Left+scene.Bounds.Width*x/16,scene.Bounds.Bottom+scene.Bounds.Height*y/24));
        watch.Restart();
        foreach(var point in points)
        {
            var result=detector.Detect(point);
            if(result.Boundary is { } b) successes.Add(new { point,area=b.SquareDrawingUnits,holes=b.Holes,bounds=b.Bounds });
            else { failures.TryGetValue(result.Message,out int count); failures[result.Message]=count+1; }
        }
        string output=JsonSerializer.Serialize(new { drawing=Path.GetFileName(path),entities=scene.Primitives.Length,preparationMs,queryMs=watch.Elapsed.TotalMilliseconds,queries=points.Count,successCount=successes.Count,successes,failures },new JsonSerializerOptions { WriteIndented=true });
        string file="artifacts/"+Path.GetFileNameWithoutExtension(path)+"-area-proof.json"; File.WriteAllText(file,output);
        Console.WriteLine($"{Path.GetFileName(path)}: {scene.Primitives.Length:N0} primitives, preparation {preparationMs:0} ms, {successes.Count}/{points.Count} verified regions. {file}");
    }
}
