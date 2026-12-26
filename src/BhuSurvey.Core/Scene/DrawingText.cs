namespace BhuSurvey.Core.Scene;

/// <summary>Original drawing references. Normalization is only for lookup; never rewrite these fields.</summary>
public sealed record FontReference(string StyleName="",string FileName="",string FamilyName="",string BigFont="",bool Bold=false,bool Italic=false)
{
    public string DisplayName => string.IsNullOrEmpty(FamilyName)?string.IsNullOrEmpty(FileName)?"Default":FileName:FamilyName;
    public bool IsLegacy => IsLegacyName(FileName)||IsLegacyName(FamilyName);
    public bool IsShx => FileName.EndsWith(".shx",StringComparison.OrdinalIgnoreCase)||!string.IsNullOrEmpty(BigFont);
    public static bool IsLegacyName(string name) { string n=Key(name); return n.Contains("krutidev")||n.Contains("devlys")||IsKruti010(name); }
    public static bool IsKruti010(string name) => Key(name) is "krutidev010" or "krutidev010regular" or "krutidev010hindifontdownload" or "kruti010" or "k010";
    public static string Key(string name)
    {
        name=name.Replace('\\','/').Split('/')[^1];
        if(name.EndsWith(".ttf",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".otf",StringComparison.OrdinalIgnoreCase)||name.EndsWith(".shx",StringComparison.OrdinalIgnoreCase)) name=name[..^4];
        return new string(name.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
    }
}
public sealed record TextRun(string Value,FontReference Font,double Height=1,double Width=1,double Tracking=1,double Oblique=0,uint? Color=null,bool Underline=false,bool Overline=false,bool Strike=false,int Alignment=0);
public sealed record DrawingText
{
    public string RawValue { get; init; }="";
    public ulong Handle { get; init; }
    public string EntityType { get; init; }="";
    public FontReference Font { get; init; }=new();
    public TextRun[] Runs { get; init; }=[];
    public bool Multiline { get; init; }
    public int Attachment { get; init; }
    public int Horizontal { get; init; }
    public int Vertical { get; init; }
    public double RectangleWidth { get; init; }
    public double LineSpacing { get; init; }=1;
    public bool ExactLineSpacing { get; init; }
    public double FitWidth { get; init; }
    public double Height { get; init; }
    public double WidthFactor { get; init; }=1;
    public double Rotation { get; init; }
    public double Oblique { get; init; }
    public int Mirror { get; init; }
}
public sealed record TextStyleInfo(ulong Handle,FontReference Font,double Height,double Width,double Oblique,int Mirror,int TrueType);
public sealed record AnnotationStyleInfo(ulong Handle,string Kind,string Name,FontReference Font);
public sealed record TextReferenceInfo(ulong Handle,string EntityType,string Block,string Style,string RawValue,string[] InlineFonts);
public sealed record RetainedObjectInfo(ulong Handle,ulong? Owner,string ClassName,string CppClass,string Name,string[] ExtendedData);
public sealed record DictionaryEntryInfo(ulong DictionaryHandle,string DictionaryName,string Key,ulong TargetHandle,string TargetType);
public enum DiagnosticKind { UnsupportedMetadata, UnresolvedReference, ReaderError, ReaderWarning }
public sealed record ReaderDiagnostic(DiagnosticKind Kind,string Message);
