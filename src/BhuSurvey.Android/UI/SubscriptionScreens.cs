using Android.Graphics.Drawables;
using Android.Views;
using BhuSurvey.Android.Services;
using BhuSurvey.Android.UI;
using BhuSurvey.Contracts;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private StoreClient? subscriptionStore;
    private SubscriptionVault? subscriptionVault;
    private StoreClient Billing=>ServiceConfigured&&SupabaseConnection.Matches(ServiceEndpoint)?Store:subscriptionStore??=new(this,SupabaseConnection.ProjectUrl);
    private SubscriptionVault Allowances=>subscriptionVault??=new(this);
    private (ReportAllowance Allowance,int Remaining)? LocalMembership=>Allowances.Access(Billing.AccountIdentity);
    private static string PlanPrice(SubscriptionPlan plan)=>$"₹{plan.PricePaise/100m:0.##}";
    private static string PlanPeriod(SubscriptionPlan plan)=>plan.Recurring?"/ month":plan.Id=="day"?"/ 24 hours":"/ 7 days";
    private void SubscriptionSignIn(string selected="professional")
    {
        if(!SupabaseConnection.Matches(ServiceEndpoint)){ShowServiceSetup();Hint("Connect the official BhuSurvey service to sign in for subscriptions.");return;}
        ShowSignIn(false,()=>ShowSubscriptions(selected));
    }
    private bool RequireSubscription(string feature)
    {
        try {if(LocalMembership is {} access&&(feature=="pdf"?access.Allowance.PdfConversion:access.Remaining>0))return true;}
        catch(IOException e){Hint(e.Message);}
        ShowSubscriptions(feature=="pdf"?"weekly":"day");return false;
    }
    private void ShowSubscriptions()=>ShowSubscriptions("professional");
    private void ShowSubscriptions(string initial)
    {
        var layout=new SubscriptionLayout(this);layout.SetPadding(Dp(16),Dp(20),Dp(16),Dp(24));
        var hero=new LinearLayout(this) {Orientation=Orientation.Vertical};hero.SetGravity(GravityFlags.CenterHorizontal);
        var emblem=new FrameLayout(this) {Background=Shape(theme.Mint,99)};emblem.AddView(Icon("Premium"),new FrameLayout.LayoutParams(Dp(28),Dp(28),GravityFlags.Center));hero.AddView(emblem,new LinearLayout.LayoutParams(Dp(56),Dp(56)));
        var headline=Text("Professional surveying.\nSimplified.",CompactControls?24:28,heading:true);headline.Gravity=GravityFlags.Center;hero.AddView(headline,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)});
        var sub=Text("Choose the right plan for your work.",14,theme.Muted);sub.Gravity=GravityFlags.Center;hero.AddView(sub,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(8)});
        var selection=new LinearLayout(this) {Orientation=Orientation.Vertical};selection.AddView(Text("Choose your plan",16,heading:true));
        var cards=new LinearLayout(this) {Orientation=Orientation.Vertical};selection.AddView(cards,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});
        var status=ServiceStatus(selection,"Checking available plans…");var accountActions=new LinearLayout(this) {Orientation=Orientation.Vertical};selection.AddView(accountActions);
        var footer=new LinearLayout(this) {Orientation=Orientation.Vertical};var buy=FilledButton("Go Professional");buy.Enabled=false;footer.AddView(buy,new LinearLayout.LayoutParams(-1,-2));
        var terms=Text("",11,theme.Muted);terms.Gravity=GravityFlags.Center;footer.AddView(terms,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(6)});
        SubscriptionPlan[] plans=SubscriptionPlans.All;string selected=SubscriptionPlans.Find(initial)?.Id??"professional";bool ready=false,guestReady=false;MembershipState? state=null;
        string checkoutRequest=Guid.NewGuid().ToString(),requestPlan=selected;bool purchasing=false;
        void UpdateChoice()
        {
            foreach(var child in Enumerable.Range(0,cards.ChildCount).Select(cards.GetChildAt))
            {
                if(child is not ViewGroup group)continue;
                foreach(var card in group is AdaptiveGrid?Enumerable.Range(0,group.ChildCount).Select(group.GetChildAt):new[]{group})
                {if(card?.Tag is not Java.Lang.String id)continue;bool on=id.ToString()==selected;var shape=Shape(on?theme.HeroSurface:theme.Surface,20,true);shape.SetStroke(Dp(on?2:1),on?accent:theme.Border);card.Background=shape;card.Selected=on;}
            }
            var plan=plans.First(p=>p.Id==selected);buy.Text=state?.Active!=null?"Current plan active":plan.Recurring?"Go Professional":"Get "+plan.Title;buy.Enabled=!purchasing&&state?.Active==null&&ready&&(plan.Id!="day"||Billing.SignedIn||guestReady);buy.Alpha=buy.Enabled?1:.45f;
            terms.Text=plan.Recurring?$"{PlanPrice(plan)} monthly · Up to 120 cycles · Cancel anytime":$"One-time {PlanPrice(plan)} · {PlanPeriod(plan).TrimStart('/',' ')} · No automatic renewal";
        }
        View PlanCard(SubscriptionPlan plan,bool featured)
        {
            var card=Card(14);card.Tag=new Java.Lang.String(plan.Id);card.Clickable=card.Focusable=true;card.ContentDescription=$"{plan.Title}, {PlanPrice(plan)} {PlanPeriod(plan)}, {(plan.ReportLimit is {} n?n+" plot reports":"unlimited plot reports")}";card.Click+=(_,_)=>{selected=plan.Id;UpdateChoice();};
            var top=new LinearLayout(this) {Orientation=Orientation.Horizontal};top.SetGravity(GravityFlags.CenterVertical);top.AddView(Icon(plan.Recurring?"Premium":plan.Id=="day"?"Clock":"Bolt"),new LinearLayout.LayoutParams(Dp(24),Dp(24)) {RightMargin=Dp(8)});top.AddView(Text(plan.Title,featured?18:14,heading:true),new LinearLayout.LayoutParams(0,-2,1));if(featured&&!CompactControls)top.AddView(Pill("Best value",theme.Lime,theme.OnLime));card.AddView(top);
            if(featured&&CompactControls)card.AddView(Pill("Best value",theme.Lime,theme.OnLime),new LinearLayout.LayoutParams(-2,-2) {TopMargin=Dp(8)});
            var price=new LinearLayout(this) {Orientation=Orientation.Horizontal};price.SetGravity(GravityFlags.Bottom);price.AddView(Text(PlanPrice(plan),featured?28:21,mono:true));price.AddView(Text(PlanPeriod(plan),11,theme.Muted),new LinearLayout.LayoutParams(-2,-2) {LeftMargin=Dp(6),BottomMargin=Dp(4)});card.AddView(price,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});
            string detail=plan.ReportLimit is {} limit?$"{limit} plot reports":"Unlimited plot reports";detail+=" · "+(plan.PdfConversion?"PDF-to-DWG":"No signup required");card.AddView(Text(detail,12,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(8)});
            if(plan.MapDiscountPercent>0)card.AddView(Pill("50% OFF Map Shop",theme.SuccessSurface,theme.SuccessText),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(10)});return card;
        }
        void RenderCards()
        {
            cards.RemoveAllViews();cards.AddView(PlanCard(plans.Single(p=>p.Id=="professional"),true),new LinearLayout.LayoutParams(-1,-2));var passes=new AdaptiveGrid(this) {MinimumColumnWidthDp=148,GapDp=8,StretchRows=true};foreach(var p in plans.Where(p=>!p.Recurring))passes.AddView(PlanCard(p,false));cards.AddView(passes,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(10)});UpdateChoice();
        }
        var compare=SubscriptionComparison();layout.AddView(hero);layout.AddView(selection);layout.AddView(compare);RenderCards();
        var restore=RoundIcon("Restore","Restore Purchases",()=>{});restore.TooltipText="Restore Purchases";
        async Task Refresh(bool restorePurchases=false)=>await ServiceWork(status,async()=>
        {
            var catalogue=await Billing.Get<SubscriptionCatalogue>("/api/subscriptions/plans",token:ServiceToken);
            if(destroyed||ServiceToken.IsCancellationRequested)return;
            if(catalogue.Plans.Length!=3||SubscriptionPlans.All.Any(p=>!catalogue.Plans.Contains(p)))throw new IOException("Plan details changed. Update BhuSurvey before purchasing.");
            plans=catalogue.Plans;ready=catalogue.PaymentsReady;guestReady=catalogue.GuestReady;
            if(Billing.SignedIn)
            {
                state=await Billing.Get<MembershipState>("/api/subscriptions/me",true,ServiceToken);if(destroyed||ServiceToken.IsCancellationRequested)return;
                if(state.Active!=null)
                {
                    var allowance=await Billing.Post<ReportAllowance>("/api/subscriptions/allowance",new AllowanceRequest(Allowances.DeviceId),true,ServiceToken);if(destroyed||ServiceToken.IsCancellationRequested)return;Allowances.Update(allowance,Billing.AccountIdentity);
                    accountActions.RemoveAllViews();
                    var active=state.Active;FieldAction(accountActions,"View active subscription",()=>ShowMembership(active),true);status.Text="Active access restored on this device.";
                }
                else {Allowances.Invalidate();accountActions.RemoveAllViews();status.Text=catalogue.Message??"Choose a plan to continue.";}
                foreach(var order in state.Purchases.Where(p=>p.Status=="Pending"))FieldAction(accountActions,"Continue "+(SubscriptionPlans.Find(order.PlanId)?.Title??"purchase"),()=>ShowMembership(order));
                foreach(var order in state.Purchases.Where(p=>p.Status!="Pending"&&p.Id!=state.Active?.Id).Take(10))FieldAction(accountActions,(SubscriptionPlans.Find(order.PlanId)?.Title??"Purchase")+" · "+order.Status,()=>ShowMembership(order));
            }
            else {status.Text=catalogue.Message??"Day Pass needs no signup. Sign in for Weekly or Professional.";if(restorePurchases){SubscriptionSignIn(selected);return;}}
            RenderCards();
        },restore);
        restore.Click+=async(_,_)=>await Refresh(true);
        buy.Click+=async(_,_)=>
        {
        if(purchasing)return;purchasing=true;UpdateChoice();
        try {await ServiceWork(status,async()=>
        {
            var plan=plans.Single(p=>p.Id==selected);string planId=plan.Id;
            if(!Billing.SignedIn)
            {
                if(!plan.GuestAllowed){SubscriptionSignIn(selected);return;}
                var tokens=await Billing.Post<AuthTokens>("/auth/guest",token:ServiceToken);Billing.SaveTokens(tokens);
            }
            state=await Billing.Get<MembershipState>("/api/subscriptions/me",true,ServiceToken);
            if(state.IsGuest&&!plan.GuestAllowed){SubscriptionSignIn(selected);return;}
            if(requestPlan!=planId){requestPlan=planId;checkoutRequest=Guid.NewGuid().ToString();}
            var purchase=await Billing.Post<Membership>("/api/subscriptions/checkout",new MembershipCheckout(planId,checkoutRequest),true,ServiceToken);
            if(!destroyed&&!ServiceToken.IsCancellationRequested)ShowMembership(purchase);
        },buy);}
        finally{purchasing=false;if(!destroyed&&buy.IsAttachedToWindow)UpdateChoice();}
        };
        FieldAction(compare,"Terms of Service & Privacy",ShowPolicies);
        try
        {
            if(LocalMembership is {} cached)
            {
                var a=cached.Allowance;var membership=new Membership(a.MembershipId,a.PlanId,"Active",a.StartsAt,a.EndsAt,null,false,null);
                FieldAction(accountActions,"View offline plan access",()=>ShowUnlocked(membership),true);
            }
        }
        catch(IOException ex){status.Text=ex.Message;}
        if(Billing.IsGuest)FieldAction(compare,"Sign out of guest pass",()=>ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Leave this guest account?")!.SetMessage("This temporary account cannot be recovered after signing out. Any remaining Day Pass access will be lost. Local drawings stay on this device.")!.SetNegativeButton("Keep pass",(_,_)=>{})!.SetPositiveButton("Sign out",(_,_)=>{Billing.ForgetTokens();ClosePage();ShowSubscriptions();})));
        OpenPage("BhuSurvey Pro","",layout,footer,restore);_=Refresh();
    }
    private LinearLayout SubscriptionComparison()
    {
        var panel=new LinearLayout(this) {Orientation=Orientation.Vertical};panel.AddView(Text("Compare plans",18,heading:true));var table=Card(12);panel.AddView(table,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});
        void Row(string name,string day,string week,string pro,bool heading=false)
        {
            if(table.ChildCount>0)Divider(table);var row=new LinearLayout(this) {Orientation=Orientation.Horizontal};row.SetGravity(GravityFlags.CenterVertical);row.SetPadding(0,Dp(12),0,Dp(12));row.AddView(Text(name,12,heading?theme.Muted:paper,heading:heading),new LinearLayout.LayoutParams(0,-2,2.4f));
            foreach(var value in new[]{day,week,pro}){var label=Text(value,12,value=="✓"?accent:theme.Muted,mono:value!="✓");label.Gravity=GravityFlags.Center;row.AddView(label,new LinearLayout.LayoutParams(0,-2,1));}table.AddView(row);
        }
        Row("","Day","Week","Pro",true);Row("Distance & area","✓","✓","✓");Row("Plot reports","3","25","Unlim.");Row("Plot boundaries & division","✓","✓","✓");Row("PDF-to-DWG","—","✓","✓");Row("No signup required","✓","—","—");Row("Map Shop discount","—","—","50%");
        panel.AddView(Text("Drawing viewing, measurement and existing CAD tools remain available without a plan. Report allowances apply to generated plot PDFs.",12,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(14)});
        var maps=Card(0);maps.AddView(SettingRow("Ready-to-use maps","Browse operator-published maps and source records.","Layers",action:ShowStore));panel.AddView(maps,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(14)});return panel;
    }
    private void ShowMembership(Membership initial)
    {
        Membership current=initial;var plan=SubscriptionPlans.Find(current.PlanId)!;var panel=FieldPanel();panel.AddView(Text(plan.Title,26,heading:true));panel.AddView(Text(PlanPrice(plan)+" "+PlanPeriod(plan),22,accent,mono:true),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(10)});var status=ServiceStatus(panel);var actions=new LinearLayout(this) {Orientation=Orientation.Vertical};panel.AddView(actions);
        void Render()
        {
            actions.RemoveAllViews();status.Text="Status: "+current.Status+(current.EndsAt is {} end?"\nAccess until "+DateTimeOffset.FromUnixTimeSeconds(end).ToLocalTime().ToString("g"):"");
            if(current.Status=="Pending"&&current.CheckoutUrl is {} url)FieldAction(actions,"Open secure payment",()=>OpenExternal(url),true);
            if(current.Status=="Pending")FieldAction(actions,"Cancel pending checkout",async()=>await ServiceWork(status,async()=>{current=await Billing.Post<Membership>("/api/subscriptions/"+current.Id+"/cancel",authorized:true,token:ServiceToken);if(!destroyed&&!ServiceToken.IsCancellationRequested)Render();}));
            if(current.Status=="Active")
            {
                FieldAction(actions,"View unlocked plan",()=>ShowUnlocked(current),true);
            }
            if(plan.Recurring&&current.Status!="Pending"&&!current.CancelAtCycleEnd&&current.ProviderStatus is not ("cancelled" or "completed" or "expired"))FieldAction(actions,"Cancel renewal",()=>ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Cancel monthly renewal?")!.SetMessage("Your paid access continues until the end of the current billing period. No further renewals will be charged.")!.SetNegativeButton("Keep plan",(_,_)=>{})!.SetPositiveButton("Cancel renewal",async(_,_)=>await ServiceWork(status,async()=>{current=await Billing.Post<Membership>("/api/subscriptions/"+current.Id+"/cancel",authorized:true,token:ServiceToken);if(!destroyed&&!ServiceToken.IsCancellationRequested)Render();}))));
            if(current.CancelAtCycleEnd)actions.AddView(Text("Renewal is cancelled. Paid access continues until its expiry.",13,theme.Muted));
        }
        var refresh=FilledButton("Refresh payment & access");refresh.Click+=async(_,_)=>await ServiceWork(status,async()=>
        {
            current=await Billing.Post<Membership>("/api/subscriptions/"+current.Id+"/refresh",authorized:true,token:ServiceToken);if(destroyed||ServiceToken.IsCancellationRequested)return;
            if(current.Status=="Active"){var allowance=await Billing.Post<ReportAllowance>("/api/subscriptions/allowance",new AllowanceRequest(Allowances.DeviceId),true,ServiceToken);if(destroyed||ServiceToken.IsCancellationRequested)return;Allowances.Update(allowance,Billing.AccountIdentity);}else Allowances.Invalidate();Render();
        },refresh);
        panel.AddView(Text("Only a confirmed payment activates access. Download an allowance before working offline. Limited reports are reserved to the first device and do not reset when restored. After a device restart, reconnect once to verify plan time.",13,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(18)});
        if(plan.GuestAllowed)panel.AddView(Text("Guest Day Pass: access belongs to this app installation. Signing out, clearing app data or reinstalling loses access to the temporary account.",13,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});
        FieldAction(panel,"Back to plans",()=>ShowSubscriptions(plan.Id));Render();OpenPage("Subscription details","Verified access & billing",panel,refresh);
    }
    private void ShowUnlocked(Membership membership)
    {
        var access=LocalMembership;if(access==null||access.Value.Allowance.MembershipId!=membership.Id){ShowMembership(membership);return;}var plan=SubscriptionPlans.Find(access.Value.Allowance.PlanId)!;
        var panel=FieldPanel();var emblem=new FrameLayout(this) {Background=Shape(theme.SuccessSurface,99)};emblem.AddView(Icon("Premium"),new FrameLayout.LayoutParams(Dp(42),Dp(42),GravityFlags.Center));panel.AddView(emblem,new LinearLayout.LayoutParams(Dp(88),Dp(88)) {Gravity=GravityFlags.CenterHorizontal});
        var badge=Pill(plan.Title+" Active",theme.SuccessSurface,theme.SuccessText);panel.AddView(badge,new LinearLayout.LayoutParams(-2,-2) {Gravity=GravityFlags.CenterHorizontal,TopMargin=Dp(16)});var title=Text("Welcome to "+plan.Title,28,heading:true);title.Gravity=GravityFlags.Center;panel.AddView(title,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(16)});
        var card=Card(0);card.AddView(SettingRow("Plot reports",plan.ReportLimit==null?"Unlimited during your paid period":$"{access.Value.Remaining} reports available on this device","Report"));Divider(card);card.AddView(SettingRow("PDF-to-DWG",plan.PdfConversion?"On-device conversion available offline":"Included with Weekly and Professional","Report"));Divider(card);card.AddView(SettingRow("CAD tools & fonts","Offline drawings, precision measurements, TTF / OTF fonts and layers","Layers"));if(plan.MapDiscountPercent>0){Divider(card);card.AddView(SettingRow("50% OFF Map Shop","Discount applied by the server at checkout","Store"));}panel.AddView(card,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(24)});
        FieldAction(panel,"View subscription details",()=>ShowMembership(membership));OpenPage("Field Pro Unlocked","Payment-confirmed access",panel,FilledButton("Start Surveying",()=>{CloseAllPages();ShowHome();}));
    }
}
