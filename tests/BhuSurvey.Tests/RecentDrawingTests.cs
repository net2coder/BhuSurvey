using BhuSurvey.Core.Library;

namespace BhuSurvey.Tests;

public class RecentDrawingTests
{
    private static readonly DateTimeOffset Now=new(2026,12,10,12,0,0,TimeSpan.Zero);
    [Fact] public void ReopeningMovesToFrontWithoutDuplicatesAndUpdatesRenamedFile()
    {
        var library=new RecentDrawings(); var original=library.Open("provider:A","content://a","A.dwg",Now);
        library.Open("provider:B","content://b","B.dxf",Now.AddMinutes(1));
        var reopened=library.Open("provider:A","content://tree/a","Renamed.dwg",Now.AddMinutes(2));
        Assert.Equal(2,library.Items.Count); Assert.Equal(original.Id,reopened.Id); Assert.Equal("Renamed.dwg",library.Items[0].Name);
    }
    [Fact] public void SameFilenameInDifferentLocationsRemainsSeparate()
    {
        var library=new RecentDrawings(); library.Open("one","content://one","Plan.dwg",Now); library.Open("two","content://two","Plan.dwg",Now);
        Assert.Equal(2,RecentDrawings.Deserialize(library.Serialize()).Items.Count);
    }
    [Fact] public void RoundTripPreservesAccessTimeAndWorkspaceWithoutMarkingAsOpened()
    {
        var library=new RecentDrawings(); library.Open("a","content://a","A.dxf",Now);
        library.SaveWorkspace("a",new("hash",[10,20,3],[1,2,4,6],"{}",["Hidden"])); library.MarkUnavailable("a");
        var restored=RecentDrawings.Deserialize(library.Serialize()); var file=Assert.Single(restored.Items);
        Assert.Equal(Now,file.OpenedUtc); Assert.True(file.Unavailable); Assert.Equal(new double[]{10,20,3},file.Workspace!.Camera); Assert.Equal("Hidden",Assert.Single(file.Workspace.HiddenLayers));
        restored.Open("a","content://a","A.dxf",Now.AddDays(1)); Assert.False(restored.Items[0].Unavailable); Assert.NotNull(restored.Items[0].Workspace);
    }
    [Fact] public void InvalidHistoryAndWorkspaceFailSafely()
    {
        Assert.Empty(RecentDrawings.Deserialize("not json").Items);
        var library=new RecentDrawings(); library.Open("a","content://a","A.dxf",Now);
        library.SaveWorkspace("a",new("hash",[0,0,double.NaN],[],"{}",[])); Assert.Null(library.Items[0].Workspace);
        Assert.Throws<ArgumentException>(()=>library.Open("b","content://b","B.pdf",Now));
    }
    [Fact] public void RemovalOnlyRemovesTheChosenHistoryRecord()
    {
        var library=new RecentDrawings(); library.Open("a","content://a","A.dxf",Now); library.Open("b","content://b","B.dwg",Now);
        Assert.True(library.Remove("a")); Assert.False(library.Remove("a")); Assert.Equal("b",Assert.Single(library.Items).Identity);
    }
    [Fact] public void GrantedLocalAliasesShareHistoryButSameNameElsewhereDoesNot()
    {
        var library=new RecentDrawings(); library.Open("picker","content://picker/1","Plan.dwg",Now); library.SetSourcePath("picker","/storage/primary/Plan.dwg");
        library=RecentDrawings.Deserialize(library.Serialize());
        Assert.Equal("picker",library.ResolveIdentity("content://media/1","/storage/primary/Plan.dwg","media"));
        Assert.Equal("copy",library.ResolveIdentity("content://media/2","/storage/primary/Other/Plan.dwg","copy"));
        Assert.Equal("picker",library.ResolveIdentity("content://picker/1",null,"fallback"));
    }
}
