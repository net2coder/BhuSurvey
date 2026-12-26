using BhuSurvey.Core.Geometry;
using NetTopologySuite.Geometries;

namespace BhuSurvey.Core.Tools;

public sealed record MeasuredRegion(int EndPointIndex, AreaBoundary Boundary, Vec2 LabelPoint,
    double LabelClearance, double PerimeterDrawingUnits)
{
    public double SquareFeet(double inchesPerUnit, double calibration) =>
        Units.AreaUnits.Convert(Units.AreaUnits.SquareInches(Boundary.SquareDrawingUnits, inchesPerUnit, calibration), "ft");
    public double PerimeterFeet(double inchesPerUnit, double calibration) => PerimeterDrawingUnits * (inchesPerUnit * calibration / 12);
}

/// <summary>
/// A walk of measured straight segments, independent of CAD plot detection.
/// Completed excursions are removed from the active walk, but their regions are
/// retained. Only an actual return to a vertex/edge can close a loop. No pixel
/// tolerance, implicit closing edge, union, polygon repair or curve fitting.
/// </summary>
internal sealed class MeasurementClosures
{
    private readonly List<Vec2> active = [];
    private readonly List<MeasuredRegion> regions = [];
    public IReadOnlyList<MeasuredRegion> Regions => regions;
    public string? Message { get; private set; }

    // Four representable coordinate steps allow numerical coincidence at survey
    // origins without turning a visible/model-space gap into a closing edge.
    internal static double Tolerance(Vec2 a, Vec2 b)
    {
        double magnitude = Math.Max(1, Math.Max(Math.Max(Math.Abs(a.X), Math.Abs(a.Y)), Math.Max(Math.Abs(b.X), Math.Abs(b.Y))));
        return 4 * (Math.BitIncrement(magnitude) - magnitude);
    }

    public void Append(Vec2 point, int index)
    {
        Message = null;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (Vec2.Distance(point, active[i]) > Tolerance(point, active[i])) continue;
            if (active.Count - i >= 3) Close(active.GetRange(i, active.Count - i), index);
            else if (active.Count - i == 2) Message = "No area: the measured path doubles back on itself.";
            active.RemoveRange(i + 1, active.Count - i - 1);
            return;
        }
        // A snapped endpoint may return to the interior of a measured edge.
        for (int i = active.Count - 2; i >= 0; i--)
        {
            var nearest = new Segment(active[i], active[i + 1], 0).Nearest(point);
            if (Vec2.Distance(point, nearest) > Tolerance(point, nearest)) continue;
            var loop = new List<Vec2> { nearest };
            loop.AddRange(active.Skip(i + 1));
            if (loop.Count >= 3) Close(loop, index);
            else Message = "No area: the measured path overlaps an earlier segment.";
            active.RemoveRange(i + 1, active.Count - i - 1);
            active.Add(nearest);
            return;
        }
        active.Add(point);
    }

    private void Close(List<Vec2> ring, int index)
    {
        // Reuse the manual boundary verifier and compensated area calculation.
        double tolerance = ring.Max(p => Tolerance(p, p));
        var result = AreaDetector.Manual(ring, tolerance);
        if (result.Boundary is not { } boundary) { Message = "No area: " + result.Message; return; }
        // Robust topology validation and an interior (not bounding-box-centre)
        // label anchor. Local coordinates avoid cancellation at large origins.
        var origin = ring[0];
        var coordinates = ring.Select(p => new Coordinate(p.X - origin.X, p.Y - origin.Y)).ToList();
        coordinates.Add(coordinates[0].Copy());
        var polygon = new Polygon(new LinearRing(coordinates.ToArray()));
        if (!polygon.IsValid) { Message = "No area: the boundary crosses, touches or overlaps itself."; return; }
        var interior = polygon.InteriorPoint;
        if (interior.IsEmpty || !polygon.Contains(interior)) { Message = "No area: the boundary is below coordinate precision."; return; }
        var perimeter = new CompensatedSum();
        for (int i = 0; i < ring.Count; i++) perimeter.Add(Vec2.Distance(ring[i], ring[(i + 1) % ring.Count]));
        if (!double.IsFinite(perimeter.Value)) { Message = "No area: the perimeter exceeds numeric range."; return; }
        regions.Add(new(index, boundary, origin + new Vec2(interior.X, interior.Y),
            polygon.Boundary.Distance(interior), perimeter.Value));
    }
}
