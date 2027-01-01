using Android.Graphics;
using Android.Views;
using Android.Views.InputMethods;
using BhuSurvey.Core.Library;
using BhuSurvey.Core.Tools;
using BhuSurvey.Rendering;
using BhuSurvey.Android.UI;
using SkiaSharp;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private RecentDrawings recents=new();
    private LinearLayout homeRoot=null!,homeContent=null!,libraryRoot=null!;
    private LinearLayout homeHero=null!,homeNavigation=null!;
    private string libraryFilter="All";
    private FrameLayout loadingOverlay=null!;
    private ScrollView homeScroll=null!;
    private ListView libraryList=null!;
    private EditText librarySearch=null!;
    private TextView libraryCount=null!;
    private DrawingAdapter? libraryAdapter;
    private bool homeVisible=true,libraryVisible;
    private int homeGeneration,homePosition;
    private readonly Dictionary<ImageView,Bitmap> homeBitmaps=[];
    private readonly SemaphoreSlim thumbnailGate=new(2,2);
    private readonly HashSet<string> checkedDocuments=[];
    private string? locateIdentity;
    private readonly Dictionary<string,string?> sourcePaths=[];

    private void BuildHome(FrameLayout shell)
    {
        homeRoot=new LinearLayout(this) { Orientation=Orientation.Vertical }; homeRoot.SetBackgroundColor(ink);
        homeHero=new LinearLayout(this) { Orientation=Orientation.Vertical }; homeHero.SetBackgroundColor(ink); homeHero.SetPadding(Dp(16),Dp(12),Dp(16),Dp(8));
        var header=new LinearLayout(this) { Orientation=Orientation.Horizontal }; header.SetGravity(GravityFlags.CenterVertical);
        var logo=new FrameLayout(this) { Background=Shape(theme.Lime,12) }; logo.AddView(Icon("Area",theme.OnLime),new FrameLayout.LayoutParams(Dp(24),Dp(24),GravityFlags.Center)); header.AddView(logo,new LinearLayout.LayoutParams(Dp(40),Dp(40)) { RightMargin=Dp(12) });
        var names=new LinearLayout(this) { Orientation=Orientation.Vertical }; names.AddView(Text("Field Workspace",12,theme.HeaderMuted)); names.AddView(Text("BhuSurvey",18,theme.OnHeader,true)); header.AddView(names,new LinearLayout.LayoutParams(0,-2,1));
        header.AddView(RoundIcon("Search","Search drawings",()=>ShowLibrary(true),theme.HeaderControl,theme.OnHeader),new LinearLayout.LayoutParams(Dp(44),Dp(48)));
        header.AddView(RoundIcon("Settings","Home settings",ShowSettings,theme.HeaderControl,theme.OnHeader),new LinearLayout.LayoutParams(Dp(44),Dp(48)) { LeftMargin=Dp(8) }); homeHero.AddView(ConstrainContent(header,1100));
        var open=FilledButton("Open Drawing",PickFile); var folder=new CadIcon("Open",theme.OnAction); folder.SetBounds(0,0,Dp(20),Dp(20)); open.SetCompoundDrawables(folder,null,null,null); open.CompoundDrawablePadding=Dp(8);
        var primaryActions=new LinearLayout(this) {Orientation=Orientation.Horizontal};
        primaryActions.AddView(open,new LinearLayout.LayoutParams(0,-2,1));
        var pdf=Button("PDF",ShowPdfConverter);pdf.ContentDescription="Import PDF to DWG";SetIcon(pdf,"Report");
        primaryActions.AddView(pdf,new LinearLayout.LayoutParams(-2,-2) {LeftMargin=Dp(8)});
        homeHero.AddView(ConstrainContent(primaryActions,1100),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});homeRoot.AddView(homeHero);
        homeScroll=new ScrollView(this) { FillViewport=true }; homeContent=new LinearLayout(this) { Orientation=Orientation.Vertical }; homeContent.SetPadding(Dp(16),Dp(12),Dp(16),Dp(24)); homeScroll.AddView(ConstrainContent(homeContent,1100));
        homeRoot.AddView(homeScroll,new LinearLayout.LayoutParams(-1,0,1));
        BuildLibrary(); homeRoot.AddView(libraryRoot,new LinearLayout.LayoutParams(-1,0,1));
        homeNavigation=BottomNavigation("Drawings"); homeRoot.AddView(ConstrainContent(homeNavigation,560),new LinearLayout.LayoutParams(-1,-2) { LeftMargin=Dp(16),RightMargin=Dp(16),BottomMargin=Dp(12),TopMargin=Dp(4) });
        shell.AddView(homeRoot,new FrameLayout.LayoutParams(-1,-1));
    }

    private void ShowHome()
    {
        if(loading!=null) return;
        SaveWorkspace(); CancelAreaWork(); ClearDrawingSearch(); ClearFieldCanvas(); captureFieldPlot=false;
        checkedDocuments.Clear();
        CloseAllPages(); homeHero.Visibility=homeNavigation.Visibility=ViewStates.Visible;
        HideKeyboard(); libraryVisible=false; libraryRoot.Visibility=ViewStates.Gone; homeScroll.Visibility=ViewStates.Visible;
        homeVisible=true; root.Visibility=ViewStates.Invisible; homeRoot.Visibility=ViewStates.Visible;
        RenderHome(); UpdateBackHandler(); UpdateSurfaceAccessibility();
    }
    private void ShowWorkspace()
    {
        homePosition=homeScroll.ScrollY;
        HideKeyboard(); homeVisible=false; homeRoot.Visibility=ViewStates.Gone; root.Visibility=ViewStates.Visible; UpdateBackHandler(); UpdateSurfaceAccessibility();
    }
    private void RenderHome()
    {
        if(homeContent==null||destroyed) return;
        int position=homeScroll.ScrollY>0?homeScroll.ScrollY:homePosition;
        homeGeneration++; homeContent.RemoveAllViews(); DisposeHomePreviews();
        var items=recents.Items;
        if(items.Count==0)
        {
            var empty=new LinearLayout(this) { Orientation=Orientation.Vertical }; empty.SetPadding(0,Dp(50),0,Dp(24));
            var headline=Label("Your drawings.\nReady for the field.",36,paper); headline.Typeface=displayFont; headline.SetPadding(0,0,0,Dp(12)); empty.AddView(headline);
            var detail=Label("Open a DWG or DXF from your device.\nYour recent drawings will be here next time.",16,theme.Muted); detail.SetPadding(0,0,0,Dp(28)); empty.AddView(detail);
            empty.AddView(Button("Explore the field sketch",OpenSample),new LinearLayout.LayoutParams(-1,Dp(52)));
            var offline=Label("DWG + DXF · READY OFFLINE",10,theme.Muted); offline.LetterSpacing=.08f; offline.SetPadding(0,Dp(24),0,0); empty.AddView(offline); homeContent.AddView(empty);
        }
        else
        {
            var columns=new AdaptiveGrid(this);
            var featuredColumn=new LinearLayout(this) { Orientation=Orientation.Vertical };
            var recentColumn=new LinearLayout(this) { Orientation=Orientation.Vertical };
            var featured=items[0]; var card=Card(0); card.Clickable=card.Focusable=true;
            card.ContentDescription=$"Continue working on {featured.Name}. Last opened {OpenedLabel(featured)}";
            card.Click+=(_,_)=>_ =OpenRecent(featured);
            card.LongClick+=(_,_)=>ShowRecentOptions(featured);
            var previewPaper=CanvasColors.Background(theme.IsDark);
            var previewPanel=new LinearLayout(this) { Orientation=Orientation.Vertical,Background=Shape(new Color(previewPaper.Red,previewPaper.Green,previewPaper.Blue),theme.IsDark?8:12),ClipToOutline=true };
            var badges=new LinearLayout(this) { Orientation=Orientation.Horizontal }; badges.SetGravity(GravityFlags.CenterVertical); badges.SetPadding(Dp(8),Dp(8),Dp(8),0);
            badges.AddView(Pill(featured.Format,theme.IsDark?theme.Surface:theme.Forest,theme.IsDark?theme.Text:Color.White,true));
            badges.AddView(new View(this),new LinearLayout.LayoutParams(0,1,1));
            var saved=featured.Workspace is { } ws?preferences.LoadFile(ws.Fingerprint):null;
            if(saved?.Confirmed==true) {
                var scale=Pill(saved.Unit.ToUpperInvariant()+$" ×{saved.Calibration:0.###}",theme.Surface,paper,true); scale.SetSingleLine(true); scale.Ellipsize=global::Android.Text.TextUtils.TruncateAt.End;
                badges.AddView(scale,new LinearLayout.LayoutParams(-2,-2) { LeftMargin=Dp(8) });
            }
            previewPanel.AddView(badges,new LinearLayout.LayoutParams(-1,-2));
            // Badges have their own space: no annotation or drawing edge sits beneath them.
            var previewFrame=new LastOpenedPreviewFrame(this);
            var missing=Label(theme.IsDark?"Open drawing to refresh preview":"Preview unavailable",13,theme.Muted); missing.Gravity=GravityFlags.Center; previewFrame.AddView(missing,new FrameLayout.LayoutParams(-1,-1));
            var preview=new ImageView(this) { ImportantForAccessibility=ImportantForAccessibility.No }; preview.SetScaleType(ImageView.ScaleType.FitCenter); previewFrame.AddView(preview,new FrameLayout.LayoutParams(-1,-1));
            previewPanel.AddView(previewFrame,new LinearLayout.LayoutParams(-1,-2));
            card.AddView(previewPanel,new LinearLayout.LayoutParams(-1,-2) { LeftMargin=Dp(8),TopMargin=Dp(8),RightMargin=Dp(8) });
            var caption=new LinearLayout(this) { Orientation=Orientation.Horizontal }; caption.SetGravity(GravityFlags.CenterVertical); caption.SetPadding(Dp(16),Dp(12),Dp(12),Dp(16));
            TextView CaptionLabel(string value,float size,Color color) { var label=Label(value,size,color); label.SetPadding(0,0,0,0); return label; }
            var text=new LinearLayout(this) { Orientation=Orientation.Vertical };text.AddView(CaptionLabel("LAST OPENED",11,accent),new LinearLayout.LayoutParams(-1,-2) {BottomMargin=Dp(4)}); var name=CaptionLabel(featured.Name,18,paper); name.Typeface=displayFont; name.SetSingleLine(true); name.Ellipsize=global::Android.Text.TextUtils.TruncateAt.Middle; text.AddView(name);
            text.AddView(CaptionLabel($"{featured.Format}  ·  Opened {OpenedLabel(featured)}",12,theme.Muted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(4) });
            var location=CaptionLabel(featured.LocationLabel,11,theme.Muted); location.SetSingleLine(true); location.Ellipsize=global::Android.Text.TextUtils.TruncateAt.Middle; text.AddView(location,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(4) });
            if(featured.Unavailable) text.AddView(CaptionLabel("Unavailable · locate or retry",13,theme.Error),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(4) });
            caption.AddView(text,new LinearLayout.LayoutParams(0,-2,1)); var arrow=new ImageView(this) {Background=Shape(theme.Lime,99),ImportantForAccessibility=ImportantForAccessibility.No}; arrow.SetImageDrawable(new CadIcon("Arrow",theme.OnLime)); arrow.SetPadding(Dp(12),Dp(12),Dp(12),Dp(12)); caption.AddView(arrow,new LinearLayout.LayoutParams(Dp(44),Dp(44)) { LeftMargin=Dp(8) }); card.AddView(caption); featuredColumn.AddView(card);
            _=LoadThumbnail(preview,featured,true,homeGeneration,()=>missing.Visibility=ViewStates.Gone); _=CheckDocument(featured);
            AddStoreBanner(recentColumn);
            recentColumn.AddView(HomeQuickTools(items.Skip(1).Take(2)),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});
            columns.AddView(featuredColumn); columns.AddView(recentColumn); homeContent.AddView(columns,new LinearLayout.LayoutParams(-1,-2));
        }
        if(items.Count==0) {AddStoreBanner();homeContent.AddView(HomeQuickTools([]),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});}
        PrepareAccessibleControls(homeContent);
        homeScroll.Post(()=> { if(!destroyed) homeScroll.ScrollTo(0,position); });
        if(libraryVisible) FilterLibrary();
    }
    private void AddStoreBanner(LinearLayout? target=null)
    {
        var banner=Card(0); banner.AddView(SettingRow("Mouza Store","Maps, reports & bantwara","Store",CompactControls?null:Pill("Browse",theme.Raised,paper),ShowStore));
        (target??homeContent).AddView(banner,new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});
    }

    private View HomeQuickTools(IEnumerable<RecentDrawing> drawings)
    {
        var grid=new AdaptiveGrid(this) {MinimumColumnWidthDp=152,GapDp=8,StretchRows=true};
        var recent=Card(12);recent.AddView(Text("Recent Drawings",16,heading:true));
        var all=Button($"All drawings ({recents.Items.Count})",()=>ShowLibrary(false));all.Background=null;all.TextSize=12;all.SetPadding(0,0,0,0);all.Gravity=GravityFlags.Left|GravityFlags.CenterVertical;
        recent.AddView(all,new LinearLayout.LayoutParams(-1,-2));
        foreach(var item in drawings)
        {
            if(recent.ChildCount>2)Divider(recent);
            var row=new LinearLayout(this) {Orientation=Orientation.Vertical};row.SetPadding(0,Dp(6),0,Dp(6));
            var title=Button(item.Name,()=>_ =OpenRecent(item));title.Background=null;title.TextSize=13;title.SetPadding(0,0,0,0);title.SetMaxLines(2);title.Ellipsize=global::Android.Text.TextUtils.TruncateAt.Middle;title.Gravity=GravityFlags.Left|GravityFlags.CenterVertical;title.ContentDescription="Open "+item.Name;
            row.AddView(title,new LinearLayout.LayoutParams(-1,-2));
            var info=new LinearLayout(this) {Orientation=Orientation.Horizontal};info.SetGravity(GravityFlags.CenterVertical);
            info.AddView(Text(item.Unavailable?"Unavailable":item.Format,11,item.Unavailable?theme.Error:theme.Muted),new LinearLayout.LayoutParams(0,-2,1));
            info.AddView(IconButton("More","Options for "+item.Name,()=>ShowRecentOptions(item)),new LinearLayout.LayoutParams(Dp(48),Dp(48)));row.AddView(info);recent.AddView(row);
        }
        if(recent.ChildCount==2)recent.AddView(Text("Opened drawings appear here. Your files stay on this device.",12,theme.Muted));
        var tools=new LinearLayout(this) {Orientation=Orientation.Vertical};
        View Shortcut(string title,string detail,string icon,Action action)
        {
            var card=Card(12);card.Clickable=card.Focusable=true;card.ContentDescription=title;card.Click+=(_,_)=>action();
            var top=new LinearLayout(this) {Orientation=Orientation.Horizontal};top.AddView(Icon(icon),new LinearLayout.LayoutParams(Dp(24),Dp(24)));top.AddView(new View(this),new LinearLayout.LayoutParams(0,1,1));top.AddView(Icon("Arrow",theme.Muted),new LinearLayout.LayoutParams(Dp(18),Dp(18)));card.AddView(top);
            card.AddView(Text(title,14,heading:true),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(12)});card.AddView(Text(detail,12,theme.Muted),new LinearLayout.LayoutParams(-1,-2) {TopMargin=Dp(4)});return card;
        }
        tools.AddView(Shortcut("Plot Area Calculator","Area, perimeter & units","Calculator",ShowPlotCalculator),new LinearLayout.LayoutParams(-1,0,1));
        tools.AddView(Shortcut("Plot Drawer","Select & divide a boundary","Manual",()=>ShowSavedPlots("Plot Drawer",true)),new LinearLayout.LayoutParams(-1,0,1) {TopMargin=Dp(8)});
        grid.AddView(recent);grid.AddView(tools);return grid;
    }

    private static string OpenedLabel(RecentDrawing item)
    {
        var local=item.OpenedUtc.ToLocalTime(); var today=DateTimeOffset.Now.Date;
        return local.Date==today?$"today, {local:t}":local.Date==today.AddDays(-1)?$"yesterday, {local:t}":local.ToString("d MMM yyyy, HH:mm");
    }
    private sealed class RowHolder : Java.Lang.Object
    {
        public RecentDrawing Item=null!;
        public TextView Name=null!,Detail=null!,Location=null!;
        public ImageView Preview=null!;
        public Button More=null!;
    }
    private View CreateRecentRow(RecentDrawing item,View? reuse=null)
    {
        LinearLayout row; RowHolder holder;
        if(reuse is LinearLayout recycled&&recycled.Tag is RowHolder existing) { row=recycled; holder=existing; }
        else
        {
            row=new LinearLayout(this) { Orientation=Orientation.Horizontal,Background=Shape(theme.Surface,20,true) }; row.SetGravity(GravityFlags.CenterVertical); row.SetPadding(Dp(12),Dp(8),Dp(4),Dp(8)); row.SetMinimumHeight(Dp(72));
            holder=new RowHolder(); row.Tag=holder;
            var action=new LinearLayout(this) { Orientation=Orientation.Horizontal,Clickable=true,Focusable=true }; action.SetGravity(GravityFlags.CenterVertical); action.SetMinimumHeight(Dp(64)); action.Click+=(_,_)=>_ =OpenRecent(holder.Item);
            holder.Preview=new ImageView(this) { ImportantForAccessibility=ImportantForAccessibility.No,Background=Shape(theme.Mint,99) }; holder.Preview.SetPadding(Dp(10),Dp(10),Dp(10),Dp(10)); holder.Preview.SetScaleType(ImageView.ScaleType.FitCenter); action.AddView(holder.Preview,new LinearLayout.LayoutParams(Dp(44),Dp(44)) { RightMargin=Dp(12) });
            var labels=new LinearLayout(this) { Orientation=Orientation.Vertical }; holder.Name=Label("",16,paper); holder.Name.SetMaxLines(2); holder.Name.Ellipsize=global::Android.Text.TextUtils.TruncateAt.Middle; holder.Name.SetPadding(0,0,0,Dp(4)); labels.AddView(holder.Name);
            holder.Detail=Label("",12,theme.Muted); holder.Detail.SetPadding(0,0,0,0); labels.AddView(holder.Detail);
            holder.Location=Label("",11,theme.Muted); holder.Location.SetPadding(0,Dp(3),0,0); holder.Location.SetSingleLine(true); holder.Location.Ellipsize=global::Android.Text.TextUtils.TruncateAt.Middle; labels.AddView(holder.Location);
            action.AddView(labels,new LinearLayout.LayoutParams(0,-2,1)); row.AddView(action,new LinearLayout.LayoutParams(0,-2,1));
            holder.More=IconButton("More","Drawing options",()=>ShowRecentOptions(holder.Item)); row.AddView(holder.More,new LinearLayout.LayoutParams(Dp(48),Dp(48)));
        }
        holder.Item=item; holder.Name.Text=item.Name; holder.Detail.Text=item.Unavailable?$"{item.Format} · Unavailable":$"{item.Format} · {OpenedLabel(item)}"; holder.Detail.SetTextColor(item.Unavailable?theme.Error:theme.Muted); holder.More.ContentDescription=$"Options for {item.Name}";
        holder.Location.Text=item.LocationLabel;
        row.GetChildAt(0)!.ContentDescription=$"Open {item.Name}. "+holder.Detail.Text+". "+item.LocationLabel;
        _=LoadThumbnail(holder.Preview,item,false,homeGeneration); _=CheckDocument(item); return row;
    }

    private void BuildLibrary()
    {
        libraryRoot=new LinearLayout(this) { Orientation=Orientation.Vertical,Visibility=ViewStates.Gone };
        var hero=new LinearLayout(this) { Orientation=Orientation.Vertical,Background=BottomRound(theme.Header) }; hero.SetPadding(Dp(16),Dp(16),Dp(16),Dp(24));
        var heading=new LinearLayout(this) { Orientation=Orientation.Horizontal }; heading.SetGravity(GravityFlags.CenterVertical);
        heading.AddView(RoundIcon("Back","Back to home",CloseLibrary,theme.HeaderControl,theme.OnHeader),new LinearLayout.LayoutParams(Dp(44),Dp(48))); var title=Label("All Drawings",18,theme.OnHeader); title.Typeface=displayFont; heading.AddView(title,new LinearLayout.LayoutParams(0,-2,1)); hero.AddView(heading);
        librarySearch=new EditText(this) { Hint="Search filename, folder or format…",TextSize=14,Typeface=bodyFont,InputType=global::Android.Text.InputTypes.ClassText,ImeOptions=ImeAction.Done,ContentDescription="Search the drawing library" }; librarySearch.SetSingleLine(true); librarySearch.SetTextColor(theme.Text); librarySearch.SetHintTextColor(theme.Muted); librarySearch.SetMinHeight(Dp(48)); librarySearch.Background=Shape(theme.Soft,99,true); librarySearch.SetPadding(Dp(16),0,Dp(16),0); librarySearch.TextChanged+=(_,_)=>FilterLibrary(); hero.AddView(librarySearch,new LinearLayout.LayoutParams(-1,Dp(48)) { TopMargin=Dp(12) }); libraryRoot.AddView(hero);
        var filters=new LinearLayout(this) { Orientation=Orientation.Horizontal }; filters.SetPadding(Dp(16),Dp(12),Dp(16),Dp(4));
        foreach(string name in new[]{"All","Available","Unavailable"}) { var filter=Button(name,()=> { libraryFilter=name; foreach(Button b in Enumerable.Range(0,filters.ChildCount).Select(i=>filters.GetChildAt(i)!)) SelectControl(b,b.Text==name); FilterLibrary(); }); filter.TextSize=12; filter.SetPadding(Dp(10),0,Dp(10),0); filters.AddView(filter,new LinearLayout.LayoutParams(0,Dp(48),1) { RightMargin=Dp(4) }); } libraryRoot.AddView(filters);
        libraryCount=Label("",12,theme.Muted); libraryRoot.AddView(libraryCount);
        libraryList=new ListView(this) { DividerHeight=Dp(8),Divider=new global::Android.Graphics.Drawables.ColorDrawable(ink),ItemsCanFocus=true }; libraryList.SetPadding(Dp(16),Dp(4),Dp(16),Dp(16)); libraryAdapter=new DrawingAdapter(this); libraryList.Adapter=libraryAdapter; libraryRoot.AddView(libraryList,new LinearLayout.LayoutParams(-1,0,1));
        libraryRoot.AddView(FilledButton("Open Drawing from Device",PickFile),new LinearLayout.LayoutParams(-1,Dp(52)) { LeftMargin=Dp(16),RightMargin=Dp(16),BottomMargin=Dp(16) });
    }
    private sealed class DrawingAdapter(MainActivity owner) : BaseAdapter<RecentDrawing>
    {
        public RecentDrawing[] Records=[];
        public override int Count=>Records.Length;
        public override RecentDrawing this[int position]=>Records[position];
        public override long GetItemId(int position)=>position;
        public override View GetView(int position,View? convertView,ViewGroup? parent)=>owner.CreateRecentRow(Records[position],convertView);
    }
    private void ShowLibrary(bool focus)
    {
        libraryVisible=true; homePosition=homeScroll.ScrollY; homeHero.Visibility=homeNavigation.Visibility=homeScroll.Visibility=ViewStates.Gone; libraryRoot.Visibility=ViewStates.Visible; FilterLibrary(); UpdateBackHandler();
        if(focus) { librarySearch.RequestFocus(); librarySearch.PostDelayed(()=> { if(!destroyed&&libraryVisible) ((InputMethodManager)GetSystemService(InputMethodService)!).ShowSoftInput(librarySearch,ShowFlags.Implicit); },150); }
    }
    private void CloseLibrary() { HideKeyboard(); libraryVisible=false; libraryRoot.Visibility=ViewStates.Gone; homeHero.Visibility=homeNavigation.Visibility=homeScroll.Visibility=ViewStates.Visible; RenderHome(); UpdateBackHandler(); }
    private void HideKeyboard() { var focus=CurrentFocus; var token=focus?.WindowToken??Window?.DecorView.WindowToken; if(token!=null) ((InputMethodManager)GetSystemService(InputMethodService)!).HideSoftInputFromWindow(token,HideSoftInputFlags.None); focus?.ClearFocus(); }
    private void FilterLibrary()
    {
        if(libraryAdapter==null) return;
        string query=librarySearch.Text?.Trim()??"";
        libraryAdapter.Records=recents.Items.Where(x=>(x.Name.Contains(query,StringComparison.OrdinalIgnoreCase)||x.Format.Contains(query,StringComparison.OrdinalIgnoreCase)||x.LocationLabel.Contains(query,StringComparison.OrdinalIgnoreCase)||(x.SourcePath??"").Contains(query,StringComparison.OrdinalIgnoreCase)||x.Locations.Any(u=>u.Contains(query,StringComparison.OrdinalIgnoreCase)))&&(libraryFilter=="All"||libraryFilter=="Available"&&!x.Unavailable||libraryFilter=="Unavailable"&&x.Unavailable)).ToArray();
        libraryCount.Text=libraryAdapter.Count==0?(query.Length>0?"No matching drawings. Try another name.":"Open a DWG or DXF to add it here."):$"{libraryAdapter.Count} {(libraryAdapter.Count==1?"drawing":"drawings")} · last opened first"; libraryAdapter.NotifyDataSetChanged();
    }

    private async Task OpenRecent(RecentDrawing item,bool retry=false)
    {
        if(loading!=null) return;
        int generation=++openUriGeneration;
        item=recents.Find(item.Identity)??item;
        if(item.Unavailable&&!retry) { ShowUnavailable(item); return; }
        if(canvas.Renderer!=null&&DocumentIdentity(fileKey)==item.Identity&&!retry)
        {
            recents.Open(item.Identity,item.Uri,item.Name,DateTimeOffset.UtcNow); PersistRecents(); ShowWorkspace(); canvas.Invalidate(); return;
        }
        if(item.Uri=="sample:field-sketch") { OpenSample(); return; }
        string? available=await Task.Run(()=>ReadableLocation(item)); if(destroyed||generation!=openUriGeneration) return;
        if(available==null) { recents.MarkUnavailable(item.Identity); PersistRecents(); ShowUnavailable(item); return; }
        if(global::Android.Net.Uri.Parse(available) is { } uri) await OpenUri(uri);
    }
    private void ShowRecentOptions(RecentDrawing item)
    {
        var panel=Panel(); AlertDialog? dialog=null;
        panel.AddView(Label("Opened "+OpenedLabel(item),13,theme.Muted));
        var location=Label(item.LocationLabel+"\n\n"+item.Uri,12,theme.Muted); location.SetTextIsSelectable(true); panel.AddView(location);
        panel.AddView(Button("Copy file location",()=> { var clipboard=(global::Android.Content.ClipboardManager)GetSystemService(ClipboardService)!; clipboard.PrimaryClip=global::Android.Content.ClipData.NewPlainText("Drawing location",item.SourcePath??item.Uri); Hint("File location copied"); }));
        panel.AddView(Button("Open drawing",()=> { dialog?.Dismiss(); _=OpenRecent(item,true); }));
        if(!item.Uri.StartsWith("sample:",StringComparison.Ordinal)) panel.AddView(Button("Locate drawing…",()=> { dialog?.Dismiss(); locateIdentity=item.Identity; PickFile(); }));
        panel.AddView(Button("Remove from recents",()=> { dialog?.Dismiss(); recents.Remove(item.Identity); PersistRecents(); RemovePreview(item.Id); RenderHome(); Hint("Removed from recents. The drawing file is unchanged."); }));
        dialog=ShowDialog(new AlertDialog.Builder(this)!.SetTitle(item.Name)!.SetView(panel)!.SetNegativeButton("Close",(_,_)=>{}));
    }
    private void ShowUnavailable(RecentDrawing item) => ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Drawing unavailable")!.SetMessage($"{item.Name}\n{item.LocationLabel}\n\nThe file may have moved, been deleted, or lost access. Locate the same drawing with the system picker to reconnect it and restore its workspace.")!.SetPositiveButton("Locate drawing",(_,_)=> { locateIdentity=item.Identity; PickFile(); })!.SetNeutralButton("Try again",(_,_)=>_ =OpenRecent(item,true))!.SetNegativeButton("Close",(_,_)=>{}));

    private string DocumentName(global::Android.Net.Uri uri)
    {
        string name=uri.LastPathSegment??"drawing";
        try {
            if(uri.Authority=="com.android.externalstorage.documents") {
                string id=global::Android.Provider.DocumentsContract.GetDocumentId(uri)!; int colon=id.IndexOf(':');
                if(colon>=0) name=id[(colon+1)..];
            }
        } catch(Exception) { }
        try { using var cursor=ContentResolver!.Query(uri,[global::Android.Provider.IOpenableColumns.DisplayName],null,null,null); if(cursor?.MoveToFirst()==true) { int column=cursor.GetColumnIndex(global::Android.Provider.IOpenableColumns.DisplayName); if(column>=0) name=cursor.GetString(column)??name; } }
        catch(Exception) { }
        return DocumentLocation.LeafName(name);
    }
    private string DocumentIdentity(string uriText)
    {
        if(uriText.StartsWith("sample:",StringComparison.Ordinal)||uriText.Length==0) return uriText;
        string fallback=uriText;
        try { var uri=global::Android.Net.Uri.Parse(uriText)!; if(global::Android.Provider.DocumentsContract.IsDocumentUri(this,uri)) fallback=uri.Authority+":"+global::Android.Provider.DocumentsContract.GetDocumentId(uri); }
        catch(Exception) { }
        return recents.ResolveIdentity(uriText,sourcePaths.GetValueOrDefault(uriText),fallback);
    }
    private bool HasPersistentRead(string uri) => ContentResolver!.PersistedUriPermissions?.Any(p=>p.IsReadPermission&&p.Uri?.ToString()==uri)==true;
    private string? DocumentSourcePath(global::Android.Net.Uri uri)
    {
        // Inspect only a descriptor already granted by the provider. Never open this path,
        // enumerate storage, or request broader access. Pipes/private provider caches use URI identity.
        try
        {
            using var descriptor=ContentResolver!.OpenFileDescriptor(uri,"r");
            string? path=descriptor==null?null:global::Android.Systems.Os.Readlink("/proc/self/fd/"+descriptor.Fd);
            if(path!=null&&(path.StartsWith("/storage/",StringComparison.Ordinal)||path.StartsWith("/sdcard/",StringComparison.Ordinal))&&DocumentLocation.CanonicalPath(path) is { } canonical) return canonical;
        }
        catch(Exception) { }
        // A provider may return a pipe instead of a local descriptor. Only the system
        // external-storage provider has a document ID with a defined path meaning.
        try {
            if(uri.Authority=="com.android.externalstorage.documents") {
                string id=global::Android.Provider.DocumentsContract.GetDocumentId(uri)!;
                if(id.StartsWith("primary:",StringComparison.Ordinal)&&!id[8..].Split('/').Any(p=>p is "." or "..")) return DocumentLocation.CanonicalPath(global::Android.OS.Environment.ExternalStorageDirectory!.AbsolutePath+"/"+id[8..]);
                return DocumentLocation.ExternalStoragePath(id);
            }
        } catch(Exception) { }
        return null;
    }
    private string? ReadableLocation(RecentDrawing item)
    {
        foreach(string location in item.Locations.OrderByDescending(HasPersistentRead))
            try { using var file=ContentResolver!.OpenFileDescriptor(global::Android.Net.Uri.Parse(location)!,"r"); if(file!=null) return location; } catch(Exception) { }
        return null;
    }
    private async Task CheckDocument(RecentDrawing item)
    {
        if(item.Uri.StartsWith("sample:",StringComparison.Ordinal)||!checkedDocuments.Add(item.Identity)) return;
        bool unavailable=await Task.Run(()=>ReadableLocation(item)==null);
        if(destroyed||recents.Find(item.Identity) is not { } current||current.Uri!=item.Uri||current.Unavailable==unavailable) return;
        recents.MarkUnavailable(item.Identity,unavailable); PersistRecents(); if(homeVisible) RenderHome();
    }
    private void PersistRecents()=>preferences.SetString("recentDrawings",recents.Serialize());
    private void SaveWorkspace()
    {
        if(canvas?.Renderer==null||fileKey.Length==0||loading!=null) return;
        recents.SaveWorkspace(DocumentIdentity(fileKey),new(settingsKey,[canvas.Camera.Center.X,canvas.Camera.Center.Y,canvas.Camera.PixelsPerUnit],measurement.Points.Take(2000).SelectMany(p=>new[]{p.X,p.Y}).ToArray(),CaptureToolState(),canvas.Renderer.Scene.Layers.Where(x=>!x.Visible).Select(x=>x.Name).ToArray())); PersistRecents();
    }
    private void RestoreRecentWorkspace(string key,string fingerprint,SceneRenderer renderer,string? reconnect)
    {
        var recent=recents.Find(DocumentIdentity(key));
        if(reconnect is { } oldIdentity&&recents.Find(oldIdentity) is { } previous)
        {
            // Only reconnect workspace data when the newly selected file has identical bytes.
            if(recents.Reconnect(oldIdentity,DocumentIdentity(key),key,fingerprint) is { } linked) { recent=linked; Hint("Drawing location updated · workspace restored"); }
            else Hint("Opened as a separate drawing; the previous recent entry is retained.");
        }
        if(recent?.Workspace is not { } state||state.Fingerprint!=fingerprint) return;
        var hidden=state.HiddenLayers.ToHashSet(StringComparer.Ordinal); foreach(var layer in renderer.Scene.Layers) layer.Visible=!hidden.Contains(layer.Name);
        if(restoring) return;
        restoring=true; restoredCamera=state.Camera; restoredPoints=state.Points; RestoreToolState(state.Tool);
    }

    private const int LastOpenedPreviewWidth=1200,LastOpenedPreviewHeight=500;
    private sealed class LastOpenedPreviewFrame(global::Android.Content.Context context) : FrameLayout(context)
    {
        protected override void OnMeasure(int widthMeasureSpec,int heightMeasureSpec)
        {
            int height=(int)Math.Round(MeasureSpec.GetSize(widthMeasureSpec)*(double)LastOpenedPreviewHeight/LastOpenedPreviewWidth);
            base.OnMeasure(widthMeasureSpec,MeasureSpec.MakeMeasureSpec(Math.Max(1,height),MeasureSpecMode.Exactly));
        }
    }
    private sealed record DrawingPreview(byte[] Light,byte[] Dark,byte[] FeaturedLight,byte[] FeaturedDark);
    private string PreviewPath(string id,bool dark=false)=>System.IO.Path.Combine(CacheDir!.AbsolutePath,"drawing-previews",id+(dark?"-dark":"")+".png");
    private string LastOpenedPreviewPath(string id,bool dark)=>System.IO.Path.Combine(CacheDir!.AbsolutePath,"drawing-previews",id+"-featured"+(dark?"-dark":"")+".png");
    private static DrawingPreview CreateDrawingPreview(SceneRenderer renderer)
    {
        var bounds=renderer.VisibleBounds();
        bool wasDark=renderer.Dark; float thickness=renderer.Thickness;
        byte[] Render(bool dark,bool featured=false)
        {
            int width=featured?LastOpenedPreviewWidth:720,height=featured?LastOpenedPreviewHeight:360;
            using var bitmap=new SKBitmap(width,height); using var target=new SKCanvas(bitmap); var camera=new Viewport { Width=width,Height=height };
            if(featured&&!bounds.IsEmpty) {
                // Fit all visible geometry and text with one uniform scale. This camera is
                // thumbnail-only; source coordinates and the workspace camera stay untouched.
                const int padding=24;
                camera.Center=bounds.Center;
                camera.Zoom(Math.Min((width-2*padding)/Math.Max(bounds.Width,1e-6),(height-2*padding)/Math.Max(bounds.Height,1e-6)),new(width/2d,height/2d));
            }
            else camera.Fit(bounds);
            renderer.Thickness=featured?.7f*width/720:.7f; renderer.Dark=dark; renderer.Draw(target,camera);
            using var image=SKImage.FromBitmap(bitmap); using var bytes=image.Encode(SKEncodedImageFormat.Png,90); return bytes.ToArray();
        }
        try { return new(Render(false),Render(true),Render(false,true),Render(true,true)); }
        finally { renderer.Dark=wasDark; renderer.Thickness=thickness; }
    }
    private async Task SavePreview(string id,DrawingPreview preview)
    {
        var paths=new[] { (Path:PreviewPath(id),Bytes:preview.Light),(Path:PreviewPath(id,true),Bytes:preview.Dark),(Path:LastOpenedPreviewPath(id,false),Bytes:preview.FeaturedLight),(Path:LastOpenedPreviewPath(id,true),Bytes:preview.FeaturedDark) };
        try { await Task.Run(()=> { foreach(var (path,bytes) in paths) { Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!); string temp=path+".tmp"; File.WriteAllBytes(temp,bytes); File.Move(temp,path,true); } }); if(!destroyed&&homeVisible) RenderHome(); }
        catch(IOException) { }
    }
    private void RemovePreview(string id) { foreach(bool dark in new[] { false,true }) foreach(string path in new[] { PreviewPath(id,dark),LastOpenedPreviewPath(id,dark) }) try { File.Delete(path); } catch(IOException) { } }
    private async Task LoadThumbnail(ImageView view,RecentDrawing item,bool large,int generation,Action? loaded=null)
    {
        string tag=item.Id+":"+Guid.NewGuid().ToString("N"); view.Tag=tag; view.SetImageDrawable(large?null:new CadIcon("File",theme.Muted));
        if(homeBitmaps.Remove(view,out var old)) old.Dispose();
        string path=large&&File.Exists(LastOpenedPreviewPath(item.Id,theme.IsDark))?LastOpenedPreviewPath(item.Id,theme.IsDark):PreviewPath(item.Id,theme.IsDark); Bitmap? bitmap=null;
        try { await thumbnailGate.WaitAsync(); try { bitmap=await Task.Run(()=>BitmapFactory.DecodeFile(path,new BitmapFactory.Options { InSampleSize=large?1:4 })); } finally { thumbnailGate.Release(); } }
        catch(Exception) { bitmap?.Dispose(); return; }
        if(bitmap==null) return;
        if(destroyed||generation!=homeGeneration||view.Tag?.ToString()!=tag) { bitmap.Dispose(); return; }
        homeBitmaps[view]=bitmap; view.SetImageBitmap(bitmap); loaded?.Invoke();
    }
    private void DisposeHomePreviews() { foreach(var (view,bitmap) in homeBitmaps) { view.SetImageDrawable(null); bitmap.Dispose(); } homeBitmaps.Clear(); }
}
