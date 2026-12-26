using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Rendering;
using SkiaSharp;

namespace BhuSurvey.Tests;

public class PaintOrderTests
{
    [Fact]
    public void OrderedBatchesMatchSequentialPathRasterTextAndAlphaCompositing()
    {
        string raster=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".png");
        using(var bitmap=new SKBitmap(16,16))
        {
            bitmap.Erase(SKColors.Red);
            using var image=SKImage.FromBitmap(bitmap); using var data=image.Encode(SKEncodedImageFormat.Png,100);
            File.WriteAllBytes(raster,data.ToArray());
        }
        try
        {
            Primitive Rect(double x,double y,double size,uint color)=>new() {Kind=PrimitiveKind.Path,Points=[new(x,y),new(x+size,y),new(x+size,y+size),new(x,y+size)],Closed=true,Filled=true,Color=color,Bounds=new(x,y,x+size,y+size)};
            var primitives=new[] {
                Rect(0,0,100,0xffffffff),
                new Primitive {Kind=PrimitiveKind.Text,Points=[new(20,20)],Text="FIELD",TextX=new(30,0),TextY=new(0,30),Color=0xff000000,Bounds=new(20,20,90,50)},
                Rect(30,30,30,0xff00ff00),
                new Primitive {Kind=PrimitiveKind.Raster,Points=[new(40,40),new(70,40),new(70,70),new(40,70)],RasterPath=raster,Bounds=new(40,40,70,70)},
                Rect(50,50,30,0x800000ff),
                new Primitive {Kind=PrimitiveKind.Text,Points=[new(30,35)],Text="CAD",TextX=new(20,0),TextY=new(0,20),Color=0xff000000,Bounds=new(30,35,80,55)},
                Rect(90,90,5,0xff00ff00)
            };
            DrawingScene Scene(Primitive[] items)=>new() {Primitives=items,Layers=[new("0",0xffffffff)],Bounds=new(0,0,100,100),Index=new(items.Select(p=>p.Bounds).ToArray()),PreservePaintOrder=true};
            var camera=new Viewport {Width=400,Height=400}; camera.Fit(new(0,0,100,100));
            using var combined=SKSurface.Create(new SKImageInfo(400,400));
            using var sequential=SKSurface.Create(new SKImageInfo(400,400));
            using(var renderer=new SceneRenderer(Scene(primitives)) {Dark=false}) renderer.Draw(combined.Canvas,camera);
            sequential.Canvas.Clear(CanvasColors.Background(false));
            foreach(var primitive in primitives)
            {
                using var renderer=new SceneRenderer(Scene([primitive])) {Dark=false};
                renderer.Draw(sequential.Canvas,camera,clear:false);
            }
            using var a=combined.Snapshot(); using var b=sequential.Snapshot(); using var ap=a.PeekPixels(); using var bp=b.PeekPixels();
            Assert.True(ap.GetPixelSpan().SequenceEqual(bp.GetPixelSpan()));
        }
        finally {File.Delete(raster);}
    }
}
