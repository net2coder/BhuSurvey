using BhuSurvey.Core.Geometry;
using NetTopologySuite.Geometries;

namespace BhuSurvey.Core.Tools;

/// <summary>Display-only interior placement; never an area calculation.</summary>
public sealed record AreaLabelAnchor(Vec2 Point, double Clearance)
{
    public static AreaLabelAnchor? Create(AreaBoundary boundary, double margin = 0,
        IReadOnlyList<Box>? textBounds = null, Func<Vec2, bool>? containsExact = null)
    {
        if (boundary.Rings.Length == 0 || boundary.Rings[0].Length < 3) return null;
        var origin = boundary.Rings[0][0];
        LinearRing Ring(Vec2[] points)
        {
            var coordinates = points.Select(p => new Coordinate(p.X - origin.X, p.Y - origin.Y)).ToList();
            coordinates.Add(coordinates[0].Copy());
            return new(coordinates.ToArray());
        }
        var polygon = new Polygon(Ring(boundary.Rings[0]), boundary.Rings.Skip(1).Select(Ring).ToArray());
        if (!polygon.IsValid) return null;
        var candidates = new List<Point> { polygon.InteriorPoint, polygon.Centroid };
        var envelope = polygon.EnvelopeInternal;
        // A small, bounded set of visual candidates improves concave placement and
        // avoids existing drawing text. This never changes the measured geometry.
        for (int y = 1; y < 4; y++) for (int x = 1; x < 4; x++)
            candidates.Add(new(envelope.MinX + envelope.Width * x / 4, envelope.MinY + envelope.Height * y / 4));
        var edges = polygon.Boundary;
        AreaLabelAnchor? best = null, fallback = null;
        foreach (var candidate in candidates)
        {
            if (candidate.IsEmpty || !polygon.Contains(candidate)) continue;
            var world = origin + new Vec2(candidate.X, candidate.Y);
            if (containsExact != null && !containsExact(world)) continue;
            double clearance = edges.Distance(candidate) - margin;
            if (!double.IsFinite(clearance) || clearance <= 0) continue;
            if (fallback == null || clearance > fallback.Clearance) fallback = new(world, clearance);
            if (textBounds != null) foreach (var box in textBounds)
            {
                double dx = Math.Max(Math.Max(box.Left - world.X, world.X - box.Right), 0);
                double dy = Math.Max(Math.Max(box.Bottom - world.Y, world.Y - box.Top), 0);
                clearance = Math.Min(clearance, double.Hypot(dx, dy));
            }
            if (clearance > 0 && (best == null || clearance > best.Clearance)) best = new(world, clearance);
        }
        return best ?? fallback;
    }
}
