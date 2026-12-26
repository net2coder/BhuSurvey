using System.Text;
using System.Text.RegularExpressions;

namespace BhuSurvey.Parser;

public static class DrawingFileFormat
{
    // Providers sometimes supply an opaque numeric display name or the wrong extension.
    // Inspect bytes; never infer a format from a MIME type or an arbitrary path suffix.
    public static string Detect(string path)
    {
        using var stream=File.OpenRead(path); var buffer=new byte[8192]; int count=stream.Read(buffer);
        var bytes=buffer.AsSpan(0,count);
        if(count>=6&&bytes[0]=='A'&&bytes[1]=='C'&&bytes[2..6].ToArray().All(b=>b>='0'&&b<='9')) return ".dwg";
        if(bytes.StartsWith("AutoCAD Binary DXF\r\n\x1a\0"u8)) return ".dxf";
        string text=count>=2&&bytes[0]==255&&bytes[1]==254?Encoding.Unicode.GetString(bytes):
            count>=2&&bytes[0]==254&&bytes[1]==255?Encoding.BigEndianUnicode.GetString(bytes):Encoding.UTF8.GetString(bytes);
        text=text.TrimStart('\uFEFF',' ','\t','\r','\n');
        return Regex.IsMatch(text,@"\A(?:999\s*\r?\n[^\r\n]*\r?\n\s*)*0\s*\r?\n\s*SECTION\s*\r?\n\s*2\s*\r?\n",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)?".dxf":"";
    }
    public static string DisplayName(string name,string extension)
    {
        name=Core.Library.DocumentLocation.LeafName(name);
        return Path.GetExtension(name).Equals(extension,StringComparison.OrdinalIgnoreCase)?name:
            Path.GetExtension(name).ToLowerInvariant() is ".dwg" or ".dxf"?Path.ChangeExtension(name,extension):name+extension;
    }
}
