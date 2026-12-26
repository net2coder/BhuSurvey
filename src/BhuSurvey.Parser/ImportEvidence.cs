using System.Globalization;
using System.Text;
using System.Reflection;
using ACadSharp;
using ACadSharp.IO;
using BhuSurvey.Core.Scene;

namespace BhuSurvey.Parser;

/// <summary>DXF presence evidence: the reader's constructor defaults are not source metadata.
/// Reads group pairs without interpreting text entities or altering their encoding.</summary>
internal sealed class ImportEvidence
{
    public string Format { get; private init; }="DWG";
    public bool IsDxf => Format.StartsWith("DXF");
    public Dictionary<string,List<(int Code,string Value)>> Header { get; }=new(StringComparer.Ordinal);
    public Dictionary<ulong,List<(int Code,string Value)>> Objects { get; }=[];
    public List<string> Issues { get; }=[];
    private static readonly HashSet<string> RetainedTypes=["LAYOUT","VIEWPORT","BLOCK_RECORD","STYLE","DIMSTYLE","LTYPE","LAYER","UCS","GEODATA","SCALE"];
    public int? HeaderInt(string name) => Header.TryGetValue(name,out var values)&&values.Count==1&&int.TryParse(values[0].Value,NumberStyles.Integer,CultureInfo.InvariantCulture,out int n)?n:null;
    public int? ObjectInt(ulong handle,int code) => Objects.TryGetValue(handle,out var values)&&int.TryParse(values.FirstOrDefault(v=>v.Code==code).Value,NumberStyles.Integer,CultureInfo.InvariantCulture,out int n)?n:null;
    public bool Has(ulong handle,int code) => Objects.TryGetValue(handle,out var values)&&values.Any(v=>v.Code==code);
    public SourceValue[] Raw(ulong handle) => Objects.TryGetValue(handle,out var values)?values.Select(v=>new SourceValue(v.Code.ToString(CultureInfo.InvariantCulture),v.Value)).ToArray():[];

    public static ImportEvidence FromDwg(DwgReader reader,CadDocument document)
    {
        var result=new ImportEvidence();
        // ACadSharp 3.8.67 exposes the decoded MEASUREMENT value but not whether its
        // optional Template section existed. Verify bytes through its existing decoder;
        // fail closed if this pinned adapter is unavailable after a library upgrade.
        if(document.Header.Version<ACadVersion.AC1018) { result.Issues.Add("DWG template presence is not verified for pre-2004 files; MEASUREMENT is unavailable."); return result; }
        try
        {
            object? section=typeof(DwgReader).GetMethod("getSectionStream",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(reader,["AcDb:Template"]);
            if(section?.GetType().GetProperty("Stream")?.GetValue(section) is not Stream stream) { result.Issues.Add("DWG Template section not available; MEASUREMENT is unspecified."); return result; }
            using(stream)
            using(var bytes=new BinaryReader(stream,Encoding.UTF8,true))
            {
                if(stream.Length-stream.Position<4) throw new EndOfStreamException("Incomplete DWG Template section.");
                int length=bytes.ReadInt16()*(document.Header.Version>=ACadVersion.AC1021?2:1);
                if(length<0||stream.Length-stream.Position<length+2) throw new EndOfStreamException("Incomplete DWG Template description.");
                stream.Position+=length; int measurement=bytes.ReadInt16();
                result.Header["$MEASUREMENT"]=[(70,measurement.ToString(CultureInfo.InvariantCulture))];
            }
        }
        catch(Exception e) when(e is TargetInvocationException or IOException or NotSupportedException or MemberAccessException)
        { result.Issues.Add("DWG Template metadata is unavailable; no MEASUREMENT value is assumed."); }
        return result;
    }
    public static ImportEvidence Read(string path,CancellationToken token,string codePage="ANSI_1252",ACadVersion version=ACadVersion.AC1032)
    {
        if(DrawingFileFormat.Detect(path)!=".dxf") return new();
        bool binary=DxfReader.IsBinary(path); var result=new ImportEvidence {Format=binary?"DXF (binary)":"DXF (text)"};
        try
        {
            string section="",recordType="",variable=""; bool sectionName=false;
            List<(int Code,string Value)> record=[]; int count=0;
            void Flush()
            {
                if(!RetainedTypes.Contains(recordType)) return;
                string? id=record.FirstOrDefault(v=>v.Code is 5 or 105).Value;
                if(ulong.TryParse(id,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out var handle)) result.Objects[handle]=record;
            }
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            Encoding encoding=version>=ACadVersion.AC1021?Encoding.UTF8:int.TryParse(codePage.Replace("ANSI_","",StringComparison.OrdinalIgnoreCase),out int number)?Encoding.GetEncoding(number):Encoding.GetEncoding(1252);
            foreach(var pair in Pairs(path,binary,encoding))
            {
                if((count++&4095)==0) token.ThrowIfCancellationRequested();
                if(pair.Code==0)
                {
                    Flush(); recordType=pair.Value; record=[]; variable="";
                    if(pair.Value=="SECTION") sectionName=true;
                    if(pair.Value=="ENDSEC") section="";
                    if(pair.Value=="EOF") break;
                }
                else if(sectionName&&pair.Code==2) { section=pair.Value; sectionName=false; }
                else if(section=="HEADER")
                {
                    if(pair.Code==9)
                    {
                        variable=pair.Value;
                        if(result.Header.ContainsKey(variable)) result.Issues.Add($"Duplicate DXF header variable {variable}; confirm units before measuring.");
                        else result.Header[variable]=[];
                    }
                    else if(variable.Length>0&&pair.Code!=999) result.Header[variable].Add(pair);
                }
                else if(RetainedTypes.Contains(recordType)) record.Add(pair);
            }
            Flush();
        }
        catch(Exception e) when(e is IOException or FormatException or NotSupportedException or ArgumentException)
        {
            // Never fall back to a library-generated INSUNITS value after a failed presence scan.
            result.Header.Clear(); result.Objects.Clear();
            result.Issues.Add("DXF metadata presence could not be verified: "+e.Message);
        }
        return result;
    }
    private static IEnumerable<(int Code,string Value)> Pairs(string path,bool binary,Encoding encoding)
    {
        using var stream=File.OpenRead(path);
        if(!binary)
        {
            using var reader=new StreamReader(stream,encoding,true);
            while(reader.ReadLine() is { } code)
            {
                string value=reader.ReadLine()??throw new EndOfStreamException("Incomplete DXF group pair.");
                if(!int.TryParse(code.Trim(),NumberStyles.Integer,CultureInfo.InvariantCulture,out int n)) throw new FormatException("Invalid DXF group code.");
                yield return (n,value.TrimEnd('\r'));
            }
            yield break;
        }
        stream.Position=22; stream.ReadByte(); bool legacy=stream.ReadByte()!=0; stream.Position=22;
        using var data=new BinaryReader(stream,Encoding.UTF8);
        string Text()
        {
            var bytes=new List<byte>(); byte b;
            while((b=data.ReadByte())!=0) { if(bytes.Count>=1_048_576) throw new FormatException("Oversized DXF metadata string."); bytes.Add(b); }
            return encoding.GetString(bytes.ToArray());
        }
        while(stream.Position<stream.Length)
        {
            int code=legacy?data.ReadByte():data.ReadInt16(); if(legacy&&code==255) code=data.ReadInt16();
            string value=GroupCodeValue.TransformValue(code) switch
            {
                GroupCodeValueType.Point3D or GroupCodeValueType.Double or GroupCodeValueType.ExtendedDataDouble=>data.ReadDouble().ToString("R",CultureInfo.InvariantCulture),
                GroupCodeValueType.Byte or GroupCodeValueType.Int16 or GroupCodeValueType.ExtendedDataInt16=>data.ReadInt16().ToString(CultureInfo.InvariantCulture),
                GroupCodeValueType.Int32 or GroupCodeValueType.ExtendedDataInt32=>data.ReadInt32().ToString(CultureInfo.InvariantCulture),
                GroupCodeValueType.Int64=>data.ReadInt64().ToString(CultureInfo.InvariantCulture),
                GroupCodeValueType.Bool=>data.ReadByte().ToString(CultureInfo.InvariantCulture),
                GroupCodeValueType.Chunk or GroupCodeValueType.ExtendedDataChunk=>Convert.ToHexString(data.ReadBytes(data.ReadByte())),
                GroupCodeValueType.None=>throw new NotSupportedException($"DXF group code {code} is not recognized."),
                _=>Text()
            };
            yield return (code,value);
        }
    }
}
