using BhuSurvey.Core.Geometry;

namespace BhuSurvey.Core.Scene;

/// <summary>Immutable median-split bounding volume tree. No giant-cell problem for long CAD lines.</summary>
public sealed class SpatialIndex
{
    private readonly Box[] bounds;
    private readonly int[] order;
    private readonly double[] centerX,centerY;
    private readonly List<Node> nodes = [];
    private readonly record struct Node(Box Bounds, int Start, int Count, int Left, int Right);
    public SpatialIndex(Box[] bounds)
    {
        this.bounds = bounds; order = Enumerable.Range(0,bounds.Length).ToArray();
        centerX=bounds.Select(b=>b.Center.X).ToArray(); centerY=bounds.Select(b=>b.Center.Y).ToArray();
        if (order.Length > 0) Build(0,order.Length);
        centerX=centerY=[];
    }
    private int Build(int start, int count)
    {
        var box = Box.Empty;
        for (int i=start;i<start+count;i++) box=box.Union(bounds[order[i]]);
        int id=nodes.Count; nodes.Add(default);
        if (count<=16) { nodes[id]=new(box,start,count,-1,-1); return id; }
        bool x=box.Width>=box.Height;
        SelectMedian(start,start+count-1,start+count/2,x?centerX:centerY);
        int half=count/2, left=Build(start,half),right=Build(start+half,count-half);
        nodes[id]=new(box,0,0,left,right); return id;
    }
    private void SelectMedian(int left,int right,int middle,double[] values)
    {
        while(left<right)
        {
            double pivot=values[order[left+(right-left)/2]]; int i=left,j=right;
            while(i<=j)
            {
                while(values[order[i]]<pivot) i++;
                while(values[order[j]]>pivot) j--;
                if(i<=j) { (order[i],order[j])=(order[j],order[i]); i++; j--; }
            }
            if(middle<=j) right=j; else if(middle>=i) left=i; else return;
        }
    }
    public void Query(Box box, List<int> result)
    {
        result.Clear(); if(nodes.Count>0) Query(0,box,result);
    }
    private void Query(int id, Box box, List<int> result)
    {
        var n=nodes[id]; if(!n.Bounds.Intersects(box)) return;
        if(n.Left>=0) { Query(n.Left,box,result); Query(n.Right,box,result); return; }
        for(int i=n.Start;i<n.Start+n.Count;i++) { int item=order[i]; if(bounds[item].Intersects(box)) result.Add(item); }
    }
}
