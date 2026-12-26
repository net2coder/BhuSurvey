using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Android.Content;
using BhuSurvey.Core.Units;

namespace BhuSurvey.Android.Services;

public sealed class LocalPreferences(Context context)
{
    private readonly ISharedPreferences prefs=context.GetSharedPreferences("bhusurvey.settings",FileCreationMode.Private)!;
    private static string Prefix(string key) => "file."+Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)))+".";
    public DrawingMeasurementSettings? LoadFile(string key)
    {
        string p=Prefix(key);
        if(!prefs.Contains(p+"unit")||!prefs.Contains(p+"inches")) return null;
        double inches=Positive(prefs.GetString(p+"inches",null),double.NaN);
        if(!double.IsFinite(inches)) return null;
        return new(prefs.GetString(p+"unit","")!,inches,Positive(prefs.GetString(p+"scale","1"),1),true,prefs.GetString(p+"origin","Saved choice (earlier version)")!);
    }
    private static double Positive(string? value,double fallback) => double.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out double result)&&double.IsFinite(result)&&result>0?result:fallback;
    public void SaveFile(string key,DrawingMeasurementSettings options)
    {
        if(!options.Confirmed) return;
        string p=Prefix(key); using var editor=prefs.Edit();
        editor!.PutString(p+"unit",options.Unit)!.PutString(p+"inches",options.InchesPerUnit.ToString("R",CultureInfo.InvariantCulture))!.PutString(p+"scale",options.Calibration.ToString("R",CultureInfo.InvariantCulture))!.PutString(p+"origin",options.Origin)!.Apply();
    }
    public bool GetBool(string key,bool fallback) => prefs.GetBoolean(key,fallback);
    public float GetFloat(string key,float fallback) => prefs.GetFloat(key,fallback);
    public string GetString(string key,string fallback="") => prefs.GetString(key,fallback)??fallback;
    public void SetString(string key,string value) { using var editor=prefs.Edit(); editor!.PutString(key,value)!.Apply(); }
    public void SetBool(string key,bool value) { using var editor=prefs.Edit(); editor!.PutBoolean(key,value)!.Apply(); }
    public void SetFloat(string key,float value) { using var editor=prefs.Edit(); editor!.PutFloat(key,value)!.Apply(); }
}
