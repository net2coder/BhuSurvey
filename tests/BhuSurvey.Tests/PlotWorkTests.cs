using BhuSurvey.Core.Field;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;

namespace BhuSurvey.Tests;
public class PlotWorkTests
{
    static AreaBoundary Rect(double x=0,double y=0)=>new(100,[new Vec2[]{new(x,y),new(x+10,y),new(x+10,y+10),new(x,y+10)}],new(x,y,x+10,y+10));
    [Theory][InlineData(0)][InlineData(38)][InlineData(90)][InlineData(-90)]
    public void SharesConserveAreaAtLargeCoordinates(double angle)
    {
        var r=PlotWork.Partition(Rect(700000,2600000),[new("A",1),new("B",2),new("C",1)],angle);
        Assert.Equal(100,r.Parts.Sum(p=>p.Area),7); Assert.Equal(25,r.Parts[0].Area,7); Assert.Equal(50,r.Parts[1].Area,7);
        Assert.All(r.Parts.SelectMany(p=>p.Pieces).SelectMany(p=>p.Rings).SelectMany(r=>r),p=>Assert.InRange(p.X,700000,700010));
    }
    [Fact] public void HoleIsExcluded()
    {
        var r=Rect(); r=r with {SquareDrawingUnits=96,Rings=[r.Rings[0],[new(4,4),new(6,4),new(6,6),new(4,6)]],Holes=1};
        var split=PlotWork.Partition(r,[new("A",1),new("B",1)],0);
        Assert.Equal(48,split.Parts[0].Area,7); Assert.Equal(96,split.Parts.Sum(p=>p.Area),7);
    }
    [Theory][InlineData(false)][InlineData(true)]
    public void RequestedAreaStartsAtChosenSideInEitherWinding(bool reverse)
    {
        var b=Rect(700000,2600000); if(reverse) b=b with {Rings=[b.Rings[0].Reverse().ToArray()]};
        var split=PlotWork.TakeAreaFromSide(b,0,30);
        Assert.Equal(30,split.Parts[0].Area,7); Assert.Equal(70,split.Parts[1].Area,7);
        var piece=split.Parts[0].Pieces[0];
        Assert.Equal(reverse?2600007:2600000,piece.Bounds.Bottom,7);
        Assert.Equal(reverse?2600010:2600003,piece.Bounds.Top,7);
    }
    [Fact] public void UnsupportedConcaveSideIsExplicitlyRejected()
    {
        Vec2[] points=[new(0,0),new(10,0),new(10,2),new(2,2),new(2,8),new(10,8),new(10,10),new(0,10)];
        var b=AreaDetector.Manual(points).Boundary!;
        Assert.Throws<ArgumentException>(()=>PlotWork.TakeAreaFromSide(b,2,10));
        Assert.Throws<ArgumentException>(()=>PlotWork.TakeAreaFromSide(b,0,100));
        Assert.Equal(10,PlotWork.TakeAreaFromSide(b,0,10).Parts[0].Area,7);
    }
    [Fact] public void ConcaveCutCanProduceDisconnectedPieces()
    {
        Vec2[] points=[new(0,0),new(10,0),new(10,2),new(2,2),new(2,8),new(10,8),new(10,10),new(0,10)];
        var b=AreaDetector.Manual(points).Boundary!; var split=PlotWork.Partition(b,[new("A",1),new("B",1)],0);
        Assert.Equal(b.SquareDrawingUnits,split.Parts.Sum(p=>p.Area),7); Assert.True(split.Parts[1].Pieces.Length>1);
    }
    [Fact] public void CurveApproximationRequiresOptIn()
    {
        var b=Rect() with {HasCurves=true,SquareDrawingUnits=101};
        Assert.Throws<ArgumentException>(()=>PlotWork.Partition(b,[new("A",1),new("B",1)],0));
        var r=PlotWork.Partition(b,[new("A",1),new("B",1)],0,true); Assert.True(r.Approximate); Assert.Equal(101,r.SourceArea); Assert.Equal(100,r.OutlineArea);
    }
    [Theory][InlineData("A = 0\nB = 1")][InlineData("A = NaN\nB = 1")][InlineData("A = 1\na = 1")][InlineData("A = 1")]
    public void InvalidSharesRejected(string shares)=>Assert.Throws<ArgumentException>(()=>PlotWork.ParseShares(shares));
    [Fact] public void ReportEscapesMarkupAndSpreadsheetFormula()
    {
        var plot=new SavedPlot("id","hash","map.dwg","=1+2","<script>bad</script>",Rect(),12,2,"ft",DateTimeOffset.UtcNow);
        Assert.Contains("&lt;script&gt;",PlotWork.ReportHtml(plot)); Assert.DoesNotContain("<script>",PlotWork.ReportHtml(plot));
        Assert.Contains("\"'=1+2\"",PlotWork.ReportCsv(plot)); Assert.Contains(",400,",PlotWork.ReportCsv(plot));
    }
    [Fact] public void SavedPlotRoundTripsCoordinatesHolesAndAllocation()
    {
        string directory=Path.Combine(Path.GetTempPath(),"bhu-plots-"+Guid.NewGuid());
        try {
            var boundary=Rect(700000,2600000); var partition=PlotWork.TakeAreaFromSide(boundary,0,30);
            var plot=new SavedPlot("id","fingerprint","map.dwg","Plot 12","Original units",boundary,7.92,2,"kadi",DateTimeOffset.UtcNow,partition);
            var store=new PlotStore(directory); store.Put(plot); var restored=Assert.Single(store.Read());
            Assert.Equal(plot.Boundary.Rings[0],restored.Boundary.Rings[0]); Assert.Equal(plot.Calibration,restored.Calibration);
            Assert.Equal(30,restored.Partition!.Parts[0].Area,7); Assert.Equal(plot.SquareInches,restored.SquareInches);
            store.Put(plot with {Name="Renamed"}); Assert.Equal("Renamed",Assert.Single(store.Read()).Name); store.Delete("id"); Assert.Empty(store.Read());
        } finally { if(Directory.Exists(directory)) Directory.Delete(directory,true); }
    }
    [Theory]
    [InlineData("null")]
    [InlineData("[null]")]
    [InlineData("[{}]")]
    public void DamagedPlotLibraryIsNeverReplacedWithAnEmptyLibrary(string json)
    {
        string directory=Path.Combine(Path.GetTempPath(),"bhu-invalid-plots-"+Guid.NewGuid());
        Directory.CreateDirectory(directory); string path=Path.Combine(directory,"plots-v1.json"); File.WriteAllText(path,json);
        try
        {
            var store=new PlotStore(directory);
            var plot=new SavedPlot("id","hash","map.dwg","Plot 1","",Rect(),12,1,"ft",DateTimeOffset.UtcNow);
            Assert.Throws<InvalidDataException>(()=>store.Read());
            Assert.Throws<InvalidDataException>(()=>store.Put(plot));
            Assert.Throws<InvalidDataException>(()=>store.Delete("id"));
            Assert.Equal(json,File.ReadAllText(path));
        }
        finally { Directory.Delete(directory,true); }
    }
    [Fact]
    public void InvalidSavedGeometryAndUnitsLeaveThePreviousRecordIntact()
    {
        string directory=Path.Combine(Path.GetTempPath(),"bhu-invalid-plots-"+Guid.NewGuid());
        try
        {
            var store=new PlotStore(directory);
            var plot=new SavedPlot("id","hash","map.dwg","Plot 1","",Rect(),12,1,"ft",DateTimeOffset.UtcNow);
            store.Put(plot); string before=File.ReadAllText(Path.Combine(directory,"plots-v1.json"));
            SavedPlot[] invalid=[plot with {Calibration=0},plot with {InchesPerUnit=double.PositiveInfinity},
                plot with {Boundary=plot.Boundary with {Rings=[[new(0,0),new(double.NaN,1),new(1,0)]]}},
                plot with {Boundary=plot.Boundary with {Rings=[]}},plot with {Boundary=null!}];
            foreach(var record in invalid)
            {
                Assert.ThrowsAny<ArgumentException>(()=>store.Put(record));
                Assert.Equal(before,File.ReadAllText(Path.Combine(directory,"plots-v1.json")));
            }
            Assert.Single(store.Read());
        }
        finally { if(Directory.Exists(directory)) Directory.Delete(directory,true); }
    }
}
