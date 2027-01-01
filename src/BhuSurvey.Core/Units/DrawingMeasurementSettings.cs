namespace BhuSurvey.Core.Units;

/// <summary>Local measurement choice, never written into a source drawing.</summary>
public sealed record DrawingMeasurementSettings(string Unit="unconfirmed",double InchesPerUnit=1,double Calibration=1,bool Confirmed=false,string Origin="Unconfirmed")
{
    public static DrawingMeasurementSettings Resolve(UnitDetection source,DrawingMeasurementSettings? saved)
    {
        if(saved!=null&&(!double.IsFinite(saved.InchesPerUnit)||saved.InchesPerUnit<=0||!double.IsFinite(saved.Calibration)||saved.Calibration<=0||
            !double.IsFinite(saved.InchesPerUnit*saved.Calibration)||saved.InchesPerUnit*saved.Calibration<=0||string.IsNullOrWhiteSpace(saved.Unit))) saved=null;
        if(saved is {Confirmed:true} && saved.Origin!="Source INSUNITS") return saved;
        if(source.RequiresConfirmation||source.Unit==null) return new();
        double calibration=saved?.Calibration??1;
        double scale=source.Unit.InchesPerUnit*calibration;
        if(!double.IsFinite(scale)||scale<=0) calibration=1;
        return new(source.Unit.Name,source.Unit.InchesPerUnit,calibration,true,"Source INSUNITS");
    }
}
