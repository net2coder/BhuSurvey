using System.Text;
using ACadSharp;
using ACadSharp.IO;
using BhuSurvey.Core.Scene;

namespace BhuSurvey.Parser;

public sealed class DrawingReadException(string message, Exception? inner = null) : Exception(message, inner);

public static class CadFileLoader
{
    private static readonly HashSet<string> DwgVersions = ["AC1014","AC1015","AC1018","AC1021","AC1024","AC1027","AC1032"];
    public static DrawingScene Load(string path, CancellationToken cancellationToken = default,string? rasterDirectory=null)
    {
        try
        {
            if(new FileInfo(path).Length<6) throw new DrawingReadException("This drawing is empty or incomplete. Try copying it again.");
            string extension=DrawingFileFormat.Detect(path);
            if(extension.Length==0) throw new DrawingReadException("This file does not contain a recognizable DWG or DXF drawing. Select the original CAD file with the system picker.");
            cancellationToken.ThrowIfCancellationRequested();
            if(extension==".dwg")
            {
                using var input=File.OpenRead(path); Span<byte> header=stackalloc byte[6];
                if(input.Read(header)!=6) throw new DrawingReadException("This drawing is empty or incomplete. Try copying it again.");
                string version=Encoding.ASCII.GetString(header);
                if(!DwgVersions.Contains(version)) throw new DrawingReadException($"This DWG version ({version}) is not supported by the bundled ACadSharp reader. Save a copy as AutoCAD R14–2018 DWG or DXF, then open it here.");
            }
            // Readers are deliberately local-file-only. ACadSharp does not resolve external references here.
            var notifications=new List<ReaderDiagnostic>();
            void OnNotification(object sender,ACadSharp.IO.NotificationEventArgs args)
            {
                string type=args.NotificationType.ToString();
                if(type is not ("None" or "Info" or "Progress")) notifications.Add(new(
                    type=="Error"?DiagnosticKind.ReaderError:args.Message.StartsWith("Entry not found")?DiagnosticKind.UnresolvedReference:
                    args.Message.Contains("UnknownNonGraphicalObject")?DiagnosticKind.UnsupportedMetadata:DiagnosticKind.ReaderWarning,args.Message));
            }
            CadDocument document; ImportEvidence evidence;
            if(extension==".dwg") { using var reader=new DwgReader(path); reader.Configuration.KeepUnknownNonGraphicalObjects=true; reader.Configuration.KeepUnknownEntities=true; reader.OnNotification+=OnNotification; document=reader.Read(); evidence=ImportEvidence.FromDwg(reader,document); }
            else { using var reader=new DxfReader(path); reader.Configuration.KeepUnknownNonGraphicalObjects=true; reader.Configuration.KeepUnknownEntities=true; reader.OnNotification+=OnNotification; document=reader.Read(); evidence=ImportEvidence.Read(path,cancellationToken,document.Header.CodePage,document.Header.Version); }
            cancellationToken.ThrowIfCancellationRequested();
            var scene=new SceneBuilder(cancellationToken,rasterDirectory).Build(document,evidence);
            scene.ReaderDiagnostics=notifications.Distinct().ToArray();
            scene.Warnings.AddRange(scene.ReaderDiagnostics.Select(n=>$"{n.Kind}: {n.Message}"));
            if(scene.Primitives.Length==0) scene.Warnings.Add("No supported model-space geometry was found. Paper-space layouts and 3D solids are not displayed.");
            return scene;
        }
        catch(OperationCanceledException) { throw; }
        catch(DrawingReadException) { throw; }
        catch(Exception e) when(e is not OutOfMemoryException)
        {
            throw new DrawingReadException("BhuSurvey could not read this drawing. It may be damaged, encrypted, or use a DWG feature this reader does not support. Try a fresh DXF or AutoCAD 2018 copy.",e);
        }
    }
}
