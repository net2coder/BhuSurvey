using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;

namespace BhuSurvey.Core.Tools;

public sealed record AreaBoundary(double SquareDrawingUnits, Vec2[][] Rings, Box Bounds, int Holes = 0, bool HasCurves = false)
{
    // Display rings may tessellate arcs. Reports retain the analytic boundary separately.
    public BoundaryEdge[][]? ExactRings { get; init; }
}
public sealed record AreaDetection(AreaBoundary? Boundary, string Message)
{
    public int FaceId { get; init; } = -1;
    public AreaLabelAnchor? Label { get; init; }
    public bool Success => Boundary != null;
    public static AreaDetection Failure(string message) => new(null, message);
}

/// <summary>
/// A planar half-edge arrangement of visible CAD lines and analytic arcs. Display tessellation
/// is used only for the highlight; areas and containment are evaluated on the analytic edges.
/// Endpoints merge only within floating-point tolerance, never a screen-pixel/gap tolerance.
/// Unsupported curves or non-manifold topology fail conservatively near the requested face.
/// </summary>
public sealed class AreaDetector
{
    private sealed record Edge(Vec2 A, Vec2 B, Conic? Curve = null)
    {
        public Vec2 At(double t) => Curve is { } c ? c.At(c.Start + c.Sweep * t) : A + (B - A) * t;
        public Vec2 Tangent(bool reverse) => Curve is { } c ? c.Derivative(c.Start + (reverse ? c.Sweep : 0)) * (reverse ? -c.Sweep : c.Sweep) : reverse ? A - B : B - A;
        public Box Bounds => Curve?.Bounds ?? Box.From([A, B]);
        public Edge Slice(double a, double b) => new(At(a), At(b), Curve is { } c ? c with { Start = c.Start + a * c.Sweep, Sweep = (b - a) * c.Sweep } : null);
        public double Integral(Vec2 origin)
        {
            if (Curve is not { } c) return (A - origin).Cross(B - origin) / 2;
            return ((c.Center - origin).Cross(B - A) + c.AxisX.Cross(c.AxisY) * c.Sweep) / 2;
        }
        public double Parameter(Vec2 p)
        {
            if (Curve is not { } c) return (p - A).Dot(B - A) / (B - A).LengthSquared;
            var v = p - c.Center; double det = c.AxisX.Cross(c.AxisY);
            double angle = Math.Atan2(c.AxisX.Cross(v) / det, v.Cross(c.AxisY) / det);
            double delta = c.Sweep >= 0 ? Wrap(angle - c.Start) : Wrap(c.Start - angle);
            if (Math.Tau - delta < 1e-9) delta = 0;
            return delta / Math.Abs(c.Sweep);
        }
        private static double Wrap(double x) => (x % Math.Tau + Math.Tau) % Math.Tau;
    }
    private sealed record Half(int Edge, int From, int To, bool Reverse);
    private sealed record Face(int[] HalfEdges, double Area, Box Bounds, int Id);
    private readonly List<Edge> edges = [];
    private readonly List<Half> halves = [];
    private readonly List<Face> faces = [];
    private readonly List<Box> uncertain = [];
    private readonly List<Edge> loose = [];
    private readonly double epsilon;
    private readonly string? failure;
    private SpatialIndex faceIndex = new([]);
    private readonly DrawingScene sourceScene;
    private readonly bool[] sourceVisibility;
    private readonly object retainedLock = new();
    private Dictionary<int, AreaDetection>? retained;

    public AreaDetector(DrawingScene scene, bool[] visibleLayers, CancellationToken token = default)
    {
        sourceScene = scene; sourceVisibility = visibleLayers;
        double magnitude = new[] { Math.Abs(scene.Bounds.Left), Math.Abs(scene.Bounds.Right), Math.Abs(scene.Bounds.Top), Math.Abs(scene.Bounds.Bottom), 1d }.Max();
        epsilon = Math.Max(4*(Math.BitIncrement(magnitude)-magnitude), Math.Max(scene.Bounds.Width,scene.Bounds.Height)*2e-14);
        var source = new List<Edge>();
        foreach (var p in scene.Primitives)
        {
            token.ThrowIfCancellationRequested();
            if (p.Kind != PrimitiveKind.Path || !visibleLayers[p.Layer] || p.AncestorLayers.Any(i => !visibleLayers[i])) continue;
            if (p.Curve is { } curve)
            {
                if (Math.Abs(curve.AxisX.Cross(curve.AxisY)) < epsilon * epsilon) { uncertain.Add(p.Bounds); continue; }
                int pieces = Math.Max(1, (int)Math.Ceiling(Math.Abs(curve.Sweep) / (Math.PI / 2)));
                if (pieces > 8) { uncertain.Add(p.Bounds); continue; }
                for (int i = 0; i < pieces; i++)
                {
                    var c = curve with { Start = curve.Start + curve.Sweep * i / pieces, Sweep = curve.Sweep / pieces };
                    source.Add(new(c.At(c.Start), c.At(c.Start + c.Sweep), c));
                }
            }
            else if (p.Linear)
            {
                for (int i = 1; i < p.Points.Length; i++) AddLine(p.Points[i - 1], p.Points[i]);
                if (p.Closed && p.Points.Length > 2) AddLine(p.Points[^1], p.Points[0]);
            }
            else uncertain.Add(p.Bounds); // Splines are a display approximation, never an area boundary.
        }
        void AddLine(Vec2 a, Vec2 b) { if (a.IsFinite && b.IsFinite && Vec2.Distance(a, b) > epsilon) source.Add(new(a, b)); }
        if (source.Count > 180_000) { failure = "This boundary network is too complex to verify automatically. Select its corners manually."; return; }
        try { Build(source, token); }
        catch (TopologyLimitException) { failure = "Too many overlapping edges to verify this boundary. Hide unrelated layers or select corners manually."; faces.Clear(); }
    }

    private sealed class TopologyLimitException : Exception;
    private void Build(List<Edge> source, CancellationToken token)
    {
        var cuts = source.Select(_ => new List<double> { 0, 1 }).ToArray();
        var index = new SpatialIndex(source.Select(e => e.Bounds.Expand(epsilon)).ToArray());
        var nearby = new List<int>(); var intersections = new List<Vec2>(); long pairs = 0;
        for (int i = 0; i < source.Count; i++)
        {
            token.ThrowIfCancellationRequested(); index.Query(source[i].Bounds.Expand(epsilon), nearby);
            foreach (int j in nearby)
            {
                if (j <= i) continue;
                if (++pairs > 4_000_000) throw new TopologyLimitException();
                if ((pairs & 1023) == 0) token.ThrowIfCancellationRequested();
                var a = source[i]; var b = source[j]; intersections.Clear();
                if (a.Curve == null && b.Curve == null)
                {
                    var sa = new Segment(a.A, a.B, 0); var sb = new Segment(b.A, b.B, 0);
                    if (sa.TryIntersect(sb, out var p)) intersections.Add(p);
                    // Collinear duplicates/partial overlaps are split at all actual endpoints.
                    foreach (var v in new[] { a.A, a.B }) if (Vec2.Distance(sb.Nearest(v), v) <= epsilon) intersections.Add(v);
                    foreach (var v in new[] { b.A, b.B }) if (Vec2.Distance(sa.Nearest(v), v) <= epsilon) intersections.Add(v);
                }
                else if (a.Curve == null) b.Curve!.Intersect(new Segment(a.A, a.B, 0), intersections);
                else if (b.Curve == null) a.Curve.Intersect(new Segment(b.A, b.B, 0), intersections);
                else if (SameEllipse(a.Curve, b.Curve))
                {
                    foreach (var v in new[] { a.A, a.B, b.A, b.B })
                        if (InRange(a.Parameter(v)) && InRange(b.Parameter(v))) intersections.Add(v);
                }
                else if (IsCircle(a.Curve) && IsCircle(b.Curve)) a.Curve.Intersect(b.Curve, intersections);
                else
                {
                    // General ellipse/ellipse root finding is not certified by the snap solver.
                    // Withhold affected areas instead of using those sampled roots as topology.
                    uncertain.Add(a.Bounds); uncertain.Add(b.Bounds); continue;
                }
                foreach (var p in intersections) { AddCut(i, a.Parameter(p)); AddCut(j, b.Parameter(p)); }
            }
        }
        void AddCut(int id, double t) { if (InRange(t)) cuts[id].Add(Math.Clamp(t, 0, 1)); }
        var vertices = new List<Vec2>(); var buckets = new Dictionary<(long, long), List<int>>();
        int Vertex(Vec2 p)
        {
            long x = (long)Math.Floor(p.X / epsilon), y = (long)Math.Floor(p.Y / epsilon);
            for (long dx = -1; dx <= 1; dx++) for (long dy = -1; dy <= 1; dy++)
                if (buckets.TryGetValue((x + dx, y + dy), out var found)) foreach (int v in found) if (Vec2.Distance(vertices[v], p) <= epsilon) return v;
            int id = vertices.Count; vertices.Add(p);
            if (!buckets.TryGetValue((x, y), out var list)) buckets[(x, y)] = list = [];
            list.Add(id); return id;
        }
        var edgeKeys = new Dictionary<(int, int), List<int>>();
        for (int i = 0; i < source.Count; i++)
        {
            token.ThrowIfCancellationRequested(); cuts[i].Sort();
            for (int j = 1; j < cuts[i].Count; j++)
            {
                if (cuts[i][j] - cuts[i][j - 1] < 1e-12) continue;
                var edge = source[i].Slice(cuts[i][j - 1], cuts[i][j]); int a = Vertex(edge.A), b = Vertex(edge.B);
                if (a == b) continue;
                var key = (Math.Min(a, b), Math.Max(a, b));
                if (!edgeKeys.TryGetValue(key, out var ids)) edgeKeys[key] = ids = [];
                if (ids.Any(id => Vec2.Distance(edges[id].At(.5), edge.At(.5)) <= epsilon)) continue;
                int eid = edges.Count; ids.Add(eid); edges.Add(edge);
                halves.Add(new(eid, a, b, false)); halves.Add(new(eid, b, a, true));
                if (edges.Count > 400_000) throw new TopologyLimitException();
            }
        }
        var outgoing = vertices.Select(_ => new List<int>()).ToArray();
        for (int i = 0; i < halves.Count; i++) outgoing[halves[i].From].Add(i);
        double Angle(int h) { var d = edges[halves[h].Edge].Tangent(halves[h].Reverse); return Math.Atan2(d.Y, d.X); }
        var ambiguous = new HashSet<int>();
        foreach (var list in outgoing)
        {
            list.Sort((a, b) => Angle(a).CompareTo(Angle(b)));
            for (int i = 0; i < list.Count && list.Count > 1; i++)
            {
                double diff = Math.Abs(Angle(list[i]) - Angle(list[(i + 1) % list.Count]));
                if (diff < 1e-10 || Math.Abs(diff - Math.Tau) < 1e-10) foreach (int h in list) ambiguous.Add(halves[h].Edge);
            }
        }
        var position = new int[halves.Count]; foreach (var list in outgoing) for (int i = 0; i < list.Count; i++) position[list[i]] = i;
        var visited = new bool[halves.Count]; var validEdge = new bool[edges.Count];
        for (int start = 0; start < halves.Count; start++)
        {
            if (visited[start]) continue;
            token.ThrowIfCancellationRequested(); var walk = new List<int>(); var seenVertices = new HashSet<int>();
            int h = start; bool simple = true; var bounds = Box.Empty; var sum = new CompensatedSum(); var origin = vertices[halves[start].From];
            do
            {
                if (visited[h]) { simple = false; break; }
                visited[h] = true; walk.Add(h); var half = halves[h]; var edge = edges[half.Edge];
                if (!seenVertices.Add(half.From) || ambiguous.Contains(half.Edge)) simple = false;
                sum.Add(edge.Integral(origin) * (half.Reverse ? -1 : 1)); bounds = bounds.Union(edge.Bounds);
                var list = outgoing[half.To]; h = list[(position[h ^ 1] + list.Count - 1) % list.Count];
            } while (h != start);
            double area=sum.Value;
            if (simple && area > epsilon * epsilon && walk.Count >= 2)
            {
                faces.Add(new(walk.ToArray(), area, bounds, faces.Count)); foreach (int k in walk) validEdge[halves[k].Edge] = true;
            }
        }
        for (int i = 0; i < edges.Count; i++) if (!validEdge[i] || ambiguous.Contains(i)) loose.Add(edges[i]);
        faceIndex = new(faces.Select(f => f.Bounds).ToArray());
    }

    private static bool InRange(double t) => double.IsFinite(t) && t >= -1e-9 && t <= 1 + 1e-9;
    private static bool IsCircle(Conic c) => Math.Abs(c.AxisX.Length - c.AxisY.Length) <= 1e-10 * c.AxisX.Length && Math.Abs(c.AxisX.Dot(c.AxisY)) <= 1e-10 * c.AxisX.LengthSquared;
    private bool SameEllipse(Conic a, Conic b)
    {
        if (Vec2.Distance(a.Center, b.Center) > epsilon) return false;
        // Compare the ellipse's quadratic shape, allowing rotated/reversed parameterizations.
        double scale = Math.Max(a.AxisX.LengthSquared + a.AxisY.LengthSquared, 1);
        return Math.Abs(a.AxisX.X * a.AxisX.X + a.AxisY.X * a.AxisY.X - b.AxisX.X * b.AxisX.X - b.AxisY.X * b.AxisY.X) < scale * 1e-12
            && Math.Abs(a.AxisX.Y * a.AxisX.Y + a.AxisY.Y * a.AxisY.Y - b.AxisX.Y * b.AxisX.Y - b.AxisY.Y * b.AxisY.Y) < scale * 1e-12
            && Math.Abs(a.AxisX.X * a.AxisX.Y + a.AxisY.X * a.AxisY.Y - b.AxisX.X * b.AxisX.Y - b.AxisY.X * b.AxisY.Y) < scale * 1e-12;
    }
    // Analytic horizontal-ray crossings. Curves are initially split to <=90 degrees;
    // the half-open endpoint convention avoids double-counting shared vertices.
    private bool Contains(Face face, Vec2 p)
    {
        if (!face.Bounds.Intersects(Box.Around(p, 0))) return false;
        int crossings = 0;
        foreach (int h in face.HalfEdges)
        {
            var edge = edges[halves[h].Edge];
            if (edge.Curve is not { } c)
            {
                if ((edge.A.Y > p.Y) != (edge.B.Y > p.Y) && edge.A.X + (p.Y - edge.A.Y) * (edge.B.X - edge.A.X) / (edge.B.Y - edge.A.Y) > p.X) crossings++;
                continue;
            }
            double r = Math.Sqrt(c.AxisX.Y * c.AxisX.Y + c.AxisY.Y * c.AxisY.Y), v = (p.Y - c.Center.Y) / r;
            if (r == 0 || v <= -1 || v >= 1) continue; // horizontal tangency does not cross
            double phi = Math.Atan2(c.AxisY.Y, c.AxisX.Y), offset = Math.Acos(v);
            foreach (double angle in new[] { phi + offset, phi - offset })
            {
                var q = c.At(angle); double t = edge.Parameter(q); if (!InRange(t) || q.X <= p.X) continue;
                double dy = c.Derivative(angle).Y * c.Sweep;
                if (t < 1e-9 && dy <= 0 || t > 1 - 1e-9 && dy >= 0) continue;
                crossings++;
            }
        }
        return (crossings & 1) != 0;
    }
    private bool OnEdge(Edge edge, Vec2 p)
    {
        if (!edge.Bounds.Expand(epsilon * 4).Intersects(Box.Around(p, 0))) return false;
        if (edge.Curve == null) return Vec2.Distance(new Segment(edge.A, edge.B, 0).Nearest(p), p) <= epsilon * 4;
        double t = edge.Parameter(p); return InRange(t) && Vec2.Distance(edge.At(Math.Clamp(t, 0, 1)), p) <= epsilon * 4;
    }
    public AreaDetection Detect(Vec2 point, CancellationToken token = default)
        => DetectCore(point, false, token);

    /// <summary>Single selection with an interior display label; no retained-face cache.</summary>
    public AreaDetection DetectLabeled(Vec2 point, CancellationToken token = default)
        => DetectCore(point, false, token, true);

    /// <summary>Optional successful-face cache. Analytic hit testing remains identical.</summary>
    public AreaDetection DetectRetained(Vec2 point, CancellationToken token = default)
        => DetectCore(point, true, token);

    public void ClearRetainedResults() { lock (retainedLock) retained = null; }

    private AreaDetection DetectCore(Vec2 point, bool retain, CancellationToken token, bool placeLabel=false)
    {
        token.ThrowIfCancellationRequested();
        Dictionary<int, AreaDetection>? cache = null;
        if (retain) lock (retainedLock) cache = retained ??= [];
        if (failure != null) return AreaDetection.Failure(failure);
        if (!point.IsFinite) return AreaDetection.Failure("Choose a point inside a closed boundary.");
        var ids = new List<int>(); faceIndex.Query(Box.Around(point, epsilon * 4), ids);
        if (ids.Any(i => faces[i].HalfEdges.Any(h => OnEdge(edges[halves[h].Edge], point)))) return AreaDetection.Failure("Tap inside the plot, away from its boundary.");
        var face = ids.Select(i => faces[i]).Where(f => Contains(f, point)).OrderBy(f => f.Area).FirstOrDefault();
        if (face == null) return AreaDetection.Failure("No closed boundary found here. Retry inside a plot or select its corners manually.");
        if (cache != null) lock (retainedLock) if (cache.TryGetValue(face.Id, out var hit)) return hit;
        faceIndex.Query(face.Bounds, ids); var holes = new List<Face>();
        foreach (var child in ids.Select(i => faces[i]).Where(f => f != face && f.Area < face.Area).OrderByDescending(f => f.Area))
        {
            token.ThrowIfCancellationRequested(); var sample = edges[halves[child.HalfEdges[0]].Edge].At(.5);
            if (face.HalfEdges.Any(h => OnEdge(edges[halves[h].Edge], sample)) || !Contains(face, sample)) continue;
            if (!holes.Any(f => Contains(f, sample))) holes.Add(child);
        }
        bool InRegion(Vec2 p) => Contains(face, p) && !holes.Any(h => Contains(h, p));
        foreach (var edge in loose)
        {
            token.ThrowIfCancellationRequested();
            if (edge.Bounds.Intersects(face.Bounds) && new[] { .1, .5, .9 }.Any(t => InRegion(edge.At(t))))
                return AreaDetection.Failure("This region contains open or ambiguous edges. Hide unrelated layers, retry, or select corners manually.");
        }
        // Unsupported geometry touching the bounding box is deliberately conservative.
        if (uncertain.Any(b => b.Intersects(face.Bounds))) return AreaDetection.Failure("This region includes curves that cannot be verified automatically. Select its boundary manually.");
        var total=new CompensatedSum(); total.Add(face.Area); foreach(var hole in holes) total.Add(-hole.Area);
        double area = total.Value;
        if (!double.IsFinite(area) || area <= epsilon * epsilon) return AreaDetection.Failure("The boundary is degenerate or overlapping. Select its corners manually.");
        var selected = new[] { face }.Concat(holes).ToArray();
        var boundary = new AreaBoundary(area, selected.Select(Outline).ToArray(), face.Bounds, holes.Count, selected.Any(f=>f.HalfEdges.Any(h=>edges[halves[h].Edge].Curve!=null)))
        {
            ExactRings = selected.Select(f => f.HalfEdges.Select(h =>
            {
                var half = halves[h]; var edge = edges[half.Edge];
                return new BoundaryEdge(edge.A, edge.B, edge.Curve).Directed(half.Reverse);
            }).ToArray()).ToArray()
        };
        var result = new AreaDetection(boundary, holes.Count == 0 ? "Closed boundary detected" : $"Closed boundary · {holes.Count} enclosed hole(s) excluded") { FaceId = face.Id };
        if (cache != null || placeLabel)
        {
            // Display rings approximate curves; reserve their certified chord-error
            // bound when placing labels. Never use these rings to recalculate area.
            double margin = epsilon * 4;
            foreach (var selectedFace in selected) foreach (int h in selectedFace.HalfEdges)
                if (edges[halves[h].Edge].Curve is { } c)
                {
                    int count = Math.Max(2, (int)Math.Ceiling(Math.Abs(c.Sweep) * 64));
                    double step = c.Sweep / count;
                    margin = Math.Max(margin, (c.AxisX.Length + c.AxisY.Length) * step * step / 8 + epsilon * 4);
                }
            sourceScene.Index.Query(boundary.Bounds, ids);
            var obstacles = ids.Select(i => sourceScene.Primitives[i]).Where(p => p.Kind == PrimitiveKind.Text && sourceVisibility[p.Layer] && p.AncestorLayers.All(i => sourceVisibility[i])).Select(p => p.Bounds).ToArray();
            var label = AreaLabelAnchor.Create(boundary, margin, obstacles, InRegion);
            result = result with { Label = label };
            token.ThrowIfCancellationRequested();
            if(cache != null) lock (retainedLock) cache[face.Id] = result;
        }
        return result;
    }
    private Vec2[] Outline(Face face)
    {
        var points = new List<Vec2>();
        foreach (int h in face.HalfEdges)
        {
            var half = halves[h]; var edge = edges[half.Edge];
            int count = edge.Curve is { } c ? Math.Max(2, (int)Math.Ceiling(Math.Abs(c.Sweep) * 64)) : 1;
            for (int i = 0; i < count; i++) points.Add(edge.At(half.Reverse ? 1 - (double)i / count : (double)i / count));
        }
        return points.ToArray();
    }

    public static AreaDetection Manual(IReadOnlyList<Vec2> points, double? geometricTolerance = null)
    {
        if (points.Count < 3) return AreaDetection.Failure("Select at least three corners, then close the boundary.");
        if (points.Any(p => !p.IsFinite)) return AreaDetection.Failure("The boundary contains an invalid point.");
        var sum = new CompensatedSum(); var origin = points[0]; var bounds = Box.From(points);
        double eps = geometricTolerance ?? Math.Max(1e-9, Math.Max(bounds.Width, bounds.Height) * 1e-12);
        if (!double.IsFinite(eps) || eps <= 0) return AreaDetection.Failure("The boundary tolerance is invalid.");
        var segments=new Segment[points.Count];
        for(int i=0;i<points.Count;i++) segments[i]=new(points[i],points[(i+1)%points.Count],0);
        var index=new SpatialIndex(segments.Select(s=>s.Bounds).ToArray()); var nearby=new List<int>();
        for (int i = 0; i < points.Count; i++)
        {
            var a = segments[i];
            if (Vec2.Distance(a.A, a.B) <= eps) return AreaDetection.Failure("Two corners coincide. Undo the last point and try again.");
            sum.Add((a.A - origin).Cross(a.B - origin) / 2);
            index.Query(a.Bounds.Expand(eps),nearby);
            foreach(int j in nearby)
            {
                if(j<=i) continue;
                var b = segments[j];
                bool adjacent = j == i + 1 || i == 0 && j == points.Count - 1;
                if (!adjacent && (a.TryIntersect(b, out _) || Vec2.Distance(a.Nearest(b.A), b.A) <= eps || Vec2.Distance(b.Nearest(a.A), a.A) <= eps))
                    return AreaDetection.Failure("The boundary crosses or touches itself. Undo a corner and try again.");
                if (adjacent && Math.Abs((a.B - a.A).Cross(b.B - b.A)) <= eps * Math.Max((a.B - a.A).Length, (b.B - b.A).Length) && (a.B - a.A).Dot(b.B - b.A) < 0)
                    return AreaDetection.Failure("The boundary doubles back on itself. Undo a corner and try again.");
            }
        }
        double area=sum.Value;
        if (!double.IsFinite(area) || Math.Abs(area) <= eps * eps) return AreaDetection.Failure("The selected corners do not enclose an area.");
        return new(new(Math.Abs(area), [points.ToArray()], bounds), "Manual boundary · straight segments");
    }
}
