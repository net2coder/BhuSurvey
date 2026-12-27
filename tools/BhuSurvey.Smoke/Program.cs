using System.Diagnostics;
using System.Text.Json;
using BhuSurvey.Core.Tools;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
using SkiaSharp;

if(args.Length==2 && args[0]=="--inspect") { InspectDrawing.Run(args[1]); return; }
if(args.Contains("--viewer-label-proof")) { ViewerLabelProof.Run(); return; }
if(args.Contains("--plot-report-proof")) { PlotReportProof.Run(); return; }
if(args.Contains("--offline-accuracy-proof")) { OfflineAccuracyProof.Run(); return; }
if(args.Contains("--metadata-fixtures")) { MetadataProof.Fixtures(); return; }
if(args.Length==2&&args[0]=="--metadata-proof") { MetadataProof.Verify(args[1]); return; }
if(args.Length==2&&args[0]=="--import-profile")
{
    var timer=Stopwatch.StartNew(); var scene=CadFileLoader.Load(args[1]);
    Console.WriteLine(JsonSerializer.Serialize(new {file=Path.GetFileName(args[1]),importMs=timer.Elapsed.TotalMilliseconds,primitives=scene.Primitives.Length,scene.Source.ModelEntityCount,metadataObjects=scene.Source.Blocks.Length+scene.Source.Insertions.Length+scene.Source.EntityOverrides.Length,managedMiB=GC.GetTotalMemory(false)/1048576d})); return;
}
if(args.Length==2 && args[0]=="--metadata")
{
    var scene=CadFileLoader.Load(args[1]);
    string output="artifacts/"+Path.GetFileNameWithoutExtension(args[1])+"-metadata.json";
    File.WriteAllText(output,JsonSerializer.Serialize(scene.Source,new JsonSerializerOptions {WriteIndented=true,NumberHandling=System.Text.Json.Serialization.JsonNumberHandling.AllowNamedFloatingPointLiterals}));
    Console.WriteLine(JsonSerializer.Serialize(new {output,scene.Source.Units,layouts=scene.Source.Layouts.Length,viewports=scene.Source.Viewports.Length,scales=scene.Source.AnnotationScales.Length,geo=scene.Source.Geolocation.Length,primitives=scene.Primitives.Length})); return;
}
if(args.Length==3 && args[0]=="--font-proof") { FontProof.Run(args[1],args[2]); return; }
if(args.Contains("--text-fixture")) { TextFixture.Write(); return; }
if(args.Contains("--search-fixture")) { SearchProof.Fixture(); return; }
if(args.Length==2&&args[0]=="--search-proof") { SearchProof.Verify(args[1]); return; }
if(args.Contains("--area-fixture")) { AreaProof.Fixture(); return; }
if(args.Length==2 && args[0]=="--area-proof") { AreaProof.Run(args[1]); return; }
if(args.Contains("--normalize-sample")) { const string sample="src/BhuSurvey.Android/Assets/Field-sketch.dxf"; var doc=ACadSharp.IO.DxfReader.Read(sample); ACadSharp.IO.DxfWriter.Write(sample,doc,false); return; }
if(args.Contains("--benchmark")) { Benchmark.Run(args.Contains("--write-data"),args.Contains("--circles")); return; }
var files=args.Length>0?args:["src/BhuSurvey.Android/Assets/Field-sketch.dxf"];
foreach(var file in files)
{
    try
    {
        var timer=Stopwatch.StartNew(); var scene=CadFileLoader.Load(file); double loadMs=timer.Elapsed.TotalMilliseconds;
        using var renderer=new SceneRenderer(scene); using var surface=SKSurface.Create(new SKImageInfo(1080,1500));
        var camera=new Viewport { Width=1080,Height=1500 }; camera.Fit(scene.Bounds); renderer.Draw(surface.Canvas,camera);
        using var snapshot=surface.Snapshot(); using var image=snapshot.Encode(SKEncodedImageFormat.Png,90);
        Directory.CreateDirectory("artifacts"); string output=Path.Combine("artifacts",Path.GetFileName(file)+".png"); using(var stream=File.Create(output)) image.SaveTo(stream);
        Console.WriteLine(JsonSerializer.Serialize(new { file,objects=scene.Primitives.Length,layers=scene.Layers.Length,loadMs,bounds=scene.Bounds,warnings=scene.Warnings,image=output }));
    }
    catch(Exception e) { Console.Error.WriteLine($"{file}: {e}"); Environment.ExitCode=1; }
}
