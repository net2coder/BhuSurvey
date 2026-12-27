using System.Globalization;
using BhuSurvey.Core.Field;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using SkiaSharp;

namespace BhuSurvey.Rendering;

/// <summary>A4 vector reports using the existing Skia renderer and the report's frozen CAD snapshot.</summary>
public static class PlotReportPdf
{
    private static readonly SKColor Ink=new(15,36,27), Green=new(17,75,53), Light=new(224,237,230), Selected=new(111,164,139), Rule=new(201,215,206);
    private const float Width=595.276f,Height=841.89f,Margin=36;
    public static int PageCount(PlotReport report)=>1+(int)Math.Ceiling((report.Portion??report.Original).Rings.Sum(r=>r.Length)/19d);
    public static void Write(Stream output,PlotReport report,SKTypeface typeface,CancellationToken token=default,Func<int,bool>? includePage=null)
    {
        // Keep native PDF writes in a native-owned buffer. A printer may close or
        // cancel its descriptor at any moment; IO exceptions must not cross a
        // managed stream callback inside Skia.
        using var buffer=new SKDynamicMemoryWStream();
        using var document=SKDocument.CreatePdf(buffer,new SKDocumentPdfMetadata {Title="BhuSurvey - Detailed Plot Report",Author="BhuSurvey",Subject=report.Type,Creator="BhuSurvey offline plot report"}) ?? throw new IOException("PDF generation could not start.");
        using var font=new SKFont(typeface,10);
        using var paint=new SKPaint {IsAntialias=true,Color=Ink};
        int pageNumber=0;
        using var skipped=new SKPictureRecorder();
        bool emitPage=true;
        SKCanvas Page()
        {
            token.ThrowIfCancellationRequested(); pageNumber++;
            emitPage=includePage==null||includePage(pageNumber-1);
            var page=emitPage?document.BeginPage(Width,Height):skipped.BeginRecording(new(0,0,Width,Height));
            page.Clear(SKColors.White);return page;
        }
        void Text(SKCanvas c,string value,float x,float y,float size=10,SKColor? color=null,float maxWidth=523)
        {
            font.Size=size; paint.Color=color??Ink; paint.Style=SKPaintStyle.Fill;
            string text=value.Replace('\n',' ').Replace('\r',' ');
            if(font.MeasureText(text)>maxWidth) {while(text.Length>0&&font.MeasureText(text+"…")>maxWidth)text=text[..^1];text+="…";}
            c.DrawText(text,x,y,SKTextAlign.Left,font,paint);
        }
        void RuleAt(SKCanvas c,float y) {paint.Color=Rule;paint.StrokeWidth=.6f;c.DrawLine(Margin,y,Width-Margin,y,paint);}
        void Footer(SKCanvas c)
        {
            RuleAt(c,Height-42);Text(c,"BhuSurvey · source drawing unchanged · "+report.GeneratedAt.ToString("yyyy-MM-dd HH:mm zzz",CultureInfo.InvariantCulture),Margin,Height-27,8);
            Text(c,pageNumber.ToString(),Width-48,Height-27,8);
            if(emitPage)document.EndPage();else skipped.EndRecording().Dispose();
        }
        var canvas=Page();
        Text(canvas,"BhuSurvey - Detailed Plot Report",Margin,49,20,Green);
        Text(canvas,report.DrawingName,Margin,72,11);
        Text(canvas,"Plot: "+(string.IsNullOrWhiteSpace(report.PlotNumber)?"Not identified":report.PlotNumber),Margin,93,11,maxWidth:320);
        Text(canvas,report.Type,Width-175,93,10,Green,maxWidth:139);
        RuleAt(canvas,105);
        DrawDiagram(canvas,report,new SKRect(Margin,119,Width-Margin,460),font,paint,token);
        Text(canvas,report.North.Established?"NORTH-UP · "+report.North.Evidence:"+Y UP · Geographic north has not been verified.",Margin,477,8,maxWidth:523);
        paint.Color=Light;canvas.DrawRect(Margin,489,10,10,paint);Text(canvas,"Original plot",Margin+16,498,9);
        if(report.Portion!=null) {paint.Color=Selected;canvas.DrawRect(Margin+125,489,10,10,paint);Text(canvas,"Selected portion",Margin+141,498,9);}
        RuleAt(canvas,514);Text(canvas,"Measurement summary",Margin,536,14,Green);
        var rows=new List<(string,string)> {("Original plot area",Area(report.OriginalArea)),("Original perimeter",Distance(report.Original.Perimeter*report.FeetPerUnit))};
        if(report.Portion!=null) rows.AddRange([("Selected portion area",Area(report.SelectedArea)),("Selected perimeter",Distance(report.Portion.Perimeter*report.FeetPerUnit)),("Remaining area",Area(report.RemainingArea)),("Portion of original",F(report.Percentage)+" %")]);
        for(int i=0;i<rows.Count;i++)
        {
            float x=Margin+(i%2)*270,y=558+(i/2)*38;Text(canvas,rows[i].Item1,x,y,9);Text(canvas,rows[i].Item2,x,y+16,12,Green,maxWidth:250);
        }
        float informationY=report.Portion==null?612:690;
        Text(canvas,$"Drawing unit: {report.Settings.Unit} · {report.Settings.InchesPerUnit.ToString("G12",CultureInfo.InvariantCulture)} in/unit",Margin,informationY,9);
        Text(canvas,$"Calibration: ×{report.Settings.Calibration.ToString("G12",CultureInfo.InvariantCulture)} · {report.Settings.Origin}",Margin,informationY+16,9);
        Text(canvas,"Measurements: feet (ft), square feet (ft²). Values rounded only for display.",Margin,informationY+32,9);
        Text(canvas,"All side lengths and CAD endpoints continue on the following pages.",Margin,informationY+48,9);
        Footer(canvas);

        // Paginate every side; dense plots never truncate measurements or force microscopic labels.
        var region=report.Portion??report.Original; var sides=region.Rings.SelectMany((ring,r)=>ring.Select((edge,i)=>(Ring:r+1,Side:i+1,Edge:edge))).ToArray();
        int offset=0;
        while(offset<sides.Length)
        {
            canvas=Page();Text(canvas,report.Portion==null?"Original plot - boundary dimensions":"Selected portion - boundary dimensions",Margin,49,16,Green);
            Text(canvas,report.DrawingName+" · Plot "+(report.PlotNumber.Length>0?report.PlotNumber:"not identified"),Margin,69,9);
            Text(canvas,"Side",Margin,98,9);Text(canvas,"Length (ft)",Margin+55,98,9);Text(canvas,"Start X / Y (CAD units)",Margin+158,98,9);Text(canvas,"End X / Y (CAD units)",Margin+340,98,9);
            RuleAt(canvas,106);float y=126;
            for(int line=0;line<19&&offset<sides.Length;line++,offset++)
            {
                token.ThrowIfCancellationRequested();var side=sides[offset];
                Text(canvas,$"{side.Ring}.{side.Side}",Margin,y,9,maxWidth:48);
                Text(canvas,F(side.Edge.Length*report.FeetPerUnit),Margin+55,y,10,maxWidth:95);
                Text(canvas,side.Edge.Curve==null?"Straight":"Arc length",Margin+55,y+12,7);
                Text(canvas,side.Edge.A.X.ToString("G15",CultureInfo.InvariantCulture),Margin+158,y,8,maxWidth:173);
                Text(canvas,side.Edge.A.Y.ToString("G15",CultureInfo.InvariantCulture),Margin+158,y+12,8,maxWidth:173);
                Text(canvas,side.Edge.B.X.ToString("G15",CultureInfo.InvariantCulture),Margin+340,y,8,maxWidth:183);
                Text(canvas,side.Edge.B.Y.ToString("G15",CultureInfo.InvariantCulture),Margin+340,y+12,8,maxWidth:183);
                y+=33;
            }
            Text(canvas,"Ring 1 is the outer boundary. Other rings are excluded holes; perimeter includes hole boundaries.",Margin,766,8);
            Footer(canvas);
        }
        document.Close();
        token.ThrowIfCancellationRequested();
        using var data=buffer.DetachAsData();data.SaveTo(output);
    }
    public static string F(double value)=>value!=0&&Math.Abs(value)<.001?value.ToString("0.######E+0",CultureInfo.InvariantCulture):value.ToString("0.######",CultureInfo.InvariantCulture);
    private static string Area(double value)=>F(value)+" ft²";
    private static string Distance(double value)=>F(value)+" ft";

    private static void DrawDiagram(SKCanvas canvas,PlotReport report,SKRect rect,SKFont font,SKPaint paint,CancellationToken token)
    {
        var origin=report.Original.Bounds.Center;
        Vec2 Oriented(Vec2 p)=>report.North.Orient(p-origin);
        // Transform analytic extrema, not the viewer camera. Conservative corner extents preserve north-up.
        var b=report.Original.Bounds; var bounds=Box.From(new[]{new Vec2(b.Left,b.Bottom),new(b.Left,b.Top),new(b.Right,b.Bottom),new(b.Right,b.Top)}.Select(Oriented));
        double scale=Math.Min((rect.Width-78)/bounds.Width,(rect.Height-56)/bounds.Height);
        SKPoint Point(Vec2 p) {var q=Oriented(p)-bounds.Center;return new((float)(rect.MidX+q.X*scale),(float)(rect.MidY-q.Y*scale));}
        SKPath Path(ReportRegion region)
        {
            var path=new SKPath {FillType=SKPathFillType.EvenOdd};
            foreach(var ring in region.Rings)
            {
                path.MoveTo(Point(ring[0].A));
                foreach(var edge in ring)
                {
                    token.ThrowIfCancellationRequested();
                    if(edge.Curve is not {} c) {path.LineTo(Point(edge.B));continue;}
                    int pieces=Math.Max(1,(int)Math.Ceiling(Math.Abs(c.Sweep)/(Math.PI/2)));
                    for(int i=0;i<pieces;i++)
                    {
                        double a=c.Start+c.Sweep*i/pieces,z=c.Start+c.Sweep*(i+1)/pieces,m=(a+z)/2,w=Math.Cos((z-a)/2);
                        var control=c.Center+(c.AxisX*Math.Cos(m)+c.AxisY*Math.Sin(m))/w;
                        // Rational conics retain the original ellipse in Skia. PDF serialization
                        // handles its print representation, never measurement math.
                        path.ConicTo(Point(control),Point(c.At(z)),(float)w);
                    }
                }
                path.Close();
            }
            return path;
        }
        using var parent=Path(report.Original);using var child=report.Portion==null?null:Path(report.Portion);
        paint.Style=SKPaintStyle.Fill;paint.Color=Light;canvas.DrawPath(parent,paint);
        if(child!=null){paint.Color=Selected;canvas.DrawPath(child,paint);}
        paint.Style=SKPaintStyle.Stroke;paint.StrokeWidth=1.15f;paint.Color=Green;canvas.DrawPath(parent,paint);
        if(child!=null){paint.StrokeWidth=1.8f;paint.Color=Ink;canvas.DrawPath(child,paint);}
        var occupied=new List<SKRect> {new(rect.Right-28,rect.Top+5,rect.Right,rect.Top+60)};
        // Collision checks concern printed labels only; report measurements still use
        // analytic edges. Query the existing spatial index instead of scanning every side.
        var borders=new[]{report.Original,report.Portion}.Where(r=>r!=null).SelectMany(r=>r!.Boundary.Rings)
            .SelectMany(r=>r.Select((p,i)=>(A:Point(p),B:Point(r[(i+1)%r.Length])))).ToArray();
        var borderIndex=new SpatialIndex(borders.Select(s=>Box.From([new(s.A.X,s.A.Y),new(s.B.X,s.B.Y)])).ToArray());
        var nearby=new List<int>();
        void Label(ReportRegion region,string value,bool prominent,SKColor color)
        {
            var rings=region.Boundary.Rings.Select(r=>r.Select(p=> {var s=Point(p);return new Vec2(s.X,-s.Y);}).ToArray()).ToArray();
            var visual=new AreaBoundary(region.Area*scale*scale,rings,Box.From(rings.SelectMany(r=>r)));
            var anchor=AreaLabelAnchor.Create(visual);if(anchor==null)return;
            var layout=new InteriorAreaLabel(visual,anchor); var obstacles=occupied.Select(r=>new Box(r.Left,-r.Bottom,r.Right,-r.Top)).ToArray();
            for(float size=prominent?13:10;size>=7;size--)
            {
                font.Size=size;float width=font.MeasureText(value)+12,height=size+10;
                var placement=layout.Place(width,height,2,obstacles,visual.Bounds);
                if(placement==null)continue;var box=placement.Value;var label=new SKRect((float)box.Left,(float)-box.Top,(float)box.Right,(float)-box.Bottom);
                paint.Style=SKPaintStyle.Fill;paint.Color=SKColors.White;canvas.DrawRoundRect(label,3,3,paint);
                paint.Color=color;font.Embolden=prominent;canvas.DrawText(value,label.MidX,label.MidY+size*.33f,SKTextAlign.Center,font,paint);font.Embolden=false;
                occupied.Add(label);return;
            }
        }
        Label(report.Portion??report.Original,Area(report.SelectedArea),true,Green);
        if(report.PlotNumber.Length>0)Label(report.Original,"Plot "+report.PlotNumber,false,Ink);
        if(report.Portion!=null)Label(report.Original,"Whole: "+Area(report.OriginalArea),false,Ink);
        int ringId=0,dimensionCount=0;
        foreach(var ring in (report.Portion??report.Original).Rings)
        {
            ringId++;int side=0;
            foreach(var edge in ring)
            {
                side++;token.ThrowIfCancellationRequested();if(dimensionCount>=120)continue;
                var mid=Point(edge.At(.5));var a=Point(edge.At(.35));var z=Point(edge.At(.65));
                double dx=z.X-a.X,dy=z.Y-a.Y,length=double.Hypot(dx,dy);if(length==0)continue;
                if(dx<0){dx=-dx;dy=-dy;}
                double cos=dx/length,sin=dy/length;
                string caption=$"{ringId}.{side}  {Distance(edge.Length*report.FeetPerUnit)}";font.Size=8;
                float w=font.MeasureText(caption)+7;
                if(edge.Curve==null&&Vec2.Distance(edge.A,edge.B)*scale<w+6)continue;
                foreach(int direction in new[]{1,-1})
                {
                    float x=mid.X-(float)sin*12*direction,y=mid.Y+(float)cos*12*direction;
                    float rx=(float)(Math.Abs(cos)*w/2+Math.Abs(sin)*7),ry=(float)(Math.Abs(sin)*w/2+Math.Abs(cos)*7);
                    var box=new SKRect(x-rx,y-ry,x+rx,y+ry);
                    if(box.Left<rect.Left||box.Right>rect.Right||box.Top<rect.Top||box.Bottom>rect.Bottom||occupied.Any(r=>r.IntersectsWith(box)))continue;
                    borderIndex.Query(new(box.Left-2,box.Top-2,box.Right+2,box.Bottom+2),nearby);
                    Vec2 Local(SKPoint p)=>new((p.X-x)*cos+(p.Y-y)*sin,-(p.X-x)*sin+(p.Y-y)*cos);
                    var clearance=new Box(-w/2-2,-9,w/2+2,9);
                    bool Crosses(int id)
                    {
                        var v=Local(borders[id].A);var end=Local(borders[id].B);var line=new Segment(v,end,0);
                        if(v.X>=clearance.Left&&v.X<=clearance.Right&&v.Y>=clearance.Bottom&&v.Y<=clearance.Top||end.X>=clearance.Left&&end.X<=clearance.Right&&end.Y>=clearance.Bottom&&end.Y<=clearance.Top)return true;
                        Vec2[] corners=[new(clearance.Left,clearance.Bottom),new(clearance.Right,clearance.Bottom),new(clearance.Right,clearance.Top),new(clearance.Left,clearance.Top)];
                        return Enumerable.Range(0,4).Any(i=>line.TryIntersect(new(corners[i],corners[(i+1)%4],0),out _));
                    }
                    if(nearby.Any(Crosses))continue;
                    canvas.Save();canvas.Translate(x,y);canvas.RotateDegrees((float)(Math.Atan2(sin,cos)*180/Math.PI));
                    paint.Style=SKPaintStyle.Fill;paint.Color=SKColors.White.WithAlpha(240);canvas.DrawRoundRect(new(-w/2,-7,w/2,7),2,2,paint);
                    paint.Color=Ink;canvas.DrawText(caption,0,3,SKTextAlign.Center,font,paint);canvas.Restore();
                    occupied.Add(box);dimensionCount++;break;
                }
            }
        }
        paint.Color=Green;paint.Style=SKPaintStyle.Stroke;paint.StrokeWidth=1.2f;
        float nx=rect.Right-13,ny=rect.Top+24;canvas.DrawLine(nx,ny+30,nx,ny,paint);canvas.DrawLine(nx,ny,nx-5,ny+9,paint);canvas.DrawLine(nx,ny,nx+5,ny+9,paint);
        font.Size=9;paint.Style=SKPaintStyle.Fill;canvas.DrawText(report.North.Established?"N":"+Y",nx,ny-7,SKTextAlign.Center,font,paint);
        string scaleText="Print scale 1:"+F(report.FeetPerUnit*12*72/scale)+" at 100% A4";
        font.Size=8;canvas.DrawText(scaleText,rect.Left,rect.Bottom+2,SKTextAlign.Left,font,paint);
    }
}
