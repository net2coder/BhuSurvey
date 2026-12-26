namespace BhuSurvey.Core.Library;

/// <summary>Location hints only. Access always goes through the Android document provider.</summary>
public static class DocumentLocation
{
    public static string? CanonicalPath(string? path)
    {
        if(string.IsNullOrWhiteSpace(path)||!path.StartsWith('/')||path.EndsWith(" (deleted)",StringComparison.Ordinal)) return null;
        // These aliases describe Android's primary shared storage. Keep case and literal
        // percent characters: two different filenames must never become one document.
        foreach(string prefix in new[]{"/sdcard","/storage/self/primary","/storage/primary","/storage/emulated/legacy"})
            if(path==prefix||path.StartsWith(prefix+"/",StringComparison.Ordinal)) { path="/storage/emulated/0"+path[prefix.Length..]; break; }
        var parts=new List<string>();
        foreach(string part in path.Split('/',StringSplitOptions.RemoveEmptyEntries))
        {
            if(part==".") continue;
            if(part=="..") { if(parts.Count==0) return null; parts.RemoveAt(parts.Count-1); }
            else parts.Add(part);
        }
        return "/"+string.Join('/',parts);
    }
    public static string? ExternalStoragePath(string documentId)
    {
        int colon=documentId.IndexOf(':'); if(colon<1) return null;
        string volume=documentId[..colon],relative=documentId[(colon+1)..];
        if(relative.Split('/').Any(p=>p is "." or "..")||relative.StartsWith('/')) return null;
        // Primary user paths are resolved from descriptors on Android, where user IDs
        // can differ. This helper is for secondary volumes with explicit UUIDs only.
        if(volume.Length!=9||volume[4]!='-'||volume.Where((_,i)=>i!=4).Any(c=>!Uri.IsHexDigit(c))) return null;
        return CanonicalPath("/storage/"+volume+"/"+relative);
    }
    public static string LeafName(string? name)
    {
        if(string.IsNullOrWhiteSpace(name)) return "Drawing";
        return name.Replace('\\','/').Split('/')[^1].Trim();
    }
    public static string Display(string? path,string uri)
    {
        if(path==null&&Uri.TryCreate(uri,UriKind.Absolute,out var local)&&local.IsFile) path=local.LocalPath;
        path=CanonicalPath(path);
        if(path is not null) return path.StartsWith("/storage/emulated/0/",StringComparison.Ordinal)?"Internal storage / "+path[20..]:path;
        if(uri.StartsWith("sample:",StringComparison.Ordinal)) return "Built-in sample";
        return Uri.TryCreate(uri,UriKind.Absolute,out var parsed)?"Document provider · "+parsed.Host:"Saved document link";
    }
}
