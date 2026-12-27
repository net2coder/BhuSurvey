using System.Globalization;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Scene;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Core.Field;

/// <summary>Optional user-entered form data. Never inferred from geometry or treated as verified ownership.</summary>
public sealed record PlotReportDetails
{
    public string Mauza { get; init; } = "";
    public string Thana { get; init; } = "";
    public string Raiyat { get; init; } = "";
    public string Father { get; init; } = "";
    public string ReportNumber { get; init; } = "";
    public string Khata { get; init; } = "";
    public string Jamabandi { get; init; } = "";
    public string RecordedArea { get; init; } = "";
    public string NorthNeighbor { get; init; } = "";
    public string SouthNeighbor { get; init; } = "";
    public string EastNeighbor { get; init; } = "";
    public string WestNeighbor { get; init; } = "";
    public string Surveyor { get; init; } = "";
    public string Phone { get; init; } = "";
    public string Address { get; init; } = "";
}

public sealed record ReportNorth(Vec2 Direction, bool Established, string Evidence)
{
    public static ReportNorth From(SourceDrawingMetadata metadata)
    {
        var directions=new List<Vec2>();
        foreach(var geo in metadata.Geolocation.Where(g=>g.Type=="GEODATA"))
        {
            // Mesh reprojection and a non-planar up vector cannot establish one planar north direction.
            string? Field(string key)=>geo.Values.FirstOrDefault(v=>v.Name==key)?.Value;
            if(Field("ReportNorthBasis")!="ModelSpace")continue;
            var values=(Field("NorthDirection")??"").Split(',');
            var up=(Field("UpDirection")??"").Split(',');
            if(values.Length!=2 || up.Length!=3 || Field("MeshFaces") is not (null or "0"))continue;
            bool Parse(string s,out double n)=>double.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out n)&&double.IsFinite(n);
            if(!Parse(values[0],out double x)||!Parse(values[1],out double y)||!Parse(up[0],out double ux)||!Parse(up[1],out double uy)||!Parse(up[2],out double uz)||Math.Abs(ux)>1e-12||Math.Abs(uy)>1e-12||Math.Abs(uz-1)>1e-12)continue;
            var n=new Vec2(x,y); if(n.Length>1e-12)directions.Add(n/n.Length);
        }
        if(directions.Count>0&&directions.All(n=>(n-directions[0]).Length<1e-10))return new(directions[0],true,"North from drawing GEODATA; source orientation, not a field verification.");
        return new(new(0,1),false,"Drawing +Y up. Geographic north has not been verified.");
    }
    public Vec2 Orient(Vec2 delta) => new(delta.Dot(new(Direction.Y,-Direction.X)),delta.Dot(Direction));
}

public sealed record PlotReport(string DrawingName,string PlotNumber,string SelectionName,ReportRegion Original,ReportRegion? Portion,
    DrawingMeasurementSettings Settings,ReportNorth North,DateTimeOffset GeneratedAt)
{
    public PlotReportDetails Details { get; init; } = new();
    public double FeetPerUnit=>Settings.InchesPerUnit*Settings.Calibration/12;
    public double OriginalArea=>Original.Area*FeetPerUnit*FeetPerUnit;
    public double SelectedArea=>(Portion??Original).Area*FeetPerUnit*FeetPerUnit;
    public double RemainingArea=>OriginalArea-SelectedArea;
    public double Percentage=>SelectedArea/OriginalArea*100;
    public string Type=>Portion==null?"Full Plot":"Selected Portion";
    public string Filename
    {
        get
        {
            string Safe(string value) { var chars=value.Select(c=>char.IsLetterOrDigit(c)||c is '-' or '_'?c:'_').ToArray(); return new string(chars).Trim('_'); }
            string name=Safe(Path.GetFileNameWithoutExtension(DrawingName)); if(name.Length>70)name=name[..70];
            string plot=Safe(PlotNumber); if(plot.Length>45)plot=plot[..45];
            return $"{(name.Length>0?name:"Drawing")}_Plot_{(plot.Length>0?plot:"Unlabelled")}_{(Portion==null?"":"Selected_Portion_")}Report.pdf";
        }
    }
    public static PlotReport Create(string drawing,string number,AreaBoundary parent,AreaBoundary? portion,DrawingMeasurementSettings settings,
        SourceDrawingMetadata metadata,string selection="",CancellationToken token=default)
    {
        if(!settings.Confirmed || !double.IsFinite(settings.InchesPerUnit*settings.Calibration) || settings.InchesPerUnit<=0||settings.Calibration<=0)
            throw new ArgumentException("Confirm drawing units and calibration before generating a report.");
        var original=new ReportRegion(parent,token); var selected=portion==null?null:new ReportRegion(portion,token);
        if(selected!=null&&!original.Covers(selected,token))throw new ArgumentException("The selected portion is not wholly inside its original plot. Reselect a valid portion.");
        if(selected!=null && selected.Area>=original.Area-original.Tolerance*original.Perimeter*4)selected=null;
        var report=new PlotReport(drawing,number,selection,original,selected,settings,ReportNorth.From(metadata),DateTimeOffset.Now);
        if(!double.IsFinite(report.OriginalArea+report.SelectedArea+original.Perimeter*report.FeetPerUnit)||report.OriginalArea<=0||report.RemainingArea<0)
            throw new ArgumentException("Report measurements exceed the supported numeric range.");
        if(Math.Abs(report.SelectedArea+report.RemainingArea-report.OriginalArea)>report.OriginalArea*1e-12)
            throw new ArgumentException("The selected and remaining areas do not conserve the original plot area.");
        return report;
    }
}
