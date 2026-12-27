using System.Text;
using System.Text.Json;
using BhuSurvey.Core.Field;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;
using BhuSurvey.Rendering;
using SkiaSharp;
using SkiaSharp.HarfBuzz;

namespace BhuSurvey.Tests;

public sealed class PlotReportTests
{
    private static readonly DrawingMeasurementSettings Feet=new("ft",12,1,true,"Test reference");
    private static AreaBoundary Polygon(params Vec2[] points)=>AreaDetector.Manual(points).Boundary!;
    private static AreaBoundary Rectangle(double x=0,double y=0,double w=100,double h=80)=>Polygon(new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h));
    private static PlotReport Report(AreaBoundary parent,AreaBoundary? part=null,DrawingMeasurementSettings? units=null,SourceDrawingMetadata? source=null)
        =>PlotReport.Create("Hanuman_Nagar.dwg","355",parent,part,units??Feet,source??new());
    private static DrawingScene Scene(params Primitive[] p)=>new(){Primitives=p,Layers=[new("Boundary",0)],Bounds=p.Aggregate(Box.Empty,(b,e)=>b.Union(e.Bounds)),Index=new(p.Select(e=>e.Bounds).ToArray())};
    private static Primitive Outline(AreaBoundary b)=>new(){Kind=PrimitiveKind.Path,Points=b.Rings[0],Closed=true,Bounds=b.Bounds};
    private static AreaBoundary Ellipse(double a,double b)
    {
        var curve=new Conic(new(0,0),new(a,0),new(0,b),0,Math.Tau);
        var scene=Scene(new Primitive {Kind=PrimitiveKind.Path,Points=[],Curve=curve,Linear=false,Bounds=curve.Bounds});
        return new AreaDetector(scene,[true]).Detect(new(0,0)).Boundary!;
    }
    [Fact] public void FullPlotUsesExactAreaPerimeterAndSafeMeaningfulName()
    {
        var r=Report(Rectangle());Assert.Equal(8000,r.OriginalArea);Assert.Equal(360,r.Original.Perimeter);Assert.Null(r.Portion);
        Assert.Equal("Hanuman_Nagar_Plot_355_Report.pdf",r.Filename);
        Assert.Equal(4,r.Original.Rings[0].Length);
    }
    [Fact] public void PartialPlotConservesAreaAndMaintainsOriginalCoordinates()
    {
        var p=Rectangle(0,0,25,80);var r=Report(Rectangle(),p);
        Assert.Equal(2000,r.SelectedArea);Assert.Equal(6000,r.RemainingArea);Assert.Equal(25,r.Percentage);
        Assert.Equal(210,r.Portion!.Perimeter);Assert.Equal(new Vec2(25,80),r.Portion.Rings[0][1].B);
        Assert.Equal("Hanuman_Nagar_Plot_355_Selected_Portion_Report.pdf",r.Filename);
    }
    [Theory]
    [InlineData(1,12,8000)]
    [InlineData(12,2,32000)]
    [InlineData(1000/25.4,1,86111.28333367777)]
    public void UnitAndCalibrationScalingIsAppliedExactlyOnce(double inches,double calibration,double expected)
        =>Assert.Equal(expected,Report(Rectangle(),units:new("source",inches,calibration,true)).OriginalArea,6);
    [Fact] public void RejectsUnconfirmedUnits()=>Assert.Throws<ArgumentException>(()=>Report(Rectangle(),units:new()));
    [Fact] public void RejectsOutsideOrCrossingPortion()
    {
        Assert.Throws<ArgumentException>(()=>Report(Rectangle(),Rectangle(90,0,20,20)));
        var concave=Polygon(new(0,0),new(100,0),new(100,20),new(20,20),new(20,100),new(0,100));
        Assert.Throws<ArgumentException>(()=>Report(concave,Polygon(new(10,10),new(90,10),new(10,90))));
    }
    [Fact] public void ConcaveAndHoleGeometryRemainsExact()
    {
        var outer=Rectangle();var hole=Rectangle(20,20,20,20);
        var ring=outer with {SquareDrawingUnits=7600,Rings=[outer.Rings[0],hole.Rings[0]],Holes=1};
        var report=Report(ring,Rectangle(0,0,10,80));
        Assert.Equal(440,report.Original.Perimeter);Assert.Equal(7600,report.OriginalArea);
        Assert.Throws<ArgumentException>(()=>Report(ring,Rectangle(10,10,40,40)));
    }
    [Fact] public void LargeCoordinatesDoNotLoseAreaPrecision()
    {
        var r=Report(Rectangle(1e9,-1e9),Rectangle(1e9,-1e9,25,80));
        Assert.Equal(8000,r.OriginalArea);Assert.Equal(2000,r.SelectedArea);Assert.Equal(360,r.Original.Perimeter);
    }
    [Fact] public void DrawingNorthIsUsedOnlyWhenItsBasisIsEstablished()
    {
        var geo=new SourceObject(1,"GEODATA","",[new("NorthDirection","1, 0"),new("UpDirection","0, 0, 1"),new("MeshFaces","0"),new("ReportNorthBasis","ModelSpace")],[]);
        var north=ReportNorth.From(new(){Geolocation=[geo]});
        Assert.True(north.Established);Assert.Equal(new(0,1),north.Orient(new(1,0)));
        Assert.False(ReportNorth.From(new(){Geolocation=[geo with {Values=geo.Values.Where(v=>v.Name!="ReportNorthBasis").ToArray()}]}).Established);
        Assert.False(ReportNorth.From(new()).Established);
    }
    [Fact] public void ConflictingNorthAndGeographicMeshesNeverBecomeInventedOrientation()
    {
        SourceObject Geo(string n,string faces)=>new(1,"GEODATA","",[new("NorthDirection",n),new("UpDirection","0, 0, 1"),new("MeshFaces",faces),new("ReportNorthBasis","ModelSpace")],[]);
        Assert.False(ReportNorth.From(new(){Geolocation=[Geo("0, 1","1")]}).Established);
        Assert.False(ReportNorth.From(new(){Geolocation=[Geo("0, 1","0"),Geo("1, 0","0")]}).Established);
    }
    [Fact] public void CircleAndEllipseUseAnalyticAreaAndCurveLengths()
    {
        var circle=Report(Ellipse(10,10));Assert.Equal(Math.PI*100,circle.OriginalArea,10);Assert.Equal(Math.Tau*10,circle.Original.Perimeter,10);
        var ellipse=Report(Ellipse(10,5));Assert.Equal(Math.PI*50,ellipse.OriginalArea,10);
        // Elliptic integral reference, not a chord-based or Ramanujan approximation.
        Assert.Equal(48.44224110273838,ellipse.Original.Perimeter,9);
        Assert.NotNull(circle.Original.Boundary.ExactRings);
    }
    [Fact] public void StraightPortionInsideCircleIsCertifiedAgainstArc()
    {
        Assert.NotNull(Report(Ellipse(10,10),Rectangle(-2,-2,4,4)).Portion);
        Assert.Throws<ArgumentException>(()=>Report(Ellipse(10,10),Rectangle(5,5,4,4)));
    }
    [Theory]
    [InlineData(0)]
    [InlineData(0.7853981633974483)]
    [InlineData(1.234)]
    public void EllipseLengthDoesNotAliasItsStartingParameter(double start)
    {
        var curve=new Conic(new(0,0),new(10,0),new(0,5),start,Math.Tau);
        var edge=new BoundaryEdge(curve.At(start),curve.At(start+Math.Tau),curve);
        Assert.Equal(48.44224110273838,edge.Length,9);
        Assert.Equal(edge.Length,edge.Directed(true).Length,10);
    }
    [Fact] public void CurvedPortionSharesTheExactParentArc()
    {
        var arc=new Conic(new(0,0),new(10,0),new(0,10),0,Math.PI);
        var scene=Scene(new(){Kind=PrimitiveKind.Path,Points=[],Curve=arc,Linear=false,Bounds=arc.Bounds},new(){Kind=PrimitiveKind.Path,Points=[new(-10,0),new(10,0)],Bounds=new(-10,0,10,0)});
        var half=new AreaDetector(scene,[true]).Detect(new(0,2)).Boundary!;
        var report=Report(Ellipse(10,10),half);
        Assert.Equal(Math.PI*50,report.SelectedArea,9);Assert.Equal(50,report.Percentage,9);
        Assert.Equal(Math.PI*10+20,report.Portion!.Perimeter,9);
    }
    [Fact] public void CurvedDataRoundTripsWithoutUsingDisplayChords()
    {
        var boundary=Ellipse(10,5);var copy=JsonSerializer.Deserialize<AreaBoundary>(JsonSerializer.Serialize(boundary))!;
        Assert.Equal(Report(boundary).Original.Perimeter,Report(copy).Original.Perimeter);
        Assert.Throws<ArgumentException>(()=>Report(boundary with {ExactRings=null}));
    }
    [Fact] public void SelfIntersectionOrMismatchedAreaIsRejected()
    {
        Assert.Throws<ArgumentException>(()=>Report(Rectangle() with {SquareDrawingUnits=5}));
        var b=Rectangle() with {Rings=[[new(0,0),new(100,80),new(0,80),new(100,0)]]};
        Assert.Throws<ArgumentException>(()=>Report(b));
    }
    [Fact] public void SubdivisionResolvesWholeOriginalWithoutCombiningAdjacentPlots()
    {
        var parent=Rectangle();var scene=Scene(Outline(parent),new(){Kind=PrimitiveKind.Path,Points=[new(25,0),new(25,80)],Bounds=new(25,0,25,80)});
        var face=new AreaDetector(scene,[true]).Detect(new(5,10)).Boundary!;
        var resolved=ReportSelection.Resolve(scene,face,[],false);
        Assert.Equal(8000,resolved.Parent.SquareDrawingUnits);Assert.Equal(2000,resolved.Portion!.SquareDrawingUnits);
    }
    [Fact] public void UnverifiableParentDoesNotProducePartialReport()
        =>Assert.Throws<ArgumentException>(()=>ReportSelection.Resolve(Scene(),Rectangle(),[],true));
    [Fact] public void SourceHolesAreNeverFilledWhenResolvingTheParent()
    {
        var scene=Scene(Outline(Rectangle()),Outline(Rectangle(20,20,20,20)));
        var selected=new AreaDetector(scene,[true]).Detect(new(10,10)).Boundary!;
        var resolved=ReportSelection.Resolve(scene,selected,[],false);
        Assert.Equal(7600,resolved.Parent.SquareDrawingUnits);Assert.Null(resolved.Portion);
        Assert.Equal(1,resolved.Parent.Holes);
    }
    [Fact] public void ParsedClosedPolylineKeepsParentIdentityAfterEdgeDecomposition()
    {
        var doc=new ACadSharp.CadDocument();var poly=new ACadSharp.Entities.LwPolyline {IsClosed=true};
        foreach(var p in Rectangle().Rings[0])poly.Vertices.Add(new(p.X,p.Y));doc.Entities.Add(poly);
        doc.Entities.Add(new ACadSharp.Entities.Line(new CSMath.XYZ(25,0,0),new CSMath.XYZ(25,80,0)));
        var scene=new BhuSurvey.Parser.SceneBuilder().Build(doc);
        var selected=new AreaDetector(scene,scene.Layers.Select(l=>l.Visible).ToArray()).Detect(new(5,5)).Boundary!;
        var result=ReportSelection.Resolve(scene,selected,[],false);
        Assert.Equal(8000,result.Parent.SquareDrawingUnits);Assert.Equal(2000,result.Portion!.SquareDrawingUnits);
        Assert.Equal(4,scene.Primitives.Count(p=>p.SourceClosedBoundary));
    }
    [Fact] public void ConflictingRecordedParentsRequireAnExplicitChoice()
    {
        Assert.Throws<ArgumentException>(()=>ReportSelection.Resolve(Scene(),Rectangle(10,10,10,10),[Rectangle(),Rectangle(0,0,80,100)],true));
    }
    private static SavedPlot Saved(string id,AreaBoundary boundary,string? parent=null)=>new SavedPlot(id,"drawing","map.dwg",id,"",boundary,12,1,"ft",DateTimeOffset.Now){ParentId=parent};
    [Fact] public void NestedAllocationKeepsTheRootPlotAndTheCurrentlySelectedPiece()
    {
        var original=Saved("355",Rectangle());var allocation=Saved("Anita",Rectangle(0,0,25,80),original.Id);var part=Rectangle(0,0,10,80);
        var result=ReportSelection.ResolveSaved(allocation,part,[original,allocation]);
        Assert.Equal("355",result.Name);Assert.Equal(8000,result.Parent.SquareDrawingUnits);Assert.Equal(800,result.Portion!.SquareDrawingUnits);
        Assert.Equal(2000,ReportSelection.ResolveSaved(allocation,null,[original,allocation]).Portion!.SquareDrawingUnits);
    }
    [Fact] public void BrokenOrApproximateAllocationHistoryCannotCreateAnExactReport()
    {
        var original=Saved("355",Rectangle());var allocation=Saved("Anita",Rectangle(0,0,25,80),original.Id);
        Assert.Throws<ArgumentException>(()=>ReportSelection.ResolveSaved(allocation,null,[]));
        Assert.Throws<ArgumentException>(()=>ReportSelection.ResolveSaved(allocation,null,[original with {ApproximateBoundary=true}]));
        Assert.Throws<ArgumentException>(()=>ReportSelection.ResolveSaved(allocation,null,[original with {ParentId=allocation.Id},allocation]));
        Assert.Throws<ArgumentException>(()=>ReportSelection.ResolveSaved(allocation with {ParentId=null,Notes="Allocated from old plot"},null,[]));
    }
    [Fact] public void NumerousSidesAreAllPaginatedAndMeasured()
    {
        const int count=180;const double radius=100;
        var polygon=Polygon(Enumerable.Range(0,count).Select(i=>new Vec2(radius*Math.Cos(i*Math.Tau/count),radius*Math.Sin(i*Math.Tau/count))).ToArray());
        var report=Report(polygon);
        Assert.Equal(count*radius*radius*Math.Sin(Math.Tau/count)/2,report.OriginalArea,8);
        Assert.Equal(count*2*radius*Math.Sin(Math.PI/count),report.Original.Perimeter,8);
        Assert.Equal(10,PlotReportPdf.PageCount(report));
        using var font=SKTypeface.FromFile(Path.Combine(AppContext.BaseDirectory,"../../../../../src/BhuSurvey.Android/Assets/NotoSansDevanagari.ttf"));
        using var output=new MemoryStream();PlotReportPdf.Write(output,report,font);
        Assert.True(output.Length>1000);
    }
    [Fact] public void ReportSnapshotSurvivesSelectionChangesWithoutMutatingTheSource()
    {
        var original=Rectangle();var first=Report(original,Rectangle(0,0,25,80));var second=Report(original,Rectangle(0,0,50,80));
        original.Rings[0][0]=new(-10,-10);
        Assert.Equal(2000,first.SelectedArea);Assert.Equal(4000,second.SelectedArea);Assert.Equal(new(0,0),first.Original.Rings[0][0].A);
    }
    [Fact] public void CancelledReportStopsBeforeWork()=>Assert.Throws<OperationCanceledException>(()=>PlotReport.Create("D.dwg","",Rectangle(),null,Feet,new(),token:new(true)));
    [Theory]
    [InlineData(4,1)]
    [InlineData(16,1)]
    [InlineData(17,2)]
    [InlineData(35,2)]
    [InlineData(36,3)]
    public void SurveyFormKeepsOrdinaryPlotsOnOnePageAndRetainsDenseDimensions(int sides,int pages)
    {
        var report=Report(Polygon(Enumerable.Range(0,sides).Select(i=>new Vec2(100*Math.Cos(i*Math.Tau/sides),100*Math.Sin(i*Math.Tau/sides))).ToArray()));
        Assert.Equal(pages,PlotReportPdf.PageCount(report));
    }
    [Fact] public void HindiFormFontShapesRequiredLabelsWithoutMissingGlyphs()
    {
        using var face=SKTypeface.FromFile(Path.Combine(AppContext.BaseDirectory,"../../../../../src/BhuSurvey.Android/Assets/NotoSansDevanagari.ttf"));
        using var font=new SKFont(face,12);using var shaper=new SKShaper(face);
        var shaped=shaper.Shape("जमीन मापी प्रतिवेदन चयनित क्षेत्रफल हस्ताक्षर खेसरा अमीन 2,400 वर्ग फीट",font);
        Assert.All(shaped.Codepoints,glyph=>Assert.NotEqual(0u,glyph));
        Assert.True(shaped.Width>0);
    }
    [Fact] public void FormDetailsNeverChangeCalculatedAreasOrInventMissingFields()
    {
        var original=Report(Rectangle(0,0,100,60),Rectangle(0,0,40,60));
        Assert.Equal("",original.Details.Raiyat);
        var updated=original with {Details=new(){Mauza="रामपुर",Raiyat="राम कुमार",RecordedArea="9.5"}};
        Assert.Same(original.Original,updated.Original);Assert.Same(original.Portion,updated.Portion);
        Assert.Equal(6000,updated.OriginalArea);Assert.Equal(2400,updated.SelectedArea);Assert.Equal(3600,updated.RemainingArea);
        Assert.Equal("",original.Details.Mauza);
    }
    [Fact] public void FormRejectsOverflowInsteadOfSilentlyTruncatingEnteredNames()
    {
        using var face=SKTypeface.FromFile(Path.Combine(AppContext.BaseDirectory,"../../../../../src/BhuSurvey.Android/Assets/NotoSansDevanagari.ttf"));
        using var output=new MemoryStream();var report=Report(Rectangle()) with {Details=new(){Raiyat=new string('W',300)}};
        Assert.Throws<ArgumentException>(()=>PlotReportPdf.Write(output,report,face));Assert.Equal(0,output.Length);
    }
    private sealed class PrintPipe(bool fail=false):Stream
    {
        public MemoryStream Bytes {get;}=new();
        public override bool CanRead=>false;public override bool CanSeek=>false;public override bool CanWrite=>true;
        public override long Length=>throw new NotSupportedException();
        public override long Position {get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
        public override void Flush(){}
        public override int Read(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
        public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();
        public override void SetLength(long value)=>throw new NotSupportedException();
        public override void Write(byte[] buffer,int offset,int count) {if(fail)throw new IOException("Printer disconnected");Bytes.Write(buffer,offset,count);}
        protected override void Dispose(bool disposing){if(disposing)Bytes.Dispose();base.Dispose(disposing);}
    }
    [Fact] public void PrintOutputSupportsNonSeekableDestinationsAndReportsDisconnection()
    {
        using var font=SKTypeface.FromFile(Path.Combine(AppContext.BaseDirectory,"../../../../../src/BhuSurvey.Android/Assets/NotoSansDevanagari.ttf"));
        var report=Report(Rectangle());
        using var pipe=new PrintPipe();PlotReportPdf.Write(pipe,report,font);
        Assert.StartsWith("%PDF-",Encoding.Latin1.GetString(pipe.Bytes.ToArray()));
        using var disconnected=new PrintPipe(true);
        Assert.Throws<IOException>(()=>PlotReportPdf.Write(disconnected,report,font));
    }
    [Fact] public void CancellationDuringPageGenerationReleasesNativeResources()
    {
        using var font=SKTypeface.FromFile(Path.Combine(AppContext.BaseDirectory,"../../../../../src/BhuSurvey.Android/Assets/NotoSansDevanagari.ttf"));
        using var output=new MemoryStream();using var cancel=new CancellationTokenSource();
        Assert.Throws<OperationCanceledException>(()=>PlotReportPdf.Write(output,Report(Rectangle()),font,cancel.Token,i=>{cancel.Cancel();return true;}));
        Assert.Equal(0,output.Length);
    }
    [Fact] public void PdfIsRealVectorDocumentAndSupportsPageRanges()
    {
        var report=Report(Rectangle(),Rectangle(0,0,25,80));
        using var font=SKTypeface.FromFile(Path.Combine(AppContext.BaseDirectory,"../../../../../src/BhuSurvey.Android/Assets/NotoSansDevanagari.ttf"));
        using var output=new MemoryStream();PlotReportPdf.Write(output,report,font);
        var pdf=Encoding.Latin1.GetString(output.ToArray());
        Assert.StartsWith("%PDF-",pdf);Assert.Contains("%%EOF",pdf);Assert.DoesNotContain("/Subtype /Image",pdf);
        Assert.Equal(1,PlotReportPdf.PageCount(report));
        using var subset=new MemoryStream();var many=Report(Polygon(Enumerable.Range(0,36).Select(i=>new Vec2(100*Math.Cos(i*Math.Tau/36),100*Math.Sin(i*Math.Tau/36))).ToArray()));
        PlotReportPdf.Write(subset,many,font,includePage:i=>i==1);
        Assert.Contains("%PDF-",Encoding.Latin1.GetString(subset.ToArray()));
        string? directory=Environment.GetEnvironmentVariable("BHUSURVEY_REPORT_AUDIT");
        if(directory!=null)
        {
            Directory.CreateDirectory(directory);File.WriteAllBytes(Path.Combine(directory,"selected-portion.pdf"),output.ToArray());
            File.WriteAllBytes(Path.Combine(directory,"print-page-2.pdf"),subset.ToArray());
            foreach(var (name,sample) in new[]{("full-plot",Report(Rectangle())),("curved-plot",Report(Ellipse(10,5))),("concave-plot",Report(Polygon(new(0,0),new(100,0),new(100,20),new(35,20),new(35,85),new(0,85))))})
            {using var file=File.Create(Path.Combine(directory,name+".pdf"));PlotReportPdf.Write(file,sample,font);}
            var reference=Report(Rectangle(0,0,100,60),Rectangle(0,0,40,60)) with {PlotNumber="505"};
            using(var file=File.Create(Path.Combine(directory,"single-page-reference.pdf")))PlotReportPdf.Write(file,reference,font);
            var filled=reference with {Details=new(){Mauza="रामपुर",Raiyat="राम कुमार",Father="श्याम कुमार",Khata="125",Jamabandi="32",ReportNumber="DEMO-001",Surveyor="उदाहरण",NorthNeighbor="सड़क",SouthNeighbor="खेसरा 506"}};
            using(var file=File.Create(Path.Combine(directory,"filled-hindi-form.pdf")))PlotReportPdf.Write(file,filled,font);
            using(var file=File.Create(Path.Combine(directory,"bilingual-fields.pdf")))PlotReportPdf.Write(file,filled with {DrawingName="श्रीरामपुर_खेसरा.dwg",Details=filled.Details with {Mauza="Village श्रीरामपुर"}},font);
            using(var file=File.Create(Path.Combine(directory,"dense-plot.pdf")))PlotReportPdf.Write(file,many,font);
        }
    }
}
