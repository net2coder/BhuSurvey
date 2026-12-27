using Android.Views;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private const string MultiPlotPreference = "measurement.multiPlotAreaDetection";
    private bool multiPlotEnabled;
    private MultiPlotAreaSession? multiPlots;
    private PlotMeasurementSeed[]? pendingMultiPlotSeeds;
    private Vec2? lastAutoAreaPoint;
    private string multiPlotUnit = "ft";
    private Button clearPlotsButton = null!, resetMeasureButton = null!, cancelMeasureButton = null!;
    private bool UseMultiPlots => multiPlotEnabled && areaMode && !manualArea && !calibrating && !captureFieldPlot && fieldCanvasActions == null;
    private string ActiveAreaUnit => UseMultiPlots ? multiPlotUnit : areaDisplayUnit;

    private string DetectedPlotArea(DetectedPlot plot)
    {
        try { return AreaUnits.Format(AreaUnits.Convert(AreaUnits.SquareInches(plot.Boundary.SquareDrawingUnits, fileOptions.InchesPerUnit, fileOptions.Calibration), multiPlotUnit, fileOptions.InchesPerUnit), multiPlotUnit); }
        catch (ArgumentOutOfRangeException) { return "Area exceeds unit range"; }
    }

    private void RefreshMultiPlotOverlay()
    {
        canvas.DetectedPlots = UseMultiPlots && multiPlots != null
            ? multiPlots.Plots.Select(p => (p, $"{p.Seed.ColorId + 1} · {DetectedPlotArea(p)}")).ToArray() : [];
        if (UseMultiPlots)
        {
            if (multiPlots != null) areaBoundary = multiPlots.Plots.LastOrDefault()?.Boundary;
            canvas.AreaBoundary = null; // Its colored overlay owns the highlight.
        }
        clearPlotsButton.Visibility = UseMultiPlots ? ViewStates.Visible : ViewStates.Gone;
        clearPlotsButton.Enabled = multiPlots?.Plots.Count > 0 || pendingMultiPlotSeeds?.Length > 0;
        clearPlotsButton.Alpha = clearPlotsButton.Enabled ? 1 : .35f;
        resetMeasureButton.Visibility = undoButton.Visibility = UseMultiPlots ? ViewStates.Gone : ViewStates.Visible;
        int actionPadding = Dp(UseMultiPlots ? 8 : 12);
        if (cancelMeasureButton.PaddingLeft != actionPadding)
        {
            cancelMeasureButton.SetPadding(actionPadding, 0, actionPadding, 0);
            finishButton.SetPadding(actionPadding, 0, actionPadding, 0);
        }
    }

    private void ReleaseMultiPlots()
    {
        multiPlots?.Clear(); multiPlots = null; pendingMultiPlotSeeds = null; areaPickFailed = false;
        areaDetector?.ClearRetainedResults(); canvas.DetectedPlots = [];
    }

    private void ClearMultiPlots()
    {
        CancelAreaWork(); ReleaseMultiPlots(); lastAutoAreaPoint = null;
        areaBoundary = canvas.AreaBoundary = null; areaMessage = "Tap inside a closed plot";
        UpdateMeasurement();
    }

    private void SetMultiPlotEnabled(bool enabled)
    {
        CancelAreaWork(); areaPickFailed = false; multiPlotEnabled = enabled; preferences.SetBool(MultiPlotPreference, enabled);
        if (!enabled)
        {
            if (!manualArea && multiPlots?.Plots.LastOrDefault() is { } last) { areaBoundary = last.Boundary; lastAutoAreaPoint = last.Seed.Point; SetSingleAreaAnchor(last.Boundary,last.Detection.Label); }
            ReleaseMultiPlots();
            if (!calibrating && fieldCanvasActions == null) canvas.AreaBoundary = areaMode ? areaBoundary : null;
            areaMessage = areaBoundary == null ? "Tap inside a closed plot" : "Closed boundary detected";
        }
        else if (!manualArea && areaBoundary != null)
        {
            // Adopt an already measured single plot without modifying its geometry.
            pendingMultiPlotSeeds = lastAutoAreaPoint is { } point ? [new(point, 0)] : [];
            RestoreMultiPlots(areaBoundary);
        }
        UpdateMeasurement();
    }

    private async void RestoreMultiPlots(AreaBoundary? previousSingle = null)
    {
        if (!multiPlotEnabled || pendingMultiPlotSeeds == null || canvas.Renderer == null || loading != null) return;
        previousSingle ??= !manualArea ? areaBoundary : null;
        var seeds = pendingMultiPlotSeeds;
        CancelAreaWork(); var request = new CancellationTokenSource(); areaRequest = request; areaBusy = true;
        var scene = canvas.Renderer.Scene; var visible = scene.Layers.Select(l => l.Visible).ToArray();
        string layerKey = string.Concat(visible.Select(v => v ? '1' : '0'));
        var cached = areaScene == scene && areaLayerKey == layerKey ? areaDetector : null;
        UpdateMeasurement();
        try
        {
            var restored = await Task.Run(() =>
            {
                var detector = cached ?? new AreaDetector(scene, visible, request.Token);
                if (seeds.Length == 0 && previousSingle != null && AreaLabelAnchor.Create(previousSingle) is { } label)
                    seeds = [new(label.Point, 0)];
                return MultiPlotAreaSession.Restore(detector, seeds, request.Token);
            }, request.Token);
            if (destroyed || request.IsCancellationRequested || areaRequest != request || canvas.Renderer?.Scene != scene || !multiPlotEnabled) return;
            multiPlots = restored; areaDetector = restored.Detector; areaScene = scene; areaLayerKey = layerKey; pendingMultiPlotSeeds = null;
            if (!manualArea) { areaBoundary = restored.Plots.LastOrDefault()?.Boundary; lastAutoAreaPoint = restored.Plots.LastOrDefault()?.Seed.Point; }
            areaMessage = "Tap inside a closed plot";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            global::Android.Util.Log.Error("BhuSurvey", "Retained plot restoration failed: " + ex);
            if (!destroyed && areaRequest == request) { ReleaseMultiPlots(); areaBoundary = null; areaMessage = "Plot measurements could not be restored. Tap inside each plot to retry."; }
        }
        finally { if (areaRequest == request) { areaRequest = null; areaBusy = false; if (!destroyed) UpdateMeasurement(); } request.Dispose(); }
    }

    private void ShowMultiPlotDetails(int index = -1)
    {
        if (multiPlots == null || multiPlots.Plots.Count == 0) return;
        int count = multiPlots.Plots.Count;
        index = index < 0 ? count - 1 : Math.Clamp(index, 0, count - 1);
        var plot = multiPlots.Plots[index];
        var panel = new LinearLayout(this) { Orientation = Orientation.Vertical };
        AddSection(panel, InformationCard($"Plot {plot.Seed.ColorId + 1}", DetectedPlotArea(plot), plot.Detection.Message));
        try
        {
            double squareInches = AreaUnits.SquareInches(plot.Boundary.SquareDrawingUnits, fileOptions.InchesPerUnit, fileOptions.Calibration);
            var exact = Text(FormattableString.Invariant($"Full precision\n{AreaUnits.Convert(squareInches, multiPlotUnit, fileOptions.InchesPerUnit):R} {AreaUnits.Symbol(multiPlotUnit)}\n\nCAD area: {plot.Boundary.SquareDrawingUnits:R} units²\nReference scale ×{fileOptions.Calibration:R}"), 13, mono: true);
            exact.SetTextIsSelectable(true); AddSection(panel, exact);
        }
        catch (ArgumentOutOfRangeException) { AddSection(panel, Text("Choose a smaller unit scale to inspect this area.", 13, theme.Muted)); }
        AlertDialog? sheet = null;
        AddSection(panel,Button("Plot Report (PDF)",()=> {sheet?.Dismiss();GeneratePlotReportFor(plot.Boundary);}));
        var navigation = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        var previous = Button("Previous plot", () => { sheet?.Dismiss(); ShowMultiPlotDetails(index - 1); }); previous.Enabled = index > 0;
        var next = Button("Next plot", () => { sheet?.Dismiss(); ShowMultiPlotDetails(index + 1); }); next.Enabled = index < count - 1;
        navigation.AddView(previous, new LinearLayout.LayoutParams(0, -2, 1)); navigation.AddView(next, new LinearLayout.LayoutParams(0, -2, 1)); AddSection(panel, navigation);
        AddSection(panel, Button("Remove this plot", () =>
        {
            multiPlots.Toggle(plot.Seed.Point, plot.Detection);
            areaBoundary = multiPlots.Plots.LastOrDefault()?.Boundary; lastAutoAreaPoint = multiPlots.Plots.LastOrDefault()?.Seed.Point;
            areaMessage = "Plot deselected"; UpdateMeasurement(); sheet?.Dismiss();
        }));
        sheet = ShowSheet($"Measured plot {plot.Seed.ColorId + 1}", $"{index + 1} of {count} · original CAD geometry", panel,
            Button("Save plot", () => { sheet?.Dismiss(); ShowSavePlot(plot.Boundary); }));
    }
}
