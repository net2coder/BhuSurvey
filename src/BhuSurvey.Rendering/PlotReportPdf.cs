using System.Globalization;
using BhuSurvey.Core.Field;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using NetTopologySuite.Geometries;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace BhuSurvey.Rendering;

/// <summary>Single-page survey form, with dimension continuation only for dense boundaries.</summary>
public static class PlotReportPdf
{
    private static readonly SKColor Ink=new(35,45,41), Green=new(52,115,87), Light=new(220,236,227), Rule=new(155,174,164);
    private const float Width=595.276f,Height=841.89f,Margin=34;
    public const int FirstPageSides=16;
    private const int ContinuationSides=19;
    public static int PageCount(PlotReport report)=>1+(int)Math.Ceiling(Math.Max(0,(report.Portion??report.Original).Rings.Sum(r=>r.Length)-FirstPageSides)/(double)ContinuationSides);

    // HarfBuzz shapes Unicode Devanagari. Source CAD fonts and text are not involved.
    private sealed class Typography(SKTypeface typeface):IDisposable
    {
        public SKFont Font {get;}=new(typeface,10);
        private readonly SKShaper shaper=new(typeface);
        private SKShaper.Result Shape(string value)
        {
            using var buffer=new HarfBuzzSharp.Buffer();buffer.AddUtf8(value);buffer.GuessSegmentProperties();
            // A Latin prefix (e.g. "Drawing:") must not disable Indic shaping in
            // the following Hindi filename or an entered bilingual field value.
            if(value.Any(c=>c is >= '\u0900' and <= '\u097f' or >= '\ua8e0' and <= '\ua8ff'))buffer.Script=HarfBuzzSharp.Script.Devanagari;
            return shaper.Shape(buffer,Font);
        }
        public float Measure(string value,float size)
        {Font.Size=size;return value.Length==0?0:Shape(value).Width;}
        public void Draw(SKCanvas canvas,SKPaint paint,string value,float x,float y,float size=10,bool bold=false,SKColor? color=null,float width=523,SKTextAlign align=SKTextAlign.Left)
        {
            string text=value.Replace('\n',' ').Replace('\r',' ');
            Font.Size=size;Font.Embolden=bold;paint.Color=color??Ink;paint.Style=SKPaintStyle.Fill;
            // Fit whole grapheme clusters. Form values are validated separately; never split a matra when fitting labels.
            var elements=StringInfo.ParseCombiningCharacters(text);
            while(text.Length>0&&Measure(text,size)>width&&size>7){size=Math.Max(7,size-.5f);Font.Size=size;}
            if(Measure(text,size)>width)
            {
                int end=elements.Length;
                while(end>0&&Measure(text[..elements[--end]]+"…",size)>width){}
                text=(end>0?text[..elements[end]]:"")+"…";
            }
            if(text.Length>0)
            {
                var shaped=Shape(text);var utf8=System.Text.Encoding.UTF8.GetBytes(text);
                using var builder=new SKTextBlobBuilder();
                var run=builder.AllocatePositionedTextRun(Font,shaped.Codepoints.Length,utf8.Length);
                run.SetGlyphs(shaped.Codepoints.Select(g=>(ushort)g).ToArray());run.SetPositions(shaped.Points);
                run.SetText(utf8);run.SetClusters(shaped.Clusters);
                using var blob=builder.Build();
                canvas.DrawText(blob,x-(align==SKTextAlign.Center?shaped.Width/2:align==SKTextAlign.Right?shaped.Width:0),y,paint);
            }
            Font.Embolden=false;
        }
        public void Dispose(){shaper.Dispose();Font.Dispose();}
    }
    public static void Write(Stream output,PlotReport report,SKTypeface typeface,CancellationToken token=default,Func<int,bool>? includePage=null)
    {
        // Native-owned writes prevent printer IO exceptions crossing a Skia callback.
        using var buffer=new SKDynamicMemoryWStream();
        using var document=SKDocument.CreatePdf(buffer,new SKDocumentPdfMetadata {Title="BhuSurvey - Land Survey & Plot Measurement Report",Author="BhuSurvey",Subject=report.Type,Creator="BhuSurvey offline plot report"})??throw new IOException("PDF generation could not start.");
        using var text=new Typography(typeface);using var paint=new SKPaint {IsAntialias=true};using var skipped=new SKPictureRecorder();
        void ValidateValue(string label,string value,float width)
        {
            if(value.Length>512||value.Any(char.IsControl)||text.Measure(value,7)>width)
                throw new ArgumentException(label+" is too long for the single-page form. Shorten it without changing its meaning.");
        }
        var details=report.Details;
        foreach(var (label,value,prefix,width) in new[]{
            ("Mauza",details.Mauza,"मौजा :",255f),("Thana number",details.Thana,"थाना नंबर :",255f),
            ("Raiyat name",details.Raiyat,"रैयत का नाम :",255f),("Father's name",details.Father,"पिता का नाम :",255f),
            ("Report number",details.ReportNumber,"प्रतिवेदन संख्या :",196f),("Surveyor name",details.Surveyor,"अमीन का नाम :",255f),
            ("Mobile",details.Phone,"मोबाइल :",255f),("Address",details.Address,"पता :",255f)})
            ValidateValue(label,value,width-text.Measure(prefix,11)-8);
        foreach(var value in new[]{details.Khata,details.Jamabandi,details.RecordedArea})ValidateValue("Land-record field",value,118);
        foreach(var value in new[]{details.NorthNeighbor,details.SouthNeighbor,details.EastNeighbor,details.WestNeighbor})ValidateValue("Boundary description",value,147);
        int pageNumber=0;bool emit=true;
        SKCanvas Page()
        {
            token.ThrowIfCancellationRequested();pageNumber++;emit=includePage==null||includePage(pageNumber-1);
            var canvas=emit?document.BeginPage(Width,Height):skipped.BeginRecording(new(0,0,Width,Height));canvas.Clear(SKColors.White);return canvas;
        }
        void RuleAt(SKCanvas canvas,float y,float left=Margin,float right=Width-Margin)
        {paint.Color=Rule;paint.Style=SKPaintStyle.Stroke;paint.StrokeWidth=.5f;canvas.DrawLine(left,y,right,y,paint);}
        void Footer(SKCanvas canvas)
        {
            text.Draw(canvas,paint,"BhuSurvey · "+report.Type+" · "+report.GeneratedAt.ToString("yyyy-MM-dd HH:mm zzz",CultureInfo.InvariantCulture),Margin,821,7,width:490);
            text.Draw(canvas,paint,pageNumber+" / "+PageCount(report),Width-Margin,821,7,align:SKTextAlign.Right);
            if(emit)document.EndPage();else skipped.EndRecording().Dispose();
        }
        void Field(SKCanvas canvas,string label,string value,float x,float y,float width)
        {
            text.Draw(canvas,paint,label,x,y,11);float start=x+text.Measure(label,11)+5;
            RuleAt(canvas,y+3,start,x+width);
            text.Draw(canvas,paint,value,start+2,y,10,width:Math.Max(8,x+width-start-3));
        }
        var c=Page();var d=report.Details;
        text.Draw(c,paint,"जमीन मापी प्रतिवेदन",Width/2,41,21,true,align:SKTextAlign.Center);
        text.Draw(c,paint,"LAND SURVEY & PLOT MEASUREMENT REPORT",Width/2,60,10,true,align:SKTextAlign.Center);
        Field(c,"मौजा :",d.Mauza,Margin,85,255);Field(c,"थाना नंबर :",d.Thana,Margin,104,255);
        Field(c,"रैयत का नाम :",d.Raiyat,Margin,123,255);Field(c,"पिता का नाम :",d.Father,Margin,142,255);
        Field(c,"प्रतिवेदन संख्या :",d.ReportNumber,365,85,196);
        Field(c,"दिनांक :",report.GeneratedAt.ToString("dd / MM / yyyy",CultureInfo.InvariantCulture),365,104,196);
        RuleAt(c,155);
        string[] titles=["खाता संख्या","खेसरा संख्या","जमाबंदी संख्या","खतियानी रकबा (डी.)"];
        string[] values=[d.Khata,report.PlotNumber,d.Jamabandi,d.RecordedArea];
        for(int i=0;i<4;i++)
        {
            float x=Margin+i*(Width-2*Margin)/4,mid=x+(Width-2*Margin)/8;
            text.Draw(c,paint,titles[i],mid,177,11,true,width:126,align:SKTextAlign.Center);
            text.Draw(c,paint,values[i],mid,198,10,width:118,align:SKTextAlign.Center);
            RuleAt(c,202,x+10,x+121);
        }
        RuleAt(c,215);
        text.Draw(c,paint,"चौहद्दी विवरण",Margin,246,14,true);
        text.Draw(c,paint,"दिशा",Margin,268,11,true);
        text.Draw(c,paint,"सीमावर्ती जमीन / मालिक",98,268,11,true,width:155);
        string[] directions=["उत्तर","दक्षिण","पूरब","पश्चिम"];
        string[] neighbors=[d.NorthNeighbor,d.SouthNeighbor,d.EastNeighbor,d.WestNeighbor];
        for(int i=0;i<4;i++)
        {float y=294+i*29;text.Draw(c,paint,directions[i],Margin,y,11);text.Draw(c,paint,neighbors[i],98,y,10,width:147);RuleAt(c,y+5,98,245);}
        text.Draw(c,paint,"मापी का विवरण",Margin,420,14,true);
        var summary=new List<(string Label,string Value)> {("कुल रकबा",Area(report.OriginalArea))};
        if(report.Portion!=null)summary.AddRange([("चयनित रकबा",Area(report.SelectedArea)),("शेष रकबा",Area(report.RemainingArea))]);
        summary.Add((report.Portion==null?"कुल परिमाप":"चयनित परिमाप",Distance((report.Portion??report.Original).Perimeter*report.FeetPerUnit)));
        if(report.Portion!=null)summary.AddRange([("कुल परिमाप",Distance(report.Original.Perimeter*report.FeetPerUnit)),("चयनित प्रतिशत",Display(report.Percentage)+" %")]);
        for(int i=0;i<summary.Count;i++)
        {float y=443+i*21;text.Draw(c,paint,summary[i].Label,Margin,y,10);text.Draw(c,paint,summary[i].Value,245,y,10,true,width:121,align:SKTextAlign.Right);}
        text.Draw(c,paint,report.PlotNumber.Length>0?"खेसरा "+report.PlotNumber:"खेसरा: अज्ञात",414,246,14,true,width:270,align:SKTextAlign.Center);
        DrawDiagram(c,report,new(267,260,Width-Margin,520),text,paint,token);
        text.Draw(c,paint,"Drawing: "+report.DrawingName,Margin,566,8,width:523);
        text.Draw(c,paint,$"Unit: {report.Settings.Unit} · {report.Settings.InchesPerUnit:G12} in/unit · Calibration ×{report.Settings.Calibration:G12} · {report.Settings.Origin}",Margin,579,8,width:523);
        text.Draw(c,paint,report.North.Established?"North-up: drawing GEODATA; not a field verification.":"Drawing +Y up; geographic north has not been verified.",Margin,592,8,width:523);

        var sides=(report.Portion??report.Original).Rings.SelectMany((ring,r)=>ring.Select((edge,i)=>(Ring:r+1,Side:i+1,Edge:edge))).ToArray();
        text.Draw(c,paint,report.Portion==null?"सीमा की लंबाई (फीट)":"चयनित सीमा की लंबाई (फीट)",Margin,613,10,true);
        for(int i=0;i<Math.Min(sides.Length,FirstPageSides);i++)
        {
            var side=sides[i];float x=Margin+i%2*266,y=629+i/2*10;
            text.Draw(c,paint,$"{side.Ring}.{side.Side}   {F(side.Edge.Length*report.FeetPerUnit)} ft"+(side.Edge.Curve==null?"":" (arc)"),x,y,8,width:251);
        }
        if(sides.Length>FirstPageSides)text.Draw(c,paint,"शेष लंबाइयाँ अगले पृष्ठ पर / Dimensions continue on the following pages.",Margin,715,7);
        RuleAt(c,733);
        Field(c,"अमीन का नाम :",d.Surveyor,Margin,754,255);
        text.Draw(c,paint,"अमीन एवं भूमि मापक",Margin,772,10);
        Field(c,"मोबाइल :",d.Phone,Margin,790,255);Field(c,"पता :",d.Address,Margin,808,255);
        RuleAt(c,791,345,Width-Margin);
        text.Draw(c,paint,"अमीन का हस्ताक्षर एवं मुहर",453,808,11,true,width:216,align:SKTextAlign.Center);
        Footer(c);
        for(int offset=FirstPageSides;offset<sides.Length;)
        {
            c=Page();text.Draw(c,paint,"सीमा की लंबाई / Boundary dimensions",Margin,49,16,true);
            text.Draw(c,paint,report.DrawingName+" · Plot "+(report.PlotNumber.Length>0?report.PlotNumber:"not identified"),Margin,72,9);
            text.Draw(c,paint,"Side",Margin,98,9);text.Draw(c,paint,"Length (ft)",Margin+55,98,9);text.Draw(c,paint,"Start X / Y (CAD units)",Margin+158,98,9);text.Draw(c,paint,"End X / Y (CAD units)",Margin+340,98,9);RuleAt(c,106);
            for(int row=0;row<ContinuationSides&&offset<sides.Length;row++,offset++)
            {
                token.ThrowIfCancellationRequested();var side=sides[offset];float y=126+row*33;
                text.Draw(c,paint,$"{side.Ring}.{side.Side}",Margin,y,9,width:48);
                text.Draw(c,paint,F(side.Edge.Length*report.FeetPerUnit),Margin+55,y,10,width:95);
                text.Draw(c,paint,side.Edge.Curve==null?"Straight":"Arc length",Margin+55,y+12,7);
                text.Draw(c,paint,side.Edge.A.X.ToString("G15",CultureInfo.InvariantCulture),Margin+158,y,8,width:173);
                text.Draw(c,paint,side.Edge.A.Y.ToString("G15",CultureInfo.InvariantCulture),Margin+158,y+12,8,width:173);
                text.Draw(c,paint,side.Edge.B.X.ToString("G15",CultureInfo.InvariantCulture),Margin+340,y,8,width:183);
                text.Draw(c,paint,side.Edge.B.Y.ToString("G15",CultureInfo.InvariantCulture),Margin+340,y+12,8,width:183);
            }
            text.Draw(c,paint,"Ring 1: outer boundary. Other rings: excluded holes. Lengths use CAD geometry.",Margin,766,8);Footer(c);
        }
        document.Close();token.ThrowIfCancellationRequested();using var data=buffer.DetachAsData();data.SaveTo(output);
    }
    public static string F(double value)=>value!=0&&Math.Abs(value)<.001?value.ToString("0.######E+0",CultureInfo.InvariantCulture):value.ToString("0.######",CultureInfo.InvariantCulture);
    private static string Display(double value)=>value!=0&&Math.Abs(value)<.01?F(value):value.ToString("#,0.##",CultureInfo.InvariantCulture);
    private static string Area(double value)=>Display(value)+" वर्ग फीट";
    private static string Distance(double value)=>Display(value)+" फीट";

    private static void DrawDiagram(SKCanvas canvas,PlotReport report,SKRect rect,Typography text,SKPaint paint,CancellationToken token)
    {
        var origin=report.Original.Bounds.Center;
        Vec2 Oriented(Vec2 p)=>report.North.Orient(p-origin);
        var b=report.Original.Bounds;var bounds=Box.From(new[]{new Vec2(b.Left,b.Bottom),new(b.Left,b.Top),new(b.Right,b.Bottom),new(b.Right,b.Top)}.Select(Oriented));
        double scale=Math.Min((rect.Width-56)/bounds.Width,(rect.Height-66)/bounds.Height);
        SKPoint Point(Vec2 p){var q=Oriented(p)-bounds.Center;return new((float)(rect.MidX+q.X*scale),(float)(rect.MidY-q.Y*scale));}
        SKPath Path(ReportRegion region)
        {
            var path=new SKPath {FillType=SKPathFillType.EvenOdd};
            foreach(var ring in region.Rings)
            {
                path.MoveTo(Point(ring[0].A));
                foreach(var edge in ring)
                {
                    token.ThrowIfCancellationRequested();
                    if(edge.Curve is not {} c){path.LineTo(Point(edge.B));continue;}
                    int pieces=Math.Max(1,(int)Math.Ceiling(Math.Abs(c.Sweep)/(Math.PI/2)));
                    for(int i=0;i<pieces;i++)
                    {
                        double a=c.Start+c.Sweep*i/pieces,z=c.Start+c.Sweep*(i+1)/pieces,m=(a+z)/2,w=Math.Cos((z-a)/2);
                        var control=c.Center+(c.AxisX*Math.Cos(m)+c.AxisY*Math.Sin(m))/w;
                        path.ConicTo(Point(control),Point(c.At(z)),(float)w);
                    }
                }
                path.Close();
            }
            return path;
        }
        using var parent=Path(report.Original);using var child=report.Portion==null?null:Path(report.Portion);
        paint.Style=SKPaintStyle.Fill;paint.Color=Light;canvas.DrawPath(parent,paint);
        if(child!=null){paint.Color=Green;canvas.DrawPath(child,paint);}
        paint.Style=SKPaintStyle.Stroke;paint.StrokeWidth=.9f;paint.Color=Green;canvas.DrawPath(parent,paint);
        if(child!=null){paint.StrokeWidth=1.1f;canvas.DrawPath(child,paint);}
        var occupied=new List<SKRect> {new(rect.Right-35,rect.Top-2,rect.Right+10,rect.Top+42)};
        // These screen-space polygons are exclusively for label placement. All numeric
        // areas and lengths above remain sourced from the frozen analytic CAD region.
        Polygon Visual(ReportRegion region)
        {
            LinearRing Ring(Vec2[] ring){var p=ring.Select(v=>{var q=Point(v);return new Coordinate(q.X,-q.Y);}).ToList();p.Add(p[0].Copy());return new(p.ToArray());}
            return new(Ring(region.Boundary.Rings[0]),region.Boundary.Rings.Skip(1).Select(Ring).ToArray());
        }
        void Label(ReportRegion region,string heading,double area,bool dark,bool remainder=false)
        {
            var polygon=Visual(region);Polygon? visual=polygon;
            if(remainder&&report.Portion!=null)
            {
                try
                {
                    var difference=polygon.Difference(Visual(report.Portion));
                    visual=Enumerable.Range(0,difference.NumGeometries).Select(difference.GetGeometryN).OfType<Polygon>().OrderByDescending(p=>p.Area).FirstOrDefault();
                }
                catch(TopologyException){return;} // Summary remains available if a display label cannot fit.
            }
            if(visual==null||visual.IsEmpty||!visual.IsValid)return;
            Vec2[] Points(LineString ring)=>ring.Coordinates.Take(ring.NumPoints-1).Select(p=>new Vec2(p.X,p.Y)).ToArray();
            var rings=new[]{Points(visual.ExteriorRing)}.Concat(Enumerable.Range(0,visual.NumInteriorRings).Select(i=>Points(visual.GetInteriorRingN(i)))).ToArray();
            var boundary=new AreaBoundary(visual.Area,rings,Box.From(rings.SelectMany(r=>r)));var anchor=AreaLabelAnchor.Create(boundary);if(anchor==null)return;
            var layout=new InteriorAreaLabel(boundary,anchor);var obstacles=occupied.Select(r=>new Box(r.Left,-r.Bottom,r.Right,-r.Top)).ToArray();
            string value=Area(area);
            for(float size=11;size>=7;size--)
            {
                float width=Math.Max(text.Measure(heading,size),text.Measure(value,size))+8,height=size*2.8f;
                var placement=layout.Place(width,height,3,obstacles,boundary.Bounds);if(placement==null)continue;
                var box=placement.Value;var label=new SKRect((float)box.Left,(float)-box.Top,(float)box.Right,(float)-box.Bottom);
                text.Draw(canvas,paint,heading,label.MidX,label.MidY-3,size,true,dark?SKColors.White:Ink,width:width,align:SKTextAlign.Center);
                text.Draw(canvas,paint,value,label.MidX,label.MidY+size+3,size,true,dark?SKColors.White:Ink,width:width,align:SKTextAlign.Center);
                occupied.Add(label);return;
            }
        }
        Label(report.Portion??report.Original,report.Portion==null?"कुल रकबा":"चयनित भाग",report.SelectedArea,report.Portion!=null);
        if(report.Portion!=null)Label(report.Original,"शेष भाग",report.RemainingArea,false,true);
        var borders=new[]{report.Original,report.Portion}.Where(r=>r!=null).SelectMany(r=>r!.Boundary.Rings)
            .SelectMany(r=>r.Select((p,i)=>(A:Point(p),B:Point(r[(i+1)%r.Length])))).ToArray();
        var borderIndex=new SpatialIndex(borders.Select(s=>Box.From([new(s.A.X,s.A.Y),new(s.B.X,s.B.Y)])).ToArray());var nearby=new List<int>();
        var edges=report.Original.Rings.SelectMany(r=>r).ToList();
        var straightEdges=edges.Where(e=>e.Curve==null).Select(e=>(e.A,e.B)).ToHashSet();
        if(report.Portion!=null)foreach(var edge in report.Portion.Rings.SelectMany(r=>r))
            if(edge.Curve!=null||!straightEdges.Contains((edge.B,edge.A))&&straightEdges.Add((edge.A,edge.B)))edges.Add(edge);
        int drawn=0;
        foreach(var edge in edges)
        {
            token.ThrowIfCancellationRequested();if(drawn>=120)break;
            var mid=Point(edge.At(.5));var a=Point(edge.At(.35));var z=Point(edge.At(.65));
            double dx=z.X-a.X,dy=z.Y-a.Y,length=double.Hypot(dx,dy);if(length==0)continue;if(dx<0){dx=-dx;dy=-dy;}
            double cos=dx/length,sin=dy/length;string caption=Distance(edge.Length*report.FeetPerUnit);
            float w=text.Measure(caption,8)+5;
            if(edge.Curve==null&&Vec2.Distance(edge.A,edge.B)*scale<w+4)continue;
            // Prefer the white exterior for outer-side dimensions, as in the form.
            int first=parent.Contains(mid.X-(float)sin*10,mid.Y+(float)cos*10)?-1:1;
            foreach(int direction in new[]{first,-first})
            {
                float x=mid.X-(float)sin*10*direction,y=mid.Y+(float)cos*10*direction;
                float rx=(float)(Math.Abs(cos)*w/2+Math.Abs(sin)*6),ry=(float)(Math.Abs(sin)*w/2+Math.Abs(cos)*6);
                var box=new SKRect(x-rx,y-ry,x+rx,y+ry);
                if(box.Left<rect.Left||box.Right>rect.Right||box.Top<rect.Top||box.Bottom>rect.Bottom||occupied.Any(r=>r.IntersectsWith(box)))continue;
                borderIndex.Query(new(box.Left-1,box.Top-1,box.Right+1,box.Bottom+1),nearby);
                Vec2 Local(SKPoint p)=>new((p.X-x)*cos+(p.Y-y)*sin,-(p.X-x)*sin+(p.Y-y)*cos);
                var clearance=new Box(-w/2-1,-7,w/2+1,7);
                bool Crosses(int id)
                {
                    var v=Local(borders[id].A);var end=Local(borders[id].B);var line=new Segment(v,end,0);
                    if(v.X>=clearance.Left&&v.X<=clearance.Right&&v.Y>=clearance.Bottom&&v.Y<=clearance.Top||end.X>=clearance.Left&&end.X<=clearance.Right&&end.Y>=clearance.Bottom&&end.Y<=clearance.Top)return true;
                    Vec2[] corners=[new(clearance.Left,clearance.Bottom),new(clearance.Right,clearance.Bottom),new(clearance.Right,clearance.Top),new(clearance.Left,clearance.Top)];
                    return Enumerable.Range(0,4).Any(i=>line.TryIntersect(new(corners[i],corners[(i+1)%4],0),out _));
                }
                if(nearby.Any(Crosses))continue;
                canvas.Save();canvas.Translate(x,y);canvas.RotateDegrees((float)(Math.Atan2(sin,cos)*180/Math.PI));
                paint.Style=SKPaintStyle.Fill;paint.Color=SKColors.White;canvas.DrawRect(new(-w/2,-7,w/2,7),paint);
                text.Draw(canvas,paint,caption,0,3,8,width:w,align:SKTextAlign.Center);canvas.Restore();occupied.Add(box);drawn++;break;
            }
        }
        paint.Color=Ink;paint.Style=SKPaintStyle.Stroke;paint.StrokeWidth=.7f;
        float nx=rect.Right-12,ny=rect.Top+12;canvas.DrawLine(nx,ny+25,nx,ny,paint);canvas.DrawLine(nx,ny,nx-4,ny+8,paint);canvas.DrawLine(nx,ny,nx+4,ny+8,paint);
        text.Draw(canvas,paint,report.North.Established?"उत्तर":"+Y",nx,ny-5,8,true,align:SKTextAlign.Center);
        double target=55/scale*report.FeetPerUnit,power=Math.Pow(10,Math.Floor(Math.Log10(target)));
        double feet=(target/power>=5?5:target/power>=2?2:1)*power;float bar=(float)(feet/report.FeetPerUnit*scale),sy=rect.Bottom+12;
        paint.Style=SKPaintStyle.Stroke;paint.Color=Ink;paint.StrokeWidth=.6f;
        canvas.DrawLine(rect.Left+10,sy,rect.Left+10+bar,sy,paint);canvas.DrawLine(rect.Left+10,sy-3,rect.Left+10,sy+3,paint);canvas.DrawLine(rect.Left+10+bar,sy-3,rect.Left+10+bar,sy+3,paint);
        text.Draw(canvas,paint,"0",rect.Left+10,sy+13,7,align:SKTextAlign.Center);text.Draw(canvas,paint,Distance(feet),rect.Left+10+bar,sy+13,7,align:SKTextAlign.Center);
        text.Draw(canvas,paint,"1:"+Display(report.FeetPerUnit*12*72/scale)+" · 100% A4",rect.Right,sy+13,7,width:145,align:SKTextAlign.Right);
    }
}
