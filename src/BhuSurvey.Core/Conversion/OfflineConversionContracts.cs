namespace BhuSurvey.Core.Conversion;

public static class ConversionLimits
{
    public const long MaximumPdfBytes = 80L * 1024 * 1024;
    public const long MaximumDxfBytes = 256L * 1024 * 1024;
}
public sealed record ConversionProgress(string Stage, double? Fraction = null);
public sealed record ConversionReport(int Pages, int Entities, bool Raster, string[] Warnings, int[] PageCounts);
public sealed record ConversionRequest(string SourcePath, string DwgPath);

// A future remote adapter can implement this boundary without changing the UI.
public interface IPdfConversionEngine : IDisposable
{
    Task<ConversionReport> Convert(ConversionRequest request, IProgress<ConversionProgress>? progress, CancellationToken token);
}
public sealed record ConversionDraft(string SourceUri, string SourceName, long Size, int Pages, string OutputName,
    string RequestId, string? SavedPath = null, ConversionReport? Report = null);
