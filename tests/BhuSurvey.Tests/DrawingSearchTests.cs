using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.Tables;
using BhuSurvey.Core.Scene;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
using CSMath;

namespace BhuSurvey.Tests;

public class DrawingSearchTests
{
    private static SceneRenderer Renderer(params string[] labels)
    {
        var doc=new CadDocument(); foreach(string text in labels) doc.Entities.Add(new MText(text) { Height=2 });
        return new(new SceneBuilder().Build(doc));
    }
    [Theory]
    [InlineData("42",3)] [InlineData("खेसरा ४२",3)] [InlineData("42/1",2)]
    [InlineData("४२ / १",2)] [InlineData("42A",1)] [InlineData("42.5",1)] [InlineData("142",1)]
    [InlineData("",0)] [InlineData("42 142",0)]
    public void NumberLookupDoesNotConfusePrefixesOrSubplots(string query,int expected)
    {
        using var renderer=Renderer("42","Plot ४२","42","142","42 / 1","४२/१","42A","42.5","abc42","42ft");
        Assert.Equal(expected,renderer.TextSearch.Find(query,DrawingSearchMode.PlotNumber).Length);
    }
    [Fact] public void FormattingNumbersAreNotIndexedAndLegacyTextIsNeverConverted()
    {
        using var renderer=Renderer(@"{\H42;\fKruti Dev 010;esjk uke 18}\P{\C142;tail}");
        Assert.Empty(renderer.TextSearch.Find("42",DrawingSearchMode.PlotNumber));
        Assert.Empty(renderer.TextSearch.Find("142",DrawingSearchMode.PlotNumber));
        var match=Assert.Single(renderer.TextSearch.Find("18",DrawingSearchMode.PlotNumber));
        Assert.Equal("esjk uke 18\ntail",match.Text); Assert.Contains(@"\H42;",match.Primitive.TextData!.RawValue);
        Assert.Single(renderer.TextSearch.Find("esjk uke",DrawingSearchMode.Annotation));
    }
    [Fact] public void NestedInsertInstancesHaveSeparateLocationsAndVisibilityFollowsParentLayers()
    {
        var doc=new CadDocument(); var inner=new BlockRecord("inner"); inner.Entities.Add(new TextEntity("42") {Height=2});
        var outer=new BlockRecord("outer"); outer.Entities.Add(new Insert(inner) {XScale=2,YScale=2});
        doc.Entities.Add(new Insert(outer) {InsertPoint=new XYZ(10,20,0)});
        doc.Entities.Add(new Insert(outer) {InsertPoint=new XYZ(100,200,0),Layer=new Layer("hidden") {IsOn=false}});
        using var renderer=new SceneRenderer(new SceneBuilder().Build(doc));
        var matches=renderer.TextSearch.Find("42",DrawingSearchMode.PlotNumber);
        Assert.Equal(2,matches.Length); Assert.NotEqual(matches[0].Id,matches[1].Id); Assert.NotEqual(matches[0].Bounds.Center,matches[1].Bounds.Center);
        Assert.Single(renderer.TextSearch.Find("42",DrawingSearchMode.PlotNumber,renderer.Scene.IsVisible));
        renderer.Scene.Layers.Single(l=>l.Name=="hidden").Visible=true;
        Assert.Equal(2,renderer.TextSearch.Find("42",DrawingSearchMode.PlotNumber,renderer.Scene.IsVisible).Length);
    }
    [Fact] public void AttributesAndConstantDefinitionsAreSearchable()
    {
        var doc=new CadDocument(); var block=new BlockRecord("attributes"); block.Entities.Add(new AttributeDefinition {Tag="plot",Value="42",Flags=(AttributeFlags)2});
        var insert=new Insert(block); insert.Attributes.Clear(); insert.Attributes.Add(new AttributeEntity {Tag="khesra",Value="126"}); doc.Entities.Add(insert);
        using var renderer=new SceneRenderer(new SceneBuilder().Build(doc));
        Assert.Equal("ATTDEF",Assert.Single(renderer.TextSearch.Find("42",DrawingSearchMode.PlotNumber)).Primitive.TextData!.EntityType);
        Assert.Equal("ATTRIB",Assert.Single(renderer.TextSearch.Find("126",DrawingSearchMode.PlotNumber)).Primitive.TextData!.EntityType);
    }
    [Fact] public void SearchDoesNotTruncateResultsToOnePage()
    {
        using var renderer=Renderer(Enumerable.Repeat("42",120).ToArray());
        Assert.Equal(120,renderer.TextSearch.Find("42",DrawingSearchMode.PlotNumber).Length);
    }
}
