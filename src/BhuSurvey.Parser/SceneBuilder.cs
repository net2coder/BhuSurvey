using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Tables;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using CSMath;
using BhuSurvey.Core.Tools;

namespace BhuSurvey.Parser;

/// <summary>Model-space-only, top-down geometry. No drawing mutation, external files, or network access.</summary>
public sealed class SceneBuilder(CancellationToken cancellationToken = default,string? rasterDirectory=null)
{
    private readonly List<Primitive> primitives=[];
    private readonly List<DrawingLayer> layers=[];
    private readonly Dictionary<string,int> layerIds=new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> warnings=[];
    private readonly HashSet<BlockRecord> stack=[];
    private int visited;
    private bool pdfMode;
    private record Style(int Layer,uint Color,double Weight,int[] Ancestors,bool ClosedBoundary=false);

    public DrawingScene Build(CadDocument document) => Build(document,null);
    internal DrawingScene Build(CadDocument document,ImportEvidence? evidence)
    {
        pdfMode=rasterDirectory!=null||document.AppIds.Any(a=>a.Name=="BHUSURVEY_PDF_VECTOR_V2");
        foreach(var layer in document.Layers) LayerId(layer);
        foreach(var entity in document.Entities) Visit(entity,Transform3.Identity,null,0);
        var bounds=Box.Empty; foreach(var p in primitives) bounds=bounds.Union(p.Bounds);
        var scene=new DrawingScene { PreservePaintOrder=pdfMode,Primitives=primitives.ToArray(),Layers=layers.ToArray(),Bounds=bounds,
            Index=new SpatialIndex(primitives.Select(p=>p.Bounds).ToArray()),Warnings=warnings.Take(32).ToList() };
        DrawingMetadata.Capture(document,scene);
        scene.Source=SourceMetadataCapture.Capture(document,evidence);
        scene.Snaps=new SnapIndex(scene,cancellationToken);
        if(scene.Snaps.HasDeferredIntersections) scene.Warnings.Add("This dense drawing uses a bounded local intersection search. Not every intersection may be available as a snap; zoom in or hide unrelated layers and verify the selected point.");
        return scene;
    }
    private int LayerId(Layer layer)
    {
        if(layerIds.TryGetValue(layer.Name,out int id)) return id;
        id=layers.Count; layerIds.Add(layer.Name,id);
        layers.Add(new(layer.Name,Rgb(layer.Color),layer.IsOn && ((int)layer.Flags & 1)==0) { LineweightMm=(int)layer.LineWeight<0?.18:(int)layer.LineWeight/100d }); return id;
    }
    private static uint Rgb(ACadSharp.Color c) => 0xff000000u | (uint)c.R<<16 | (uint)c.G<<8 | c.B;
    private Style Resolve(Entity e,Style? parent)
    {
        int layer=e.Layer.Name=="0" && parent!=null ? parent.Layer : LayerId(e.Layer);
        uint color=e.Color.IsByLayer ? layers[layer].Color : e.Color.IsByBlock ? parent?.Color??0xffeeeeee : Rgb(e.Color);
        if(pdfMode&&!e.Transparency.IsByLayer&&!e.Transparency.IsByBlock)
            color=(color&0x00ffffffu)|((uint)Math.Clamp(Math.Round((100-e.Transparency.Value)*2.55),0,255)<<24);
        int weight=(int)e.LineWeight;
        double mm=weight==-1?layers[layer].LineweightMm:weight==-2 ? parent?.Weight??.18 : weight<0 ? .18 : weight/100d;
        return new(layer,color,mm,parent?.Ancestors??[]);
    }
    private static Transform3 Ocs(XYZ n) => Transform3.Ocs(n.X,n.Y,n.Z);
    private static Vec2 Point(Transform3 t,XYZ p) => t.Project(p.X,p.Y,p.Z);
    private void Visit(Entity e,Transform3 transform,Style? parent,int depth)
    {
        if((visited++ & 1023)==0) cancellationToken.ThrowIfCancellationRequested();
        if(e.IsInvisible || e is AttributeBase hiddenAttribute && ((int)hiddenAttribute.Flags&1)!=0) return;
        if(depth>48) { warnings.Add("A recursive or overly deep block was skipped."); return; }
        var style=Resolve(e,parent);
        try
        {
            switch(e)
            {
                case Insert insert:
                    if(insert.Block==null || !stack.Add(insert.Block)) { warnings.Add("A missing or recursive block was skipped."); break; }
                    try
                    {
                        var b=insert.Block.BlockEntity.BasePoint; var p=insert.InsertPoint;
                        var baseTransform=transform*Ocs(insert.Normal)*Transform3.Translation(p.X,p.Y,p.Z)*Transform3.Rotate(insert.Rotation);
                        var inherited=style with { Ancestors=style.Ancestors.Append(style.Layer).Distinct().ToArray() };
                        for(int row=0;row<Math.Max(1,(int)insert.RowCount);row++)
                        for(int col=0;col<Math.Max(1,(int)insert.ColumnCount);col++)
                        {
                            var t=baseTransform*Transform3.Translation(col*insert.ColumnSpacing,row*insert.RowSpacing)*Transform3.Scale(insert.XScale,insert.YScale,insert.ZScale)*Transform3.Translation(-b.X,-b.Y,-b.Z);
                            foreach(var child in insert.Block.Entities)
                                if(child is not AttributeDefinition definition || ((int)definition.Flags&2)!=0 && !insert.Attributes.Any(a=>a.Tag==definition.Tag)) Visit(child,t,inherited,depth+1);
                        }
                        // Attribute positions are already expressed in the owning space.
                        foreach(var attribute in insert.Attributes) Visit(attribute,transform,inherited,depth+1);
                    }
                    finally { stack.Remove(insert.Block); }
                    break;
                case Dimension dimension:
                    if(dimension.Block==null||dimension.Block.Entities.Count==0)
                    {
                        dimension.UpdateBlock();
                        // ACadSharp's generated MTEXT currently defaults to Standard. Restore the
                        // dimension's font on generated text only; saved display blocks keep theirs.
                        if(dimension.Block!=null) foreach(var text in dimension.Block.Entities.OfType<IText>()) text.Style=dimension.Style.Style;
                    }
                    if(dimension.Block!=null && stack.Add(dimension.Block))
                    {
                        try { foreach(var child in dimension.Block.Entities) Visit(child,transform,style with { Ancestors=style.Ancestors.Append(style.Layer).Distinct().ToArray() },depth+1); }
                        finally { stack.Remove(dimension.Block); }
                    }
                    else warnings.Add("A dimension without saved display geometry was skipped. Regenerate dimensions in the source CAD app.");
                    break;
                case Line line: Path([Point(transform,line.StartPoint),Point(transform,line.EndPoint)],false,style); break;
                case ACadSharp.Entities.Point point: var pp=Point(transform,point.Location); Path([pp,pp],false,style,true,[new(pp,SnapKind.Endpoint)]); break;
                case Solid solid:
                    var st=transform*Ocs(solid.Normal);
                    int previousCount=primitives.Count;
                    Path([Point(st,solid.FirstCorner),Point(st,solid.SecondCorner),Point(st,solid.FourthCorner),Point(st,solid.ThirdCorner)],true,style);
                    if(primitives.Count>previousCount) primitives[^1]=primitives[^1] with { Filled=true };
                    break;
                case Arc arc: Circular(arc,arc.StartAngle,arc.Sweep,false,transform,style); break;
                case Circle circle: Circular(circle,0,Math.Tau,true,transform,style); break;
                case Ellipse ellipse:
                    var major=ellipse.MajorAxisEndPoint; var minor=ellipse.MinorAxisEndPoint; var c=ellipse.Center;
                    double sweep=ellipse.EndParameter-ellipse.StartParameter; if(sweep<=0) sweep+=Math.Tau;
                    var center=Point(transform,c);
                    Curve(new(center,transform.ProjectVector(major.X,major.Y,major.Z),transform.ProjectVector(minor.X,minor.Y,minor.Z),ellipse.StartParameter,sweep),ellipse.IsFullEllipse,style);
                    break;
                case LwPolyline poly:
                    Polyline(poly.Vertices.Select(v=>(new XYZ(v.Location.X,v.Location.Y,poly.Elevation),v.Bulge)).ToArray(),poly.IsClosed,transform*Ocs(poly.Normal),style); break;
                case Polyline2D poly:
                    Polyline(poly.Vertices.Select(v=>(new XYZ(v.Location.X,v.Location.Y,poly.Elevation),v.Bulge)).ToArray(),poly.IsClosed,transform*Ocs(poly.Normal),style); break;
                case Polyline3D poly:
                    Path(poly.Vertices.Select(v=>Point(transform,v.Location)).ToArray(),poly.IsClosed,style); break;
                case Spline spline:
                    if(spline.Degree==3&&spline.ControlPoints.Count==4&&spline.Knots.Count==8&&spline.Knots[0]<spline.Knots[4]
                        &&spline.Knots.Take(4).All(k=>k==spline.Knots[0])&&spline.Knots.Skip(4).All(k=>k==spline.Knots[4])
                        &&(spline.Weights.Count==0||spline.Weights.Count==4&&spline.Weights.All(w=>w==1)))
                    {
                        var controls=spline.ControlPoints.Select(p=>Point(transform,p)).ToArray();
                        if(controls.All(p=>p.IsFinite)) primitives.Add(new() {
                            Kind=PrimitiveKind.Path,Points=[controls[0],controls[3]],CubicControls=controls,Linear=false,Closed=spline.IsClosed,
                            Layer=style.Layer,Color=style.Color,LineweightMm=style.Weight,AncestorLayers=style.Ancestors,Bounds=Box.From(controls),
                            Anchors=spline.IsClosed?[]:[new(controls[0],SnapKind.Endpoint),new(controls[3],SnapKind.Endpoint)] });
                        break;
                    }
                    if(spline.TryPolygonalVertexes(Math.Clamp(spline.ControlPoints.Count*12,64,2048),out var vertices)) {
                        var pts=vertices.Select(v=>Point(transform,v)).ToArray(); Path(pts,spline.IsClosed,style,false,spline.IsClosed||pts.Length<2?[]:[new(pts[0],SnapKind.Endpoint),new(pts[^1],SnapKind.Endpoint)]);
                        warnings.Add("General NURBS curves use an approximate display outline. Their display chords are excluded from intersection/nearest snapping and automatic area measurements.");
                    }
                    else warnings.Add("A malformed spline could not be approximated.");
                    break;
                case AttributeBase attribute when attribute.MText is { } multiline:
                    var at=transform*Transform3.Translation(multiline.InsertPoint.X,multiline.InsertPoint.Y,multiline.InsertPoint.Z)*Ocs(multiline.Normal)*Transform3.Rotate(multiline.Rotation);
                    Text(multiline.Value,at,multiline.Height,multiline.Style.Width,style,new() {Handle=attribute.Handle,EntityType=attribute.ObjectName+"/MTEXT",Font=DrawingMetadata.Font(multiline.Style),Multiline=true,Attachment=(int)multiline.AttachmentPoint,RectangleWidth=multiline.RectangleWidth/multiline.Height,LineSpacing=multiline.LineSpacing,ExactLineSpacing=(int)multiline.LineSpacingStyle==2,Height=multiline.Height,WidthFactor=multiline.Style.Width,Rotation=multiline.Rotation});
                    break;
                case MText text:
                    var mt=transform*Transform3.Translation(text.InsertPoint.X,text.InsertPoint.Y,text.InsertPoint.Z)*Ocs(text.Normal)*Transform3.Rotate(text.Rotation);
                    Text(text.Value,mt,text.Height,text.Style.Width,style,new() {Handle=text.Handle,EntityType=text.ObjectName,Font=DrawingMetadata.Font(text.Style),Multiline=true,Attachment=(int)text.AttachmentPoint,RectangleWidth=text.RectangleWidth/text.Height,LineSpacing=text.LineSpacing,ExactLineSpacing=(int)text.LineSpacingStyle==2,Height=text.Height,Rotation=text.Rotation,WidthFactor=text.Style.Width});
                    if(text.HasColumns || (int)text.DrawingDirection==3) warnings.Add($"MTEXT {text.Handle:X}: columns/vertical writing are not yet laid out faithfully; original content is retained.");
                    break;
                case TextEntity text:
                    bool fitted=text.VerticalAlignment==0 && text.HorizontalAlignment is TextHorizontalAlignment.Aligned or TextHorizontalAlignment.Fit;
                    var tp=!fitted && (text.HorizontalAlignment!=TextHorizontalAlignment.Left || (int)text.VerticalAlignment!=0) ? text.AlignmentPoint : text.InsertPoint;
                    var delta=text.AlignmentPoint-text.InsertPoint; double rotation=fitted?Math.Atan2(delta.Y,delta.X):text.Rotation;
                    var tt=transform*Ocs(text.Normal)*Transform3.Translation(tp.X,tp.Y,tp.Z)*Transform3.Rotate(rotation);
                    Text(text.Value,tt,text.Height,text.WidthFactor,style,new() {Handle=text.Handle,EntityType=text.ObjectName,Font=DrawingMetadata.Font(text.Style),Horizontal=(int)text.HorizontalAlignment,Vertical=(int)text.VerticalAlignment,Height=text.Height,WidthFactor=text.WidthFactor,Rotation=text.Rotation,Oblique=text.ObliqueAngle,Mirror=(int)text.Mirror,FitWidth=fitted?Math.Sqrt(delta.X*delta.X+delta.Y*delta.Y)/text.Height:0}); break;
                case MultiLeader leader:
                    var context=leader.ContextData;
                    if(context.HasTextContents)
                    {
                        var lt=transform*Transform3.Translation(context.TextLocation.X,context.TextLocation.Y,context.TextLocation.Z)*Ocs(context.TextNormal)*Transform3.Rotate(context.TextRotation);
                        Text(context.TextLabel??"",lt,context.TextHeight,1,style,new() {Handle=leader.Handle,EntityType=leader.ObjectName,Font=DrawingMetadata.Font(context.TextStyle??leader.TextStyle??leader.Style.TextStyle),Multiline=true,Attachment=(int)context.TextAttachmentPoint,RectangleWidth=context.BoundaryWidth/context.TextHeight,LineSpacing=context.LineSpacingFactor>0?context.LineSpacingFactor:1,ExactLineSpacing=(int)context.LineSpacing==2,Height=context.TextHeight,Rotation=context.TextRotation});
                    }
                    foreach(var leaderRoot in context.LeaderRoots) foreach(var line in leaderRoot.Lines) Path(line.Points.Select(p=>Point(transform,p)).ToArray(),false,style);
                    warnings.Add("MULTILEADER: text and leader vertices are shown; arrowhead, landing and block-content layout may be incomplete.");
                    break;
                case RasterImage image:
                    if(!image.ShowImage) break;
                    // Resolve only app-owned attachments explicitly supplied by the importer.
                    // Arbitrary DWG references cannot read other files or fetch network URLs.
                    string? imagePath=rasterDirectory==null?null:System.IO.Path.Combine(rasterDirectory,System.IO.Path.GetFileName(image.Definition?.FileName??""));
                    if(imagePath==null||!File.Exists(imagePath)) { warnings.Add($"IMAGE: missing local attachment {image.Definition?.FileName}"); break; }
                    var origin=Point(transform,image.InsertPoint);
                    var right=Point(transform,image.InsertPoint+image.UVector*image.Size.X);
                    var top=Point(transform,image.InsertPoint+image.VVector*image.Size.Y);
                    Vec2[] corners=[origin,right,right+top-origin,top];
                    primitives.Add(new() {Kind=PrimitiveKind.Raster,Points=corners,RasterPath=imagePath,Layer=style.Layer,AncestorLayers=style.Ancestors,Bounds=Box.From(corners),Linear=false});
                    break;
                case Hatch hatch:
                    var ht=transform*Ocs(hatch.Normal)*Transform3.Translation(0,0,hatch.Elevation);
                    // PDF-owned scenes need faithful filled regions. Ordinary CAD
                    // imports retain the established outline view and edge snaps.
                    if(hatch.IsSolid&&pdfMode)
                    {
                        var contours=hatch.Paths.Select(p=>p.GetPoints(24).Select(v=>Point(ht,v)).ToArray()).Where(p=>p.Length>=3).ToArray();
                        if(contours.Length>0) primitives.Add(new() {Points=contours[0],Contours=contours,Filled=true,Closed=true,SnapEnabled=!e.Layer.Name.EndsWith("_Glyphs",StringComparison.Ordinal),Layer=style.Layer,Color=style.Color,AncestorLayers=style.Ancestors,Bounds=Box.From(contours.SelectMany(p=>p))});
                        break;
                    }
                    foreach(var boundary in hatch.Paths)
                    foreach(var edge in boundary.Edges)
                    {
                        var entity=edge.ToEntity(); entity.Layer=e.Layer; entity.Color=e.Color; entity.LineWeight=e.LineWeight;
                        Visit(entity,ht,parent,depth+1);
                    }
                    break;
                default: warnings.Add($"{e.ObjectName}: this entity type has no 2D renderer."); break;
            }
        }
        catch(OperationCanceledException) { throw; }
        catch(Exception ex) when(ex is not OutOfMemoryException) { warnings.Add($"{e.ObjectName}: some geometry could not be read ({ex.GetType().Name})."); }
    }
    private void Circular(Circle c,double start,double sweep,bool closed,Transform3 t,Style style)
    {
        t*=Ocs(c.Normal);
        var center=Point(t,c.Center);
        Curve(new(center,t.ProjectVector(c.Radius,0),t.ProjectVector(0,c.Radius),start,sweep),closed,style);
    }
    private void Curve(Conic curve,bool closed,Style style)
    {
        var points=new[] { curve.At(curve.Start),curve.At(curve.Start+curve.Sweep/2),curve.At(curve.Start+curve.Sweep) };
        if(points.Any(p=>!p.IsFinite)||!curve.Center.IsFinite) return;
        var anchors=new List<SnapAnchor> { new(curve.Center,SnapKind.Center) };
        if(!closed) anchors.AddRange([new(points[0],SnapKind.Endpoint),new(points[2],SnapKind.Endpoint),new(points[1],SnapKind.Midpoint)]);
        primitives.Add(new() { Kind=PrimitiveKind.Path,Points=points,Curve=curve,Closed=closed,SourceClosedBoundary=style.ClosedBoundary,Layer=style.Layer,Color=style.Color,LineweightMm=style.Weight,AncestorLayers=style.Ancestors,Bounds=curve.Bounds,Linear=false,Anchors=anchors.ToArray() });
    }
    private void Polyline((XYZ Point,double Bulge)[] vertices,bool closed,Transform3 t,Style style)
    {
        if(vertices.Length<2) return;
        if(closed)style=style with {ClosedBoundary=true};
        int count=closed?vertices.Length:vertices.Length-1;
        for(int i=0;i<count;i++)
        {
            var a=vertices[i]; var b=vertices[(i+1)%vertices.Length].Point;
            if(Math.Abs(a.Bulge)<1e-12) { Path([Point(t,a.Point),Point(t,b)],false,style); continue; }
            var start=new Vec2(a.Point.X,a.Point.Y); var end=new Vec2(b.X,b.Y); var d=end-start;
            var center=start+d/2+new Vec2(-d.Y,d.X)*((1-a.Bulge*a.Bulge)/(4*a.Bulge));
            double radius=Vec2.Distance(start,center),angle=Math.Atan2(start.Y-center.Y,start.X-center.X),sweep=4*Math.Atan(a.Bulge);
            var projected=t.Project(center.X,center.Y,a.Point.Z);
            Curve(new(projected,t.ProjectVector(radius,0),t.ProjectVector(0,radius),angle,sweep),false,style);
        }
    }
    private void Path(Vec2[] points,bool closed,Style style,bool linear=true,SnapAnchor[]? anchors=null)
    {
        if(points.Length<2 || points.Any(p=>!p.IsFinite)) return;
        if(anchors==null)
        {
            var list=new List<SnapAnchor>(); foreach(var p in points) list.Add(new(p,SnapKind.Endpoint));
            for(int i=1;i<points.Length;i++) list.Add(new((points[i-1]+points[i])/2,SnapKind.Midpoint));
            if(closed) list.Add(new((points[^1]+points[0])/2,SnapKind.Midpoint)); anchors=list.ToArray();
        }
        primitives.Add(new() { Kind=PrimitiveKind.Path,Points=points,Closed=closed,SourceClosedBoundary=style.ClosedBoundary,Layer=style.Layer,Color=style.Color,LineweightMm=style.Weight,AncestorLayers=style.Ancestors,Bounds=Box.From(points),Linear=linear,Anchors=anchors });
    }
    private void Text(string value,Transform3 t,double height,double width,Style style,DrawingText data)
    {
        if(string.IsNullOrWhiteSpace(value)||!double.IsFinite(height)||height<=0) return;
        var runs=CadTextParser.Parse(value,data.Font,data.Multiline,height,message=>warnings.Add(message));
        data=data with {RawValue=value,Runs=runs};
        var origin=t.Project(0,0); var x=t.ProjectVector(height*width,0)*((data.Mirror&2)!=0?-1:1);
        var y=t.ProjectVector(height*Math.Tan(data.Oblique),height)*((data.Mirror&4)!=0?-1:1);
        double estimate=runs.Sum(r=>r.Value.Length*r.Height*r.Width)*.8;
        var bounds=Box.From([origin-x*estimate-y*2,origin+x*estimate+y*2]);
        primitives.Add(new() { Kind=PrimitiveKind.Text,Points=[origin],Text=value,TextData=data,TextX=x,TextY=y,Layer=style.Layer,Color=style.Color,AncestorLayers=style.Ancestors,Bounds=bounds });
    }
}
