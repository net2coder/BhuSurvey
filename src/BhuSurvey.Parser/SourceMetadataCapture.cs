using System.Globalization;
using System.Reflection;
using ACadSharp;
using ACadSharp.Attributes;
using ACadSharp.Entities;
using ACadSharp.Objects;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Units;
using CSMath;

namespace BhuSurvey.Parser;

internal static class SourceMetadataCapture
{
    private static readonly string[] HeaderNames=["$ACADVER","$DWGCODEPAGE","$INSUNITS","$LUNITS","$LUPREC","$AUNITS","$AUPREC","$ANGBASE","$ANGDIR","$LTSCALE","$CELTSCALE","$PSLTSCALE","$INSBASE","$EXTMIN","$EXTMAX","$UCSNAME","$UCSORG","$UCSXDIR","$UCSYDIR","$PINSBASE","$PEXTMIN","$PEXTMAX","$PUCSNAME","$PUCSORG","$PUCSXDIR","$PUCSYDIR","$DIMLFAC","$DIMSCALE","$DIMLUNIT","$DIMDEC"];
    private static readonly Dictionary<Type,PropertyInfo[]> Properties=[];
    private static readonly object PropertyLock=new();
    private static string Value(object? value) => value switch
    {
        null=>"", string s=>s, double d=>d.ToString("R",CultureInfo.InvariantCulture), float f=>f.ToString("R",CultureInfo.InvariantCulture),
        IVector v=>string.Join(", ",Enumerable.Range(0,(int)v.Dimension).Select(i=>v[i].ToString("R",CultureInfo.InvariantCulture))),
        CadObject o=>$"{o.Handle:X} · {(o is INamedCadObject named?named.Name:o.ObjectName)}",
        IFormattable f=>f.ToString(null,CultureInfo.InvariantCulture)??"", _=>value.ToString()??""
    };
    private static SourceValue[] Fields(object obj,ImportEvidence? evidence=null)
    {
        PropertyInfo[] properties;
        lock(PropertyLock)
        {
            if(!Properties.TryGetValue(obj.GetType(),out properties!)) Properties[obj.GetType()]=properties=obj.GetType().GetProperties().Where(p=>p.CanRead&&p.GetIndexParameters().Length==0&&
                (p.PropertyType.IsPrimitive||p.PropertyType.IsEnum||p.PropertyType==typeof(string)||p.PropertyType==typeof(Color)||p.PropertyType==typeof(Transparency)||typeof(IVector).IsAssignableFrom(p.PropertyType)||typeof(CadObject).IsAssignableFrom(p.PropertyType))&&
                p.Name is not ("Document" or "Owner" or "XDictionary" or "Handle" or "ObjectType" or "ObjectName" or "SubclassMarker" or "HasDynamicSubclass")).ToArray();
        }
        var result=new List<SourceValue>();
        foreach(var p in properties)
        {
            if(evidence?.IsDxf==true&&obj is CadObject cad&&evidence.Objects.ContainsKey(cad.Handle))
            {
                var codes=p.GetCustomAttribute<DxfCodeValueAttribute>()?.ValueCodes;
                if(p.Name!="Name"&&(codes==null||!codes.Any(c=>evidence.Has(cad.Handle,(int)c)))) continue;
            }
            try { var v=p.GetValue(obj); if(v!=null) result.Add(new(p.Name,Value(v))); }
            catch(TargetInvocationException) { /* An unresolved optional reference is not an invented value. */ }
        }
        return result.ToArray();
    }
    public static SourceDrawingMetadata Capture(CadDocument doc,ImportEvidence? evidence)
    {
        bool dxf=evidence?.IsDxf==true;
        var h=doc.Header; var issues=new List<string>(evidence?.Issues??[]);
        var header=new List<SourceValue>();
        if(dxf) header.AddRange(evidence!.Header.Select(p=>new SourceValue(p.Key,string.Join(", ",p.Value.Select(v=>v.Value)))));
        else foreach(string name in HeaderNames)
        {
            if(name=="$INSUNITS"&&h.Version<ACadVersion.AC1015) continue;
            var values=h.GetValues(name); if(values!=null) header.Add(new(name,string.Join(", ",values.Values.Select(v=>v is Enum?Convert.ToInt32(v).ToString(CultureInfo.InvariantCulture):Value(v)))));
        }
        if(!dxf)
        {
            if(evidence?.HeaderInt("$MEASUREMENT") is { } system) header.Add(new("$MEASUREMENT",system.ToString(CultureInfo.InvariantCulture)));
            issues.Add("CANNOSCALE and some proxy annotation contexts may be unavailable in DWG; unexposed metadata is not guessed.");
        }
        int? ins=dxf?evidence!.HeaderInt("$INSUNITS"):h.Version>=ACadVersion.AC1015?(int)h.InsUnits:null;
        int? model=dxf?evidence!.ObjectInt(doc.ModelSpace.Handle,70):h.Version>=ACadVersion.AC1021?(int)doc.ModelSpace.Units:null;
        int? linear=dxf?evidence!.HeaderInt("$LUNITS"):(int)h.LinearUnitFormat;
        var units=DrawingUnitDetection.Detect(ins,model,linear);
        if(dxf&&issues.Any(s=>s.Contains("$INSUNITS")||s.StartsWith("DXF metadata"))) units=units with { ConfirmationReason="Source unit metadata could not be verified. Confirm the drawing units." };
        bool Exists(CadObject o) => !dxf||!new[] {"LAYOUT","VIEWPORT","BLOCK_RECORD","STYLE","DIMSTYLE","LTYPE","LAYER","UCS","GEODATA","SCALE"}.Contains(o.ObjectName)||evidence!.Objects.ContainsKey(o.Handle);
        SourceObject Snapshot(CadObject o,string? name=null,SourceValue[]? extras=null) => new(o.Handle,o.ObjectName,name??(o as INamedCadObject)?.Name??"",Fields(o,evidence).Concat(extras??[]).ToArray(),evidence?.Raw(o.Handle)??[],o.Owner?.Handle);
        var blocks=new List<SourceObject>(); var inserts=new List<SourceObject>(); var overrides=new List<SourceObject>();
        var annotative=new List<SourceObject>(); var geo=new List<SourceObject>(); var visited=new HashSet<CadObject>(ReferenceEqualityComparer.Instance);
        void Extensions(CadObject obj)
        {
            if(!visited.Add(obj)) return;
            if(obj is GeoData g) geo.Add(Snapshot(g,extras:new SourceValue[] {new("MeshPoints",g.Points.Count.ToString()),new("MeshFaces",g.Faces.Count.ToString()),new("ReportNorthBasis",g.HostBlock==doc.ModelSpace&&(!dxf||new[]{12,22,210,220,230}.All(code=>evidence!.Has(g.Handle,code)))?"ModelSpace":"Unverified")}
                .Concat(g.Points.SelectMany((p,i)=>Fields(p).Select(v=>new SourceValue($"MeshPoint[{i}].{v.Name}",v.Value))))
                .Concat(g.Faces.SelectMany((p,i)=>Fields(p).Select(v=>new SourceValue($"MeshFace[{i}].{v.Name}",v.Value)))).ToArray()));
            if(obj is AnnotScaleObjectContextData context) annotative.Add(Snapshot(context,extras:[new("ContextScale",context.Scale?.Name??"Unresolved"),new("DefaultContext",context.Default.ToString())]));
            var xdata=obj.ExtendedData.Where(x=>x.Key.Name.Contains("Annot",StringComparison.OrdinalIgnoreCase)).SelectMany(x=>x.Value.Records.Select(r=>new SourceValue($"{x.Key.Name}:{(int)r.Code}",Value(r.RawValue)))).ToArray();
            if(xdata.Length>0) annotative.Add(new(obj.Handle,obj.ObjectName,(obj as INamedCadObject)?.Name??"",xdata,[]));
            if(obj is CadDictionary dictionary)
            {
                if(dictionary.Name.Contains("CONTEXT",StringComparison.OrdinalIgnoreCase)||dictionary.Name.Contains("ANNOTATION",StringComparison.OrdinalIgnoreCase))
                    annotative.Add(Snapshot(dictionary,extras:dictionary.Select(c=>new SourceValue(c.Name,c.Handle.ToString("X"))).ToArray()));
                foreach(var child in dictionary) Extensions(child);
            }
            if(obj.XDictionary!=null) Extensions(obj.XDictionary);
        }
        if(doc.RootDictionary!=null) Extensions(doc.RootDictionary);
        foreach(var b in doc.BlockRecords)
        {
            if(Exists(b)) blocks.Add(Snapshot(b,extras:[new("BasePoint",Value(b.BlockEntity.BasePoint)),new("EntityCount",b.Entities.Count.ToString())]));
            Extensions(b);
            foreach(var e in b.Entities)
            {
                Extensions(e);
                if(e is Insert insert)
                {
                    inserts.Add(new(e.Handle,e.ObjectName,b.Name,[new("Block",insert.Block?.Name??"Unresolved"),new("Position",Value(insert.InsertPoint)),new("ScaleXYZ",Value(new XYZ(insert.XScale,insert.YScale,insert.ZScale))),new("RotationRadians",Value(insert.Rotation)),new("Normal",Value(insert.Normal)),new("Rows",Value(insert.RowCount)),new("Columns",Value(insert.ColumnCount)),new("RowSpacing",Value(insert.RowSpacing)),new("ColumnSpacing",Value(insert.ColumnSpacing))],[]));
                    foreach(var a in insert.Attributes) Extensions(a);
                }
                if(e.LineTypeScale!=1||!e.LineType.Name.Equals("ByLayer",StringComparison.OrdinalIgnoreCase)&&!e.LineType.Name.Equals("Continuous",StringComparison.OrdinalIgnoreCase)||e is Dimension||e is MultiLeader)
                {
                    var values=new List<SourceValue> { new("Layer",e.Layer.Name),new("LineType",e.LineType.Name),new("LineTypeScale",Value(e.LineTypeScale)) };
                    if(e is Dimension dim) { values.Add(new("DimensionStyle",dim.Style.Name)); values.Add(new("TextOverride",dim.Text??"")); }
                    if(e is MultiLeader ml) { values.Add(new("EnableAnnotationScale",ml.EnableAnnotationScale.ToString())); values.Add(new("TextStyle",(ml.ContextData.TextStyle??ml.TextStyle??ml.Style.TextStyle).Name)); }
                    overrides.Add(new(e.Handle,e.ObjectName,b.Name,values.ToArray(),[]));
                }
            }
        }
        foreach(var style in doc.TextStyles) Extensions(style);
        foreach(var style in doc.DimensionStyles) Extensions(style);
        var layouts=(doc.Layouts??Enumerable.Empty<Layout>()).Where(Exists).ToArray();
        var viewports=layouts.SelectMany(l=>l.Viewports.Where(Exists).Select(v=>new SourceViewport(v.Handle,l.Name,evidence?.ObjectInt(v.Handle,69)??v.Id,v.Height,v.ViewHeight,
            (!dxf||evidence!.Has(v.Handle,41)&&evidence.Has(v.Handle,45))&&v.Height>0&&v.ViewHeight>0&&double.IsFinite(v.Height/v.ViewHeight)?v.Height/v.ViewHeight:null,v.Scale?.Name))).ToArray();
        issues.Add("Paper layouts, plot settings, annotation contexts and geolocation are retained as metadata. The canvas renders a top view of model space; it does not render paper layouts or reproject coordinates.");
        return new()
        {
            Format=evidence?.Format??"In-memory drawing",Version=dxf?header.FirstOrDefault(v=>v.Name=="$ACADVER")?.Value??"Not specified":h.Version.ToString(),
            HeaderEvidence=dxf?"Original DXF header group values (absent fields stay absent)":"DWG header fields decoded by ACadSharp; unavailable fields omitted",
            Header=header.ToArray(),Units=units,ModelEntityCount=doc.Entities.Count,
            Layouts=layouts.Select(l=>Snapshot(l,extras:[new("PaperSpace",l.IsPaperSpace.ToString()),new("EntityCount",(l.AssociatedBlock?.Entities.Count??0).ToString())])).ToArray(),Viewports=viewports,
            AnnotationScales=(doc.Scales??Enumerable.Empty<Scale>()).Where(Exists).Select(s=>Snapshot(s)).ToArray(),AnnotativeObjects=annotative.ToArray(),
            DimensionStyles=doc.DimensionStyles.Where(Exists).Select(s=>Snapshot(s)).ToArray(),
            LineTypes=doc.LineTypes.Where(Exists).Select(l=>Snapshot(l,extras:l.Segments.SelectMany((s,i)=>Fields(s).Where(v=>v.Name!="Owner").Select(v=>new SourceValue($"Segment[{i}].{v.Name}",v.Value))).ToArray())).ToArray(),
            LayerSettings=doc.Layers.Where(Exists).Select(l=>Snapshot(l)).ToArray(),Blocks=blocks.ToArray(),Insertions=inserts.ToArray(),EntityOverrides=overrides.ToArray(),
            CoordinateSystems=doc.UCSs.Where(Exists).Select(u=>Snapshot(u)).ToArray(),Geolocation=geo.ToArray(),Limitations=issues.ToArray()
        };
    }
}
