using System.Text.Json;

namespace BhuSurvey.Core.Field;

/// <summary>Private local records. Atomic replacement keeps the previous file intact on a failed write.</summary>
public sealed class PlotStore(string directory)
{
    private static readonly JsonSerializerOptions Json=new() { IgnoreReadOnlyProperties=true };
    private static readonly object Gate=new();
    private readonly string path=Path.Combine(directory,"plots-v1.json");
    public SavedPlot[] Read()
    {
        lock(Gate) return ReadLocked();
    }
    private SavedPlot[] ReadLocked()
    {
        if(!File.Exists(path)) return [];
        if(new FileInfo(path).Length>64*1024*1024) throw new IOException("The plot library exceeds its 64 MB limit.");
        using var input=File.OpenRead(path);
        var records=JsonSerializer.Deserialize<SavedPlot[]>(input,Json)
            ??throw new InvalidDataException("The saved plot library is invalid. Its original file has been preserved.");
        try
        {
            if(records.Length>1000||records.Any(p=>p==null)||records.Select(p=>p.Id).Distinct(StringComparer.Ordinal).Count()!=records.Length)
                throw new ArgumentException("Invalid or duplicate saved plot records.");
            foreach(var record in records) Validate(record);
        }
        catch(ArgumentException ex) { throw new InvalidDataException("The saved plot library contains an invalid record. Its original file has been preserved.",ex); }
        return records;
    }
    public void Put(SavedPlot plot)
    {
        lock(Gate) PutLocked(plot);
    }
    private void PutLocked(SavedPlot plot)
    {
        Validate(plot);
        var records=ReadLocked().Where(p=>p.Id!=plot.Id).Prepend(plot).ToArray();
        if(records.Length>1000) throw new IOException("The local library holds up to 1,000 plots. Export and remove older records first.");
        Write(records);
    }
    public void Delete(string id) { lock(Gate) Write(ReadLocked().Where(p=>p.Id!=id).ToArray()); }
    private static void Validate(SavedPlot plot)
    {
        if(plot==null||string.IsNullOrWhiteSpace(plot.Id)||string.IsNullOrWhiteSpace(plot.DrawingKey)||plot.DrawingName==null||
            string.IsNullOrWhiteSpace(plot.Name)||plot.Name.Length>100||plot.Notes==null||plot.Notes.Length>4000||string.IsNullOrWhiteSpace(plot.Unit))
            throw new ArgumentException("Use a named plot with a source drawing, a name up to 100 characters and notes up to 4,000 characters.");
        static void Boundary(Core.Tools.AreaBoundary? boundary)
        {
            if(boundary==null||!double.IsFinite(boundary.SquareDrawingUnits)||boundary.SquareDrawingUnits<=0||
                boundary.Rings is not {Length:>0}||boundary.Rings.Any(r=>r==null||r.Length<3||r.Any(p=>!p.IsFinite))||
                boundary.Rings.Sum(r=>(long)r.Length)>20000||boundary.Holes!=boundary.Rings.Length-1||boundary.Bounds.IsEmpty||
                !double.IsFinite(boundary.Bounds.Left)||!double.IsFinite(boundary.Bounds.Right)||!double.IsFinite(boundary.Bounds.Top)||!double.IsFinite(boundary.Bounds.Bottom))
                throw new ArgumentException("Use a finite closed boundary with at most 20,000 vertices.");
        }
        Boundary(plot.Boundary);
        try { _=plot.SquareInches; } // Reject invalid units/scale before a record can reach the UI.
        catch(ArgumentOutOfRangeException ex) { throw new ArgumentException("The plot area, drawing unit or reference scale is outside numeric range.",nameof(plot),ex); }
        if(plot.Partition is {} partition)
        {
            if(partition.Parts is not {Length:>=2 and <=50}||!double.IsFinite(partition.DirectionDegrees)||
                !double.IsFinite(partition.SourceArea)||partition.SourceArea<=0||!double.IsFinite(partition.OutlineArea)||partition.OutlineArea<=0)
                throw new ArgumentException("The saved allocation is invalid.");
            foreach(var part in partition.Parts)
            {
                if(part==null||string.IsNullOrWhiteSpace(part.Name)||!double.IsFinite(part.Share)||part.Share<=0||part.Pieces is not {Length:>0})
                    throw new ArgumentException("The saved allocation has an invalid part.");
                foreach(var piece in part.Pieces) Boundary(piece);
            }
        }
    }
    private void Write(SavedPlot[] records)
    {
        Directory.CreateDirectory(directory); string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try
        {
            using(var output=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                JsonSerializer.Serialize(output,records,Json);
                if(output.Length>64*1024*1024) throw new IOException("The plot library exceeds its 64 MB limit.");
                output.Flush(true);
            }
            File.Move(temporary,path,true);
        }
        finally { try { File.Delete(temporary); } catch(IOException) { } }
    }
}
