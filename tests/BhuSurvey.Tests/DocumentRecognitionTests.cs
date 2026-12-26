using System.Text;
using BhuSurvey.Core.Library;
using BhuSurvey.Parser;

namespace BhuSurvey.Tests;

public class DocumentRecognitionTests
{
    [Theory]
    [InlineData("/sdcard/Download/Plan.dwg")]
    [InlineData("/storage/primary/Download/Plan.dwg")]
    [InlineData("/storage/self/primary/Download/Plan.dwg")]
    [InlineData("/storage/emulated/0//Download/./Plan.dwg")]
    public void SharedStorageAliasesHaveTheSameIdentity(string path)
    {
        Assert.Equal("/storage/emulated/0/Download/Plan.dwg",DocumentLocation.CanonicalPath(path));
        var library=new RecentDrawings(); library.Open("one","content://one","Plan.dwg",DateTimeOffset.UtcNow); library.SetSourcePath("one",path);
        Assert.Equal("one",library.ResolveIdentity("content://two","/storage/emulated/0/Download/Plan.dwg","two"));
        Assert.Equal("different",library.ResolveIdentity("content://three","/storage/emulated/0/Other/Plan.dwg","different"));
    }
    [Fact] public void LiteralPercentCaseUnicodeAndSecondaryStorageArePreserved()
    {
        Assert.Equal("/storage/emulated/0/नक्शा%20a.dwg",DocumentLocation.CanonicalPath("/sdcard/नक्शा%20a.dwg"));
        Assert.NotEqual(DocumentLocation.CanonicalPath("/sdcard/a.dwg"),DocumentLocation.CanonicalPath("/sdcard/A.dwg"));
        Assert.Equal("/storage/ABCD-1234/Plans/a.dwg",DocumentLocation.ExternalStoragePath("ABCD-1234:Plans/a.dwg"));
        Assert.Null(DocumentLocation.ExternalStoragePath("ABCD-1234:../a.dwg")); Assert.Null(DocumentLocation.CanonicalPath("/storage/a.dwg (deleted)"));
        Assert.Equal("Internal storage / Download/a.dwg",DocumentLocation.Display("/sdcard/Download/a.dwg","content://provider/1"));
    }
    [Fact] public void ReconnectKeepsWorkspaceAndIdOnlyForTheSameContent()
    {
        var library=new RecentDrawings(); var original=library.Open("one","content://one","Plan.dwg",DateTimeOffset.UtcNow);
        library.SetFingerprint("one","hash"); library.SaveWorkspace("one",new("hash",[1,2,3],[],"{}",[]));
        Assert.Null(library.Reconnect("one","wrong","content://wrong","different"));
        var reconnected=library.Reconnect("one","two","content://two","hash")!;
        Assert.Equal(original.Id,reconnected.Id); Assert.Equal(new double[]{1,2,3},reconnected.Workspace!.Camera); Assert.Single(library.Items); Assert.Null(library.Find("one"));
        Assert.Equal("two",RecentDrawings.Deserialize(library.Serialize()).Items[0].Identity);
    }
    [Fact] public void TemporaryLinksDoNotLoseEarlierAccessRoutes()
    {
        var library=new RecentDrawings(); library.Open("one","content://picker","Plan.dwg",DateTimeOffset.UtcNow);
        library.Open("one","content://openwith","Plan.dwg",DateTimeOffset.UtcNow);
        var restored=RecentDrawings.Deserialize(library.Serialize());
        Assert.Contains("content://picker",restored.Items[0].Locations); Assert.Equal("one",restored.ResolveIdentity("content://picker",null,"other"));
    }
    [Fact] public void OldAliasDuplicatesMergeWithoutMergingSeparateCopies()
    {
        var now=DateTimeOffset.UtcNow;
        var older=new RecentDrawing(Guid.NewGuid().ToString("N"),"old","content://old","Plan.dwg",now,SourcePath:"/sdcard/Plans/Plan.dwg");
        var newer=new RecentDrawing(Guid.NewGuid().ToString("N"),"new","content://new","Plan.dwg",now.AddMinutes(1),SourcePath:"/storage/emulated/0/Plans/Plan.dwg");
        var copy=new RecentDrawing(Guid.NewGuid().ToString("N"),"copy","content://copy","Plan.dwg",now,SourcePath:"/storage/emulated/0/Other/Plan.dwg");
        var restored=RecentDrawings.Deserialize(System.Text.Json.JsonSerializer.Serialize(new[]{older,newer,copy}));
        Assert.Equal(2,restored.Items.Count); Assert.Equal(newer.Id,restored.Items[0].Id);
        Assert.Contains("content://old",restored.Items[0].Locations); Assert.Contains("content://new",restored.Items[0].Locations);
        Assert.Equal("new",restored.ResolveIdentity("content://old",null,"wrong"));
    }
    [Theory]
    [InlineData("AC1032payload",".dwg")]
    [InlineData("AC1099payload",".dwg")]
    [InlineData("AutoCAD Binary DXF\r\n\u001a\0payload",".dxf")]
    [InlineData("999\nComment\n  0\nSECTION\n  2\nHEADER\n",".dxf")]
    [InlineData("%PDF-1.7","")]
    [InlineData("not a drawing SECTION","")]
    public void BytesIdentifyFormatEvenWithoutAValidExtension(string content,string expected)
    {
        string path=Path.GetTempFileName(); try { File.WriteAllText(path,content,new UTF8Encoding(false)); Assert.Equal(expected,DrawingFileFormat.Detect(path)); } finally { File.Delete(path); }
    }
    [Fact] public void OpaqueDxfStillExtractsSourceMetadata()
    {
        string source=Path.GetFullPath("../../../../../src/BhuSurvey.Android/Assets/Field-sketch.dxf",AppContext.BaseDirectory);
        var original=CadFileLoader.Load(source);
        string path=Path.GetTempFileName(); try { File.Copy(source,path,true); var scene=CadFileLoader.Load(path); Assert.NotEmpty(scene.Primitives); Assert.Equal("DXF (text)",scene.Source.Format); Assert.Equal(original.Source.HeaderValue("$INSUNITS"),scene.Source.HeaderValue("$INSUNITS")); Assert.Equal(original.Source.Header.Length,scene.Source.Header.Length); Assert.Equal(original.Source.Units.RequiresConfirmation,scene.Source.Units.RequiresConfirmation); } finally { File.Delete(path); }
        Assert.Equal("drawing.dwg",DrawingFileFormat.DisplayName("folder/drawing.dxf",".dwg"));
        Assert.Equal("123.dwg",DrawingFileFormat.DisplayName("123",".dwg"));
    }
}
