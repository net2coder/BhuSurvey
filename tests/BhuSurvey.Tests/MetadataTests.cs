using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects;
using ACadSharp.Tables;
using ACadSharp.Types.Units;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
using CSMath;
using System.Text.RegularExpressions;

namespace BhuSurvey.Tests;

public class MetadataTests
{
    private static DrawingScene RoundTrip(CadDocument doc,string extension=".dxf",bool binary=false,Func<string,string>? edit=null)
    {
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+extension);
        try
        {
            if(extension==".dwg") DwgWriter.Write(path,doc); else DxfWriter.Write(path,doc,binary);
            if(edit!=null) File.WriteAllText(path,edit(File.ReadAllText(path)));
            return CadFileLoader.Load(path);
        }
        finally { File.Delete(path); }
    }
    private static CadDocument Rectangle(int code)
    {
        var doc=new CadDocument(); doc.Header.InsUnits=(UnitsType)code; doc.ModelSpace.Units=(UnitsType)code;
        var poly=new LwPolyline {IsClosed=true};
        foreach(var (x,y) in new[] {(1000000d,2000000d),(1000010.5,2000000),(1000010.5,2000004),(1000000,2000004)}) poly.Vertices.Add(new(x,y));
        doc.Entities.Add(poly); return doc;
    }
    [Theory]
    [InlineData(2,12,false)] [InlineData(6,1000/25.4,false)] [InlineData(4,1/25.4,false)]
    [InlineData(2,12,true)] [InlineData(6,1000/25.4,true)] [InlineData(4,1/25.4,true)]
    public void ExplicitDxfUnitsConvertDistancesAndAreasWithoutChangingCoordinates(int code,double inches,bool binary)
    {
        var doc=Rectangle(code); doc.Header.LinearUnitPrecision=6;
        var scene=RoundTrip(doc,binary:binary); var settings=DrawingMeasurementSettings.Resolve(scene.Source.Units,null);
        Assert.True(settings.Confirmed); Assert.Equal(inches,settings.InchesPerUnit,12); Assert.Equal(1,settings.Calibration);
        Assert.Equal("6",scene.Source.HeaderValue("$LUPREC"));
        Assert.Equal(4,scene.Primitives.Length); var path=scene.Primitives[0]; Assert.Equal(new Vec2(1000000,2000000),path.Points[0]);
        var chain=new MeasurementChain(); chain.SetConversion(settings.InchesPerUnit,1); chain.Add(path.Points[0]); chain.Add(path.Points[1]);
        Assert.Equal(10.5*inches,chain.TotalInches,9);
        var boundary=new AreaDetector(scene,scene.Layers.Select(l=>l.Visible).ToArray()).Detect(new(1000005,2000002)).Boundary!;
        Assert.NotNull(boundary); Assert.Equal(42,boundary.SquareDrawingUnits,8);
        Assert.Equal(42*inches*inches,AreaUnits.SquareInches(boundary.SquareDrawingUnits,inches,1),7);
        var camera=new BhuSurvey.Core.Tools.Viewport {Width=500,Height=800}; camera.Fit(scene.Bounds); camera.Zoom(23,new(100,100));
        Assert.Equal(new Vec2(1000000,2000000),path.Points[0]); Assert.Equal(42,boundary.SquareDrawingUnits,8);
    }
    [Theory] [InlineData(2)] [InlineData(6)] [InlineData(4)]
    public void DwgUsesStoredUnits(int code)
    {
        var scene=RoundTrip(Rectangle(code),".dwg");
        Assert.Equal(code,scene.Source.Units.InsUnits); Assert.False(scene.Source.Units.RequiresConfirmation);
        Assert.Equal("DWG",scene.Source.Format);
        // The writer emits a Template section: presence is checked, not its constructor default.
        Assert.Equal("1",scene.Source.HeaderValue("$MEASUREMENT"));
    }
    [Fact] public void MissingDxfFieldsAreNotFilledWithReaderDefaults()
    {
        var scene=RoundTrip(Rectangle(0),edit:text=>Regex.Replace(text,@"(?m)^\s*9\r?\n\$(INSUNITS|LUPREC|MEASUREMENT)\r?\n[^\r\n]*\r?\n[^\r\n]*\r?\n",""));
        Assert.Null(scene.Source.HeaderValue("$INSUNITS")); Assert.Null(scene.Source.HeaderValue("$LUPREC")); Assert.Null(scene.Source.HeaderValue("$MEASUREMENT"));
        Assert.Null(scene.Source.Units.InsUnits); Assert.False(DrawingMeasurementSettings.Resolve(scene.Source.Units,null).Confirmed);
    }
    [Fact] public void ConflictingModelBlockUnitsNeedConfirmation()
    {
        var doc=Rectangle(2); doc.ModelSpace.Units=UnitsType.Meters;
        var source=RoundTrip(doc).Source; Assert.True(source.Units.RequiresConfirmation); Assert.Contains("model-space",source.Units.ConfirmationReason);
        Assert.False(DrawingMeasurementSettings.Resolve(source.Units,null).Confirmed);
    }
    [Fact] public void UnitlessAndInvalidAndDuplicateUnitsNeverGetInvented()
    {
        foreach(int? code in new int?[] {null,0,-1,999}) Assert.False(DrawingMeasurementSettings.Resolve(DrawingUnitDetection.Detect(code,0),null).Confirmed);
        var scene=RoundTrip(Rectangle(2),edit:text=>Regex.Replace(text,@"(?m)(^\s*9\r?\n\$INSUNITS\r?\n[^\r\n]*\r?\n[^\r\n]*\r?\n)","$1$1"));
        Assert.True(scene.Source.Units.RequiresConfirmation);
    }
    [Fact] public void SavedChoicesAndCalibrationAreIndependentOfSource()
    {
        var source=DrawingUnitDetection.Detect(6,6); var saved=new DrawingMeasurementSettings("kadi",7.92,.5,true,"User confirmed");
        Assert.Equal(saved,DrawingMeasurementSettings.Resolve(source,saved)); Assert.Equal(6,source.InsUnits);
        var automatic=DrawingMeasurementSettings.Resolve(source,null); Assert.Equal("m",automatic.Unit);
        Assert.Equal(.75,DrawingMeasurementSettings.Resolve(source,automatic with {Calibration=.75}).Calibration);
        Assert.False(DrawingMeasurementSettings.Resolve(DrawingUnitDetection.Detect(0,0),automatic).Confirmed);
    }
    [Fact] public void PlotDimensionAndAnnotationScalesAreRetainedButNeverAUnitConversion()
    {
        var doc=Rectangle(2); doc.Header.DimensionScaleFactor=50; doc.Header.DimensionLinearScaleFactor=1000; doc.Header.LineTypeScale=7;
        if(!doc.PaperSpace.Viewports.Any()) doc.PaperSpace.Entities.Add(new ACadSharp.Entities.Viewport {Width=297,Height=210,ViewHeight=210});
        var viewport=new ACadSharp.Entities.Viewport {Width=60,Height=40,ViewHeight=4000}; doc.PaperSpace.Entities.Add(viewport);
        var layout=doc.PaperSpace.Layout; layout.NumeratorScale=1; layout.DenominatorScale=250;
        doc.Scales.Add(new Scale {Name="Bhu 1:50",PaperUnits=1,DrawingUnits=50});
        var scene=RoundTrip(doc); var v=Assert.Single(scene.Source.Viewports,v=>v.Id==2); Assert.Equal(.01,v.PaperPerModelUnit);
        Assert.Contains(scene.Source.Layouts,l=>l.Values.Any(v=>v.Name=="DenominatorScale"&&v.Value=="250"));
        Assert.Contains(scene.Source.AnnotationScales,s=>s.Name=="Bhu 1:50"); Assert.Equal("7",scene.Source.HeaderValue("$LTSCALE"));
        Assert.Equal(12,DrawingMeasurementSettings.Resolve(scene.Source.Units,null).InchesPerUnit);
    }
    [Fact] public void BlockInsertionScaleIsAppliedExactlyOnce()
    {
        var doc=new CadDocument(); doc.Header.InsUnits=UnitsType.Feet;
        var block=new BlockRecord("metric component") {Units=UnitsType.Millimeters}; block.Entities.Add(new Line(XYZ.Zero,new XYZ(10,0,0)));
        doc.Entities.Add(new Insert(block) {InsertPoint=new XYZ(100,200,0),XScale=2,YScale=3,ZScale=1});
        var scene=RoundTrip(doc); Assert.Equal(20,Vec2.Distance(scene.Primitives[0].Points[0],scene.Primitives[0].Points[1]),9);
        Assert.Equal(new Vec2(100,200),scene.Primitives[0].Points[0]); Assert.Single(scene.Source.Insertions);
        Assert.False(scene.Source.Units.RequiresConfirmation); // Child-block units are intentionally independent.
    }
    [Fact] public void EveryInsUnitsCodeHasADistinctPositiveConversion()
    {
        for(int code=1;code<=24;code++) { var u=DrawingUnitDetection.FromCode(code); Assert.NotNull(u); Assert.True(double.IsFinite(u.InchesPerUnit)&&u.InchesPerUnit>0); }
        Assert.NotEqual(DrawingUnitDetection.FromCode(2)!.InchesPerUnit,DrawingUnitDetection.FromCode(21)!.InchesPerUnit);
        Assert.Equal(1200d/3937,DrawingUnitDetection.FromCode(21)!.InchesPerUnit*.0254,12);
        Assert.True(DrawingUnitDetection.Detect(6,6,4).RequiresConfirmation);
    }
    [Fact] public void AllStylesIncludingUnusedStylesAppearInFontAvailabilityAndShxIsExplicit()
    {
        var doc=Rectangle(2); doc.TextStyles.Add(new TextStyle("unused Hindi") {Filename="Kruti Dev 010.ttf"});
        doc.TextStyles.Add(new TextStyle("SHX") {Filename="romans.shx"});
        var scene=RoundTrip(doc); using var renderer=new SceneRenderer(scene);
        Assert.Contains(renderer.FontResolutions,r=>r.Reference.StyleName=="unused Hindi"&&r.Suppressed);
        Assert.Contains(renderer.FontResolutions,r=>r.Reference.FileName=="romans.shx"&&r.Suppressed&&r.Source.Contains("unsupported"));
    }
    [Fact] public void GeolocationAndAnnotationContextStayAssociatedWithTheirOwners()
    {
        var doc=Rectangle(1);
        var geo=new GeoData {HostBlock=doc.ModelSpace,CoordinateSystemDefinition="<Dictionary><ProjectedCoordinateSystem id=\"LOCAL-TEST\"/></Dictionary>",HorizontalUnits=UnitsType.Inches,HorizontalUnitScale=.0254,DesignPoint=new XYZ(10,20,0),ReferencePoint=new XYZ(500000,6000000,0)};
        doc.ModelSpace.CreateExtendedDictionary().Add("ACAD_GEOGRAPHICDATA",geo);
        var block=new BlockRecord("annotation"); block.Entities.Add(new TextEntity("esjk uke") {Style=new TextStyle("Legacy") {Filename="Kruti Dev 010.ttf"},Height=2});
        var insert=new Insert(block); doc.Entities.Add(insert);
        var scale=new Scale {Name="Bhu annotation 1:25",PaperUnits=1,DrawingUnits=25}; doc.Scales.Add(scale);
        var context=new BlockReferenceObjectContextData {Scale=scale};
        insert.CreateExtendedDictionary().Add("BHU_ANNOTATION_CONTEXT",context);
        var scene=new SceneBuilder().Build(doc); var g=Assert.Single(scene.Source.Geolocation);
        Assert.Contains(g.Values,v=>v.Name=="CoordinateSystemDefinition"&&v.Value.Contains("LOCAL-TEST"));
        Assert.Contains(g.Values,v=>v.Name=="HorizontalUnitScale"&&v.Value=="0.0254");
        var c=Assert.Single(scene.Source.AnnotativeObjects,o=>o.Handle==context.Handle);
        Assert.Equal(context.Owner!.Handle,c.OwnerHandle); Assert.Contains(c.Values,v=>v.Name=="ContextScale"&&v.Value==scale.Name);
        Assert.Equal(1,DrawingMeasurementSettings.Resolve(scene.Source.Units,null).InchesPerUnit);
    }
    [Fact] public void HeaderCommentsDoNotTurnValidUnitsIntoAmbiguity()
    {
        var scene=RoundTrip(Rectangle(6),edit:text=>Regex.Replace(text,@"(?m)(^\s*9\r?\n\$INSUNITS\r?\n[^\r\n]*\r?\n[^\r\n]*\r?\n)","${1}999\nOriginal metadata comment\n"));
        Assert.Equal(6,scene.Source.Units.InsUnits); Assert.False(scene.Source.Units.RequiresConfirmation);
    }
}
