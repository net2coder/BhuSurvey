namespace BhuSurvey.Core.Units;

public sealed record SourceUnit(int Code,string Name,string Label,double InchesPerUnit);
public sealed record UnitDetection(int? InsUnits,int? ModelBlockUnits,SourceUnit? Unit,string? ConfirmationReason)
{
    public bool RequiresConfirmation => ConfirmationReason!=null || Unit==null;
    public static UnitDetection Unknown(string reason) => new(null,null,null,reason);
}

public static class DrawingUnitDetection
{
    // INSUNITS values, including the distinct US survey definitions. Never use MEASUREMENT,
    // DIMLFAC, a viewport ratio, a geolocation transform, or apparent geometry size as units.
    public static SourceUnit? FromCode(int? code) => code switch
    {
        1=>new(1,"in","Inches",1), 2=>new(2,"ft","Feet",12), 3=>new(3,"mi","Miles",63360),
        4=>new(4,"mm","Millimetres",1/25.4), 5=>new(5,"cm","Centimetres",10/25.4),
        6=>new(6,"m","Metres",1000/25.4), 7=>new(7,"km","Kilometres",1e6/25.4),
        8=>new(8,"µin","Microinches",1e-6), 9=>new(9,"mil","Mils",.001), 10=>new(10,"yd","Yards",36),
        11=>new(11,"Å","Angstroms",1e-7/25.4), 12=>new(12,"nm","Nanometres",1e-6/25.4),
        13=>new(13,"µm","Microns",.001/25.4), 14=>new(14,"dm","Decimetres",100/25.4),
        15=>new(15,"dam","Decametres",1e4/25.4), 16=>new(16,"hm","Hectometres",1e5/25.4),
        17=>new(17,"Gm","Gigametres",1e12/25.4), 18=>new(18,"au","Astronomical units",149597870700d*1000/25.4),
        19=>new(19,"ly","Light years",9460730472580800d*1000/25.4),
        20=>new(20,"pc","Parsecs",3.0856775814913673e16*1000/25.4),
        21=>new(21,"ftUS","US survey feet",1200d/3937*1000/25.4),
        22=>new(22,"inUS","US survey inches",100d/3937*1000/25.4),
        23=>new(23,"ydUS","US survey yards",3600d/3937*1000/25.4),
        24=>new(24,"miUS","US survey miles",6336000d/3937*1000/25.4), _=>null
    };
    public static UnitDetection Detect(int? insUnits,int? modelBlockUnits,int? linearFormat=null)
    {
        var unit=FromCode(insUnits);
        string? reason=insUnits==null?"INSUNITS is absent or unreadable. Confirm what one drawing unit represents.":
            insUnits==0?"INSUNITS is unitless. Confirm what one drawing unit represents.":
            unit==null?$"INSUNITS {insUnits} is unsupported. Confirm the drawing units.":null;
        if(unit!=null && modelBlockUnits is >0 && modelBlockUnits!=insUnits)
            reason=$"INSUNITS declares {unit.Label}, but the model-space block declares {FromCode(modelBlockUnits)?.Label??$"code {modelBlockUnits}"}. Confirm the intended units.";
        if(unit!=null && linearFormat is 3 or 4 && insUnits is not (1 or 22))
            reason=$"INSUNITS declares {unit.Label}, but LUNITS uses an inch-based engineering/architectural display. Confirm the intended units.";
        return new(insUnits,modelBlockUnits,unit,reason);
    }
    public static double InchesForName(string name,double custom=1) =>
        UnitService.Presets.FirstOrDefault(p=>p.Name==name)?.InchesPerUnit ??
        Enumerable.Range(1,24).Select(FromCodeValue).FirstOrDefault(u=>u?.Name==name)?.InchesPerUnit ?? custom;
    private static SourceUnit? FromCodeValue(int code) => FromCode(code);
}
