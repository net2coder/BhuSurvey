using System.Diagnostics;
using System.Text.Json;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
using CSMath;
using SkiaSharp;
using Viewport=BhuSurvey.Core.Tools.Viewport;

internal static class ViewerLabelProof
{
    public static void Run()
    {
        string folder="artifacts/label-rendering";Directory.CreateDirectory(folder);
        var doc=new CadDocument();doc.Header.InsUnits=ACadSharp.Types.Units.UnitsType.Feet;
        var style=new TextStyle("Plot identifiers") {Filename="arial.ttf"};
        void Plot(string id,Vec2[] ring,Vec2 center,double height=30,double rotation=0)
        {
            for(int i=0;i<ring.Length;i++) doc.Entities.Add(new Line(new XYZ(ring[i].X,ring[i].Y,0),new XYZ(ring[(i+1)%ring.Length].X,ring[(i+1)%ring.Length].Y,0)));
            var position=new XYZ(center.X,center.Y,0);
            doc.Entities.Add(new TextEntity(id) {Style=style,Height=height,InsertPoint=position,AlignmentPoint=position,
                HorizontalAlignment=TextHorizontalAlignment.Center,VerticalAlignment=TextVerticalAlignmentType.Middle,
                Color=new ACadSharp.Color(235,54,64),Rotation=rotation});
        }
        Plot("211",[new(0,0),new(70,-20),new(130,170),new(120,210),new(140,300),new(55,330),new(-15,100),new(-8,70)],new(60,155),45);
        Plot("210",[new(-120,0),new(-20,0),new(-20,140),new(-120,140)],new(-70,70));
        Plot("209",[new(-120,145),new(-30,145),new(-30,300),new(-120,300)],new(-75,220),65,.2);
        Plot("208",[new(-120,305),new(45,305),new(45,400),new(-120,400)],new(-40,355));
        Plot("207",[new(50,340),new(150,340),new(150,400),new(50,400)],new(100,370));
        Plot("199",[new(155,190),new(260,190),new(260,330),new(155,330)],new(205,260));
        Plot("195",[new(140,0),new(260,0),new(260,180),new(140,180)],new(200,90));
        Plot("194",[new(-10,-110),new(130,-110),new(130,-30),new(-10,-30)],new(60,-70));
        DwgWriter.Write(folder+"/Label-hierarchy.dwg",doc);
        var scene=CadFileLoader.Load(folder+"/Label-hierarchy.dwg");
        var timer=Stopwatch.StartNew();using var renderer=new SceneRenderer(scene);double prepare=timer.Elapsed.TotalMilliseconds;
        var camera=new Viewport {Width=1080,Height=1500};camera.Fit(scene.Bounds);
        using var surface=SKSurface.Create(new SKImageInfo(1080,1500));
        var rows=new List<object>();
        foreach(float density in new[]{0f,3f})
        {
            renderer.ViewerTextDensity=density;renderer.Draw(surface.Canvas,camera);
            var times=new List<double>();for(int i=0;i<30;i++){renderer.Draw(surface.Canvas,camera);times.Add(renderer.LastDrawMilliseconds);}
            rows.Add(new {compact=density>0,medianMs=times.Order().ElementAt(15),maxMs=times.Max(),renderer.LastVisible});
            using var image=surface.Snapshot();using var data=image.Encode(SKEncodedImageFormat.Png,90);
            using var stream=File.Create(folder+(density>0?"/compact.png":"/source-size.png"));data.SaveTo(stream);
        }
        var detection=new AreaDetector(scene,scene.Layers.Select(l=>l.Visible).ToArray()).DetectLabeled(new(60,140));
        if(detection.Boundary==null)throw new InvalidOperationException(detection.Message);
        var report=new {prepareMs=prepare,frames=rows,area=detection.Boundary.SquareDrawingUnits,bounds=renderer.VisibleBounds(),plots=renderer.TextSearch.Count,
            geometryUnchanged=scene.Primitives.Length==renderer.Scene.Primitives.Length};
        File.WriteAllText(folder+"/proof.json",JsonSerializer.Serialize(report,new JsonSerializerOptions {WriteIndented=true}));
        Console.WriteLine(JsonSerializer.Serialize(report));
        Dense(folder);
        BoundaryLabels(folder);
    }
    private static void BoundaryLabels(string folder)
    {
        var doc=new CadDocument();doc.Header.InsUnits=ACadSharp.Types.Units.UnitsType.Feet;
        foreach(var (number,bottom,labelY) in new[]{("422",0d,40d),("421",80d,158d),("411",160d,238d)})
        {
            Vec2[] ring=[new(0,bottom),new(180,bottom),new(180,bottom+80),new(0,bottom+80)];
            for(int i=0;i<4;i++)doc.Entities.Add(new Line(new XYZ(ring[i].X,ring[i].Y,0),new XYZ(ring[(i+1)%4].X,ring[(i+1)%4].Y,0)));
            var point=new XYZ(90,labelY,0);
            doc.Entities.Add(new TextEntity(number) {Height=24,InsertPoint=point,AlignmentPoint=point,
                HorizontalAlignment=TextHorizontalAlignment.Center,VerticalAlignment=TextVerticalAlignmentType.Middle});
        }
        string file=folder+"/Boundary-labels.dwg";DwgWriter.Write(file,doc);
        var scene=CadFileLoader.Load(file);using var renderer=new SceneRenderer(scene) {ViewerTextDensity=3};
        var camera=new Viewport {Width=1080,Height=1500};camera.Fit(renderer.VisibleBounds());
        using var surface=SKSurface.Create(new SKImageInfo(1080,1500));
        foreach(bool dark in new[]{true,false})
        {
            renderer.Dark=dark;renderer.Draw(surface.Canvas,camera);
            if(renderer.LastVisible!=scene.Primitives.Length)throw new InvalidOperationException("Readable boundary labels disappeared.");
            using var image=surface.Snapshot();using var data=image.Encode(SKEncodedImageFormat.Png,90);
            using var output=File.Create(folder+"/boundary-labels-"+(dark?"dark":"light")+".png");data.SaveTo(output);
        }
        Console.WriteLine(JsonSerializer.Serialize(new {fixture=file,visible=renderer.LastVisible,total=scene.Primitives.Length,labels=renderer.TextSearch.Count}));
    }
    private static void Dense(string folder)
    {
        var primitives=new List<Primitive>();
        for(int y=0;y<100;y++) for(int x=0;x<100;x++)
        {
            var a=new Vec2(x*100,y*100);var box=new Box(a.X,a.Y,a.X+80,a.Y+90);
            primitives.Add(new() {Kind=PrimitiveKind.Path,Points=[a,a+new Vec2(80,0),a+new Vec2(80,90),a+new Vec2(0,90)],Closed=true,Bounds=box});
            var position=a+new Vec2(20,45);
            primitives.Add(new() {Kind=PrimitiveKind.Text,Points=[position],Text=(1000+y*100+x).ToString(),TextX=new(25,0),TextY=new(0,25),Bounds=Box.Around(position,30),Color=0xffeb3640});
        }
        var scene=new DrawingScene {Primitives=primitives.ToArray(),Layers=[new("0",0xffffffff)],Bounds=new(0,0,10000,10000),Index=new(primitives.Select(p=>p.Bounds).ToArray())};
        var timer=Stopwatch.StartNew();using var renderer=new SceneRenderer(scene);double prepare=timer.Elapsed.TotalMilliseconds;
        using var surface=SKSurface.Create(new SKImageInfo(1080,1500));var rows=new List<object>();
        foreach(double zoom in new[]{1d,20d}) foreach(float density in new[]{0f,3f})
        {
            var camera=new Viewport {Width=1080,Height=1500};camera.Fit(scene.Bounds);camera.Zoom(zoom,new(540,750));
            renderer.ViewerTextDensity=density;renderer.Draw(surface.Canvas,camera);
            var times=new List<double>();long before=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<20;i++){renderer.Draw(surface.Canvas,camera);times.Add(renderer.LastDrawMilliseconds);}
            long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            rows.Add(new {zoom,compact=density>0,medianMs=times.Order().ElementAt(10),maxMs=times.Max(),bytesPerFrame=allocated/20,renderer.LastVisible});
        }
        var report=new {plots=10000,primitives=primitives.Count,prepareMs=prepare,frames=rows};
        File.WriteAllText(folder+"/dense-performance.json",JsonSerializer.Serialize(report,new JsonSerializerOptions {WriteIndented=true}));
        Console.WriteLine(JsonSerializer.Serialize(report));
    }
}
