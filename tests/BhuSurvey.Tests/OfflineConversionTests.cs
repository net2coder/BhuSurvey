using System.Text.Json;
using BhuSurvey.Core.Conversion;
using BhuSurvey.Parser;

namespace BhuSurvey.Tests;

public sealed class OfflineConversionTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "bhu-offline-tests-" + Guid.NewGuid().ToString("N"));
    private static string Fixture(string name) => Path.GetFullPath("../../../../../tests/Fixtures/OfflineConversion/" + name, AppContext.BaseDirectory);
    public OfflineConversionTests() => Directory.CreateDirectory(folder);
    public void Dispose() => Directory.Delete(folder, true);

    [Theory][InlineData("plan", 200)][InlineData("scan", 1190)][InlineData("multipage", 6)][InlineData("clip-nesting", 2)]
    [InlineData("precise-plan",236)][InlineData("precise-scan",1476)][InlineData("precise-multipage",6)]
    public void ActualPdfExtractionWritesGenuineFeetDwgAndPreservesGeometry(string name, int expected)
    {
        string input = Fixture("offline-" + name + ".dxf"), output = Path.Combine(folder, "drawing.partial");
        var report = JsonSerializer.Deserialize<ConversionReport>(File.ReadAllText(Fixture("offline-" + name + ".json")), new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(expected, report.Entities);
        var source = CadFileLoader.Load(input);
        OfflineDwgWriter.Write(input, output, expected, default);
        Assert.Equal("AC1015", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(output), 0, 6));
        var actual = ConvertedDrawingValidator.Load(output);
        Assert.Equal(2, actual.Source.Units.InsUnits); Assert.Equal(source.Primitives.Length, actual.Primitives.Length);
        for (int i = 0; i < source.Primitives.Length; i++)
        {
            var a = source.Primitives[i]; var b = actual.Primitives[i];
            Assert.Equal(a.Kind, b.Kind); Assert.Equal(a.Text, b.Text); Assert.Equal(a.Points.Length, b.Points.Length);
            for (int j = 0; j < a.Points.Length; j++) { Assert.Equal(a.Points[j].X, b.Points[j].X, 8); Assert.Equal(a.Points[j].Y, b.Points[j].Y, 8); }
            Assert.Equal(a.CubicControls,b.CubicControls);
        }
        Assert.DoesNotContain(actual.ReaderDiagnostics, d => d.Kind == Core.Scene.DiagnosticKind.ReaderError);
    }
    [Fact] public void ExistingOutputIsNeverDeletedByWriterFailure()
    {
        string output = Path.Combine(folder, "existing.dwg"); File.WriteAllText(output, "Keep original");
        Assert.Throws<IOException>(() => OfflineDwgWriter.Write(Fixture("offline-plan.dxf"), output, 200, default));
        Assert.Equal("Keep original", File.ReadAllText(output));
    }
    [Fact] public void CancellationPublishesNoDrawing()
    {
        using var cancel = new CancellationTokenSource(); cancel.Cancel(); string output = Path.Combine(folder, "cancelled.partial");
        Assert.Throws<OperationCanceledException>(() => OfflineDwgWriter.Write(Fixture("offline-plan.dxf"), output, 200, cancel.Token)); Assert.False(File.Exists(output));
    }
    [Fact] public void DuplicateNamesUseNumberedSuffixAndKeepBothDrawings()
    {
        string staged = Path.Combine(folder, ".new.partial");
        OfflineDwgWriter.Write(Fixture("offline-plan.dxf"), staged, 200, default);
        File.WriteAllText(Path.Combine(folder, "Survey.dwg"), "original"); File.WriteAllText(Path.Combine(folder, "survey (1).dwg"), "second");
        string saved = DrawingSaveStore.Commit(staged, folder, "Survey.pdf");
        Assert.Equal("Survey (2).dwg", Path.GetFileName(saved)); Assert.Equal("original", File.ReadAllText(Path.Combine(folder, "Survey.dwg")));
        Assert.NotEmpty(ConvertedDrawingValidator.Load(saved).Primitives);
    }
    [Theory][InlineData("../../map.pdf", "map")][InlineData("CON.dwg", "_CON")][InlineData("  Survey name.pdf  ", "Survey name")][InlineData("a:b?.dwg", "a_b_")][InlineData("...", "Drawing")]
    public void FilenamesStayInsideTheDrawingFolder(string input, string expected) => Assert.Equal(expected, DrawingSaveStore.SafeBaseName(input));
    [Fact] public void InvalidOrRenamedDxfCannotBeCommittedAsDwg()
    {
        string path = Path.Combine(folder, "invalid.partial"); File.Copy(Fixture("offline-plan.dxf"), path);
        Assert.Throws<IOException>(() => DrawingSaveStore.Commit(path, folder, "invalid")); Assert.False(File.Exists(Path.Combine(folder, "invalid.dwg")));
    }
    [Fact] public async Task ConcurrentCaseVariantSavesNeverOverwrite()
    {
        var files=Enumerable.Range(0,20).Select(i=>Path.Combine(folder,$".{i}.partial")).ToArray();
        for(int i=0;i<files.Length;i++) File.WriteAllText(files[i],"AC1015"+i);
        var saved=await Task.WhenAll(files.Select((path,i)=>Task.Run(()=>DrawingSaveStore.Commit(path,folder+Path.DirectorySeparatorChar,i%2==0?"Survey":"survey"))));
        Assert.Equal(20,saved.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        for(int i=0;i<saved.Length;i++) Assert.Equal("AC1015"+i,File.ReadAllText(saved[i]));
    }
}
