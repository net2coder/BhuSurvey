using Android.Content.PM;
using BhuSurvey.Android.Services;
using BhuSurvey.Contracts;
using ServiceInfo = BhuSurvey.Contracts.ServiceInfo;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private Switch? deviceNotificationToggle;
    private void ShowNotifications()
    {
        var panel=FieldPanel();panel.AddView(Text("Your field updates",25,heading:true));panel.AddView(Text("Account and resource updates appear here. Optional device notifications check the service approximately hourly; Android may delay background checks to save battery.",14,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});
        var toggle=Toggle(preferences.GetBool("service.notifications",false)&&NotificationUpdates.Permitted(this),"Device notifications",enabled=> {
            preferences.SetBool("service.notifications",enabled);NotificationUpdates.Schedule(this,enabled&&ServiceConfigured);
            if(enabled&&OperatingSystem.IsAndroidVersionAtLeast(33)&&!NotificationUpdates.Permitted(this))RequestPermissions(["android.permission.POST_NOTIFICATIONS"],104);
        });panel.AddView(SettingRow("Device notifications","Opt in to periodic account updates","Notification",toggle));
        deviceNotificationToggle=toggle;
        var status=ServiceStatus(panel);var list=new LinearLayout(this) {Orientation=Orientation.Vertical};panel.AddView(list);
        var refresh=FilledButton("Refresh updates");refresh.Click+=async(_,_)=>await ServiceWork(status,async()=> {
            if(!ServiceConfigured){status.Text="Connect a service to retrieve account updates. Local tools remain available offline.";return;}
            if(!Store.SignedIn){status.Text="Sign in to retrieve account updates.";return;}
            var items=await Store.Get<NoticeInfo[]>("/api/notifications",true,ServiceToken);if(destroyed||ServiceToken.IsCancellationRequested)return;list.RemoveAllViews();status.Text=items.Length==0?"You’re all caught up. There are no account updates.":$"{items.Length} recent updates";
            foreach(var notice in items){var card=Card();card.AddView(Text(notice.Title,17,heading:true));card.AddView(Text(notice.Message,14,theme.Muted));card.AddView(Text(DateTimeOffset.FromUnixTimeSeconds(notice.CreatedAt).ToLocalTime().ToString("g"),11,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(8)});if(!notice.Read)FieldAction(card,"Mark as read",async()=>await ServiceWork(status,async()=>{await Store.Post("/api/notifications/"+Uri.EscapeDataString(notice.Id)+"/read",authorized:true,token:ServiceToken);if(!destroyed&&!ServiceToken.IsCancellationRequested){status.Text="Marked as read.";card.Alpha=.65f;}}));list.AddView(card,new LinearLayout.LayoutParams(-1,-2) {BottomMargin=Dp(12)});}
        },refresh);panel.AddView(refresh,new LinearLayout.LayoutParams(-1,Dp(52)) {TopMargin=Dp(12)});
        FieldAction(panel,"Account & service connection",ShowAccount);
        FieldAction(panel,"Show test notification",()=> {if(!NotificationUpdates.Permitted(this)){Hint("Enable device notification permission first.");return;}NotificationUpdates.Show(this,"local-test","BhuSurvey test notification","Notification permission is working. This is a local test, not an account event.");});OpenPage("Notifications","Account & download updates",panel);refresh.PerformClick();
    }
    public override void OnRequestPermissionsResult(int requestCode,string[] permissions,Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode,permissions,grantResults);if(requestCode!=104)return;bool granted=grantResults.Length>0&&grantResults[0]==Permission.Granted;preferences.SetBool("service.notifications",granted);if(deviceNotificationToggle!=null)deviceNotificationToggle.Checked=granted;NotificationUpdates.Schedule(this,granted&&ServiceConfigured);Hint(granted?"Account notifications enabled":"Device notifications are off. Updates remain available in the app.");
    }
    private void ShowOnboarding(int step=0)
    {
        string[] titles=["Your drawings.\nReady for the field.","A precise point.\nA clear result.","From plot\nto allocation."];
        string[] detail=["Open DWG and DXF files directly from your device. Pan, zoom, inspect layers and preserve drawing units and font associations.","Use endpoint, midpoint, center, intersection, perpendicular and nearest snaps. Measure distance or area and calibrate from a known reference.","Save boundaries, divide by equal parts, named shares or required area from a side. Keep reports locally and export HTML or CSV."];
        var panel=FieldPanel();var hero=Card(24,theme.HeroSurface);hero.AddView(Pill($"0{step+1} / 03",theme.Lime,theme.OnLime,true));hero.AddView(Text(titles[step],32,theme.OnHero,true),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(32),BottomMargin=Dp(20)});hero.AddView(Text(detail[step],16,theme.HeroMuted));panel.AddView(hero);
        panel.AddView(Text("Online services are optional. Store accounts, purchases and resources require an operator-configured server. Local CAD work remains available offline.",14,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(24)});
        void Done(){preferences.SetBool("onboarding.complete",true);CloseAllPages();ShowHome();}
        FieldAction(panel,"Skip introduction",Done);OpenPage("Welcome to BhuSurvey","Your field workspace",panel,FilledButton(step<2?"Continue":"Start fieldwork",()=>{if(step<2){ClosePage();ShowOnboarding(step+1);}else Done();}));
    }
    private void ShowCapabilities()
    {
        var panel=FieldPanel();foreach(var (title,detail,action) in new (string,string,Action)[] {
            ("PDF to DWG Converter","Convert PDF vectors and scanned drawings locally to DWG.",ShowPdfConverter),
            ("CAD viewer","DWG / DXF · layers · original units and font references",()=>{CloseAllPages();if(canvas.Renderer!=null)ShowWorkspace();else PickFile();}),
            ("Precision measurement","Distance, dX / dY, angle, chain and closed areas",()=>{CloseAllPages();if(HasDrawing()){ShowWorkspace();StartMeasure();}}),
            ("Plot division & Bantwara","Equal parts, named shares and required area from a boundary side",ShowFieldTools),
            ("Reports","Saved plots with HTML / CSV export",()=>ShowSavedPlots("Reports")),
            ("Fonts","Import TTF / supported OTF, including legacy Kruti Dev. SHX is reported as unsupported.",ShowFonts),
            ("Store resources","Verified downloads from your configured service",ShowStore) }) {var c=Card(0);c.AddView(SettingRow(title,detail,"Details",action:action));panel.AddView(c,new LinearLayout.LayoutParams(-1,-2) {BottomMargin=Dp(12)});}OpenPage("Field Capabilities","Available tools & formats",panel);
    }
    private void ShowHelp()
    {
        var panel=FieldPanel();AddDeveloperProfile(panel);panel.AddView(SectionHeading("Help in the field"));
        foreach(var (question,answer) in new[]{
            ("How do I measure a drawing?","Open a DWG/DXF, confirm any ambiguous source units, then choose Measure. Points use the offset crosshair above your finger. Release to place a point; use two fingers to move the canvas while placing points."),
            ("How do I divide a plot?","Open Field → Plot Calculator → Select plot in drawing. Tap inside a closed boundary or select corners manually, then save it. Choose Divide / Bantwara and use equal areas, Name = share lines, or a required area. Pick an outer side on the canvas to control where a required-area cut starts."),
            ("How are areas and calibration applied?","Original geometry coordinates are retained. Distances use drawing units × inches per unit × calibration. Areas use the square of that physical scale. Changing display units or zoom does not modify geometry."),
            ("What about curved or concave plots?","Concave plots and holes are supported. A division can create multiple disconnected pieces for a beneficiary. Curved divisions require explicit tessellation approval and are labelled approximate; the original whole-plot measurement remains available."),
            ("Why is a font missing?","Import the exact TTF or compatible OTF used by the drawing. Legacy Kruti Dev text retains its stored character sequence. Unicode Hindi fonts cannot substitute its legacy mapping. SHX rendering is not available in this version."),
            ("How do online resources work?","Configure a trusted BhuSurvey server, verify your email and sign in. Prices and source records come from that operator. Checkout opens in your browser; payment is confirmed by the server before download. Downloaded files are checked by SHA-256 and then work offline."),
            ("How can I move reports?","Select a closed plot in the CAD Viewer and tap Plot Report (PDF) in the floating dock to preview, rename, save, share or print an offline report. View a saved allocation on its drawing and tap a portion to report it within its original plot. Field → Reports also retains HTML and CSV export. Use Field → PDF to DWG Converter to convert a PDF entirely on this device.")})
        {
            var card=Card(12);var details=Text(answer,13,theme.Muted);details.Visibility=global::Android.Views.ViewStates.Gone;
            var toggle=Button(question);toggle.TextSize=14;toggle.Background=null;toggle.SetPadding(0,Dp(6),0,Dp(6));toggle.Gravity=global::Android.Views.GravityFlags.Left|global::Android.Views.GravityFlags.CenterVertical;toggle.SetMaxLines(3);
            toggle.ContentDescription=question+". Expand answer";toggle.Click+=(_,_)=>{bool show=details.Visibility!=global::Android.Views.ViewStates.Visible;details.Visibility=show?global::Android.Views.ViewStates.Visible:global::Android.Views.ViewStates.Gone;toggle.ContentDescription=question+(show?". Collapse answer":". Expand answer");};card.AddView(toggle,new LinearLayout.LayoutParams(-1,-2));card.AddView(details,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(8)});panel.AddView(card,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(8)});
        }
        FieldAction(panel,"Field capabilities",ShowCapabilities);FieldAction(panel,"Replay introduction",()=>ShowOnboarding());FieldAction(panel,"Terms & privacy",ShowPolicies);FieldAction(panel,"Online service settings",ShowServiceSetup);FieldAction(panel,"Open-source licenses",ShowLicenses);FieldAction(panel,"Original design references",ShowScreenGallery);OpenPage("Developer & Help","Using BhuSurvey",panel);
    }
    private void ShowPolicies()
    {
        var panel=FieldPanel();panel.AddView(Text("Your drawings stay on your device",24,heading:true));panel.AddView(Text("BhuSurvey reads files you choose through Android’s file picker. Drawings, imported fonts, plot records, settings and downloads are stored locally. Opening or measuring a local drawing does not send it to the store service. No ads, analytics or Firebase are included.",14,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)});
        panel.AddView(SectionHeading("Optional online services"));panel.AddView(Text("Signing up sends your email and password over HTTPS to your configured service. The service stores a password hash, account status, purchase records and resource entitlements. Checkout uses the payment provider’s browser page; BhuSurvey does not receive your card or banking credentials. Notifications periodically retrieve account updates only when enabled.",14,theme.Muted));
        panel.AddView(SectionHeading("PDF conversion"));panel.AddView(Text("PDF selection, preview, vector extraction, scan tracing and DWG writing run entirely on this device. No source PDF or drawing is uploaded. Saved drawings remain available offline.",14,theme.Muted));
        panel.AddView(SectionHeading("Local controls"));panel.AddView(Text("Disconnect the service to stop account requests. Sign out to remove stored authentication tokens. Delete downloaded copies from My Downloads and saved plots from Reports. Uninstalling removes app-private files. Files you exported through the system picker remain where you saved them.",14,theme.Muted));
        var status=ServiceStatus(panel,"The service operator is responsible for its catalogue, prices, refund conditions and account policies. Review those policies before making a purchase.");
        OpenPage("Terms & Privacy","App behavior & operator policies",panel);
        if(ServiceConfigured)_=ServiceWork(status,async()=>{var config=await Store.Get<ServiceInfo>("/api/config",token:ServiceToken);if(destroyed||ServiceToken.IsCancellationRequested)return;status.Text="Service: "+Store.Endpoint;if(config.TermsUrl is {} terms)FieldAction(panel,"Operator terms",()=>OpenExternal(terms));if(config.PrivacyUrl is {} privacy)FieldAction(panel,"Operator privacy policy",()=>OpenExternal(privacy));if(config.SupportEmail is {} support){var label=Text("Operator support: "+support,14,theme.Muted);label.SetTextIsSelectable(true);panel.AddView(label);}if(config.TermsUrl==null||config.PrivacyUrl==null)panel.AddView(Text("The operator has not configured all policy links. This service is not ready for a public commercial launch.",13,theme.Muted));});
    }
}
