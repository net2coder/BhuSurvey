using System.Globalization;

namespace BhuSurvey.Core.Units;

public static class AreaUnits
{
    public static double SquareInches(double drawingArea, double inchesPerUnit, double calibration)
    {
        double scale = inchesPerUnit * calibration;
        double result = drawingArea * scale * scale;
        if (!double.IsFinite(result) || result <= 0 || inchesPerUnit <= 0 || calibration <= 0) throw new ArgumentOutOfRangeException(nameof(drawingArea));
        return result;
    }
    public static double Convert(double squareInches, string unit, double customInchesPerUnit = 1)
    {
        double inches = DrawingUnitDetection.InchesForName(unit,customInchesPerUnit);
        double result = squareInches / (inches * inches);
        if (!double.IsFinite(result) || inches <= 0) throw new ArgumentOutOfRangeException(nameof(squareInches));
        return result;
    }
    public static string Symbol(string unit) => unit == "custom" ? "unit²" : unit + "²";
    public static string Format(double value, string unit) => value.ToString("G12", CultureInfo.InvariantCulture) + " " + Symbol(unit);
}
