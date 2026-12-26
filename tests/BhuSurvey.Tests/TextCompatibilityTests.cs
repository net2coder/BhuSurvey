using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Tables;
using BhuSurvey.Core.Scene;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
using CSMath;
using SkiaSharp;

namespace BhuSurvey.Tests;

public class TextCompatibilityTests
{
    [Theory]
    [InlineData("Kruti Dev 010.ttf")]
    [InlineData("C:\\CAD Fonts\\Kruti_Dev_010.TTF")]
    [InlineData("krutidev-010-hindi-font-download.ttf")]
    [InlineData("K010.TTF")]
    public void BundledKrutiResolvesAliasesUsingTheRealFamily(string filename)
    {
        string path=Path.GetFullPath("../../../../../src/BhuSurvey.Android/Assets/KrutiDev010.ttf",AppContext.BaseDirectory);
        using var fonts=new DrawingFonts([new(path,"KrutiDev010.ttf",true)]);
        var reference=new FontReference("Standard",filename); var resolved=fonts.Resolve(reference);
        Assert.False(resolved.Resolution.Missing); Assert.Equal("Bundled",resolved.Resolution.Source); Assert.Equal("Kruti Dev 010",resolved.Face.FamilyName); Assert.Equal(reference,resolved.Resolution.Reference);
        Assert.True(fonts.Resolve(new("Other","Kruti Dev 011.ttf")).Resolution.Suppressed);
        Assert.True(fonts.Resolve(new("Other","DevLys010.ttf")).Resolution.Suppressed);
        Assert.NotEqual("Kruti Dev 010",fonts.Resolve(new("Kruti style name only","arial.ttf","Arial")).Face.FamilyName);
        using var legacy=new SKFont(resolved.Face,100); using var ordinary=new SKFont(SKTypeface.Default,100);
        using var hindiGlyph=legacy.GetGlyphPath(legacy.GetGlyphs("e")[0]); using var latinGlyph=ordinary.GetGlyphPath(ordinary.GetGlyphs("e")[0]);
        Assert.NotEqual(hindiGlyph.Bounds,latinGlyph.Bounds);
    }
    [Fact] public void MtextBracesFollowCadControlSemanticsAndEscapedBracesRemainGlyphs()
    {
        var font=new FontReference("Standard","Kruti Dev 010.ttf");
        Assert.Equal("losZk.k dk;kZy;]",string.Concat(CadTextParser.Parse("losZ{k.k dk;kZy;]",font,true).Select(r=>r.Value)));
        Assert.Equal("losZ{k.k",string.Concat(CadTextParser.Parse(@"losZ\{k.k",font,true).Select(r=>r.Value)));
    }
    private static TextStyle Legacy() => new("Hindi") {Filename="Kruti Dev 010.ttf"};
    [Fact] public void RawLegacyCodesAndStyleSurviveNestedBlocksAndAttributeInstances()
    {
        string raw=" esjk uke  10'6\" %%d ,-. é "; var font=Legacy();
        var inner=new BlockRecord("inner"); inner.Entities.Add(new TextEntity(raw) {Style=font,Height=2,WidthFactor=.75,ObliqueAngle=.1,Rotation=.25});
        var outer=new BlockRecord("outer"); outer.Entities.Add(new Insert(inner) {XScale=2,YScale=3,Rotation=.5});
        var doc=new CadDocument(); var insertion=new Insert(outer) {InsertPoint=new XYZ(20,30,0)}; doc.Entities.Add(insertion);
        var scene=new SceneBuilder().Build(doc); var p=Assert.Single(scene.Primitives); var data=p.TextData!;
        Assert.Equal(raw,p.Text); Assert.Equal(raw,data.RawValue); Assert.Equal("Kruti Dev 010.ttf",data.Font.FileName);
        Assert.Equal(.1,data.Oblique); Assert.Equal(.75,data.WidthFactor); Assert.Equal(20,p.Points[0].X); Assert.Equal(30,p.Points[0].Y);
        Assert.Contains(scene.TextReferences,t=>t.Block=="inner"&&t.RawValue==raw);
        Assert.Contains(data.Runs,r=>r.Value.Contains("°")); // CAD display escape, raw retained separately.
    }
    [Fact] public void ScopedInlineFontOverridesRestoreFontAndPreserveLegacyOrdering()
    {
        var font=new FontReference("English","arial.ttf","Arial");
        string raw=@"English {\fKruti Dev 010|b0|i0;esjk uke {\W0.75;abc}} tail\Pnext";
        var runs=CadTextParser.Parse(raw,font,true);
        Assert.Equal("English esjk uke abc tail\nnext",string.Concat(runs.Select(r=>r.Value)));
        Assert.Equal(font,runs[0].Font); Assert.True(runs[1].Font.IsLegacy); Assert.Equal(.75,runs[2].Width); Assert.Equal(font,runs[^1].Font);
    }
    [Fact] public void UnknownMtextFormattingIsReportedAndNeverDiscarded()
    {
        var notes=new List<string>(); var runs=CadTextParser.Parse(@"abc\Zprivate;xyz",new(),true,1,notes.Add);
        Assert.Single(notes); Assert.Equal(@"abc\Zprivate;xyz",string.Concat(runs.Select(r=>r.Value)));
    }
    [Fact] public void MissingLegacyFontNeverResolvesToUnicodeOrLatinSubstitute()
    {
        using var fonts=new DrawingFonts(); var source=new FontReference("Hindi","missing/Kruti_Dev_010.ttf","Kruti Dev 010");
        var result=fonts.Resolve(source); Assert.True(result.Resolution.Missing); Assert.True(result.Resolution.Suppressed); Assert.Equal(source,result.Resolution.Reference);
    }
    [Fact] public void RenamingOrdinaryFontToKrutiDoesNotSatisfyLegacyReference()
    {
        string barlow=Path.GetFullPath("../../../../../src/BhuSurvey.Android/Assets/Barlow-Regular.ttf",AppContext.BaseDirectory);
        using var fonts=new DrawingFonts([new(barlow,"Kruti Dev 010.ttf")]);
        Assert.True(fonts.Resolve(new("Hindi","Kruti Dev 010.ttf","Kruti Dev 010")).Resolution.Suppressed);
        Assert.False(fonts.Resolve(new("English","Barlow-Regular.ttf","Barlow")).Resolution.Missing);
    }
    [Fact] public void ConstantAttributeDefinitionsAndInsertedAttributeTextAreRendered()
    {
        var doc=new CadDocument(); var block=new BlockRecord("attributes");
        block.Entities.Add(new AttributeDefinition {Tag="constant",Value="esjk uke",Style=Legacy(),Flags=(AttributeFlags)2});
        var insert=new Insert(block); insert.Attributes.Clear(); insert.Attributes.Add(new AttributeEntity {Tag="label",Value="English 126",Style=new TextStyle("English") {Filename="arial.ttf"}}); doc.Entities.Add(insert);
        var scene=new SceneBuilder().Build(doc);
        Assert.Contains(scene.Primitives,p=>p.TextData?.EntityType=="ATTDEF"&&p.Text=="esjk uke");
        Assert.Contains(scene.Primitives,p=>p.TextData?.EntityType=="ATTRIB"&&p.Text=="English 126");
    }
    [Fact] public void FontMetricsDetermineRightJustificationAndObliqueBounds()
    {
        var doc=new CadDocument(); doc.Entities.Add(new TextEntity("IIII") {Height=10,AlignmentPoint=new XYZ(100,0,0),HorizontalAlignment=TextHorizontalAlignment.Right,ObliqueAngle=.2});
        var scene=new SceneBuilder().Build(doc); using var renderer=new SceneRenderer(scene); var bounds=renderer.VisibleBounds();
        Assert.True(bounds.Left<100); Assert.InRange(bounds.Right,99,105); Assert.InRange(bounds.Height,9,15);
    }
    [Fact] public void DimensionAndMLeaderTextRetainStyleReferences()
    {
        var doc=new CadDocument(); var font=Legacy();
        var dim=new DimensionAligned {FirstPoint=XYZ.Zero,SecondPoint=new XYZ(10,0,0),DefinitionPoint=new XYZ(10,4,0),Text="esjk uke",Style=new DimensionStyle("Hindi dimension") {Style=font}};
        doc.Entities.Add(dim);
        var leader=new MultiLeader(); leader.ContextData.HasTextContents=true; leader.ContextData.TextStyle=font; leader.ContextData.TextLabel="esjk uke"; leader.ContextData.TextHeight=2; leader.ContextData.TextNormal=XYZ.AxisZ;
        doc.Entities.Add(leader); var scene=new SceneBuilder().Build(doc);
        Assert.Contains(scene.Primitives,p=>p.TextData?.EntityType=="MULTILEADER"&&p.TextData.Font.IsLegacy&&p.Text=="esjk uke");
        Assert.Contains(scene.TextReferences,r=>r.EntityType=="DIMENSION"&&r.Style=="Hindi");
        Assert.Contains(scene.AnnotationStyles,s=>s.Kind=="DIMSTYLE"&&s.Font.IsLegacy);
        Assert.Contains(scene.Primitives.Where(p=>p.TextData!=null),p=>p.TextData!.Font.IsLegacy&&p.TextData.EntityType is "MTEXT" or "TEXT");
    }
    [Fact] public void MultilineAttributesUseTheirEmbeddedFontAndKeepBothRawRepresentations()
    {
        var doc=new CadDocument(); doc.Entities.Add(new AttributeEntity {Value="fallback",Tag="note",MText=new MText(@"esjk\Puke") {Style=Legacy(),Height=2}});
        var scene=new SceneBuilder().Build(doc); var p=Assert.Single(scene.Primitives);
        Assert.True(p.TextData!.Font.IsLegacy); Assert.Equal(@"esjk\Puke",p.TextData.RawValue);
        Assert.Contains(scene.TextReferences,r=>r.RawValue=="fallback"); Assert.Contains(scene.TextReferences,r=>r.RawValue==@"esjk\Puke");
    }
}
