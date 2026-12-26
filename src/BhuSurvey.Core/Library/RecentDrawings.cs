using System.Text.Json;

namespace BhuSurvey.Core.Library;

public sealed record DrawingWorkspace(string Fingerprint, double[] Camera, double[] Points, string Tool, string[] HiddenLayers);
public sealed record RecentDrawing(string Id, string Identity, string Uri, string Name, DateTimeOffset OpenedUtc,
    bool Unavailable=false, DrawingWorkspace? Workspace=null, string? SourcePath=null, string[]? AccessUris=null, string? Fingerprint=null)
{
    public string Format => Path.GetExtension(Name).TrimStart('.').ToUpperInvariant();
    [System.Text.Json.Serialization.JsonIgnore] public IEnumerable<string> Locations => new[]{Uri}.Concat(AccessUris??[]).Distinct(StringComparer.Ordinal);
    [System.Text.Json.Serialization.JsonIgnore] public string LocationLabel => DocumentLocation.Display(SourcePath,Uri);
}

/// <summary>Local access history, independent of CAD data. Identity is a provider document ID,
/// not a content hash: two separately stored copies remain separate documents.</summary>
public sealed class RecentDrawings
{
    private readonly List<RecentDrawing> items=[];
    public IReadOnlyList<RecentDrawing> Items => items.OrderByDescending(x=>x.OpenedUtc).ThenBy(x=>x.Id,StringComparer.Ordinal).ToArray();
    public RecentDrawing? Find(string identity) => items.FirstOrDefault(x=>x.Identity==identity);
    public string ResolveIdentity(string uri,string? sourcePath,string fallback) =>
        (DocumentLocation.CanonicalPath(sourcePath) is not { } path?null:items.FirstOrDefault(x=>DocumentLocation.CanonicalPath(x.SourcePath)==path))?.Identity
        ??items.FirstOrDefault(x=>x.Locations.Contains(uri,StringComparer.Ordinal))?.Identity??fallback;
    public void SetSourcePath(string identity,string? path)
    {
        var old=Find(identity); if(old!=null&&DocumentLocation.CanonicalPath(path) is { } canonical) Replace(old,old with { SourcePath=canonical });
    }
    public void SetFingerprint(string identity,string fingerprint) { var old=Find(identity); if(old!=null) Replace(old,old with { Fingerprint=fingerprint }); }
    public RecentDrawing? Reconnect(string oldIdentity,string identity,string uri,string fingerprint)
    {
        var old=Find(oldIdentity); if(old==null||(old.Fingerprint??old.Workspace?.Fingerprint)!=fingerprint) return null;
        if(Find(identity) is { } duplicate&&duplicate!=old) items.Remove(duplicate);
        var next=old with { Identity=identity,Uri=uri,AccessUris=new[]{uri},SourcePath=null,Unavailable=false,Fingerprint=fingerprint };
        Replace(old,next); return next;
    }
    public RecentDrawing Open(string identity,string uri,string name,DateTimeOffset now)
    {
        if(string.IsNullOrWhiteSpace(identity)||string.IsNullOrWhiteSpace(uri)||Path.GetExtension(name).ToLowerInvariant() is not (".dwg" or ".dxf"))
            throw new ArgumentException("A local DWG or DXF document is required.");
        var old=Find(identity);
        var next=old is null ? new RecentDrawing(Guid.NewGuid().ToString("N"),identity,uri,name,now)
            : old with { Uri=uri,Name=name,OpenedUtc=now,Unavailable=false,AccessUris=new[]{uri}.Concat(old.Locations).Distinct(StringComparer.Ordinal).Take(8).ToArray() };
        if(old!=null) items.Remove(old);
        items.Add(next); return next;
    }
    public void SaveWorkspace(string identity,DrawingWorkspace state)
    {
        var old=Find(identity); if(old==null||!Valid(state)) return;
        Replace(old,old with { Workspace=state });
    }
    public void MarkUnavailable(string identity,bool value=true) { var old=Find(identity); if(old!=null) Replace(old,old with { Unavailable=value }); }
    public bool Remove(string identity)=>items.RemoveAll(x=>x.Identity==identity)>0;
    private void Replace(RecentDrawing old,RecentDrawing next) { items[items.IndexOf(old)]=next; }
    public string Serialize()=>JsonSerializer.Serialize(Items);
    public static RecentDrawings Deserialize(string json)
    {
        var result=new RecentDrawings();
        try
        {
            foreach(var item in JsonSerializer.Deserialize<RecentDrawing[]>(json)??[])
            {
                if(item is null||!Guid.TryParseExact(item.Id,"N",out _)||string.IsNullOrWhiteSpace(item.Identity)||string.IsNullOrWhiteSpace(item.Uri)||string.IsNullOrWhiteSpace(item.Name)||
                    Path.GetExtension(item.Name).ToLowerInvariant() is not (".dwg" or ".dxf")) continue;
                var safe=item with { Workspace=item.Workspace is { } w&&Valid(w)?w:null,SourcePath=DocumentLocation.CanonicalPath(item.SourcePath),AccessUris=(item.AccessUris??[]).Where(u=>!string.IsNullOrWhiteSpace(u)).Distinct(StringComparer.Ordinal).Take(8).ToArray() };
                var duplicate=result.items.FirstOrDefault(x=>x.Identity==safe.Identity||safe.SourcePath is { } path&&x.SourcePath==path);
                if(duplicate!=null) {
                    // Migrate pre-1.2.2 histories that recorded storage aliases as two files.
                    // A filename or fingerprint alone is deliberately never a merge key.
                    var latest=duplicate.OpenedUtc>=safe.OpenedUtc?duplicate:safe;
                    safe=latest with { AccessUris=latest.Locations.Concat(duplicate.Locations).Concat(safe.Locations).Distinct(StringComparer.Ordinal).Take(8).ToArray() };
                    result.items.Remove(duplicate);
                }
                result.items.Add(safe);
            }
        }
        catch(JsonException) { }
        return result;
    }
    private static bool Valid(DrawingWorkspace state) => state.Camera is { Length:3 }&&state.Camera.All(double.IsFinite)&&state.Camera[2] is >=1e-9 and <=1e9&&
        state.Points is { Length:<=4000 }&&state.Points.Length%2==0&&state.Points.All(double.IsFinite)&&state.Tool is { Length:<=250000 }&&state.HiddenLayers is { Length:<=10000 }&&state.HiddenLayers.All(x=>x!=null);
}
