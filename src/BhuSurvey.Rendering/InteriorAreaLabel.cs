using System.Globalization;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;

namespace BhuSurvey.Rendering;

/// <summary>Layout against the displayed highlight only; never modifies or calculates a measured area.</summary>
public sealed class InteriorAreaLabel
{
    private readonly Vec2 origin;
    private readonly Vec2[][] rings;
    private readonly Segment[] edges;
    private readonly SpatialIndex index;
    private readonly Vec2[] candidates;
    private readonly List<int> nearby=[];
    public InteriorAreaLabel(AreaBoundary boundary,AreaLabelAnchor anchor)
    {
        origin=boundary.Bounds.Center;
        rings=boundary.Rings.Select(r=>r.Select(p=>p-origin).ToArray()).ToArray();
        edges=rings.SelectMany(r=>Enumerable.Range(0,r.Length).Select(i=>new Segment(r[i],r[(i+1)%r.Length],0))).ToArray();
        index=new(edges.Select(e=>e.Bounds).ToArray());
        var points=new List<Vec2> {new(0,0),anchor.Point-origin};
        for(int y=1;y<8;y++) for(int x=1;x<8;x++)
            points.Add(new(boundary.Bounds.Width*(x/8d-.5),boundary.Bounds.Height*(y/8d-.5)));
        candidates=points.Where(Contains).Distinct().OrderBy(p=>p.LengthSquared).ToArray();
    }
    private bool Contains(Vec2 p)
    {
        bool inside=false;
        foreach(var ring in rings) for(int i=0,j=ring.Length-1;i<ring.Length;j=i++)
        {
            var a=ring[i];var b=ring[j];
            if((a.Y>p.Y)!=(b.Y>p.Y)&&p.X<(b.X-a.X)*(p.Y-a.Y)/(b.Y-a.Y)+a.X) inside=!inside;
        }
        return inside;
    }
    public Box? Place(double width,double height,double padding,IReadOnlyList<Box> obstacles,Box viewport)
    {
        for(int i=0;i<=candidates.Length;i++)
        {
            var candidate=i<candidates.Length?candidates[i]:viewport.Center-origin;
            if(i==candidates.Length&&!Contains(candidate)) continue;
            var center=origin+candidate;
            var box=new Box(center.X-width/2,center.Y-height/2,center.X+width/2,center.Y+height/2);
            if(box.Left<viewport.Left||box.Right>viewport.Right||box.Bottom<viewport.Bottom||box.Top>viewport.Top) continue;
            bool blocked=false;
            foreach(var obstacle in obstacles) if(box.Intersects(obstacle)){blocked=true;break;}
            if(blocked) continue;
            var local=new Box(candidate.X-width/2-padding,candidate.Y-height/2-padding,candidate.X+width/2+padding,candidate.Y+height/2+padding);
            index.Query(local,nearby);
            foreach(int id in nearby) if(Intersects(edges[id],local)){blocked=true;break;}
            if(!blocked) return box;
        }
        return null;
    }
    private static bool Intersects(Segment edge,Box box)
    {
        double low=0,high=1;var d=edge.B-edge.A;
        bool Clip(double start,double delta,double min,double max)
        {
            if(delta==0) return start>=min&&start<=max;
            double a=(min-start)/delta,b=(max-start)/delta;
            if(a>b)(a,b)=(b,a);low=Math.Max(low,a);high=Math.Min(high,b);return low<=high;
        }
        return Clip(edge.A.X,d.X,box.Left,box.Right)&&Clip(edge.A.Y,d.Y,box.Bottom,box.Top);
    }
    public static (string Value,string Unit) Caption(string text)
    {
        string prefix="";int marker=text.IndexOf(" · ",StringComparison.Ordinal);
        if(marker>=0){prefix=text[..marker]+" · ";text=text[(marker+3)..];}
        int split=text.LastIndexOf(' ');
        if(split<=0) return(text,"");
        string value=text[..split],unit=prefix+text[(split+1)..];
        if(double.TryParse(value,NumberStyles.Float|NumberStyles.AllowThousands,CultureInfo.InvariantCulture,out double number)&&double.IsFinite(number))
            value=number==0?"0":Math.Abs(number)<.01?number.ToString("0.##E+0",CultureInfo.InvariantCulture):number.ToString("0.##",CultureInfo.InvariantCulture);
        return(value,unit);
    }
}
