using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private AreaBoundary? labeledBoundary;
    private AreaLabelAnchor? singleAreaAnchor;
    private int annotatedRevision=-1;
    private AreaBoundary? annotatedBoundary;
    private double annotatedScale;
    private bool annotatedDistance;

    private void SetSingleAreaAnchor(AreaBoundary? boundary,AreaLabelAnchor? anchor)
    { labeledBoundary=boundary; singleAreaAnchor=anchor; }

    private void UpdateMeasurementAnnotations()
    {
        bool distance=!areaMode&&!calibrating&&ReferenceEquals(canvas.MeasurePoints,measurement.Points);
        var boundary=areaMode&&!UseMultiPlots&&!calibrating&&fieldCanvasActions==null?canvas.AreaBoundary:null;
        canvas.LabeledMeasurePoints=distance?measurement.Points:null; canvas.LabeledAreaBoundary=boundary;
        double scale=fileOptions.InchesPerUnit*fileOptions.Calibration;
        if(boundary!=labeledBoundary)
        {
            // Manual straight boundaries need placement only once. Analytic
            // curved boundaries receive their certified anchor from detection.
            SetSingleAreaAnchor(boundary,boundary is {HasCurves:false}?AreaLabelAnchor.Create(boundary):null);
        }
        canvas.SingleAreaLabel=boundary!=null&&singleAreaAnchor!=null?(boundary,singleAreaAnchor,FormatArea()):null;
        if(annotatedRevision==measurement.Revision&&annotatedBoundary==boundary&&annotatedScale==scale&&annotatedDistance==distance) return;
        annotatedRevision=measurement.Revision; annotatedBoundary=boundary; annotatedScale=scale; annotatedDistance=distance;
        var labels=new List<(Vec2 A,Vec2 B,string Text)>();
        if(distance)
            for(int i=0;i<measurement.Segments.Count;i++) labels.Add((measurement.Points[i],measurement.Points[i+1],UnitService.FormatFeetInches(measurement.Segments[i].Inches)));
        // Display rings tessellate curves. Never label their chords as true CAD
        // edge lengths; the area itself still comes from analytic integration.
        else if(boundary is {HasCurves:false}) foreach(var ring in boundary.Rings)
            for(int i=0;i<ring.Length;i++)
            {
                var a=ring[i]; var b=ring[(i+1)%ring.Length]; double feet=Vec2.Distance(a,b)*scale/12;
                if(double.IsFinite(feet)) labels.Add((a,b,feet.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+" ft"));
            }
        canvas.MeasurementLabels=labels.ToArray();
    }
}
