using Android.Content;
using Android.Text;
using Android.Views;
using BhuSurvey.Core.Geometry;
using BhuSurvey.Core.Tools;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private bool calibrating;
    private readonly List<Vec2> reference=[];
    private void StartScale()
    {
        ClearDrawingSearch();
        if(!HasDrawing()) return;
        if(!fileOptions.Confirmed) { ShowUnits(); return; }
        ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Reference scale")!.SetMessage($"Active scale  ×{fileOptions.Calibration:0.########}\nDrawing unit: {fileOptions.Unit}\n\nPick two reference points, then enter their real distance. Measurements change; drawing coordinates stay the same.")!
            .SetPositiveButton(fileOptions.Calibration==1?"Pick reference":"Redo",(_,_)=>BeginReference())!
            .SetNeutralButton("Reset to 1.0",(_,_)=> { try { SaveFileOptions(fileOptions with { Calibration=1 }); CancelReference(); } catch(ArgumentException ex) { Hint(ex.Message); } })!
            .SetNegativeButton("Close",(_,_)=>{}));
    }
    private void BeginReference()
    {
        CancelAreaWork(); calibrating=true; reference.Clear(); canvas.AreaBoundary=null; canvas.AreaPickMode=false; canvas.MeasurePoints=reference; canvas.PointMode=true; Reveal(measurementPanel);
        measureHeader.Visibility=fallbackRow.Visibility=areaUnitButton.Visibility=ViewStates.Gone; finishButton.Enabled=false; finishButton.Alpha=.35f; finishButton.Text="Finish";
        status.Text="Reference scale · Aim above your finger · Release to place"; UpdateReference();
    }
    private void UpdateReference()
    {
        RefreshClosureOverlay();
        RefreshMultiPlotOverlay();
        UpdateMeasurementAnnotations();
        measureTitle.Text=$"REFERENCE / ACTIVE SCALE ×{fileOptions.Calibration:0.######}";
        measureValue.Text=reference.Count==0?"Place reference point A":"Place reference point B";
        measureDetails.Text="Snap to a known distance · release to place"; undoButton.Enabled=reference.Count>0; undoButton.Alpha=undoButton.Enabled?1:.35f; canvas.Invalidate(); UpdateToolbar();
    }
    private void CancelReference() { calibrating=false; reference.Clear(); canvas.MeasurePoints=measurement.Points; canvas.PointMode=false; measurementPanel.Visibility=ViewStates.Gone; RefreshClosureOverlay(); RefreshMultiPlotOverlay(); canvas.Invalidate(); UpdateToolbar(); }
    private void EnterReferenceDistance()
    {
        canvas.PointMode=false;
        double drawn=Vec2.Distance(reference[0],reference[1]); double current=UnitService.ToInches(drawn,fileOptions.InchesPerUnit,fileOptions.Calibration);
        var panel=Panel(); panel.AddView(Label($"Current measurement\n{UnitService.Format(current)}",17,paper));
        var input=new EditText(this) { Hint="10' 6\"  or  25 kadi",TextSize=21,Typeface=bodyFont,InputType=InputTypes.ClassText|InputTypes.TextFlagNoSuggestions };
        input.SetSingleLine(true); panel.AddView(input); panel.AddView(Label("Plain numbers are inches. Fractions are welcome.",13,paper));
        var preview=Label("Enter the real distance to calculate the new scale.",14,accent); panel.AddView(preview);
        input.TextChanged+=(_,_)=>
        {
            if(UnitService.TryParse(input.Text,out double inches,out _) && inches>0)
            {
                try { var result=CalibrationService.Compute(drawn,fileOptions.InchesPerUnit,fileOptions.Calibration,inches); preview.Text=$"New scale ×{result.Factor:0.########}\n{UnitService.Format(inches)}"; } catch(ArgumentException ex) { preview.Text=ex.Message; }
            }
            else preview.Text="Enter a positive real distance.";
        };
        var scroll=new ScrollView(this); scroll.AddView(panel);
        var dialog=new AlertDialog.Builder(this)!.SetTitle("Known reference distance")!.SetView(scroll)!.SetNegativeButton("Cancel",(_,_)=>CancelReference())!.SetPositiveButton("Apply scale",(_,_)=>{})!.Create()!;
        dialog.CancelEvent+=(_,_)=>CancelReference(); dialog.Show(); StyleDialog(dialog);
        dialog.GetButton((int)DialogButtonType.Positive)!.Click+=(_,_)=>
        {
            if(!UnitService.TryParse(input.Text,out double inches,out var error)||inches<=0) { input.Error=inches<=0?"Enter a positive distance.":error; return; }
            try
            {
                var result=CalibrationService.Compute(drawn,fileOptions.InchesPerUnit,fileOptions.Calibration,inches);
                SaveFileOptions(fileOptions with { Calibration=result.Factor }); CancelReference(); dialog.Dismiss(); Hint("Reference scale applied");
            }
            catch(ArgumentException ex) { input.Error=ex.Message; }
        };
    }
}
