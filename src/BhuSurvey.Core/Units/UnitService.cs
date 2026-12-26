using System.Globalization;
using System.Text.RegularExpressions;

namespace BhuSurvey.Core.Units;

public sealed record DrawingUnit(string Name,double InchesPerUnit);
public static partial class UnitService
{
    public const double InchesPerKadi=7.92;
    public static IReadOnlyList<DrawingUnit> Presets { get; }=[new("kadi",7.92),new("ft",12),new("in",1),new("mm",1/25.4),new("m",1000/25.4)];
    public static double ToInches(double drawn,double inchesPerUnit,double calibrationFactor=1) => drawn*inchesPerUnit*calibrationFactor;
    public static string FormatFeetInches(double inches)
    {
        if(!double.IsFinite(inches) || Math.Abs(inches)>1e12) return "Out of range";
        long ticks=(long)Math.Round(Math.Abs(inches)*16,MidpointRounding.AwayFromZero);
        long feet=ticks/192,whole=ticks%192/16,numerator=ticks%16,denominator=16;
        while(numerator>0 && numerator%2==0) { numerator/=2; denominator/=2; }
        string fraction=numerator==0?"":$" {numerator}/{denominator}";
        return $"{(inches<0&&ticks!=0?"−":"")}{feet}' {whole}{fraction}\"";
    }
    public static string FormatKadi(double inches) => (inches/InchesPerKadi).ToString("0.###",CultureInfo.InvariantCulture)+" kadi";
    public static string Format(double inches) => FormatFeetInches(inches)+"  ·  "+FormatKadi(inches);

    /// <summary>Readable decimal presentation only; never used for stored measurements.</summary>
    public static string FormatDecimal(double value,int places=3)
    {
        if(places is <0 or >12) throw new ArgumentOutOfRangeException(nameof(places));
        if(!double.IsFinite(value)) return "Out of range";
        double rounded=Math.Round(value,places,MidpointRounding.AwayFromZero);
        if(rounded==0) return "0"; // Suppress negative zero from floating-point residue.
        return rounded.ToString(places==0?"#,0":"#,0."+new string('#',places),CultureInfo.InvariantCulture);
    }

    /// <summary>Plain numbers are inches, regardless of drawing units. Decimal separator is a dot.</summary>
    public static bool TryParse(string? input,out double inches,out string error)
    {
        inches=0; error="Enter a distance such as 10' 6 1/2\", 126, or 25 kadi.";
        if(string.IsNullOrWhiteSpace(input)||input.Length>128) return false;
        string text=input.Trim().Replace('′','\'').Replace('’','\'').Replace('″','"').Replace('”','"').Replace('−','-').Replace('\u00a0',' ').Replace("½"," 1/2").Replace("¼"," 1/4").Replace("¾"," 3/4").ToLowerInvariant();
        text=text.Trim(); double sign=1; if(text.StartsWith('-')||text.StartsWith('+')) { sign=text[0]=='-'?-1:1; text=text[1..].Trim(); }
        if(text.EndsWith("kadi")) { if(!Number(text[..^4].Trim(),out inches)) return false; inches*=InchesPerKadi; }
        else if(text.EndsWith("ft")) { if(!Number(text[..^2].Trim(),out inches)) return false; inches*=12; }
        else
        {
            text=text.Replace("inches","\"").Replace("inch","\"");
            if(text.EndsWith("in")) text=text[..^2].Trim()+"\"";
            int foot=text.IndexOf('\'');
            if(foot>=0)
            {
                if(!Number(text[..foot].Trim(),out double feet)) return false;
                string remainder=text[(foot+1)..].Trim(); if(remainder.EndsWith('"')) remainder=remainder[..^1].Trim();
                double rest=0; if(remainder.Length>0&&!Number(remainder,out rest)) return false;
                inches=feet*12+rest;
            }
            else { if(text.EndsWith('"')) text=text[..^1].Trim(); if(!Number(text,out inches)) return false; }
        }
        inches*=sign;
        if(!double.IsFinite(inches)||Math.Abs(inches)>1e12) { error="Distance must be finite and no larger than 1 trillion inches."; inches=0; return false; }
        error=""; return true;
    }
    private static bool Number(string text,out double value)
    {
        value=0; var match=NumberPattern().Match(text); if(!match.Success) return false;
        if(match.Groups["decimal"].Success) return double.TryParse(match.Groups["decimal"].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value)&&double.IsFinite(value);
        if(!double.TryParse(match.Groups["num"].Value,NumberStyles.None,CultureInfo.InvariantCulture,out double n)||!double.TryParse(match.Groups["den"].Value,NumberStyles.None,CultureInfo.InvariantCulture,out double d)||d==0) return false;
        double whole=0; if(match.Groups["whole"].Success&&!double.TryParse(match.Groups["whole"].Value,NumberStyles.None,CultureInfo.InvariantCulture,out whole)) return false;
        value=whole+n/d; return double.IsFinite(value);
    }
    [GeneratedRegex(@"^(?:(?<decimal>(?:\d+(?:\.\d*)?|\.\d+))|(?:(?<whole>\d+)\s+)?(?<num>\d+)\s*/\s*(?<den>\d+))$",RegexOptions.CultureInvariant)]
    private static partial Regex NumberPattern();
}
