using System.Globalization;
using Android.Content;
using Android.Text;
using Android.Views;
using BhuSurvey.Android.Services;
using BhuSurvey.Core.Units;
using FileOptions = BhuSurvey.Core.Units.DrawingMeasurementSettings;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private LocalPreferences preferences=null!;
    private FileOptions fileOptions=new();
    private void ShowUnits()
    {
        if(!HasDrawing()) return;
        if(calibrating) CancelReference();
        var source=canvas.Renderer!.Scene.Source.Units;
        var panel=Panel();
        panel.AddView(Label(source.Unit==null?"Source units: not specified":$"Source INSUNITS: {source.Unit.Label} ({source.InsUnits})",16,paper));
        if(source.ConfirmationReason!=null) panel.AddView(Label(source.ConfirmationReason,14,accent));
        if(fileOptions.Confirmed) panel.AddView(Label($"Using {fileOptions.Unit} · {fileOptions.Origin}\nCalibration ×{fileOptions.Calibration:0.########}",13,theme.Muted));
        panel.AddView(Label("One drawing unit represents:",16,paper));
        var group=new RadioGroup(this) { Orientation=Orientation.Vertical };
        int selected=UnitService.Presets.ToList().FindIndex(u=>u.Name==fileOptions.Unit); if(selected<0) selected=fileOptions.Confirmed?5:-1;
        string[] labels=["Kadi · 0.66 feet","Feet","Inches","Millimetres","Metres","Custom inches per drawing unit"];
        for(int i=0;i<labels.Length;i++) { var radio=new RadioButton(this) { Id=1000+i,Text=labels[i],Typeface=bodyFont,TextSize=16 }; radio.SetMinHeight(Dp(48)); group.AddView(radio); }
        if(source.Unit is { } sourceUnit)
        {
            var radio=new RadioButton(this) { Id=1006,Text=$"Source: {sourceUnit.Label}",Typeface=bodyFont,TextSize=16 }; radio.SetMinHeight(Dp(48)); group.AddView(radio);
            if(fileOptions.Confirmed&&fileOptions.Origin=="Source INSUNITS") selected=6;
        }
        panel.AddView(group); if(selected>=0) group.Check(1000+selected);
        var custom=new EditText(this) { Text=fileOptions.InchesPerUnit.ToString("R",CultureInfo.InvariantCulture),Hint="Inches per drawing unit",InputType=InputTypes.ClassNumber|InputTypes.NumberFlagDecimal,Typeface=bodyFont };
        custom.Visibility=selected==5?ViewStates.Visible:ViewStates.Gone; custom.SetSelectAllOnFocus(true); panel.AddView(custom);
        var note=Label("100 kadi = 66 feet. Your choice is remembered for this file. Geometry, viewport ratios and plot scales stay unchanged.\nChanging units retains the calibration shown above; reset it in Reference scale if no longer needed.",13,paper); panel.AddView(note);
        group.CheckedChange+=(_,e)=>custom.Visibility=e.CheckedId==1005?ViewStates.Visible:ViewStates.Gone;
        var scroll=new ScrollView(this); scroll.AddView(panel);
        var dialog=new AlertDialog.Builder(this)!.SetTitle("Drawing units")!.SetView(scroll)!.SetNegativeButton(fileOptions.Confirmed?"Keep current":"View only",(_,_)=>pendingFieldSelection=false)!.SetPositiveButton("Apply",(_,_)=>{})!.Create()!;
        dialog.CancelEvent+=(_,_)=>pendingFieldSelection=false;
        dialog.Show(); StyleDialog(dialog); dialog.GetButton((int)DialogButtonType.Positive)!.Click+=(_,_)=>
        {
            int index=group.CheckedRadioButtonId-1000; double inches; string name;
            if(index<0) { note.Text="Choose a unit before measuring. View only keeps the units unconfirmed."; return; }
            if(index==6&&source.Unit is { } original) { name=original.Name; inches=original.InchesPerUnit; }
            else if(index==5)
            {
                if(!double.TryParse(custom.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out inches)||!double.IsFinite(inches)||inches<=0||inches>1e12) { custom.Error="Use a positive number up to 1 trillion."; return; }
                name="custom";
            }
            else { name=UnitService.Presets[index].Name; inches=UnitService.Presets[index].InchesPerUnit; }
            try
            {
                SaveFileOptions(fileOptions with { Unit=name,InchesPerUnit=inches,Confirmed=true,Origin=index==6&&!source.RequiresConfirmation?"Source INSUNITS":"User confirmed" });
                dialog.Dismiss(); ResumePendingFieldSelection();
            }
            catch(ArgumentException ex) { note.Text=ex.Message; }
        };
    }
    private void SaveFileOptions(FileOptions next)
    {
        // Validate against existing measurements before persisting or changing the UI.
        measurement.SetConversion(next.InchesPerUnit,next.Calibration);
        fileOptions=next;
        if(!areaUnitExplicit) areaDisplayUnit=fileOptions.Unit;
        preferences.SaveFile(settingsKey,fileOptions); UpdateMeasurement(); UpdateScaleLabel();
        status.Text=$"{fileOptions.Unit} drawing · scale ×{fileOptions.Calibration:0.######} · {(canvas.SnapEnabled?"Snap on":"Snap off")}";
    }
    private void UpdateScaleLabel()
    {
        bool compact=(Resources?.Configuration?.ScreenWidthDp??360)>=390&&(Resources?.Configuration?.FontScale??1)<=1.15;
        scaleLabel.SetMaxWidth(Dp(144));
        scaleLabel.Text=!fileOptions.Confirmed?"UNITS?":fileOptions.Calibration==1?fileOptions.Unit.ToUpperInvariant():$"{fileOptions.Unit.ToUpperInvariant()}{(compact?" ":"\n")}×{fileOptions.Calibration:0.######}";
    }
}
