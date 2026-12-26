using System.Diagnostics;
using System.Text.Json;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
using CSMath;
using SkiaSharp;
using Viewport=BhuSurvey.Core.Tools.Viewport;

internal static class Benchmark
{
    public static void Run(bool writeData,bool circles=false)
    {
        Directory.CreateDirectory("artifacts"); var document=new CadDocument();
        for(int i=0;i<100000;i++) { int x=i%320,y=i/320; document.Entities.Add(circles?new Circle(new XYZ(x,y,0),.3):new Line(new XYZ(x,y,0),new XYZ(x+.8,y+(i%2==0?.6:0),0))); }
        string suffix=circles?"-circles":"";
        if(writeData) { DxfWriter.Write($"artifacts/dense-100k{suffix}.dxf",document,false); DwgWriter.Write($"artifacts/dense-100k{suffix}.dwg",document); }
        var timer=Stopwatch.StartNew(); var scene=new SceneBuilder().Build(document); double sceneMs=timer.Elapsed.TotalMilliseconds;
        timer.Restart(); using var renderer=new SceneRenderer(scene); double cacheMs=timer.Elapsed.TotalMilliseconds;
        using var surface=SKSurface.Create(new SKImageInfo(1080,1800)); var camera=new Viewport { Width=1080,Height=1800 }; camera.Fit(scene.Bounds);
        var frames=new List<double>(); var gestures=new List<double>();
        for(int i=0;i<65;i++) { renderer.Draw(surface.Canvas,camera); if(i>=5) frames.Add(renderer.LastDrawMilliseconds); }
        for(int i=0;i<125;i++) { camera.Pan(i%2==0?3:-3,0); renderer.Draw(surface.Canvas,camera,true); if(i>=5) gestures.Add(renderer.LastDrawMilliseconds); }
        using var navigation=new NavigationCache(); navigation.Prime(renderer,camera); var cachedFrames=new List<double>();
        for(int i=0;i<125;i++) { camera.Pan(i%2==0?3:-3,0); timer.Restart(); navigation.Draw(surface.Canvas,renderer,camera); if(i>=5) cachedFrames.Add(timer.Elapsed.TotalMilliseconds); }
        camera.Zoom(20,new(540,900)); var snapTimes=new List<double>(); var random=new Random(17);
        for(int i=0;i<1000;i++) { var screen=new Vec2(random.Next(1080),random.Next(1800)); timer.Restart(); scene.Snaps!.Find(camera.ToWorld(screen),camera.PixelsPerUnit,SnapKind.All,20); snapTimes.Add(timer.Elapsed.TotalMilliseconds); }
        static object Stats(List<double> values) { values.Sort(); return new { medianMs=values[values.Count/2],p95Ms=values[(int)(values.Count*.95)],maxMs=values[^1] }; }
        var report=new { environment=$"{Environment.OSVersion}; .NET {Environment.Version}; desktop CPU Skia 1080×1800",entities=100000,sceneMs,cacheMs,renderer.BatchCount,snapPoints=scene.Snaps!.PointCount,scene.Snaps.HasDeferredIntersections,full=Stats(frames),gestureGeometry=Stats(gestures),gestureCached=Stats(cachedFrames),navigation.RebuildCount,snap=Stats(snapTimes),managedMemoryMiB=GC.GetTotalMemory(false)/1048576d };
        string json=JsonSerializer.Serialize(report,new JsonSerializerOptions { WriteIndented=true }); File.WriteAllText($"artifacts/performance-desktop{suffix}.json",json); Console.WriteLine(json);
    }
}
