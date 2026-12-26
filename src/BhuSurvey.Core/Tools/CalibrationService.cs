namespace BhuSurvey.Core.Tools;

public readonly record struct CalibrationResult(double Adjustment,double Factor);
public static class CalibrationService
{
    public static CalibrationResult Compute(double drawnDistance,double inchesPerUnit,double currentFactor,double realInches)
    {
        if(!double.IsFinite(drawnDistance)||drawnDistance<=1e-12 || !double.IsFinite(inchesPerUnit)||inchesPerUnit<=0 || !double.IsFinite(currentFactor)||currentFactor<=0 || !double.IsFinite(realInches)||realInches<=0)
            throw new ArgumentException("Choose two different reference points and enter a positive real distance.");
        // Solve directly from the reference. An already-large current factor must not
        // overflow an intermediate product or introduce repeated-calibration drift.
        double factor=(realInches/drawnDistance)/inchesPerUnit;
        double adjustment=factor/currentFactor;
        if(!double.IsFinite(factor)||factor<1e-12||factor>1e12) throw new ArgumentException("This scale is outside the supported range. Check the drawing unit and reference distance.");
        return new(adjustment,factor);
    }
}
