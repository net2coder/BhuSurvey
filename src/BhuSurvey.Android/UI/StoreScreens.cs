using Android.Content;
using Android.Text;
using Android.Views;
using BhuSurvey.Android.Services;
using BhuSurvey.Contracts;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private StoreClient? store;
    private readonly CancellationTokenSource serviceLifetime=new();
    private readonly AsyncLocal<CancellationToken?> serviceRequestToken=new();
    private CancellationToken ServiceToken=>serviceRequestToken.Value??serviceLifetime.Token;
    private CancellationTokenSource? downloadRequest;
    private string ServiceEndpoint=>preferences.GetString("store.endpoint",SupabaseConnection.ProjectUrl);
    private bool ServiceConfigured {get {try {StoreClient.ValidateEndpoint(ServiceEndpoint);return true;}catch(ArgumentException){return false;}}}
    private StoreClient Store=>store??=new(this,ServiceEndpoint);
    private static string Price(ProductInfo p)=>p.PricePaise==0?"Free":$"₹{p.PricePaise/100d:N2}";
    private TextView ServiceStatus(LinearLayout panel,string text="") { var label=Text(text,13,theme.Muted); label.AccessibilityLiveRegion=AccessibilityLiveRegion.Polite; panel.AddView(label,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(12),BottomMargin=Dp(12) }); return label; }
    private async Task ServiceWork(TextView status,Func<Task> work,Button? button=null)
    {
        var previous=serviceRequestToken.Value;
        using var request=CancellationTokenSource.CreateLinkedTokenSource(PageToken(status),serviceLifetime.Token);
        serviceRequestToken.Value=request.Token;
        if(button!=null) button.Enabled=false; status.Text="Connecting…";
        try {await work();} catch(OperationCanceledException) {if(!destroyed&&!ServiceToken.IsCancellationRequested) status.Text="Request cancelled or timed out. Retry when connected.";}
        catch(Exception ex) {if(!destroyed&&!ServiceToken.IsCancellationRequested) status.Text=ex is InvalidOperationException or ArgumentException or IOException?ex.Message:"Unable to reach the service. Check your connection and server address.";}
        finally {if(!destroyed&&!request.IsCancellationRequested&&button?.IsAttachedToWindow==true) button.Enabled=true; serviceRequestToken.Value=previous;}
    }
    private bool RequireService()
    {
        if(ServiceConfigured) return true; ShowServiceSetup(); return false;
    }
    private void ShowServiceSetup()
    {
        var panel=FieldPanel(); panel.AddView(Text("Connect your service",24,heading:true)); panel.AddView(Text("Local drawing and field tools work without an account. Accounts, purchases and the catalogue use the BhuSurvey server address configured here.",14,theme.Muted));
        var endpoint=FieldInput(panel,"BhuSurvey server URL",ServiceEndpoint); endpoint.InputType=InputTypes.ClassText|InputTypes.TextVariationUri;
        var status=ServiceStatus(panel,"BhuSurvey uses its connected Supabase project. Published resources and payments depend on the operator’s configuration."); var save=FilledButton("Test & save connection");
        save.Click+=async(_,_)=>await ServiceWork(status,async()=> {
            string value=StoreClient.ValidateEndpoint(endpoint.Text??""); using var test=new StoreClient(this,value); var config=await test.Get<ServiceInfo>("/api/config",token:ServiceToken);
            if(destroyed||ServiceToken.IsCancellationRequested) return; store?.Dispose(); store=null; preferences.SetString("store.endpoint",value); NotificationUpdates.Schedule(this,preferences.GetBool("service.notifications",false)); status.Text=$"Connected to {config.Name}. "+(config.Development?"Development server; email uses a local outbox when configured.":"HTTPS connection verified.");
        },save);
        panel.AddView(save,new LinearLayout.LayoutParams(-1,Dp(52)) {TopMargin=Dp(16)}); FieldAction(panel,"Open Store",()=> {if(ServiceConfigured) ShowStore(); else status.Text="Save a working connection first.";});
        FieldAction(panel,"My Downloads",ShowDownloads);
        FieldAction(panel,"Disconnect service",()=> {store?.Dispose();store=null;preferences.SetString("store.endpoint","");preferences.SetBool("service.notifications",false);NotificationUpdates.Schedule(this,false);endpoint.Text="";status.Text="Disconnected. Local drawings and downloads remain on this device.";});
        OpenPage("Online Services","Server connection",panel);
    }
    private void ShowStore()=>ShowCatalogue(null);
    private void ShowCatalogue(string? category)
    {
        if(category=="plan"){ShowSubscriptions();return;}
        if(!RequireService()) return; var panel=FieldPanel();var heading=new LinearLayout(this) {Orientation=Orientation.Horizontal};heading.SetGravity(GravityFlags.CenterVertical);
        var intro=new LinearLayout(this) {Orientation=Orientation.Vertical};intro.AddView(Text("Map Shop",26,heading:true));intro.AddView(Text("Maps and field resources",13,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(4)});heading.AddView(intro,new LinearLayout.LayoutParams(0,-2,1));
        heading.AddView(RoundIcon("Download","My Downloads",ShowDownloads),new LinearLayout.LayoutParams(Dp(48),Dp(48)));panel.AddView(heading);
        var search=FieldInput(panel,"Search village, location or resource"); var categories=new HorizontalScrollView(this); var chips=new LinearLayout(this); foreach(var (title,value) in new (string,string?)[]{("All",null),("Maps","map"),("Reports","report"),("Bantwara","bantwara"),("Plans","plan")}) {var chip=Button(title,()=> {ClosePage();ShowCatalogue(value);}); SelectControl(chip,category==value); chips.AddView(chip,new LinearLayout.LayoutParams(-2,-2) {RightMargin=Dp(8)});} categories.AddView(chips); panel.AddView(categories,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});
        var status=ServiceStatus(panel); var list=new UI.AdaptiveGrid(this) {MinimumColumnWidthDp=152,MaximumColumns=3,GapDp=10,StretchRows=true};
        var searchButton=FilledButton("Search catalogue"); async Task Load() { await ServiceWork(status,async()=> {
            string route="/api/catalogue?q="+Uri.EscapeDataString(search.Text??"")+(category==null?"":"&category="+Uri.EscapeDataString(category)); var items=await Store.Get<ProductInfo[]>(route,Store.SignedIn,ServiceToken); if(destroyed||ServiceToken.IsCancellationRequested) return;
            list.RemoveAllViews(); status.Text=items.Length==0?"No published resources match this search. The operator must add its catalogue and prices before sales can begin.":$"{items.Length} resources";
            foreach(var p in items)list.AddView(CatalogueTile(p));
            if(items.Length==100) list.AddView(Text("Showing the first 100. Refine your location or resource search.",12,theme.Muted));
        },searchButton); }
        searchButton.Click+=async(_,_)=>await Load(); panel.AddView(searchButton,new LinearLayout.LayoutParams(-1,-2)); panel.AddView(list,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});FieldAction(panel,"BhuSurvey Pro · Plans & Offers",ShowSubscriptions); FieldAction(panel,"My Downloads",ShowDownloads); FieldAction(panel,"My orders & access",ShowAccount); OpenPage("Mouza Store","Map Shop · your connected catalogue",panel,BottomNavigation("Store")); _=Load();
    }
    private View CatalogueTile(ProductInfo p)
    {
        var tile=Card(10);tile.Clickable=tile.Focusable=true;tile.ContentDescription=$"{p.Title}. {Price(p)}. View resource details";tile.Click+=(_,_)=>ShowProduct(p);
        var preview=new FrameLayout(this) {Background=Shape(theme.Soft,12,true)};preview.AddView(Icon(p.Category=="map"?"Map":"Report",theme.OnMint),new FrameLayout.LayoutParams(Dp(40),Dp(40),GravityFlags.Center));
        var format=Pill(System.IO.Path.GetExtension(p.FileName).TrimStart('.').ToUpperInvariant(),theme.Surface,theme.Muted,true);preview.AddView(format,new FrameLayout.LayoutParams(-2,-2,GravityFlags.Top|GravityFlags.Left) {LeftMargin=Dp(6),TopMargin=Dp(6)});tile.AddView(preview,new LinearLayout.LayoutParams(-1,Dp(100)));
        var title=Text(p.Title,14,heading:true);title.SetMaxLines(2);title.Ellipsize=TextUtils.TruncateAt.End;tile.AddView(title,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(10)});
        var location=Text(string.IsNullOrWhiteSpace(p.Location)?p.Category:p.Location,11,theme.Muted);location.SetMaxLines(2);location.Ellipsize=TextUtils.TruncateAt.End;tile.AddView(location,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(4)});
        var row=new LinearLayout(this) {Orientation=Orientation.Horizontal};row.SetGravity(GravityFlags.CenterVertical);row.AddView(Text(Price(p),15,accent,mono:true),new LinearLayout.LayoutParams(0,-2,1));row.AddView(Icon("Chevron"),new LinearLayout.LayoutParams(Dp(18),Dp(18)));tile.AddView(row,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});return tile;
    }
    private void ShowProduct(ProductInfo p)
    {
        var panel=FieldPanel(); var hero=Card(20,theme.HeroSurface); hero.AddView(Pill(p.Category.ToUpperInvariant(),theme.Lime,theme.OnLime)); hero.AddView(Text(p.Title,26,theme.OnHero,true),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)}); hero.AddView(Text(Price(p),28,theme.HeroAccent,mono:true),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)}); panel.AddView(hero);
        if(p.ListPricePaise is {} listPrice&&listPrice>p.PricePaise)hero.AddView(Text($"Professional discount applied · List price ₹{listPrice/100m:0.00}",12,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(8)});
        panel.AddView(Text(p.Description,15),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(20)});
        if(p.Location.Length>0) panel.AddView(Text(p.Location,14,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});
        panel.AddView(Text(p.PlanDays is {} days?$"Access period: {days} days from payment confirmation. This is a one-time purchase; renewal is manual.":$"{p.FileName} · {p.Size/1024d:N1} KB\nDownloads remain available locally for offline use.",13,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(14)});
        if(p.OfferEndsAt is {} until) panel.AddView(Text($"Offer ends {DateTimeOffset.FromUnixTimeSeconds(until).ToLocalTime():g}",13,theme.Accent),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(10)});
        if(p.PlanDays!=null&&p.IncludedProductIds is {Length:>0} included) {
            panel.AddView(SectionHeading($"{included.Length} included resources"));
            var contents=new LinearLayout(this) {Orientation=Orientation.Vertical};panel.AddView(contents);var contentsStatus=ServiceStatus(panel);
            var retry=Button("Refresh included resources");
            async Task LoadContents()=>await ServiceWork(contentsStatus,async()=> {
                var resources=await Store.Get<ProductInfo[]>("/api/products/"+Uri.EscapeDataString(p.Id)+"/contents",token:ServiceToken);
                if(destroyed||ServiceToken.IsCancellationRequested)return;contents.RemoveAllViews();foreach(var resource in resources)contents.AddView(SettingRow(resource.Title,resource.FileName,"Map",action:()=>ShowProduct(resource)));
                contentsStatus.Text=resources.Length==included.Length?"": "Some resources are no longer published. Check with the operator before buying.";
            },retry);
            retry.Click+=async(_,_)=>await LoadContents();panel.AddView(retry,new LinearLayout.LayoutParams(-1,Dp(48)));_=LoadContents();
        }
        FieldAction(panel,"Verification record",()=>ShowVerification(p)); FieldAction(panel,"My downloads & library",ShowDownloads);
        var status=ServiceStatus(panel); var buy=FilledButton(p.PricePaise==0?"Add to my library":"Review purchase",()=> {if(!Store.SignedIn) ShowSignIn(); else ShowCheckout(p);});
        OpenPage("Resource Details",p.PlanDays!=null?"Plan terms":"Catalogue information",panel,buy);
    }
    private void ShowVerification(ProductInfo p)
    {
        var panel=FieldPanel(); panel.AddView(Text(p.Title,22,heading:true)); panel.AddView(SectionHeading("Operator’s source record")); panel.AddView(Text(p.Verification.Length>0?p.Verification:"The operator has not supplied a verification record.",14,theme.Muted));
        if(p.Sha256.Length>0) {panel.AddView(SectionHeading("File integrity")); var hash=Text($"SHA-256\n{p.Sha256}\n\n{p.Size:N0} bytes. BhuSurvey checks the downloaded bytes against this checksum before import.",13,mono:true); hash.SetTextIsSelectable(true);panel.AddView(hash);}
        panel.AddView(Text("The source record is supplied by the catalogue operator. File integrity does not establish the accuracy or legal status of a boundary.",13,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(20)}); OpenPage("Verification Record","Source & integrity",panel);
    }
    private void ShowCheckout(ProductInfo product)
    {
        var panel=FieldPanel(); panel.AddView(Text(product.Title,24,heading:true)); panel.AddView(Text(Price(product),30,theme.Accent,mono:true),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)}); panel.AddView(Text("Confirm the resource and amount. Paid checkout opens in your browser. BhuSurvey unlocks access after the server verifies the payment.",14,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)});
        var status=ServiceStatus(panel); string requestId=Guid.NewGuid().ToString(); var button=FilledButton(product.PricePaise==0?"Confirm free resource":"Create secure checkout",()=>{});
        button.Click+=async(_,_)=>await ServiceWork(status,async()=> {var order=await Store.Post<OrderInfo>("/api/orders",new CreateOrder(product.Id,requestId),true,ServiceToken);if(!destroyed&&!ServiceToken.IsCancellationRequested) {ClosePage(); ShowOrder(order);}},button);
        OpenPage("Checkout","Review before continuing",panel,button);
    }
    private void ShowOrder(OrderInfo order)
    {
        var panel=FieldPanel(); panel.AddView(Text(order.Title,24,heading:true)); panel.AddView(Text($"₹{order.AmountPaise/100d:N2}",28,theme.Accent,mono:true),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)}); var state=Text(order.Status,18,heading:true); panel.AddView(state,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});
        var actions=new LinearLayout(this) {Orientation=Orientation.Vertical}; var status=ServiceStatus(panel);
        void Render(OrderInfo value) {
            order=value; state.Text="Status: "+order.Status; actions.RemoveAllViews();
            if(order.Status=="Pending"&&order.CheckoutUrl is {} url) FieldAction(actions,"Open secure payment",()=>OpenExternal(url),true);
            if(order.Status=="Paid") FieldAction(actions,"Open my library",ShowDownloads,true);
            if(order.Status=="Pending"&&order.CheckoutUrl==null) actions.AddView(Text("Checkout creation did not finish. Do not pay another request until you have checked this order with the operator.",13,theme.Muted));
        }
        Render(order); panel.AddView(actions); var refresh=FilledButton("Refresh payment status"); refresh.Click+=async(_,_)=>await ServiceWork(status,async()=> {var current=await Store.Post<OrderInfo>("/api/orders/"+Uri.EscapeDataString(order.Id)+"/refresh",authorized:true,token:ServiceToken); if(!destroyed&&!ServiceToken.IsCancellationRequested) {Render(current);status.Text=current.Status=="Paid"?"Payment verified. Your access is active.":"Latest status received from the server.";}},refresh); panel.AddView(refresh,new LinearLayout.LayoutParams(-1,Dp(52)) {TopMargin=Dp(12)});
        panel.AddView(Text($"Order {order.Id}\nCreated {DateTimeOffset.FromUnixTimeSeconds(order.CreatedAt).ToLocalTime():g}",12,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)}); OpenPage("Payment & Access","Server-confirmed status",panel);
    }
    private void OpenExternal(string value)
    {
        if(!Uri.TryCreate(value,UriKind.Absolute,out var uri)||uri.Scheme!="https") {Hint("Only secure HTTPS links can be opened.");return;}
        try {StartActivity(new Intent(Intent.ActionView,global::Android.Net.Uri.Parse(value)));} catch(ActivityNotFoundException) {Hint("No browser is available on this device.");}
    }
    private void ShowAccount()
    {
        if(!RequireService()) return; if(!Store.SignedIn) {ShowSignIn();return;} if(Store.IsGuest){ShowSubscriptions("day");return;}
        var panel=FieldPanel(); var email=Text("Your account",24,heading:true);panel.AddView(email); var status=ServiceStatus(panel); var content=new LinearLayout(this) {Orientation=Orientation.Vertical}; panel.AddView(content);
        async Task Load()=>await ServiceWork(status,async()=> {
            var account=await Store.Get<AccountInfo>("/api/me",true,ServiceToken);if(destroyed||ServiceToken.IsCancellationRequested)return;email.Text=account.Email;status.Text=$"{account.Resources.Length} active resources · {account.Orders.Length} recent orders";content.RemoveAllViews();
            content.AddView(SectionHeading("Active access")); foreach(var item in account.Resources) content.AddView(SettingRow(item.Product.Title,item.ExpiresAt is {} until?"Until "+DateTimeOffset.FromUnixTimeSeconds(until).ToLocalTime().ToString("d"):"Purchased resource","Store",action:()=>ShowProduct(item.Product)));
            if(account.Resources.Length==0) content.AddView(Text("No purchased resources yet. Your local CAD tools remain available.",13,theme.Muted));
            FieldAction(content,"My Downloads",ShowDownloads); FieldAction(content,"Plans & Offers",()=>ShowCatalogue("plan")); FieldAction(content,"Notifications",ShowNotifications); FieldAction(content,"Change password",ShowChangePassword);
            content.AddView(SectionHeading("Recent orders")); foreach(var order in account.Orders) content.AddView(SettingRow(order.Title,$"{order.Status} · ₹{order.AmountPaise/100d:N2}","Report",action:()=>ShowOrder(order)));
            FieldAction(content,"Sign out on all devices",async()=>await ServiceWork(status,async()=> {await Store.Post("/api/logout",authorized:true,token:ServiceToken);Store.ForgetTokens();preferences.SetBool("service.notifications",false);NotificationUpdates.Schedule(this,false);CloseAllPages();ShowSignIn();}));
            FieldAction(content,"Sign out on this device",()=> {Store.ForgetTokens();preferences.SetBool("service.notifications",false);NotificationUpdates.Schedule(this,false);CloseAllPages();ShowSignIn();});
            FieldAction(content,"Delete account",()=>ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Delete your online account?")!.SetMessage("This removes account access, online orders and notifications. Export any records first. Local drawings and reports remain on this device.")!.SetNegativeButton("Keep account",(_,_)=>{})!.SetPositiveButton("Delete account",async(_,_)=>await ServiceWork(status,async()=> {await Store.DeleteAccount(ServiceToken);preferences.SetBool("service.notifications",false);NotificationUpdates.Schedule(this,false);CloseAllPages();ShowSignIn();}))));
        }); OpenPage("Account & Usage","Connected account",panel,BottomNavigation("Account")); _=Load();
    }
    private void ShowSignIn(bool register=false,Action? onSignedIn=null)
    {
        if(!RequireService())return;var panel=FieldPanel();panel.AddView(Text(register?"A home for your resources.":"Back to your fieldwork.",27,heading:true));panel.AddView(Text("Accounts are used for store purchases and downloads. Local drawings are never uploaded by signing in.",14,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});
        var email=FieldInput(panel,"Email");email.InputType=InputTypes.ClassText|InputTypes.TextVariationEmailAddress;var password=FieldInput(panel,"Password");password.InputType=InputTypes.ClassText|InputTypes.TextVariationPassword;password.ImportantForAutofill=ImportantForAutofill.Yes;var status=ServiceStatus(panel,register?"Use 12+ characters with upper/lowercase, a digit and a symbol.":"");
        var button=FilledButton(register?"Create account":"Sign in",()=>{});button.Click+=async(_,_)=>await ServiceWork(status,async()=> {
            var request=new PasswordRequest((email.Text??"").Trim(),password.Text??"");
            if(register) {await Store.Post("/auth/register",request,token:ServiceToken);if(!destroyed&&!ServiceToken.IsCancellationRequested){password.Text="";ShowVerifyEmail(request.Email);status.Text="Check your email for the confirmation link.";}}
            else {var tokens=await Store.Post<AuthTokens>("/auth/login",request,token:ServiceToken);Store.SaveTokens(tokens);if(!destroyed&&!ServiceToken.IsCancellationRequested){password.Text="";CloseAllPages();if(onSignedIn!=null)onSignedIn();else ShowAccount();}}
        },button);panel.AddView(button,new LinearLayout.LayoutParams(-1,Dp(52)) {TopMargin=Dp(16)});
        FieldAction(panel,"BhuSurvey Pro · View plans",ShowSubscriptions);FieldAction(panel,register?"Already registered? Sign in":"Create an account",()=>ShowSignIn(!register,onSignedIn));FieldAction(panel,"Verify email / resend link",()=>ShowVerifyEmail(email.Text??""));FieldAction(panel,"Reset password",()=>ShowResetPassword(email.Text??""));FieldAction(panel,"Terms & privacy",ShowPolicies);FieldAction(panel,"Server connection",ShowServiceSetup);OpenPage(register?"Create Account":"Sign In","BhuSurvey account",panel);
    }
    private void ShowVerifyEmail(string address)
    {
        var panel=FieldPanel();panel.AddView(Text("Confirm your email",25,heading:true));panel.AddView(Text("Open the confirmation link in the email from your BhuSurvey service. Return here after confirmation to sign in.",14,theme.Muted));var email=FieldInput(panel,"Email",address);email.InputType=InputTypes.ClassText|InputTypes.TextVariationEmailAddress;var status=ServiceStatus(panel);
        if(SupabaseConnection.Matches(ServiceEndpoint))
        {
            panel.AddView(Text("You can also paste the original confirmation link here before opening it, or enter the code if your email includes one.",13,theme.Muted));
            var verification=FieldInput(panel,"Confirmation code or original email link");
            FieldAction(panel,"Confirm email",async()=>await ServiceWork(status,async()=> {
                await Store.Post("/auth/verifyEmail",new {email=(email.Text??"").Trim(),code=verification.Text??""},token:ServiceToken);
                if(!destroyed&&!ServiceToken.IsCancellationRequested){verification.Text="";status.Text="Email confirmed. You can sign in.";}
            }));
        }
        var resend=FilledButton("Resend confirmation link");resend.Click+=async(_,_)=>await ServiceWork(status,async()=> {await Store.Post("/auth/resendConfirmationEmail",new EmailRequest((email.Text??"").Trim()),token:ServiceToken);if(!destroyed&&!ServiceToken.IsCancellationRequested)status.Text="If this account needs verification, a confirmation email has been sent.";},resend);panel.AddView(resend,new LinearLayout.LayoutParams(-1,Dp(52)) {TopMargin=Dp(14)});FieldAction(panel,"I’ve confirmed · Sign in",()=>ShowSignIn(),true);OpenPage("Verify Email","Email confirmation",panel);
    }
    private void ShowResetPassword(string address="")
    {
        if(!RequireService())return;var panel=FieldPanel();var email=FieldInput(panel,"Email",address);var status=ServiceStatus(panel);var send=FilledButton("Send reset code");send.Click+=async(_,_)=>await ServiceWork(status,async()=> {await Store.Post("/auth/forgotPassword",new EmailRequest((email.Text??"").Trim()),token:ServiceToken);if(!destroyed&&!ServiceToken.IsCancellationRequested)status.Text="If this email belongs to a confirmed account, a reset code has been sent.";},send);panel.AddView(send,new LinearLayout.LayoutParams(-1,Dp(52)) {TopMargin=Dp(12)});if(SupabaseConnection.Matches(ServiceEndpoint))panel.AddView(Text("Paste the original reset link from your email before opening it, or use the code if one is included.",13,theme.Muted));var code=FieldInput(panel,SupabaseConnection.Matches(ServiceEndpoint)?"Reset code or original email link":"Reset code from email");var password=FieldInput(panel,"New password (12+ characters)");password.InputType=InputTypes.ClassText|InputTypes.TextVariationPassword;
        var reset=FilledButton("Reset password");reset.Click+=async(_,_)=>await ServiceWork(status,async()=> {await Store.Post("/auth/resetPassword",new ResetRequest((email.Text??"").Trim(),(code.Text??"").Trim(),password.Text??""),token:ServiceToken);if(!destroyed&&!ServiceToken.IsCancellationRequested){password.Text="";code.Text="";status.Text="Password reset. Sign in with your new password.";}},reset);FieldAction(panel,"Back to sign in",()=>ShowSignIn());OpenPage("Reset Password","Recover account access",panel,reset);
    }
    private void ShowChangePassword()
    {
        var panel=FieldPanel();var current=FieldInput(panel,"Current password");var next=FieldInput(panel,"New password (12+ characters)");current.InputType=next.InputType=InputTypes.ClassText|InputTypes.TextVariationPassword;var status=ServiceStatus(panel);var button=FilledButton("Change password");button.Click+=async(_,_)=>await ServiceWork(status,async()=> {await Store.Post("/auth/manage/info",new {oldPassword=current.Text,newPassword=next.Text},true,ServiceToken);Store.ForgetTokens();if(!destroyed&&!ServiceToken.IsCancellationRequested){current.Text=next.Text="";status.Text="Password changed. Sign in again.";}},button);FieldAction(panel,"Sign in",()=>ShowSignIn());OpenPage("Change Password","Account security",panel,button);
    }
    private void ShowDownloads()
    {
        var panel=FieldPanel();var local=StoreClient.Downloads(this);panel.AddView(SectionHeading("On this device"));if(local.Length==0)panel.AddView(Text("No store files downloaded yet.",14,theme.Muted));foreach(var item in local) {var c=Card(0);c.AddView(SettingRow(item.Product.Title,item.Product.FileName,"Open",action:()=>ShowLocalDownload(item)));panel.AddView(c,new LinearLayout.LayoutParams(-1,-2) {BottomMargin=Dp(10)});}
        var status=ServiceStatus(panel);var online=new LinearLayout(this) {Orientation=Orientation.Vertical};panel.AddView(online);OpenPage("My Downloads","Verified files · ready offline",panel);
        if(ServiceConfigured&&Store.SignedIn) _=ServiceWork(status,async()=> {var account=await Store.Get<AccountInfo>("/api/me",true,ServiceToken);if(destroyed||ServiceToken.IsCancellationRequested)return;status.Text="Your online library";foreach(var item in account.Resources.Where(a=>a.Product.PlanDays==null))online.AddView(SettingRow(item.Product.Title,$"{item.Product.Size/1024d:N1} KB","Download",action:()=>ShowDownload(item.Product)));if(account.Resources.Length==0)online.AddView(Text("Your library is empty. Browse the catalogue to add resources.",13,theme.Muted));});else {status.Text="Downloaded files work offline. Sign in to retrieve purchased resources.";FieldAction(panel,"Sign in to library",()=>ShowSignIn());}
    }
    private void ShowDownload(ProductInfo product)
    {
        var panel=FieldPanel();panel.AddView(Text(product.Title,24,heading:true));panel.AddView(Text($"{product.FileName}\n{product.Size/1024d:N1} KB",14,theme.Muted));var bar=new ProgressBar(this,null,global::Android.Resource.Attribute.ProgressBarStyleHorizontal) {Max=100};panel.AddView(bar,new LinearLayout.LayoutParams(-1,Dp(8)) {TopMargin=Dp(24)});var status=ServiceStatus(panel,"Downloaded bytes are checked before the file is made available.");var button=FilledButton("Download verified file");
        button.Click+=async(_,_)=> {if(downloadRequest!=null)return;using var cancel=CancellationTokenSource.CreateLinkedTokenSource(serviceLifetime.Token);downloadRequest=cancel;await ServiceWork(status,async()=> {using var transfer=CancellationTokenSource.CreateLinkedTokenSource(cancel.Token,ServiceToken); var item=await Store.Download(product,new Progress<double>(p=> {if(!destroyed&&!ServiceToken.IsCancellationRequested){bar.Progress=(int)(p*100);status.Text=$"Downloading {p:P0}";}}),transfer.Token);if(!destroyed&&!ServiceToken.IsCancellationRequested){status.Text="Download verified.";ShowLocalDownload(item);}},button);if(downloadRequest==cancel)downloadRequest=null;};FieldAction(panel,"Cancel download",()=>downloadRequest?.Cancel());OpenPage("Download & Import","Verified offline resource",panel,button);
    }
    private void ShowLocalDownload(LocalDownload item)
    {
        var panel=FieldPanel();panel.AddView(Text(item.Product.Title,24,heading:true));panel.AddView(Text($"{item.Product.FileName}\nDownloaded {DateTimeOffset.FromUnixTimeSeconds(item.DownloadedAt).ToLocalTime():g}\nSHA-256 verified",14,theme.Muted));
        if(Path.GetExtension(item.Path).ToLowerInvariant() is ".dwg" or ".dxf")FieldAction(panel,"Open drawing",async()=> {CloseAllPages();await LoadDrawing(item.Product.FileName,global::Android.Net.Uri.FromFile(new Java.IO.File(item.Path))!.ToString()!,async(path,token)=> {using var input=File.OpenRead(item.Path);using var output=File.Create(path);await input.CopyToAsync(output,token);});},true);
        FieldAction(panel,"Save a copy with system picker",()=> {preferences.SetString("report.pending",item.Path);var intent=new Intent(Intent.ActionCreateDocument);intent.AddCategory(Intent.CategoryOpenable);intent.SetType("application/octet-stream");intent.PutExtra(Intent.ExtraTitle,item.Product.FileName);StartActivityForResult(intent,103);});
        FieldAction(panel,"Remove downloaded copy",()=>ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Remove this local download?")!.SetMessage("Your online purchase remains in your account. The downloaded copy on this device will be removed.")!.SetNegativeButton("Keep",(_,_)=>{})!.SetPositiveButton("Remove",(_,_)=> {try{File.Delete(item.Path);File.Delete(item.Path+".json");ClosePage();ShowDownloads();}catch(IOException ex){FieldFailure(ex);}})));OpenPage("Offline Resource","On this device",panel);
    }
}
