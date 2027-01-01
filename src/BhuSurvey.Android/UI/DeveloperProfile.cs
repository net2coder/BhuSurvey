using Android.Content;
using Android.Views;
using BhuSurvey.Android.UI;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private const string DeveloperEmail="kushwahaalok185@gmail.com";
    private void ComposeSupportEmail()
    {
        try {StartActivity(new Intent(Intent.ActionSendto,global::Android.Net.Uri.Parse("mailto:"+DeveloperEmail)));}
        catch(ActivityNotFoundException){Hint("No email app is available. Contact "+DeveloperEmail);}
    }
    private void ShareBhuSurvey()
    {
        var share=new Intent(Intent.ActionSend);share.SetType("text/plain");share.PutExtra(Intent.ExtraText,"BhuSurvey · CAD and surveying tools\nhttps://net2coder.github.io/BhuSurvey/");
        try {StartActivity(Intent.CreateChooser(share,"Share BhuSurvey"));}catch(ActivityNotFoundException){Hint("No sharing app is available.");}
    }
    private void AddDeveloperProfile(LinearLayout panel)
    {
        var hero=Card(20);hero.SetGravity(GravityFlags.CenterHorizontal);
        var photo=new ImageView(this) {Background=Shape(theme.Raised,99),ClipToOutline=true,ContentDescription="Alok Kuswaha"};photo.SetImageResource(Resource.Drawable.developer_profile);photo.SetScaleType(ImageView.ScaleType.CenterCrop);
        hero.AddView(photo,new LinearLayout.LayoutParams(Dp(96),Dp(96)) {Gravity=GravityFlags.CenterHorizontal});
        var name=Text("Alok Kuswaha",24,heading:true);name.Gravity=GravityFlags.Center;hero.AddView(name,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)});
        var role=Text("Developer & Owner · @net2coder",13,theme.Muted);role.Gravity=GravityFlags.Center;hero.AddView(role,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(6)});
        var tags=new BhuSurvey.Android.UI.AdaptiveGrid(this) {MinimumColumnWidthDp=88,MaximumColumns=3,GapDp=6};
        foreach(var tag in new[]{"BhuSurvey","Field CAD","net2coder"})tags.AddView(Pill(tag));
        hero.AddView(tags,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)});
        var stats=new LinearLayout(this) {Orientation=Orientation.Horizontal,Background=Shape(theme.Soft,16,true)};stats.SetPadding(Dp(8),Dp(14),Dp(8),Dp(14));
        string version=PackageManager!.GetPackageInfo(PackageName!,0)!.VersionName??"BhuSurvey";
        foreach(var (value,label) in new[]{(version,"Version"),("Email","Support"),("Offline","DWG Engine")})
        {var cell=new LinearLayout(this) {Orientation=Orientation.Vertical};cell.SetGravity(GravityFlags.Center);var v=Text(value,15,heading:true);v.Gravity=GravityFlags.Center;cell.AddView(v);cell.AddView(Text(label,11,theme.Muted),new LinearLayout.LayoutParams(-2,-2) {TopMargin=Dp(4)});stats.AddView(cell,new LinearLayout.LayoutParams(0,-2,1));}
        hero.AddView(stats,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(20)});
        var actions=new LinearLayout(this) {Orientation=Orientation.Horizontal};actions.AddView(FilledButton("Get in touch",ComposeSupportEmail),new LinearLayout.LayoutParams(0,-2,1));actions.AddView(RoundIcon("Share","Share BhuSurvey",ShareBhuSurvey),new LinearLayout.LayoutParams(Dp(48),Dp(48)) {LeftMargin=Dp(8)});hero.AddView(actions,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)});panel.AddView(hero);
        panel.AddView(SectionHeading("Contact & Links"));var links=Card(0);
        links.AddView(SettingRow("Website","www.net2coder.in","Website",action:()=>OpenExternal("https://www.net2coder.in")));Divider(links);
        links.AddView(SettingRow("GitHub","github.com/net2coder","Code",action:()=>OpenExternal("https://github.com/net2coder")));Divider(links);
        links.AddView(SettingRow("Support Email",DeveloperEmail,"Email",action:ComposeSupportEmail));panel.AddView(links);
    }
}
