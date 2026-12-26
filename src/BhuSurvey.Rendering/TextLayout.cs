using System.Text.RegularExpressions;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using SkiaSharp;

namespace BhuSurvey.Rendering;

/// <summary>Cached, unshaped glyph runs. Legacy Latin code points go directly to the requested cmap.</summary>
internal sealed class TextLayout : IDisposable
{
    private sealed record Piece(TextRun Run,SKTextBlob? Blob,float X,float Y,float Advance,SKRect Ink,bool Missing);
    private readonly List<Piece> pieces=[];
    private float offsetX,offsetY,fitX=1,fitY=1;
    public Box WorldBounds { get; }
    public double InkHeight { get; }
    public TextLayout(Primitive p,DrawingFonts fonts)
    {
        var data=p.TextData??new DrawingText {RawValue=p.Text,Runs=[new(p.Text,new())]};
        float x=0,y=0,lineHeight=100,lineAscent=100,lineDescent=0;
        float maxWidth=data.Multiline?(float)(data.RectangleWidth*100/Math.Max(data.WidthFactor,1e-12)):0;
        var lines=new List<(int Start,int End,float Width,float Top,float Bottom)>(); int lineStart=0;
        void FinishLine(bool next)
        {
            // MTEXT attaches its nominal line box; accent glyphs may extend above it.
            lines.Add((lineStart,pieces.Count,x,y-(data.Multiline?lineHeight:lineAscent),y+lineDescent));
            if(next) { y+=(float)(Math.Max(.25,data.LineSpacing)*5/3*(data.ExactLineSpacing?100:Math.Max(100,lineHeight))); x=0; lineHeight=lineAscent=100; lineDescent=0; lineStart=pieces.Count; }
        }
        foreach(var run in data.Runs)
        {
            var resolution=fonts.Resolve(run.Font); var font=fonts.Font(run.Font,run.Height);
            foreach(string token in Regex.Split(run.Value,"(\r\n|\n|\r|[ \\t]+)"))
            {
                if(token.Length==0) continue;
                if(token is "\n" or "\r" or "\r\n") { FinishLine(true); continue; }
                // A tracking override positions each code point without changing the source text.
                var fragments=run.Tracking==1?new[] {token}:token.EnumerateRunes().Select(r=>r.ToString());
                float tokenWidth=font.MeasureText(token)*(float)(run.Width*run.Tracking);
                if(maxWidth>0 && x>0 && x+tokenWidth>maxWidth && !string.IsNullOrWhiteSpace(token)) FinishLine(true);
                foreach(string fragment in fragments)
                {
                    float advance=font.MeasureText(fragment,out SKRect ink)*(float)(run.Width*run.Tracking);
                    float align=(float)((run.Alignment==2?1:run.Alignment==1?.5:0)*(run.Height-1)*100);
                    pieces.Add(new(run,resolution.Resolution.Suppressed?null:SKTextBlob.Create(fragment,font),x,y+align,advance,ink,resolution.Resolution.Suppressed));
                    x+=advance; lineHeight=Math.Max(lineHeight,(float)(run.Height*100)); lineAscent=Math.Max(lineAscent,-ink.Top-align); lineDescent=Math.Max(lineDescent,ink.Bottom+align);
                }
            }
        }
        FinishLine(false);
        float width=lines.Max(l=>l.Width),top=lines.Min(l=>l.Top),bottom=lines.Max(l=>l.Bottom);
        if(data.FitWidth>0 && width>0) { fitX=(float)(data.FitWidth*100/Math.Max(data.WidthFactor,1e-12)/width); if(data.Horizontal==3) fitY=fitX; }
        if(data.Multiline && data.Attachment>0)
        {
            int col=(data.Attachment-1)%3,row=(data.Attachment-1)/3;
            offsetX=-col*(maxWidth>0?maxWidth:width)/2;
            offsetY=-(row==0?top:row==1?(top+bottom)/2:bottom);
        }
        else
        {
            offsetX=data.Horizontal is 1 or 4?-width/2:data.Horizontal==2?-width:0;
            offsetY=data.Horizontal==4?-(top+bottom)/2:data.Vertical==1?-bottom:data.Vertical==2?-(top+bottom)/2:data.Vertical==3?-top:0;
        }
        var bounds=Box.Empty;
        double minY=double.PositiveInfinity,maxY=double.NegativeInfinity;
        foreach(var piece in pieces)
        {
            var r=piece.Ink;
            if(piece.Missing) r=new(0,-100,(float)(piece.Advance/Math.Max(piece.Run.Width,.01)),15);
            foreach(var pt in new[] {new SKPoint(r.Left,r.Top),new SKPoint(r.Right,r.Top),new SKPoint(r.Left,r.Bottom),new SKPoint(r.Right,r.Bottom)})
            {
                double localX=(piece.X+pt.X*piece.Run.Width-pt.Y*Math.Tan(piece.Run.Oblique)+offsetX)*fitX/100;
                double localY=(piece.Y+pt.Y+offsetY)*fitY/100;
                minY=Math.Min(minY,localY);maxY=Math.Max(maxY,localY);
                bounds=bounds.Union(Box.From([p.Points[0]+p.TextX*localX-p.TextY*localY]));
            }
        }
        WorldBounds=bounds.IsEmpty?p.Bounds:bounds;
        InkHeight=double.IsFinite(maxY-minY)&&p.TextX.Length>0?(maxY-minY)*Math.Abs(p.TextX.Cross(p.TextY))/p.TextX.Length:p.TextY.Length;
    }
    public void Draw(SKCanvas canvas,SKPaint paint,Func<uint,SKColor> color)
    {
        canvas.Save(); canvas.Scale(fitX,fitY); canvas.Translate(offsetX,offsetY);
        SKColor original=paint.Color;
        foreach(var piece in pieces)
        {
            paint.Color=piece.Run.Color is { } c?color(c):original;
            canvas.Save(); canvas.Translate(piece.X,piece.Y); canvas.Skew((float)-Math.Tan(piece.Run.Oblique),0); canvas.Scale((float)piece.Run.Width,1);
            if(piece.Missing)
            {
                paint.Color=new SKColor(229,145,65); paint.Style=SKPaintStyle.Stroke; paint.StrokeWidth=2;
                canvas.DrawRect(0,-100,(float)(piece.Advance/Math.Max(piece.Run.Width,.01)),110,paint); paint.Style=SKPaintStyle.Fill;
            }
            else if(piece.Blob!=null) canvas.DrawText(piece.Blob,0,0,paint);
            if(piece.Run.Underline||piece.Run.Overline||piece.Run.Strike)
            {
                float w=(float)(piece.Advance/Math.Max(piece.Run.Width,.01)),h=(float)piece.Run.Height;
                if(piece.Run.Underline) canvas.DrawRect(0,10*h,w,4*h,paint);
                if(piece.Run.Overline) canvas.DrawRect(0,-110*h,w,4*h,paint);
                if(piece.Run.Strike) canvas.DrawRect(0,-50*h,w,4*h,paint);
            }
            canvas.Restore();
        }
        paint.Color=original; canvas.Restore();
    }
    public void Dispose() { foreach(var p in pieces) p.Blob?.Dispose(); }
}
