using BhuSurvey.Core.Geometry;

namespace BhuSurvey.Core.Tools;

public sealed record PlotMeasurementSeed(Vec2 Point, int ColorId);
public sealed record DetectedPlot(AreaDetection Detection, PlotMeasurementSeed Seed)
{
    public AreaBoundary Boundary => Detection.Boundary!;
}

/// <summary>Created only for the enabled option, and bound to one geometry/layer snapshot.</summary>
public sealed class MultiPlotAreaSession(AreaDetector detector)
{
    private readonly List<DetectedPlot> plots = [];
    private readonly Dictionary<int, int> colors = [];
    private int nextColor;
    public AreaDetector Detector { get; } = detector;
    public IReadOnlyList<DetectedPlot> Plots => plots;

    public bool Toggle(Vec2 point, AreaDetection detection)
    {
        if (!detection.Success || detection.FaceId < 0) return false;
        int index = plots.FindIndex(p => p.Detection.FaceId == detection.FaceId);
        if (index >= 0) { plots.RemoveAt(index); return false; }
        Add(point, detection); return true;
    }

    public void Add(Vec2 point, AreaDetection detection, int? restoredColor = null)
    {
        if (!detection.Success || detection.FaceId < 0 || plots.Any(p => p.Detection.FaceId == detection.FaceId)) return;
        if (!colors.TryGetValue(detection.FaceId, out int color))
        {
            color = restoredColor is >= 0 and < int.MaxValue ? restoredColor.Value : nextColor;
            colors[detection.FaceId] = color; nextColor = Math.Max(nextColor, color + 1);
        }
        plots.Add(new(detection, new(point, color)));
    }

    public void Clear() { plots.Clear(); colors.Clear(); nextColor = 0; Detector.ClearRetainedResults(); }
    public PlotMeasurementSeed[] Capture() => plots.Select(p => p.Seed).ToArray();

    public static MultiPlotAreaSession Restore(AreaDetector detector, IEnumerable<PlotMeasurementSeed> seeds, CancellationToken token = default)
    {
        var session = new MultiPlotAreaSession(detector);
        foreach (var seed in seeds)
        {
            token.ThrowIfCancellationRequested();
            session.Add(seed.Point, detector.DetectRetained(seed.Point, token), seed.ColorId);
        }
        return session;
    }
}
