using BhuSurvey.Core.Units;

namespace BhuSurvey.Tests;

public class MeasurementDisplayTests
{
    [Theory]
    [InlineData(678.3888265589147,3,"678.389")]
    [InlineData(646.7999999999884,3,"646.8")]
    [InlineData(-204.59999999999127,3,"-204.6")]
    [InlineData(342.4464551736605,2,"342.45")]
    [InlineData(-0.00000000001,3,"0")]
    [InlineData(12345.9999,3,"12,346")]
    [InlineData(1.2345,3,"1.235")]
    [InlineData(-1.2345,3,"-1.235")]
    public void DecimalReadoutsRoundWithoutFloatingPointNoise(double value,int places,string expected) =>
        Assert.Equal(expected,UnitService.FormatDecimal(value,places));

    [Fact]
    public void DisplayRoundingDoesNotChangeTheCalibratedMeasurement()
    {
        var chain=new Core.Tools.MeasurementChain(); chain.SetConversion(7.92,1);
        chain.Add(new(0,0)); chain.Add(new(81.6666666666652,-25.8333333333322));
        var original=chain.Segments[0];
        Assert.Equal("646.8",UnitService.FormatDecimal(original.DxInches));
        Assert.Equal("-204.6",UnitService.FormatDecimal(original.DyInches));
        Assert.Equal(original,chain.Segments[0]);
        Assert.Equal(original.Inches,chain.TotalInches);
    }
}
