namespace BhuSurvey.Core.Units;

/// <summary>Local measurement choice, never written into a source drawing.</summary>
public sealed record DrawingMeasurementSettings(string Unit="unconfirmed",double InchesPerUnit=1,double Calibration=1,bool Confirmed=false,string Origin="Unconfirmed")
{
    public static DrawingMeasurementSettings Resolve(UnitDetection source,DrawingMeasurementSettings? saved)
    {
        if(saved is {Confirmed:true} && saved.Origin!="Source INSUNITS") return saved;
        if(source.RequiresConfirmation||source.Unit==null) return new();
        return new(source.Unit.Name,source.Unit.InchesPerUnit,saved?.Calibration??1,true,"Source INSUNITS");
    }
}
