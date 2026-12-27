using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;

namespace BhuSurvey.Core.Scene;

public sealed class DrawingLayer(string name, uint color, bool visible = true)
{
    public string Name { get; } = name;
    public uint Color { get; } = color;
    public bool Visible { get; set; } = visible;
    public double LineweightMm { get; init; }=.18;
}

public enum PrimitiveKind { Path, Text, Raster }
public sealed record Primitive
{
    public PrimitiveKind Kind { get; init; }
    public required Vec2[] Points { get; init; }
    public bool Closed { get; init; }
    // Provenance only: a closed source polyline may be emitted as separate analytic edges.
    public bool SourceClosedBoundary { get; init; }
    public bool Filled { get; init; }
    public int Layer { get; init; }
    public int[] AncestorLayers { get; init; } = [];
    public uint Color { get; init; } = 0xffeeeeee;
    public double LineweightMm { get; init; } = .18;
    public string Text { get; init; } = "";
    public DrawingText? TextData { get; init; }
    public string? RasterPath { get; init; }
    public Vec2[][] Contours { get; init; }=[];
    public Vec2 TextX { get; init; } = new(1,0);
    public Vec2 TextY { get; init; } = new(0,1);
    public Box Bounds { get; init; }
    public bool Linear { get; init; }=true;
    public bool SnapEnabled { get; init; }=true;
    public Conic? Curve { get; init; }
    public Vec2[] CubicControls { get; init; }=[];
    public SnapAnchor[] Anchors { get; init; }=[];
}

public sealed class DrawingScene
{
    public bool PreservePaintOrder { get; init; }
    public required Primitive[] Primitives { get; init; }
    public required DrawingLayer[] Layers { get; init; }
    public required Box Bounds { get; init; }
    public required SpatialIndex Index { get; init; }
    public List<string> Warnings { get; init; } = [];
    public TextStyleInfo[] TextStyles { get; set; }=[];
    public AnnotationStyleInfo[] AnnotationStyles { get; set; }=[];
    public TextReferenceInfo[] TextReferences { get; set; }=[];
    public RetainedObjectInfo[] RetainedObjects { get; set; }=[];
    public DictionaryEntryInfo[] DictionaryEntries { get; set; }=[];
    public ReaderDiagnostic[] ReaderDiagnostics { get; set; }=[];
    public SourceDrawingMetadata Source { get; set; }=new();
    public SnapIndex? Snaps { get; set; }
    public bool IsVisible(Primitive p) { if(!Layers[p.Layer].Visible) return false; foreach(int layer in p.AncestorLayers) if(!Layers[layer].Visible) return false; return true; }
    public Box VisibleBounds() { var b=Box.Empty; foreach(var p in Primitives) if(IsVisible(p)) b=b.Union(p.Bounds); return b; }
}
