using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Objects;
using BhuSurvey.Core.Scene;
using BhuSurvey.Parser;
using CSMath;
using System.Text.RegularExpressions;

namespace BhuSurvey.Tests;

public class ReaderCompatibilityTests
{
    [Fact] public void GenuinelyMissingDictionaryTargetIsStillReported()
    {
        string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".dxf");
        try
        {
            var doc=new CadDocument(); doc.Entities.Add(new Line(XYZ.Zero,new XYZ(10,0,0)));
            doc.RootDictionary.Add(new XRecord("BHU_MISSING_TARGET")); DxfWriter.Write(path,doc,false);
            string original=File.ReadAllText(path);
            string broken=Regex.Replace(original,@"(\r?\n\s*3\r?\nBHU_MISSING_TARGET\r?\n\s*35[0-9]\r?\n)[0-9A-Fa-f]+", "${1}ABCDEF");
            Assert.NotEqual(original,broken); File.WriteAllText(path,broken);
            var scene=CadFileLoader.Load(path);
            Assert.Single(scene.Primitives);
            Assert.Contains(scene.ReaderDiagnostics,d=>d.Kind==DiagnosticKind.UnresolvedReference&&d.Message.Contains("BHU_MISSING_TARGET"));
            Assert.DoesNotContain(scene.DictionaryEntries,d=>d.TargetHandle==0xABCDEF);
        }
        finally { File.Delete(path); }
    }
}
