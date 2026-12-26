using ACadSharp;
using ACadSharp.IO;
using BhuSurvey.Core.Conversion;

namespace BhuSurvey.Parser;

/// <summary>Actual binary DWG writing, isolated from UI and destination policy.</summary>
public static class OfflineDwgWriter
{
    public static void Write(string dxfPath, string dwgPath, int expectedEntities, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (new FileInfo(dxfPath).Length > ConversionLimits.MaximumDxfBytes) throw new IOException("Extracted geometry exceeds the device memory limit.");
        CadDocument document;
        using (var reader = new DxfReader(dxfPath))
        {
            var errors = new List<string>();
            reader.OnNotification += (_, e) => { if (e.NotificationType.ToString() == "Error") errors.Add(e.Message); };
            document = reader.Read();
            if (errors.Count > 0) throw new IOException("The extracted drawing contains invalid CAD data.");
        }
        token.ThrowIfCancellationRequested();
        if (document.Entities.Count != expectedEntities || expectedEntities < 1) throw new IOException("Extraction did not preserve its reported entity count.");
        if ((int)document.Header.InsUnits != 2) throw new IOException("The extracted drawing does not declare feet.");
        // Minimal interchange DXF omits optional dictionaries. Binary DWG header
        // references need their standard objects even when no entity uses them.
        document.UpdateCollections(createDictionaries: true, createDefaults: true);
        document.Header.Version = ACadVersion.AC1015;
        bool complete = false, created = false;
        try
        {
            // The writer is synchronous. Cancellation after it returns prevents commit.
            using (var output = new FileStream(dwgPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                using var writer = new DwgWriter(output, document); writer.Write();
            }
            token.ThrowIfCancellationRequested();
            using var reopened = new DwgReader(dwgPath);
            var check = reopened.Read();
            ConversionGeometryVerifier.Verify(document,check,token);
            _ = ConvertedDrawingValidator.Load(dwgPath, token);
            complete = true;
        }
        finally { if (created && !complete && File.Exists(dwgPath)) File.Delete(dwgPath); }
    }
}
