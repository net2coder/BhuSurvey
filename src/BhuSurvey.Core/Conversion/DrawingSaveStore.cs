using System.Text;

namespace BhuSurvey.Core.Conversion;

public static class DrawingSaveStore
{
    private static readonly object CommitGate=new();
    public static string SafeBaseName(string name)
    {
        string leaf = name.Replace('\\', '/').Split('/').Last().Trim();
        if (leaf.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) || leaf.EndsWith(".dwg", StringComparison.OrdinalIgnoreCase)) leaf = leaf[..^4];
        var safe = new string(leaf.Select(c => char.IsControl(c) || "<>:\"/\\|?*".Contains(c) ? '_' : c).ToArray()).Trim().TrimEnd('.');
        if (safe.Length > 100) safe = safe[..100];
        while (Encoding.UTF8.GetByteCount(safe) > 180) safe = safe[..^1];
        if (safe.Length > 0 && char.IsHighSurrogate(safe[^1])) safe = safe[..^1];
        if (string.IsNullOrWhiteSpace(safe) || safe.All(c => c == '.')) safe = "Drawing";
        if (new[] {"CON","PRN","AUX","NUL","COM1","COM2","COM3","COM4","COM5","COM6","COM7","COM8","COM9","LPT1","LPT2","LPT3","LPT4","LPT5","LPT6","LPT7","LPT8","LPT9"}.Contains(safe.Split('.')[0], StringComparer.OrdinalIgnoreCase)) safe = "_" + safe;
        return safe;
    }
    public static void CheckDwgHeader(string path)
    {
        using var input = File.OpenRead(path); Span<byte> header = stackalloc byte[6];
        if (input.Read(header) != 6 || Encoding.ASCII.GetString(header) is not ("AC1014" or "AC1015" or "AC1018" or "AC1021" or "AC1024" or "AC1027" or "AC1032"))
            throw new IOException("The converter produced an unsupported or invalid DWG. No drawing was saved.");
    }
    // staging must already be verified by the real DWG reader. Move within the
    // same existing app folder is atomic; never overwrite, including case variants.
    public static string Commit(string staging, string existingDrawingFolder, string requestedName)
    {
        lock(CommitGate) return CommitLocked(staging,existingDrawingFolder,requestedName);
    }
    private static string CommitLocked(string staging, string existingDrawingFolder, string requestedName)
    {
        if (!Directory.Exists(existingDrawingFolder)) throw new DirectoryNotFoundException(existingDrawingFolder);
        CheckDwgHeader(staging);
        string root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(existingDrawingFolder));
        if (!string.Equals(Path.GetDirectoryName(Path.GetFullPath(staging)),root,OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal)) throw new ArgumentException("The staging file must be in the drawings folder.");
        string name = SafeBaseName(requestedName);
        var existing=new HashSet<string>(Directory.EnumerateFileSystemEntries(root).Select(p=>Path.GetFileName(p)),StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < 10000; i++)
        {
            string leaf = name + (i == 0 ? "" : $" ({i})") + ".dwg", target = Path.Combine(root, leaf);
            if (existing.Contains(leaf)) continue;
            try { File.Move(staging, target, false); return target; }
            catch (IOException) when (File.Exists(target)) { }
        }
        throw new IOException("There are too many drawings with this name. Choose a different name.");
    }
}
