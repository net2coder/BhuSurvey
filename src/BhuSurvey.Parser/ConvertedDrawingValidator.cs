using BhuSurvey.Core.Conversion;
using BhuSurvey.Core.Scene;

namespace BhuSurvey.Parser;

public static class ConvertedDrawingValidator
{
    public static DrawingScene Load(string path, CancellationToken token = default)
    {
        DrawingSaveStore.CheckDwgHeader(path);
        var scene = CadFileLoader.Load(path, token);
        if (scene.Primitives.Length == 0 || scene.Source.Units.InsUnits != 2 || scene.Source.Units.RequiresConfirmation)
            throw new IOException("The converted drawing has no supported geometry or does not declare feet. No drawing was saved.");
        if (scene.ReaderDiagnostics.Any(d => d.Kind == DiagnosticKind.ReaderError))
            throw new IOException("The converted DWG contains reader errors. No drawing was saved.");
        return scene;
    }
}
