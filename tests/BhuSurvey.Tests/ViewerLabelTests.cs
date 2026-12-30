using ACadSharp;
using ACadSharp.Entities;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
using CSMath;
using SkiaSharp;
using Viewport=BhuSurvey.Core.Tools.Viewport;

namespace BhuSurvey.Tests;

public sealed class ViewerLabelTests
{
    [Theory]
    [InlineData("211",true)]
    [InlineData("४२/१",true)]
    [InlineData("655X",true)]
    [InlineData("1-25",true)]
    [InlineData("10.25",false)]
    [InlineData("42 ft",false)]
    [InlineData("Survey 211",false)]
    [InlineData("211\n212",false)]
    public void OnlyShortStandaloneIdentifiersUsePlotStyling(string text,bool expected)
        =>Assert.Equal(expected,PlotTextLayout.IsPlotNumber(text));

    private static SceneRenderer Labels(double height=20,double rotation=0,int count=1)
    {
        var doc=new CadDocument();
        for(int i=0;i<count;i++) doc.Entities.Add(new TextEntity("211") {Height=height,Rotation=rotation,InsertPoint=new XYZ(100,100,0)});
        return new(new SceneBuilder().Build(doc));
    }
    [Fact] public void PlotSizingIsDensityIndependentAndNeverChangesSourceOrSearch()
    {
        using var renderer=Labels();var primitive=renderer.Scene.Primitives[0];
        var sourceBounds=renderer.VisibleBounds();var matches=renderer.TextSearch.Find("211",DrawingSearchMode.PlotNumber);
        var a=renderer.PlotLabels.WorldBox(0,100,1);var b=renderer.PlotLabels.WorldBox(0,300,3);
        Assert.Equal(a,b);Assert.Equal(sourceBounds.Center,a.Center);
        Assert.InRange(a.Height*100,6,10.5+1e-8);
        Assert.InRange(primitive.TextY.Length*100*renderer.PlotLabels.Scale(0,100,1),6,12);
        using var surface=SKSurface.Create(new SKImageInfo(400,400));
        var camera=new Viewport {Width=400,Height=400,Center=sourceBounds.Center};camera.Zoom(100,new(200,200));
        renderer.ViewerTextDensity=1;renderer.Draw(surface.Canvas,camera);
        Assert.Same(primitive,renderer.Scene.Primitives[0]);Assert.Equal(sourceBounds,renderer.VisibleBounds());
        Assert.Equal(matches,renderer.TextSearch.Find("211",DrawingSearchMode.PlotNumber));
    }
    [Fact] public void RotatedPlotNumbersShrinkAboutTheirOriginalCenter()
    {
        using var renderer=Labels(rotation:Math.PI/2);
        var source=renderer.VisibleBounds();var compact=renderer.PlotLabels.WorldBox(0,30,2);
        Assert.Equal(source.Center,compact.Center);Assert.True(compact.Height>compact.Width);
        Assert.Equal(source.Width/source.Height,compact.Width/compact.Height,8);
        Assert.Equal(0,renderer.PlotLabels.Scale(0,.01,2));
    }
    [Fact] public void EquivalentFeetAndMillimetreTextHasTheSameScreenSize()
    {
        using var feet=Labels(height:20);using var mm=Labels(height:20*304.8);
        var a=feet.PlotLabels.WorldBox(0,100,3);var b=mm.PlotLabels.WorldBox(0,100/304.8,3);
        Assert.Equal(a.Width*100,b.Width*100/304.8,7);
        Assert.Equal(a.Height*100,b.Height*100/304.8,7);
    }
    [Theory]
    [InlineData(1,0)]
    [InlineData(2,.35)]
    [InlineData(3,1.5707963267948966)]
    public void NearbyBoundaryCannotEraseAnOtherwiseReadablePlotNumber(double density,double rotation)
    {
        var doc=new CadDocument();
        doc.Entities.Add(new TextEntity("411") {Height=20,Rotation=rotation,InsertPoint=new XYZ(100,100,0)});
        using(var source=new SceneRenderer(new SceneBuilder().Build(doc)))
        {
            var center=source.VisibleBounds().Center;
            // An edge close to the source text used to force its compact height below
            // the visibility cutoff, even while other labels of the same size showed.
            doc.Entities.Add(new Line(new XYZ(center.X-40,center.Y+3,0),new XYZ(center.X+40,center.Y+3,0)));
        }
        // The surrounding map is larger than this viewport, as in a survey DWG.
        doc.Entities.Add(new Line(new XYZ(1000,1000,0),new XYZ(2000,1000,0)));
        using var renderer=new SceneRenderer(new SceneBuilder().Build(doc)) {ViewerTextDensity=(float)density};
        var originals=renderer.Scene.Primitives.ToArray();
        var match=Assert.Single(renderer.TextSearch.Find("411",DrawingSearchMode.PlotNumber));
        using var surface=SKSurface.Create(new SKImageInfo(600,600));
        using var cache=new NavigationCache();
        foreach(double zoom in new[]{1d,2d,4d,2d,1d})
        {
            var camera=new Viewport {Width=600,Height=600,Center=match.Bounds.Center};
            camera.Zoom(zoom*density,new(300,300));
            Assert.True(renderer.PlotLabels.Scale(0,camera.PixelsPerUnit,density)>0);
            renderer.Draw(surface.Canvas,camera);Assert.Equal(2,renderer.LastVisible);
            cache.Prime(renderer,camera);Assert.Equal(2,renderer.LastVisible);
            camera.Center+=new Vec2(1,1);cache.Draw(surface.Canvas,renderer,camera);
        }
        Assert.Equal(originals,renderer.Scene.Primitives);
        Assert.Equal(match,Assert.Single(renderer.TextSearch.Find("411",DrawingSearchMode.PlotNumber)));
    }
    [Fact] public void CompactStylingDoesNotHideReadableSmallSourceText()
    {
        using var renderer=Labels();
        double zoom=7/renderer.VisibleBounds().Height;
        var visible=renderer.PlotLabels.WorldBox(0,zoom,1);
        Assert.False(visible.IsEmpty);
        Assert.InRange(visible.Height*zoom,6-1e-8,7+1e-8);
        // Truly illegible source text still disappears at overview scale.
        Assert.True(renderer.PlotLabels.WorldBox(0,zoom/2,1).IsEmpty);
    }
    [Fact] public void CollisionSuppressionDoesNotRemoveSearchResultsOrAffectOrdinaryRendering()
    {
        using var renderer=Labels(count:2);using var surface=SKSurface.Create(new SKImageInfo(500,500));
        var camera=new Viewport {Width=500,Height=500,Center=renderer.VisibleBounds().Center};camera.Zoom(10,new(250,250));
        renderer.Draw(surface.Canvas,camera);Assert.Equal(2,renderer.LastVisible);
        renderer.ViewerTextDensity=1;renderer.Draw(surface.Canvas,camera);Assert.Equal(1,renderer.LastVisible);
        Assert.Equal(2,renderer.TextSearch.Find("211",DrawingSearchMode.PlotNumber).Length);
        renderer.ViewerTextDensity=0;renderer.Draw(surface.Canvas,camera);Assert.Equal(2,renderer.LastVisible);
    }
    private static AreaBoundary Boundary(Vec2[] outer,params Vec2[][] holes)
        =>new(123,[outer,..holes],Box.From(outer),holes.Length);
    [Fact] public void AreaLabelAvoidsPlotNumberAndStaysWithinLongNarrowPlot()
    {
        var boundary=Boundary([new(0,0),new(4,0),new(4,30),new(0,30)]);
        var layout=new InteriorAreaLabel(boundary,new(new(2,3),.01));
        var obstacle=new Box(1,13,3,17);
        var placed=layout.Place(3,3,.1,[obstacle],boundary.Bounds);
        Assert.NotNull(placed);Assert.False(placed.Value.Intersects(obstacle));
        Assert.InRange(placed.Value.Left,0,4);Assert.InRange(placed.Value.Right,0,4);
        Assert.Equal(123,boundary.SquareDrawingUnits);
    }
    [Fact] public void AreaRectanglesAvoidHolesAndConcaveNotches()
    {
        var boundary=Boundary([new(0,0),new(20,0),new(20,20),new(0,20)],
            new Vec2[] {new(8,8),new(12,8),new(12,12),new(8,12)});
        var placed=new InteriorAreaLabel(boundary,new(new(4,4),4)).Place(5,3,.2,[],boundary.Bounds);
        Assert.NotNull(placed);Assert.False(placed.Value.Intersects(new(8,8,12,12)));
        var concave=Boundary([new(0,0),new(10,0),new(10,3),new(3,3),new(3,10),new(0,10)]);
        var layout=new InteriorAreaLabel(concave,new(new(1,1),1));
        Assert.Null(layout.Place(5,5,.1,[],concave.Bounds));
        Assert.NotNull(layout.Place(2,2,.1,[],concave.Bounds));
    }
    [Fact] public void PlacementUsesLocalCoordinatesAndKeepsTextInTheVisiblePlot()
    {
        var shift=new Vec2(1e12,-1e12);
        var boundary=Boundary([shift,shift+new Vec2(100,0),shift+new Vec2(100,100),shift+new Vec2(0,100)]);
        var viewport=new Box(shift.X+42,shift.Y+42,shift.X+58,shift.Y+58);
        var placed=new InteriorAreaLabel(boundary,new(shift+new Vec2(10,10),10)).Place(10,5,.5,[],viewport);
        Assert.NotNull(placed);Assert.Equal(shift+new Vec2(50,50),placed.Value.Center);
    }
    [Fact] public void CaptionCompactionIsDisplayOnlyAndKeepsUnitAndRegionIdentity()
    {
        Assert.Equal(("37649.3","1 · ft²"),InteriorAreaLabel.Caption("1 · 37649.30125 ft²"));
        Assert.Equal(("1.23E-3","m²"),InteriorAreaLabel.Caption("0.001234 m²"));
        Assert.Equal(("100","ft²"),InteriorAreaLabel.Caption("100 ft²"));
    }
    [Fact] public void NavigationCacheRefreshesWhenViewerDensityChanges()
    {
        using var renderer=Labels();using var cache=new NavigationCache();
        var camera=new Viewport {Width=300,Height=300,Center=renderer.VisibleBounds().Center};
        cache.Prime(renderer,camera);int before=cache.RebuildCount;
        renderer.ViewerTextDensity=3;cache.Prime(renderer,camera);
        Assert.Equal(before+1,cache.RebuildCount);cache.Prime(renderer,camera);Assert.Equal(before+1,cache.RebuildCount);
    }
}
