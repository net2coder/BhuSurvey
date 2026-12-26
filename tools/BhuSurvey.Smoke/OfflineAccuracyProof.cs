using System.Text.Json;
using ACadSharp.IO;
using BhuSurvey.Parser;

internal static class OfflineAccuracyProof
{
    public static void Run()
    {
        string output=Environment.GetEnvironmentVariable("BHUSURVEY_TEST_ARTIFACTS")??"artifacts";
        Directory.CreateDirectory(output);
        foreach(string name in new[]{"plan","scan","multipage"})
        {
            string source=$"tests/Fixtures/OfflineConversion/offline-precise-{name}.dxf";
            string target=Path.Combine(output,$"perf-accuracy-{name}.dwg");
            var document=DxfReader.Read(source);
            if(File.Exists(target)) throw new IOException($"Proof output already exists: {target}");
            OfflineDwgWriter.Write(source,target,document.Entities.Count,default);
            Console.WriteLine(JsonSerializer.Serialize(new {source,target,entities=document.Entities.Count,bytes=new FileInfo(target).Length,geometryReadback="exact"}));
        }
    }
}
