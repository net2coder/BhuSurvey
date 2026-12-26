using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
using SkiaSharp;
using System.Globalization;
using System.Text.Json;

internal static class FontProof
{
    public static void Run(string path,string font)
    {
        var scene=CadFileLoader.Load(path);
        using var renderer=new SceneRenderer(scene,[new(font,Path.GetFileName(font))]);
        using(var tf=SKTypeface.FromFile(font)) using(var skfont=new SKFont(tf,100))
        {
            Console.WriteLine($"Family={tf.FamilyName}, ascent={skfont.Metrics.Ascent}, cap={skfont.Metrics.CapHeight}, descent={skfont.Metrics.Descent}");
            foreach(string s in new[] {"H","A","M","esjk uke","losZk.k dk;kZy;]"}) { float width=skfont.MeasureText(s,out var bounds); using var outline=skfont.GetGlyphPath(skfont.GetGlyphs(s)[0]); Console.WriteLine($"{s}: {width} {bounds}, outline={outline?.Bounds}"); }
        }
        using var surface=SKSurface.Create(new SKImageInfo(942,534));
        var camera=new Viewport {Width=942,Height=534}; camera.Fit(renderer.VisibleBounds());
        void Save(string output)
        {
            renderer.Draw(surface.Canvas,camera); using var image=surface.Snapshot(); using var data=image.Encode(SKEncodedImageFormat.Png,100); using var f=File.Create(output); data.SaveTo(f);
        }
        Save("artifacts/dumri-bhusurvey-font.png");
        if(File.Exists("artifacts/cad-camera.txt"))
        {
            var values=File.ReadAllLines("artifacts/cad-camera.txt").Select(s=>double.Parse(s,CultureInfo.InvariantCulture)).ToArray();
            camera.Zoom(534/values[2]/camera.PixelsPerUnit,new(471,267)); camera.Center=new(values[0],values[1]); Save("artifacts/dumri-bhusurvey-detail.png");
        }
        var standard=scene.TextReferences.Where(r=>r.Block=="*Model_Space"&&r.Style=="Standard").ToArray();
        File.WriteAllText("artifacts/dumri-font-inventory.json",JsonSerializer.Serialize(new {styles=scene.TextStyles,annotationStyles=scene.AnnotationStyles,entities=scene.TextReferences,rendered=scene.Primitives.Where(p=>p.TextData!=null).Select(p=>new {p.TextData,p.Points,p.TextX,p.TextY})},new JsonSerializerOptions {WriteIndented=true}));
        File.WriteAllText("artifacts/font-proof.json",JsonSerializer.Serialize(new {geometry=scene.Primitives.Length,layers=scene.Layers.Length,styles=scene.TextStyles,references=scene.TextReferences.Length,modelKruti=standard.Length,fonts=renderer.FontResolutions,notes=scene.ReaderDiagnostics,retained=scene.RetainedObjects,dictionaries=scene.DictionaryEntries.Where(d=>d.DictionaryName.Contains("VIEWSTYLE")),sourceSha256=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))),fontSha256=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(font)))},new JsonSerializerOptions {WriteIndented=true}));
        if(scene.ReaderDiagnostics.Any(n=>n.Kind==DiagnosticKind.UnresolvedReference)) throw new Exception("Unresolved dictionaries remain.");
        if(renderer.FontResolutions.Any(f=>f.Reference.IsLegacy&&(f.Missing||f.Suppressed))) throw new Exception("Legacy font did not resolve.");
        Console.WriteLine($"Verified {scene.Primitives.Length:N0} primitives, {scene.Layers.Length} layers, {standard.Length} model-space Standard references; font resolved. See artifacts/font-proof.json.");
    }
}
