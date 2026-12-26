using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using BhuSurvey.Core.Geometry;

namespace BhuSurvey.Core.Scene;

public enum DrawingSearchMode { PlotNumber, Annotation }
public sealed record DrawingTextMatch(int Id,Primitive Primitive,string Text,Box Bounds);

/// <summary>Indexes displayed text, never the MTEXT formatting codes. Search normalization
/// is separate from source text, font selection and geometry.</summary>
public sealed class DrawingTextSearch
{
    private sealed record Entry(DrawingTextMatch Match,string Normalized);
    private readonly Entry[] entries;
    private readonly Dictionary<string,List<int>> numbers=new(StringComparer.Ordinal);
    private static readonly Regex NumberToken=new(@"(?<![\p{L}\p{N}_.])\d+(?:\s*[/.-]\s*\d+)*(?:[A-Za-z])?(?![\p{L}\p{N}_])",RegexOptions.Compiled|RegexOptions.CultureInvariant);
    private static readonly Regex Separator=new(@"\s*([/.-])\s*",RegexOptions.Compiled|RegexOptions.CultureInvariant);
    public int Count=>entries.Length;
    public DrawingTextSearch(IEnumerable<Primitive> primitives,Func<Primitive,Box>? bounds=null)
    {
        entries=primitives.Where(p=>p.Kind==PrimitiveKind.Text).Select((p,i)=> {
            string value=p.TextData is { Runs.Length:>0 } data?string.Concat(data.Runs.Select(r=>r.Value)):p.Text;
            return new Entry(new(i,p,value,bounds?.Invoke(p)??p.Bounds),Normalize(value));
        }).ToArray();
        for(int i=0;i<entries.Length;i++)
            foreach(string number in Tokens(entries[i].Normalized).Distinct(StringComparer.Ordinal))
            { if(!numbers.TryGetValue(number,out var list)) numbers[number]=list=[]; list.Add(i); }
    }
    public DrawingTextMatch[] Find(string query,DrawingSearchMode mode,Func<Primitive,bool>? visible=null)
    {
        query=Normalize(query.Trim()); if(query.Length==0||query.Length>256) return [];
        IEnumerable<Entry> candidates;
        if(mode==DrawingSearchMode.PlotNumber)
        {
            // Accept a bare number or a label such as "खेसरा ४२/१"; multiple
            // different numbers are ambiguous and require a more specific query.
            var keys=Tokens(query).Distinct(StringComparer.Ordinal).ToArray();
            if(keys.Length!=1||!numbers.TryGetValue(keys[0],out var ids)) return [];
            candidates=ids.Select(id=>entries[id]);
        }
        else candidates=entries.Where(e=>e.Normalized.Contains(query,StringComparison.OrdinalIgnoreCase));
        return candidates.Where(e=>visible==null||visible(e.Match.Primitive)).Select(e=>e.Match).ToArray();
    }
    private static IEnumerable<string> Tokens(string value)=>NumberToken.Matches(value).Select(m=>Separator.Replace(m.Value,"$1").ToUpperInvariant());
    private static string Normalize(string value)
    {
        var b=new StringBuilder(value.Length); bool space=false;
        foreach(char c in value)
        {
            if(char.IsWhiteSpace(c)) { if(!space) b.Append(' '); space=true; continue; }
            space=false; int digit=CharUnicodeInfo.GetDecimalDigitValue(c);
            b.Append(digit>=0?(char)('0'+digit):c);
        }
        return b.ToString();
    }
}
