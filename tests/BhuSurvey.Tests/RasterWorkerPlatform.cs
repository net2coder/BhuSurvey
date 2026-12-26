// Desktop lifecycle harness only. These adapters do not claim to test Android
// graphics or JNI; they let the production scheduling/ownership code run on CI.
namespace Android.Graphics
{
    internal sealed class Bitmap(SkiaSharp.SKBitmap pixels) : IDisposable
    {
        public void Dispose()=>pixels.Dispose();
    }
}
namespace Android.Util
{
    internal static class Log { public static void Error(string tag,string message)=>System.Diagnostics.Debug.WriteLine(tag+": "+message); }
}
namespace SkiaSharp.Views.Android
{
    internal static class BitmapExtensions
    {
        public static global::Android.Graphics.Bitmap ToBitmap(this SKImage image)=>new(SKBitmap.FromImage(image));
    }
}
