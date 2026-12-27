using System.Globalization;
using System.Net;
using System.Text;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;
using NetTopologySuite.Geometries;
using NtsGeometry = NetTopologySuite.Geometries.Geometry;

namespace BhuSurvey.Core.Field;

public sealed record Beneficiary(string Name,double Share);
public sealed record PlotPart(string Name,double Share,AreaBoundary[] Pieces)
{
    public double Area=>Pieces.Sum(p=>p.SquareDrawingUnits);
}
public sealed record PartitionResult(PlotPart[] Parts,double DirectionDegrees,bool Approximate,double SourceArea,double OutlineArea);
public sealed record SavedPlot(string Id,string DrawingKey,string DrawingName,string Name,string Notes,AreaBoundary Boundary,
    double InchesPerUnit,double Calibration,string Unit,DateTimeOffset SavedAt,PartitionResult? Partition=null,bool ApproximateBoundary=false)
{
    public string? ParentId { get; init; }
    public double SquareInches=>AreaUnits.SquareInches(Boundary.SquareDrawingUnits,InchesPerUnit,Calibration);
}

public static class PlotWork
{
    private static readonly GeometryFactory Factory=new();
    public static PartitionResult TakeAreaFromSide(AreaBoundary boundary,int side,double requiredDrawingArea,string name="Selected area",bool allowApproximation=false,CancellationToken token=default)
    {
        if(boundary.Rings.Length==0||side<0||side>=boundary.Rings[0].Length) throw new ArgumentException("Choose a side of the outer boundary.");
        var ring=boundary.Rings[0]; var a=ring[side]; var edge=ring[(side+1)%ring.Length]-a;
        double SignedArea(Vec2[] points) { var o=points[0]; var sum=new CompensatedSum(); for(int i=0;i<points.Length;i++) sum.Add((points[i]-o).Cross(points[(i+1)%points.Length]-o)); return sum.Value/2; }
        double signed=SignedArea(ring),outline=Math.Abs(signed)-boundary.Rings.Skip(1).Sum(r=>Math.Abs(SignedArea(r)));
        if(!double.IsFinite(requiredDrawingArea)||requiredDrawingArea<=0||requiredDrawingArea>=outline) throw new ArgumentException("Required area must be greater than zero and smaller than the plot outline area.");
        if(edge.Length<=1e-12||signed==0) throw new ArgumentException("This side has no usable length.");
        var inward=new Vec2(-edge.Y,edge.X)*(Math.Sign(signed)/edge.Length);
        double tolerance=Math.Max(boundary.Bounds.Width,boundary.Bounds.Height)*1e-9;
        if(ring.Any(p=>(p-a).Dot(inward)<-tolerance)) throw new ArgumentException("This is an inward side of a concave plot. Choose an outer supporting side, or use a directional division.");
        return Partition(boundary,[new(name,requiredDrawingArea),new("Remainder",outline-requiredDrawingArea)],Math.Atan2(inward.Y,inward.X)*180/Math.PI,allowApproximation,token);
    }
    public static Beneficiary[] ParseShares(string text)
    {
        var result=new List<Beneficiary>();
        foreach(string row in text.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
        {
            int separator=row.LastIndexOf('=');
            if(separator<1||!double.TryParse(row[(separator+1)..],NumberStyles.Float,CultureInfo.InvariantCulture,out double share)||!double.IsFinite(share)||share<=0)
                throw new ArgumentException("Use one beneficiary per line: Name = positive share. Example: Anita = 1");
            string name=row[..separator].Trim();
            if(name.Length is 0 or >100||result.Any(r=>r.Name.Equals(name,StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("Use distinct beneficiary names, up to 100 characters.");
            result.Add(new(name,share));
        }
        if(result.Count is <2 or >50) throw new ArgumentException("Enter between 2 and 50 beneficiaries.");
        if(!double.IsFinite(result.Sum(r=>r.Share))) throw new ArgumentException("The shares are too large.");
        return result.ToArray();
    }
    public static PartitionResult Partition(AreaBoundary boundary,IReadOnlyList<Beneficiary> shares,double directionDegrees,bool allowApproximation=false,CancellationToken token=default)
    {
        if(!double.IsFinite(directionDegrees)||shares.Count is <2 or >50||shares.Any(s=>!double.IsFinite(s.Share)||s.Share<=0)) throw new ArgumentException("Use 2–50 positive shares and a finite direction.");
        if(boundary.HasCurves&&!allowApproximation) throw new ArgumentException("This plot has curved edges. Subdivision requires explicit permission to use its tessellated outline.");
        if(boundary.Rings.Length==0||boundary.Rings.Sum(r=>r.Length)>20000) throw new ArgumentException("Use a boundary with at most 20,000 vertices.");
        double total=shares.Sum(s=>s.Share); if(!double.IsFinite(total)) throw new ArgumentException("The shares are too large.");
        var origin=boundary.Bounds.Center; double radians=directionDegrees*Math.PI/180;
        var u=new Vec2(Math.Cos(radians),Math.Sin(radians)); var v=new Vec2(-u.Y,u.X);
        Coordinate Convert(Vec2 p) { var d=p-origin; return new(d.Dot(u),d.Dot(v)); }
        LinearRing Ring(Vec2[] ring)
        {
            if(ring.Length<3||ring.Any(p=>!p.IsFinite)) throw new ArgumentException("Invalid plot ring.");
            var coords=ring.Select(Convert).ToList(); if(!coords[0].Equals2D(coords[^1])) coords.Add(coords[0].Copy());
            return Factory.CreateLinearRing(coords.ToArray());
        }
        var polygon=Factory.CreatePolygon(Ring(boundary.Rings[0]),boundary.Rings.Skip(1).Select(Ring).ToArray());
        if(!polygon.IsValid||!double.IsFinite(polygon.Area)||polygon.Area<=1e-16) throw new ArgumentException("The selected outline is not a valid polygon. Check crossings and holes.");
        double relativeError=Math.Abs(polygon.Area-boundary.SquareDrawingUnits)/boundary.SquareDrawingUnits;
        bool approximate=boundary.HasCurves||relativeError>1e-8;
        if(approximate&&!allowApproximation) throw new ArgumentException("Outline area differs from the exact measurement. Confirm approximation before subdividing.");
        var extent=polygon.EnvelopeInternal; double margin=Math.Max(extent.Width,extent.Height)+1;
        NtsGeometry Clip(double left,double right)=>polygon.Intersection(Factory.ToGeometry(new Envelope(left,right,extent.MinY-margin,extent.MaxY+margin)));
        double previous=extent.MinX-margin,cumulative=0; var parts=new List<PlotPart>();
        for(int index=0;index<shares.Count;index++)
        {
            token.ThrowIfCancellationRequested(); cumulative+=shares[index].Share;
            double cut=extent.MaxX+margin;
            if(index<shares.Count-1)
            {
                double target=polygon.Area*(cumulative/total),lo=extent.MinX,hi=extent.MaxX;
                for(int iteration=0;iteration<64;iteration++)
                {
                    token.ThrowIfCancellationRequested(); double mid=lo+(hi-lo)/2;
                    if(mid==lo||mid==hi) break; // No further representable cut position.
                    if(Clip(extent.MinX-margin,mid).Area<target) lo=mid; else hi=mid;
                }
                cut=lo+(hi-lo)/2;
            }
            var geometry=Clip(previous,cut); var pieces=new List<AreaBoundary>();
            void Collect(NtsGeometry g)
            {
                if(g is Polygon p&&!p.IsEmpty&&p.Area>0)
                {
                    Vec2[] Points(LineString line)=>line.Coordinates.Take(line.NumPoints-1).Select(c=>origin+u*c.X+v*c.Y).ToArray();
                    var rings=new[]{Points(p.ExteriorRing)}.Concat(Enumerable.Range(0,p.NumInteriorRings).Select(i=>Points(p.GetInteriorRingN(i)))).ToArray();
                    pieces.Add(new(p.Area,rings,Box.From(rings.SelectMany(r=>r)),p.NumInteriorRings));
                }
                else if(g is GeometryCollection) for(int i=0;i<g.NumGeometries;i++) Collect(g.GetGeometryN(i));
            }
            Collect(geometry);
            if(pieces.Count==0) throw new InvalidOperationException("A requested share is below the geometric precision of this boundary.");
            double expected=polygon.Area*(shares[index].Share/total);
            if(Math.Abs(pieces.Sum(p=>p.SquareDrawingUnits)-expected)>Math.Max(1e-10,polygon.Area*1e-8)) throw new InvalidOperationException("Subdivision failed its area conservation check.");
            parts.Add(new(shares[index].Name,shares[index].Share,pieces.ToArray())); previous=cut;
        }
        if(Math.Abs(parts.Sum(p=>p.Area)-polygon.Area)>Math.Max(1e-10,polygon.Area*1e-8)) throw new InvalidOperationException("Subdivision does not conserve area.");
        return new(parts.ToArray(),directionDegrees,approximate,boundary.SquareDrawingUnits,polygon.Area);
    }
    public static string ReportCsv(SavedPlot plot)
    {
        string Q(string value)=>"\""+(value.TrimStart() is {Length:>0} trimmed&&"=+-@".Contains(trimmed[0])?"'":"")+value.Replace("\"","\"\"")+"\"";
        var b=new StringBuilder("Plot,Drawing,Part,Share,Area_ft2,Area_m2,Area_kadi2,Calibration,Approximate\r\n");
        void Row(string name,double share,double area,bool approximate)
        {
            double inches=AreaUnits.SquareInches(area,plot.InchesPerUnit,plot.Calibration);
            b.AppendLine(string.Join(',',Q(plot.Name),Q(plot.DrawingName),Q(name),share.ToString("R",CultureInfo.InvariantCulture),(inches/144).ToString("R",CultureInfo.InvariantCulture),(inches/Math.Pow(1000/25.4,2)).ToString("R",CultureInfo.InvariantCulture),(inches/Math.Pow(7.92,2)).ToString("R",CultureInfo.InvariantCulture),plot.Calibration.ToString("R",CultureInfo.InvariantCulture),approximate?"true":"false"));
        }
        Row("Whole plot",1,plot.Boundary.SquareDrawingUnits,plot.ApproximateBoundary);
        if(plot.Partition is {} partition) foreach(var part in partition.Parts) Row(part.Name,part.Share,part.Area,partition.Approximate);
        return b.ToString();
    }
    public static string ReportHtml(SavedPlot plot)
    {
        string E(string value)=>WebUtility.HtmlEncode(value);
        string F(double value)=>value.ToString("0.########",CultureInfo.InvariantCulture);
        var b=new StringBuilder("<!doctype html><html lang=\"en\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><title>BhuSurvey plot report</title><style>body{font:16px system-ui;color:#0f241b;background:#f7faf8;max-width:960px;margin:32px auto;padding:24px}h1{color:#114b35}table{border-collapse:collapse;width:100%;margin:24px 0}td,th{padding:10px;border:1px solid #d9e5de;text-align:left}svg{width:100%;max-height:420px;background:white}small{color:#3e564b}</style><h1>");
        b.Append(E(plot.Name)).Append("</h1><p>").Append(E(plot.DrawingName)).Append("</p><p>").Append(E(plot.Notes)).Append("</p>");
        b.Append("<p>Area: <b>").Append(F(plot.SquareInches/144)).Append(" ft²</b> · ").Append(F(plot.SquareInches/Math.Pow(7.92,2))).Append(" kadi²</p>");
        b.Append("<p>Inches per drawing unit: ").Append(F(plot.InchesPerUnit)).Append(" · Calibration: ×").Append(F(plot.Calibration)).Append("</p>");
        if(plot.ApproximateBoundary) b.Append("<p><b>This saved boundary derives from an approximate subdivision.</b></p>");
        if(plot.Partition is { Approximate:true }) b.Append("<p><b>Subdivision uses a tessellated outline approximation; whole-plot area retains its original measurement.</b></p>");
        var bounds=plot.Boundary.Bounds; double width=Math.Max(bounds.Width,1e-9),height=Math.Max(bounds.Height,1e-9),stroke=Math.Max(width,height)/500;
        b.Append("<svg role=\"img\" aria-label=\"Plot subdivision\" viewBox=\"").Append(F(-width*.03)).Append(' ').Append(F(-height*.03)).Append(' ').Append(F(width*1.06)).Append(' ').Append(F(height*1.06)).Append("\">");
        var boundaries=plot.Partition?.Parts.SelectMany((p,i)=>p.Pieces.Select(piece=>(piece,i))).ToArray()??[(plot.Boundary,0)];
        string[] colors=["#d6efe2","#8ae85c","#d4e4f4","#ffe4bd","#e0d8f0"];
        foreach(var (boundary,i) in boundaries)
        {
            b.Append("<path fill-rule=\"evenodd\" fill=\"").Append(colors[i%colors.Length]).Append("\" stroke=\"#114b35\" stroke-width=\"").Append(F(stroke)).Append("\" d=\"");
            foreach(var ring in boundary.Rings) { for(int j=0;j<ring.Length;j++) b.Append(j==0?'M':'L').Append(F(ring[j].X-bounds.Left)).Append(' ').Append(F(bounds.Top-ring[j].Y)).Append(' '); b.Append("Z "); }
            b.Append("\"/>");
        }
        b.Append("</svg><table><tr><th>Beneficiary / Part</th><th>Share</th><th>Area ft²</th><th>Pieces</th></tr>");
        foreach(var part in plot.Partition?.Parts??[new PlotPart("Whole plot",1,[plot.Boundary])])
            b.Append("<tr><td>").Append(E(part.Name)).Append("</td><td>").Append(F(part.Share)).Append("</td><td>").Append(F(AreaUnits.SquareInches(part.Area,plot.InchesPerUnit,plot.Calibration)/144)).Append("</td><td>").Append(part.Pieces.Length).Append("</td></tr>");
        b.Append("</table><h2>Boundary coordinates (original drawing units)</h2><table><tr><th>Ring</th><th>Vertex</th><th>X</th><th>Y</th></tr>");
        for(int r=0;r<plot.Boundary.Rings.Length;r++) for(int i=0;i<plot.Boundary.Rings[r].Length;i++) { var p=plot.Boundary.Rings[r][i]; b.Append($"<tr><td>{r+1}</td><td>{i+1}</td><td>{F(p.X)}</td><td>{F(p.Y)}</td></tr>"); }
        b.Append("</table>");
        if(plot.Partition is {} allocation) foreach(var part in allocation.Parts) {
            b.Append("<h2>").Append(E(part.Name)).Append(" — allocated boundary coordinates</h2><table><tr><th>Piece</th><th>Ring</th><th>Vertex</th><th>X</th><th>Y</th></tr>");
            for(int k=0;k<part.Pieces.Length;k++) for(int r=0;r<part.Pieces[k].Rings.Length;r++) for(int i=0;i<part.Pieces[k].Rings[r].Length;i++) {var p=part.Pieces[k].Rings[r][i];b.Append($"<tr><td>{k+1}</td><td>{r+1}</td><td>{i+1}</td><td>{F(p.X)}</td><td>{F(p.Y)}</td></tr>");} b.Append("</table>");
        }
        return b.Append("<small>Saved ").Append(E(plot.SavedAt.ToString("u"))).Append(". BhuSurvey calculation record; source drawing unchanged. Source fingerprint: ").Append(E(plot.DrawingKey)).Append("</small></html>").ToString();
    }
}
