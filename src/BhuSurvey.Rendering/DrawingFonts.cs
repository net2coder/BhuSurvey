using BhuSurvey.Core.Scene;
using SkiaSharp;

namespace BhuSurvey.Rendering;

public sealed record LocalFontFile(string Path,string OriginalName,bool Bundled=false);
public sealed record FontResolution(FontReference Reference,string Family,string Source,bool Missing,bool Suppressed);

/// <summary>One immutable font snapshot per renderer, disposed on the raster worker with its scene.</summary>
public sealed class DrawingFonts : IDisposable
{
    private sealed record Face(LocalFontFile File,SKTypeface Typeface);
    private readonly List<Face> faces=[];
    private readonly Dictionary<FontReference,(SKTypeface Face,FontResolution Resolution)> resolved=[];
    private readonly List<SKTypeface> systemFaces=[];
    private readonly Dictionary<(FontReference,double),SKFont> fonts=[];
    private readonly Dictionary<string,string> systemNames=SKFontManager.Default.FontFamilies.GroupBy(FontReference.Key).ToDictionary(g=>g.Key,g=>g.First());
    public IReadOnlyCollection<FontResolution> Resolutions => resolved.Values.Select(r=>r.Resolution).ToArray();
    public DrawingFonts(IEnumerable<LocalFontFile>? files=null)
    {
        foreach(var file in (files??[]).OrderByDescending(f=>f.Bundled))
        {
            // Only explicitly bundled/imported files are opened. Never follow paths from a DWG.
            if(!File.Exists(file.Path)) continue;
            var face=SKTypeface.FromFile(file.Path); if(face!=null) faces.Add(new(file,face));
        }
    }
    public (SKTypeface Face,FontResolution Resolution) Resolve(FontReference reference)
    {
        if(resolved.TryGetValue(reference,out var found)) return found;
        if(reference.IsShx) return resolved[reference]=(SKTypeface.Default,new(reference,"","SHX unsupported by this renderer",true,true));
        string family=FontReference.Key(reference.FamilyName),file=FontReference.Key(reference.FileName);
        bool kruti010=FontReference.IsKruti010(reference.FamilyName)||(family.Length==0&&FontReference.IsKruti010(reference.FileName));
        var candidates=faces.Where(f=>kruti010?FontReference.Key(f.Typeface.FamilyName)=="krutidev010":
            (file.Length>0 && FontReference.Key(f.File.OriginalName)==file || family.Length>0 && FontReference.Key(f.Typeface.FamilyName)==family)
            && (!reference.IsLegacy || FontReference.IsLegacyName(f.Typeface.FamilyName) && (family.Length>0?FontReference.Key(f.Typeface.FamilyName)==family:file.Contains(FontReference.Key(f.Typeface.FamilyName)))));
        var candidate=candidates.OrderByDescending(f=>f.File.Bundled).ThenBy(f=>f.Typeface.IsBold==reference.Bold?0:1).ThenBy(f=>f.Typeface.IsItalic==reference.Italic?0:1).FirstOrDefault();
        if(candidate!=null) return resolved[reference]=(candidate.Typeface,new(reference,candidate.Typeface.FamilyName,candidate.File.Bundled?"Bundled":"Imported",false,false));
        string? exact=null;
        if(!reference.IsLegacy && (systemNames.TryGetValue(family,out exact)||systemNames.TryGetValue(file,out exact)))
        {
            var tf=SKTypeface.FromFamilyName(exact,reference.Bold?SKFontStyleWeight.Bold:SKFontStyleWeight.Normal,SKFontStyleWidth.Normal,reference.Italic?SKFontStyleSlant.Italic:SKFontStyleSlant.Upright);
            systemFaces.Add(tf); return resolved[reference]=(tf,new(reference,tf.FamilyName,"Device",false,false));
        }
        bool unspecified=string.IsNullOrEmpty(reference.FileName)&&string.IsNullOrEmpty(reference.FamilyName);
        // Never draw legacy codes in a substitute font. A placeholder marks the missing annotation.
        return resolved[reference]=(SKTypeface.Default,new(reference,SKTypeface.Default.FamilyName,reference.IsLegacy?"Missing — text withheld":"Approximate device font",!unspecified,reference.IsLegacy));
    }
    public SKFont Font(FontReference reference,double height)
    {
        if(fonts.TryGetValue((reference,height),out var font)) return font;
        var resolved=Resolve(reference); font=new SKFont(resolved.Face,100) {Subpixel=true,LinearMetrics=true,Embolden=reference.Bold&&!resolved.Face.IsBold,SkewX=reference.Italic&&!resolved.Face.IsItalic?-.25f:0};
        // CAD's nominal capital-height reference differs from Skia's synthesized H metric
        // for old fonts without OS/2 sCapHeight (including this Kruti Dev 010 file).
        using var capital=font.GetGlyphPath(font.GetGlyphs("A")[0]);
        float cap=capital==null?font.Metrics.CapHeight:-capital.Bounds.Top;
        if(cap<=0) cap=font.Metrics.CapHeight; if(cap<=0) cap=-font.Metrics.Ascent;
        font.Size=(float)(100*height*100/Math.Max(cap,1));
        fonts.Add((reference,height),font); return font;
    }
    public void Dispose() { foreach(var font in fonts.Values) font.Dispose(); foreach(var face in faces) face.Typeface.Dispose(); foreach(var face in systemFaces) face.Dispose(); }
}
