using System.Globalization;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private const string AutoAreaClosurePreference = "measurement.autoAreaOnClosure";
    private void ShowAdvancedSettings()
    {
        var panel = new LinearLayout(this) { Orientation = Orientation.Vertical };
        var settings = Card(0, theme.Soft);
        settings.AddView(SettingRow("Multi-Plot Area Detection",
            "Retain and display multiple plot area measurements simultaneously, with individual colors and area labels.",
            "Area", Toggle(multiPlotEnabled, "Multi-Plot Area Detection", SetMultiPlotEnabled)));
        settings.AddView(SettingRow("Auto Area on Closure",
            "Automatically calculate and display the enclosed area when progressively measured distance segments form a closed boundary.",
            "Area", Toggle(measurement.AutoAreaOnClosure, "Auto Area on Closure", enabled =>
            {
                preferences.SetBool(AutoAreaClosurePreference, enabled);
                measurement.AutoAreaOnClosure = enabled;
                UpdateMeasurement();
            })));
        panel.AddView(settings);
        AddSection(panel, Text("Both options are off by default and independent. Multi-Plot retains verified CAD plot areas, initially in ft². Auto Area on Closure uses measured straight segments and your drawing units/reference scale; snap to a previous point or edge to close each region. Existing subdivision tools are unchanged.", 12, theme.Muted));
        ShowSheet("Advanced Settings", "Independent measurement options · off by default", panel);
    }

    private static string RegionArea(MeasuredRegion region, MeasurementChain chain)
    {
        try { return AreaUnits.Format(region.SquareFeet(chain.InchesPerUnit, chain.CalibrationFactor), "ft"); }
        catch (ArgumentOutOfRangeException) { return "Area exceeds unit range"; }
    }
    private static string RegionPerimeter(MeasuredRegion region, MeasurementChain chain)
    {
        double value = region.PerimeterFeet(chain.InchesPerUnit, chain.CalibrationFactor);
        return double.IsFinite(value) ? value.ToString("G12", CultureInfo.InvariantCulture) + " ft" : "Perimeter exceeds unit range";
    }
    private void RefreshClosureOverlay()
    {
        bool visible = measurement.AutoAreaOnClosure && !areaMode && !calibrating && ReferenceEquals(canvas.MeasurePoints, measurement.Points);
        canvas.ClosureMeasurement = visible ? measurement : null;
        canvas.ClosureRegions = visible ? measurement.ClosedRegions.Select((r, i) => (r, $"{i + 1} · {RegionArea(r, measurement)}")).ToArray() : [];
    }
    private void AppendClosureSummary()
    {
        if (!measurement.AutoAreaOnClosure || areaMode || calibrating) return;
        if (measurement.ClosureMessage is { } error) measureDetails.Text += "\n" + error;
        else if (measurement.ClosedRegions.Count > 0)
        {
            var latest = measurement.ClosedRegions[^1];
            measureDetails.Text += $"\nArea {measurement.ClosedRegions.Count} · {RegionArea(latest, measurement)} · perimeter {RegionPerimeter(latest, measurement)}";
        }
    }
    private void AddClosureDetails(LinearLayout panel, ref string exact, Action dismiss)
    {
        if (!measurement.AutoAreaOnClosure) return;
        foreach (var (region, number) in measurement.ClosedRegions.Select((r, i) => (r, i + 1)))
        {
            AddSection(panel, InformationCard($"Measured region {number}", RegionArea(region, measurement), "Perimeter " + RegionPerimeter(region, measurement)));
            AddSection(panel,Button($"PDF for region {number}",()=> {dismiss();GeneratePlotReportFor(region.Boundary,true);}));
            try { exact += FormattableString.Invariant($"\n\nRegion {number}: {region.SquareFeet(measurement.InchesPerUnit, measurement.CalibrationFactor):R} ft²\nPerimeter: {region.PerimeterFeet(measurement.InchesPerUnit, measurement.CalibrationFactor):R} ft"); }
            catch (ArgumentOutOfRangeException) { exact += $"\n\nRegion {number}: area exceeds unit range"; }
        }
        AddSection(panel, Text("Regions follow explicitly closed measured paths. Crossings, overlapping edges and degenerate loops are rejected. Coordinates and the source drawing are not edited.", 12, theme.Muted));
    }
    private void ShowMeasurementPointEditor(int selected = 0)
    {
        if (!measurement.AutoAreaOnClosure || measurement.Points.Count == 0) return;
        selected = Math.Clamp(selected, 0, measurement.Points.Count - 1);
        var point = measurement.Points[selected];
        var panel = new LinearLayout(this) { Orientation = Orientation.Vertical };
        AddSection(panel, Text("Edit a measured point in original CAD drawing coordinates. Moving a closure endpoint away from its matching point opens that region. The DWG is unchanged.", 12, theme.Muted));
        var x = FieldInput(panel, "Point X", point.X.ToString("R", CultureInfo.InvariantCulture));
        var y = FieldInput(panel, "Point Y", point.Y.ToString("R", CultureInfo.InvariantCulture));
        AlertDialog? sheet = null;
        var navigation = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        var previous = Button("Previous point", () => { sheet?.Dismiss(); ShowMeasurementPointEditor(selected - 1); }); previous.Enabled = selected > 0;
        var next = Button("Next point", () => { sheet?.Dismiss(); ShowMeasurementPointEditor(selected + 1); }); next.Enabled = selected < measurement.Points.Count - 1;
        navigation.AddView(previous, new LinearLayout.LayoutParams(0, -2, 1)); navigation.AddView(next, new LinearLayout.LayoutParams(0, -2, 1)); AddSection(panel, navigation);
        var apply = FilledButton("Apply point", () =>
        {
            if (!double.TryParse(x.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var px) || !double.IsFinite(px)) { x.Error = "Enter a finite CAD coordinate."; return; }
            if (!double.TryParse(y.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var py) || !double.IsFinite(py)) { y.Error = "Enter a finite CAD coordinate."; return; }
            if (!measurement.MovePoint(selected, new(px, py))) { x.Error = "Choose a distinct point within numeric range."; return; }
            UpdateMeasurement(); sheet?.Dismiss();
        });
        AddSection(panel, Button("Remove point", () => { measurement.RemovePoint(selected); UpdateMeasurement(); sheet?.Dismiss(); }));
        sheet = ShowSheet($"Measurement point {selected + 1} of {measurement.Points.Count}", "Coordinates · " + fileOptions.Unit, panel, apply);
    }
}
