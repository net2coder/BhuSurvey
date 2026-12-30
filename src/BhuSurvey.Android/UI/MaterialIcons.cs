using Android.Content.Res;
using Android.Graphics;
namespace BhuSurvey.Android.UI;
internal sealed partial class CadIcon
{
    private static Typeface? symbolFont;
    internal static void Initialize(AssetManager assets) => symbolFont??=Typeface.CreateFromAsset(assets,"MaterialSymbols.ttf");
    private static readonly Dictionary<string,string> Symbols=new()
    {
        ["Home"]="\uE9B2",
        ["Search"]="\uEF7A",
        ["Arrow"]="\uE5C8",
        ["Back"]="\uE5C4",
        ["Chevron"]="\uE5CC",
        ["File"]="\uE873",
        ["Open"]="\uE2C8",
        ["Plot Report (PDF)"]="\uE873",
        ["Layers"]="\uE53B",
        ["Measure"]="\uE41C",
        ["Distance"]="\uE41C",
        ["Area"]="\uEA49",
        ["Snap"]="\uE55C",
        ["Fit"]="\uEA10",
        ["Scale"]="\uE85B",
        ["Units"]="\uE41C",
        ["Fonts"]="\uE167",
        ["Background"]="\uE51C",
        ["Settings"]="\uE429",
        ["Details"]="\uE88E",
        ["More"]="\uE5D4",
        ["Undo"]="\uE166",
        ["Reset"]="\uE15A",
        ["Close"]="\uE5CD",
        ["Check"]="\uE668",
        ["Manual"]="\uEBBB",
        ["Store"]="\uEA12",
        ["Map"]="\uE55B",
        ["Account"]="\uF0D3",
        ["Notification"]="\uE7F5",
        ["Download"]="\uF090",
        ["Unavailable"]="\uE2C1",
        ["Endpoint"]="\uE3C6",
        ["Midpoint"]="\uE86B",
        ["Intersection"]="\uE5CD",
        ["Center"]="\uEF4A",
        ["Nearest"]="\uE55C",
        ["Perpendicular"]="\uE22F",
        ["Help"]="\uF0E2",
        ["Report"]="\uE873",
        ["Bantwara"]="\uE9B0",
        ["Calculator"]="\uEA5F",
        ["Collapse"]="\uE5CF",
    };
}
