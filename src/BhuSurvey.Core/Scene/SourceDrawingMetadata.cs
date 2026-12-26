using BhuSurvey.Core.Units;

namespace BhuSurvey.Core.Scene;

/// <summary>Read-only import snapshot. None of these values is a camera or a user calibration.</summary>
public sealed record SourceValue(string Name,string Value);
public sealed record SourceObject(ulong Handle,string Type,string Name,SourceValue[] Values,SourceValue[] RawDxf,ulong? OwnerHandle=null);
public sealed record SourceViewport(ulong Handle,string Layout,int Id,double PaperHeight,double ViewHeight,double? PaperPerModelUnit,string? AnnotationScale);
public sealed record SourceDrawingMetadata
{
    public string Format { get; init; }="In-memory drawing";
    public string Version { get; init; }="Unknown";
    public string HeaderEvidence { get; init; }="Decoded by ACadSharp";
    public SourceValue[] Header { get; init; }=[];
    public UnitDetection Units { get; init; }=UnitDetection.Unknown("Drawing units have not been read.");
    public int ModelEntityCount { get; init; }
    public SourceObject[] Layouts { get; init; }=[];
    public SourceViewport[] Viewports { get; init; }=[];
    public SourceObject[] AnnotationScales { get; init; }=[];
    public SourceObject[] AnnotativeObjects { get; init; }=[];
    public SourceObject[] DimensionStyles { get; init; }=[];
    public SourceObject[] LineTypes { get; init; }=[];
    public SourceObject[] LayerSettings { get; init; }=[];
    public SourceObject[] Blocks { get; init; }=[];
    public SourceObject[] Insertions { get; init; }=[];
    public SourceObject[] EntityOverrides { get; init; }=[];
    public SourceObject[] CoordinateSystems { get; init; }=[];
    public SourceObject[] Geolocation { get; init; }=[];
    public string[] Limitations { get; init; }=[];
    public string? HeaderValue(string name) => Header.FirstOrDefault(v=>v.Name==name)?.Value;
}
