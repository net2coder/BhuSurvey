namespace BhuSurvey.Core.Geometry;

/// <summary>Neumaier accumulation retains small terms when lengths or signed areas differ greatly.</summary>
public struct CompensatedSum
{
    private double sum, correction;
    public readonly double Value => sum + correction;
    public void Add(double value)
    {
        double next = sum + value;
        correction += Math.Abs(sum) >= Math.Abs(value) ? (sum - next) + value : (value - next) + sum;
        sum = next;
    }
}
