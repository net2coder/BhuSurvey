using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;

namespace BhuSurvey.Core.Tools;

/// <summary>Optional measurement anchors use the existing snap kinds and radius.
/// Pixel distance selects a target; the returned coordinate is the exact target.</summary>
internal sealed class MeasurementSnapIndex
{
    private readonly Vec2[] points;
    private readonly Segment[] edges;
    private readonly SpatialIndex pointIndex, edgeIndex;
    private readonly List<int> nearby = [];
    public MeasurementSnapIndex(IReadOnlyList<Vec2> source)
    {
        points = source.Take(Math.Max(0, source.Count - 1)).ToArray();
        edges = Enumerable.Range(0, Math.Max(0, source.Count - 2)).Select(i => new Segment(source[i], source[i + 1], 0)).ToArray();
        pointIndex = new(points.Select(p => Box.Around(p, 0)).ToArray());
        edgeIndex = new(edges.Select(e => e.Bounds).ToArray());
    }
    public SnapResult Find(Vec2 world, double pixelsPerUnit, SnapKind kinds, double radiusPixels, SnapResult current)
    {
        if (!world.IsFinite || !double.IsFinite(pixelsPerUnit) || pixelsPerUnit <= 0 || !double.IsFinite(radiusPixels) || radiusPixels <= 0) return current;
        var box = Box.Around(world, radiusPixels / pixelsPerUnit);
        void Consider(Vec2 p, SnapKind kind)
        {
            double distance = Vec2.Distance(world, p) * pixelsPerUnit;
            bool semantic = kind == SnapKind.Endpoint && current.Kind == SnapKind.Nearest;
            if (distance <= radiusPixels && (current.Kind == SnapKind.None || semantic || distance < current.PixelDistance - .5 || Math.Abs(distance - current.PixelDistance) <= .5 && (int)kind <= (int)current.Kind))
                current = new(p, kind, distance);
        }
        if ((kinds & SnapKind.Endpoint) != 0)
        {
            pointIndex.Query(box, nearby);
            foreach (int i in nearby) Consider(points[i], SnapKind.Endpoint);
        }
        if ((kinds & SnapKind.Nearest) != 0 && current.Kind is SnapKind.None or SnapKind.Nearest)
        {
            edgeIndex.Query(box, nearby);
            foreach (int i in nearby) Consider(edges[i].Nearest(world), SnapKind.Nearest);
        }
        return current;
    }
}
