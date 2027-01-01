using Android.Graphics;
using Android.Graphics.Drawables;

namespace BhuSurvey.Android.UI;

internal sealed record ThemeTokens(Color Background, Color Surface, Color Selected, Color Text, Color Muted, Color Accent, Color Error, bool IsDark)
{
    public Color Forest => IsDark?Color.Rgb(20,83,59):Color.Rgb(17,75,53);
    public Color Lime => Color.Rgb(138,232,92);
    public Color OnLime => Color.Rgb(11,46,31);
    public Color Border => IsDark?Color.Rgb(42,48,53):Color.Rgb(217,229,222);
    public Color Soft => IsDark?Color.Rgb(19,22,24):Color.Rgb(239,245,241);
    public Color Raised => IsDark?Color.Rgb(30,35,39):Soft;
    public Color Mint => IsDark?Color.Rgb(30,36,40):Color.Rgb(214,239,226);
    public Color OnMint => IsDark?Color.Rgb(200,209,204):Accent;
    public Color SuccessSurface => IsDark?Color.Rgb(17,46,31):Mint;
    public Color SuccessText => IsDark?Color.Rgb(134,239,172):Forest;
    public Color ErrorSurface => IsDark?Color.Rgb(59,21,24):Soft;
    public Color OnSelected => IsDark?OnLime:Accent;
    // Surfaces and their foregrounds travel together; brand colors are not page backgrounds.
    public Color Header => IsDark?Soft:Surface;
    public Color OnHeader => Text;
    public Color HeaderMuted => IsDark?OnMint:Muted;
    public Color HeaderControl => IsDark?Mint:Soft;
    public Color HeroSurface => IsDark?Soft:Mint;
    public Color OnHero => Text;
    public Color HeroMuted => Muted;
    public Color HeroAccent => IsDark?Lime:Forest;
    public Color Action => IsDark?Lime:Forest;
    public Color OnAction => IsDark?OnLime:Color.White;
    public Color Navigation => Surface;
    public Color OnNavigation => Muted;
    public Color NavigationSelected => IsDark?Lime:Mint;
    public Color OnNavigationSelected => IsDark?OnLime:Forest;
    public static ThemeTokens For(bool dark) => dark
        ? new(Color.Rgb(11,13,14), Color.Rgb(23,27,30), Color.Rgb(138,232,92), Color.Rgb(242,245,243), Color.Rgb(163,173,178), Color.Rgb(138,232,92), Color.Rgb(248,113,113),true)
        : new(Color.Rgb(245,247,246), Color.White, Color.Rgb(214,239,226), Color.Rgb(15,36,27), Color.Rgb(62,86,75), Color.Rgb(17,75,53), Color.Rgb(183,43,43),false);
}

/// <summary>Subset Material Symbols from the supplied designs, with original survey icon fallbacks.</summary>
internal sealed partial class CadIcon(string name, Color color) : Drawable
{
    private readonly Paint paint = new(PaintFlags.AntiAlias);
    public override void Draw(Canvas canvas)
    {
        canvas.Save(); canvas.Translate(Bounds.Left,Bounds.Top); canvas.Scale(Bounds.Width()/24f,Bounds.Height()/24f);
        if(symbolFont!=null&&Symbols.TryGetValue(name,out var glyph))
        {
            paint.Color=color; paint.SetStyle(Paint.Style.Fill); paint.SetTypeface(symbolFont); paint.TextSize=24; paint.TextAlign=Paint.Align.Center;
            canvas.DrawText(glyph,12,12-(paint.Ascent()+paint.Descent())/2,paint); canvas.Restore(); return;
        }
        paint.Color=color; paint.StrokeWidth=1.65f; paint.StrokeCap=Paint.Cap.Round; paint.StrokeJoin=Paint.Join.Round; paint.SetStyle(Paint.Style.Stroke);
        void Line(params float[] xy) { using var path=new global::Android.Graphics.Path(); path.MoveTo(xy[0],xy[1]); for(int i=2;i<xy.Length;i+=2) path.LineTo(xy[i],xy[i+1]); canvas.DrawPath(path,paint); }
        void Circle(float x,float y,float radius)=>canvas.DrawCircle(x,y,radius,paint);
        switch(name)
        {
            case "Premium": Line(5,3,19,3,21,8,12,17,3,8,5,3);Line(3,8,21,8);Line(8,3,6,8,12,17,18,8,16,3);Line(8,18,7,22,12,20,17,22,16,18);break;
            case "Clock": Circle(12,12,9);Line(12,6,12,12,16,14);break;
            case "Bolt": Line(14,2,4,14,11,14,10,22,20,10,13,10,14,2);break;
            case "Website": Circle(12,12,9);canvas.DrawOval(8,3,16,21,paint);Line(3,12,21,12);Line(5,7,19,7);Line(5,17,19,17);break;
            case "Email": Line(3,5,21,5,21,19,3,19,3,5);Line(3,6,12,13,21,6);break;
            case "Code": Line(8,6,2,12,8,18);Line(16,6,22,12,16,18);Line(14,3,10,21);break;
            case "Share": Circle(5,12,2);Circle(18,5,2);Circle(18,19,2);Line(7,11,16,6);Line(7,13,16,18);break;
            case "Restore": canvas.DrawArc(4,4,20,20,-135,315,false,paint);Line(3,3,3,9,9,9);Line(12,8,12,12,15,14);break;
            case "Home": Line(3,11,12,3,21,11); Line(5,9,5,21,10,21,10,15,14,15,14,21,19,21,19,9); break;
            case "Search": Circle(10,10,6); Line(15,15,21,21); break;
            case "Arrow": Line(4,12,20,12); Line(14,6,20,12,14,18); break;
            case "File": case "Report": case "Plot Report (PDF)": Line(5,3,14,3,19,8,19,21,5,21,5,3); Line(14,3,14,8,19,8); Line(8,13,16,13); Line(8,17,13,17); break;
            case "Open": Line(3,18,3,6,9,6,11,8,21,8,21,18,3,18); Line(3,11,21,11); break;
            case "Layers": Line(3,8,12,3,21,8,12,13,3,8); Line(3,12,12,17,21,12); Line(3,16,12,21,21,16); break;
            case "Measure": case "Distance": Line(3,16,17,2,22,7,8,21,3,16); Line(9,10,11,12); Line(12,7,15,10); Line(15,4,17,6); break;
            case "Area": Line(4,5,19,3,21,18,8,21,4,5); Circle(4,5,1.5f); Circle(19,3,1.5f); Circle(21,18,1.5f); Circle(8,21,1.5f); Line(9,13,12,16,17,9); break;
            case "Snap": Line(5,3,5,13); Line(19,3,19,13); canvas.DrawArc(5,7,19,21,0,180,false,paint); Line(5,7,8,7); Line(16,7,19,7); Line(8,3,8,13); Line(16,3,16,13); canvas.DrawArc(8,10,16,18,0,180,false,paint); break;
            case "Fit": Line(8,3,3,3,3,8); Line(16,3,21,3,21,8); Line(3,16,3,21,8,21); Line(16,21,21,21,21,16); Line(8,8,16,8,16,16,8,16,8,8); break;
            case "Scale": Line(3,19,21,19); Line(5,15,5,19); Line(10,15,10,19); Line(15,15,15,19); Line(20,15,20,19); Line(4,7,20,7); Line(7,4,4,7,7,10); Line(17,4,20,7,17,10); break;
            case "Units": Line(4,4,4,16,7,19,10,16,10,4); Line(15,19,15,8,18,5,21,8,21,19); Line(15,12,21,12); break;
            case "Fonts": Line(3,19,9,4,15,19); Line(5,14,13,14); Line(15,9,22,9); Line(18.5f,9,18.5f,19); break;
            case "Background": Circle(12,12,8); Line(12,4,12,20); Line(15,6,15,18); Line(18,8,18,16); break;
            case "Settings": Line(4,6,20,6); Line(4,12,20,12); Line(4,18,20,18); Circle(8,6,2); Circle(16,12,2); Circle(10,18,2); break;
            case "Details": Circle(12,12,9); Line(12,11,12,17); Circle(12,7,0.6f); break;
            case "More": Circle(12,5,1); Circle(12,12,1); Circle(12,19,1); break;
            case "Undo": Line(8,4,3,9,8,14); Line(3,9,15,9); canvas.DrawArc(10,9,22,21,-90,180,false,paint); break;
            case "Reset": canvas.DrawArc(4,4,20,20,-55,300,false,paint); Line(14,3,19,6,20,1); break;
            case "Close": Line(6,6,18,18); Line(18,6,6,18); break;
            case "Check": Line(4,12,10,18,20,6); break;
            case "Manual": Line(4,18,4,6,19,6,19,18); Circle(4,6,2); Circle(19,6,2); Circle(19,18,2); Circle(4,18,2); break;
        }
        canvas.Restore();
    }
    public override void SetAlpha(int alpha) { color.A=(byte)alpha; InvalidateSelf(); }
    public override void SetColorFilter(ColorFilter? filter) => paint.SetColorFilter(filter);
    public override int Opacity => (int)Format.Translucent;
    protected override void Dispose(bool disposing) { if(disposing) paint.Dispose(); base.Dispose(disposing); }
}
