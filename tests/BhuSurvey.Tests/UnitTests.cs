using BhuSurvey.Core.Units;

namespace BhuSurvey.Tests;

public class UnitTests
{
    [Theory]
    [InlineData(126,"10' 6\"")]
    [InlineData(126.5,"10' 6 1/2\"")]
    [InlineData(11.9375,"0' 11 15/16\"")]
    [InlineData(11.96875,"1' 0\"")]
    [InlineData(119.999,"10' 0\"")]
    [InlineData(0.03125,"0' 0 1/16\"")]
    [InlineData(-.001,"0' 0\"")]
    [InlineData(-126.5,"−10' 6 1/2\"")]
    [InlineData(0,"0' 0\"")]
    public void FormatRoundsTotalSixteenthsBeforeSplitting(double inches,string expected) => Assert.Equal(expected,UnitService.FormatFeetInches(inches));
    [Theory]
    [InlineData("10'6\"",126)] [InlineData("10' 6 1/2\"",126.5)] [InlineData("10.5'",126)] [InlineData("126",126)]
    [InlineData("25 kadi",198)] [InlineData("100 KADI",792)] [InlineData("1/2",.5)] [InlineData("-10' 6\"",-126)]
    [InlineData("10′ 6½″",126.5)] [InlineData("6 1/2 in",6.5)] [InlineData(".5 ft",6)] [InlineData("0",0)]
    public void ParseAcceptedDistances(string input,double expected)
    {
        Assert.True(UnitService.TryParse(input,out double inches,out string error),error); Assert.Equal(expected,inches,9);
    }
    [Theory] [InlineData("")] [InlineData("NaN")] [InlineData("Infinity")] [InlineData("1/0")] [InlineData("10' -6\"")] [InlineData("3 dogs")] [InlineData("1,000")] [InlineData("10''")] [InlineData("--1")] [InlineData("1e40")]
    public void RejectMalformedInput(string input) => Assert.False(UnitService.TryParse(input,out _,out _));
    [Fact] public void KadiAndMetricPresetsConvertCorrectly()
    {
        Assert.Equal(792,UnitService.ToInches(100,7.92),9); Assert.Equal("66' 0\"",UnitService.FormatFeetInches(UnitService.ToInches(100,7.92)));
        Assert.Equal(1,UnitService.ToInches(25.4,UnitService.Presets.Single(u=>u.Name=="mm").InchesPerUnit),10);
        Assert.Equal(1000/25.4,UnitService.ToInches(1,UnitService.Presets.Single(u=>u.Name=="m").InchesPerUnit),10);
    }
    [Fact] public void FormatParseRoundTripsWithinHalfASixteenth()
    {
        var random=new Random(77); for(int i=0;i<10000;i++) { double original=(random.NextDouble()-.5)*1e6; Assert.True(UnitService.TryParse(UnitService.FormatFeetInches(original),out double parsed,out _)); Assert.InRange(Math.Abs(original-parsed),0,1d/32+1e-8); }
    }
    [Theory]
    [InlineData(1e-200,1e-200)]
    [InlineData(1e200,1e200)]
    [InlineData(12,0)]
    [InlineData(double.NaN,1)]
    public void UnusableSavedScaleFallsBackToVerifiedSourceUnits(double inches,double scale)
    {
        var source=DrawingUnitDetection.Detect(2,2);
        var settings=DrawingMeasurementSettings.Resolve(source,new("custom",inches,scale,true,"User confirmed"));
        Assert.Equal("ft",settings.Unit); Assert.Equal(12,settings.InchesPerUnit); Assert.Equal(1,settings.Calibration);
        Assert.True(settings.Confirmed);
        var unknown=DrawingMeasurementSettings.Resolve(UnitDetection.Unknown("Missing units"),new("custom",inches,scale,true,"User confirmed"));
        Assert.False(unknown.Confirmed);
    }
}
