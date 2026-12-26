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
        return JsonSerializer.Deserialize<SavedPlot[]>(input,Json)??[];
    }
    public void Put(SavedPlot plot)
    {
        lock(Gate) PutLocked(plot);
    }
    private void PutLocked(SavedPlot plot)
    {
        if(string.IsNullOrWhiteSpace(plot.Name)||plot.Name.Length>100||plot.Notes.Length>4000||plot.Boundary.Rings.Sum(r=>r.Length)>20000) throw new ArgumentException("Use a plot name up to 100 characters, notes up to 4,000 characters and at most 20,000 boundary vertices.");
        var records=Read().Where(p=>p.Id!=plot.Id).Prepend(plot).ToArray();
        if(records.Length>1000) throw new IOException("The local library holds up to 1,000 plots. Export and remove older records first.");
        Write(records);
    }
    public void Delete(string id) { lock(Gate) Write(ReadLocked().Where(p=>p.Id!=id).ToArray()); }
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
