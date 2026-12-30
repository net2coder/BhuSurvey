using System.Text.RegularExpressions;
using SkiaSharp;

namespace BhuSurvey.Tests;

public sealed class IconFontTests
{
    [Fact] public void EveryMappedToolbarIconExistsInTheBundledFont()
    {
        string root=Path.GetFullPath("../../../../../",AppContext.BaseDirectory);
        using var face=SKTypeface.FromFile(Path.Combine(root,"src/BhuSurvey.Android/Assets/MaterialSymbols.ttf"));
        using var font=new SKFont(face,24);
        string mappings=File.ReadAllText(Path.Combine(root,"src/BhuSurvey.Android/UI/MaterialIcons.cs"));
        var icons=Regex.Matches(mappings,"\\[\"([^\"]+)\"\\]=\"\\\\u([0-9A-Fa-f]{4})\"");
        Assert.NotEmpty(icons);
        foreach(Match icon in icons)
        {
            string glyph=char.ConvertFromUtf32(Convert.ToInt32(icon.Groups[2].Value,16));
            Assert.True(font.GetGlyphs(glyph).All(id=>id!=0),$"Missing bundled icon: {icon.Groups[1].Value}");
        }
    }
}
