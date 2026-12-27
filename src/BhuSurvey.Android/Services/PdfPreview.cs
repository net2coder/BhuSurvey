using Android.Graphics;
using Android.Graphics.Pdf;
using Android.OS;
using BhuSurvey.Core.Conversion;

namespace BhuSurvey.Android.Services;

internal sealed record PdfPreviewResult(Bitmap Bitmap, int Pages, long Size);
internal static class PdfPreview
{
    public static async Task Copy(Stream input, string destination, CancellationToken token)
    {
        await using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        byte[] buffer = new byte[81920]; long size = 0; int read;
        while ((read = await input.ReadAsync(buffer, token)) > 0)
        {
            size += read;
            if (size > ConversionLimits.MaximumPdfBytes) throw new IOException("Select a PDF no larger than 80 MB.");
            await output.WriteAsync(buffer.AsMemory(0, read), token);
        }
        if (size == 0) throw new IOException("The selected PDF is empty.");
    }
    public static PdfPreviewResult Render(string path, CancellationToken token, int pageIndex=0)
    {
        token.ThrowIfCancellationRequested();
        using (var input = File.OpenRead(path))
        {
            byte[] header = new byte[Math.Min(1024, input.Length)]; input.ReadExactly(header);
            if (!System.Text.Encoding.ASCII.GetString(header).Contains("%PDF-", StringComparison.Ordinal)) throw new IOException("This file is not a PDF. Select the original PDF document.");
        }
        using var file = new Java.IO.File(path);
        using var descriptor = ParcelFileDescriptor.Open(file, ParcelFileMode.ReadOnly)!;
        using var renderer = new PdfRenderer(descriptor);
        if (renderer.PageCount < 1) throw new IOException("This PDF does not contain any pages.");
        if(pageIndex<0||pageIndex>=renderer.PageCount) throw new ArgumentOutOfRangeException(nameof(pageIndex));
        using var page = renderer.OpenPage(pageIndex)!;
        double scale = 1600d / Math.Max(page.Width, page.Height);
        var bitmap = Bitmap.CreateBitmap(Math.Max(1, (int)(page.Width * scale)), Math.Max(1, (int)(page.Height * scale)), Bitmap.Config.Argb8888!)!;
        try
        {
            bitmap.EraseColor(Color.White); page.Render(bitmap, null, null, PdfRenderMode.ForDisplay);
            token.ThrowIfCancellationRequested();
            return new(bitmap, renderer.PageCount, new FileInfo(path).Length);
        }
        catch { bitmap.Dispose(); throw; }
    }
}
