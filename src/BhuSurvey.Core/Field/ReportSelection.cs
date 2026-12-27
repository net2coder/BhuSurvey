using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;

namespace BhuSurvey.Core.Field;

public static class ReportSelection
{
    public static (AreaBoundary Parent,AreaBoundary? Portion,string Name) ResolveSaved(SavedPlot saved,AreaBoundary? portion,
        IEnumerable<SavedPlot> records,CancellationToken token=default)
    {
        if(saved.ApproximateBoundary||portion!=null&&saved.Partition?.Approximate==true)
            throw new ArgumentException("This allocation uses an approximate boundary. Reselect exact source geometry before making a detailed PDF.");
        var original=saved;var visited=new HashSet<string>{saved.Id};var all=records.ToArray();
        while(true)
        {
            token.ThrowIfCancellationRequested();
            if(original.ParentId==null)
            {
                if(original.Notes.StartsWith("Allocated from ",StringComparison.Ordinal))
                    throw new ArgumentException("This older allocation has no recorded parent link. View its original saved plot and select the portion again.");
                break;
            }
            var matches=all.Where(p=>p.Id==original.ParentId&&p.DrawingKey==saved.DrawingKey).ToArray();
            if(matches.Length!=1)throw new ArgumentException("The saved parent plot is unavailable or ambiguous. Reselect the original plot.");
            var next=matches[0];
            if(!visited.Add(next.Id)||next.ApproximateBoundary||!new ReportRegion(next.Boundary,token).Covers(new(original.Boundary,token),token))
                throw new ArgumentException("The parent plot history is invalid or approximate.");
            original=next;
        }
        return(original.Boundary,portion??(original.Id==saved.Id?null:saved.Boundary),original.Name);
    }
    /// <summary>Resolve only recorded or explicit closed source boundaries; never union neighboring plots.</summary>
    public static (AreaBoundary Parent,AreaBoundary? Portion) Resolve(DrawingScene scene,AreaBoundary selection,
        IEnumerable<AreaBoundary> recordedParents,bool requireParent,CancellationToken token=default)
    {
        var selected=new ReportRegion(selection,token); var candidates=new List<ReportRegion>();
        void Consider(AreaBoundary boundary)
        {
            token.ThrowIfCancellationRequested();
            if(!boundary.Bounds.Intersects(selection.Bounds) || boundary.SquareDrawingUnits<selected.Area)return;
            try { var region=new ReportRegion(boundary,token); if(region.Covers(selected,token))candidates.Add(region); }
            catch(ArgumentException) { /* A saved approximation is never promoted into an exact parent. */ }
        }
        foreach(var parent in recordedParents)Consider(parent);
        var closed=scene.Primitives.Where(p=>p.Kind==PrimitiveKind.Path&&scene.IsVisible(p)&&
            (p.SourceClosedBoundary || p.Closed&&p.Linear || p.Curve is {} c&&Math.Abs(Math.Abs(c.Sweep)-Math.Tau)<1e-12)).ToArray();
        if(closed.Length>0&&AreaLabelAnchor.Create(selection) is {} seed)
        {
            // Keep all closed rings together so inner holes stay excluded. An outer
            // polyline alone is not sufficient evidence to fill a hole in the parent.
            var outlines=new DrawingScene {Primitives=closed,Layers=scene.Layers,Bounds=closed.Aggregate(Box.Empty,(b,p)=>b.Union(p.Bounds)),Index=new(closed.Select(p=>p.Bounds).ToArray())};
            var parent=new AreaDetector(outlines,scene.Layers.Select(l=>l.Visible).ToArray(),token).Detect(seed.Point,token);
            if(parent.Boundary!=null)Consider(parent.Boundary);
        }
        var best=candidates.OrderBy(c=>c.Area).FirstOrDefault();
        if(best!=null)
        {
            if(candidates.Any(c=>!c.Covers(best,token)&&!best.Covers(c,token)))
                throw new ArgumentException("More than one incompatible parent plot contains this portion. Select its original saved plot explicitly.");
            return Math.Abs(best.Area-selected.Area)<=Math.Max(best.Area*1e-10,best.Tolerance*best.Perimeter*4)
                ? (selection,null) : (best.Boundary,selection);
        }
        if(requireParent)
        {
            var anchor=AreaLabelAnchor.Create(selection) ?? throw new ArgumentException("Select a valid enclosed portion.");
            var detection=new AreaDetector(scene,scene.Layers.Select(l=>l.Visible).ToArray(),token).Detect(anchor.Point,token);
            if(detection.Boundary is {} parent && new ReportRegion(parent,token).Covers(selected,token))
                return Math.Abs(parent.SquareDrawingUnits-selected.Area)<=selected.Area*1e-10 ? (parent,null):(parent,selection);
            throw new ArgumentException("The original parent plot could not be identified. Select a saved plot and its allocated portion; no report was generated.");
        }
        // A verified automatic face is itself the selected plot when no recorded parent exists.
        return (selection,null);
    }
}
