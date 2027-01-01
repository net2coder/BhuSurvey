using Android.Content;
using Android.Provider;
using BhuSurvey.Rendering;
using SkiaSharp;
using System.Text.Json;

namespace BhuSurvey.Android;

public partial class MainActivity
{
    private const int FontPicker=102;
    private string FontDirectory => System.IO.Path.Combine(FilesDir!.AbsolutePath,"drawing-fonts");
    private LocalFontFile[] ImportedFonts()
    {
        try { return JsonSerializer.Deserialize<LocalFontFile[]>(preferences.GetString("drawingFonts","[]"))??[]; }
        catch(JsonException) { return []; }
    }
    private LocalFontFile[] DrawingFontFiles()
    {
        Directory.CreateDirectory(FontDirectory); var files=new List<LocalFontFile>();
        foreach(string name in new[] {"Barlow-Regular.ttf","BarlowCondensed-SemiBold.ttf","KrutiDev010.ttf"})
        {
            string path=System.IO.Path.Combine(FontDirectory,"bundled-"+name);
            if(!File.Exists(path)) { using var input=Assets!.Open(name); using var output=File.Create(path); input.CopyTo(output); }
            files.Add(new(path,name,true));
        }
        files.AddRange(ImportedFonts()); return files.ToArray();
    }
    private void PickFont()
    {
        var intent=new Intent(Intent.ActionOpenDocument); intent.SetType("*/*"); intent.AddCategory(Intent.CategoryOpenable); intent.PutExtra(Intent.ExtraLocalOnly,true);
        intent.AddFlags(ActivityFlags.GrantReadUriPermission); StartActivityForResult(intent,FontPicker);
    }
    private async Task ImportFont(global::Android.Net.Uri uri)
    {
        string? temp=null;
        var token=serviceLifetime.Token;
        try
        {
            string name=uri.LastPathSegment??"font.ttf";
            using(var cursor=ContentResolver!.Query(uri,[IOpenableColumns.DisplayName],null,null,null))
                if(cursor?.MoveToFirst()==true) { int c=cursor.GetColumnIndex(IOpenableColumns.DisplayName); if(c>=0) name=cursor.GetString(c)??name; }
            if(System.IO.Path.GetExtension(name).ToLowerInvariant() is not (".ttf" or ".otf")) throw new IOException("Choose the original .ttf or .otf font file.");
            Directory.CreateDirectory(FontDirectory); temp=System.IO.Path.Combine(FontDirectory,"import-"+Guid.NewGuid()+".tmp");
            string destination=temp;
            var imported=await Task.Run(async()=>
            {
                using(var input=ContentResolver.OpenInputStream(uri)??throw new IOException("The font file could not be opened."))
                using(var output=File.Create(destination))
                {
                    var buffer=new byte[81920]; long total=0; int n;
                    while((n=await input.ReadAsync(buffer,token))>0) { total+=n; if(total>32*1024*1024) throw new IOException("This font exceeds the 32 MB import limit."); await output.WriteAsync(buffer.AsMemory(0,n),token); }
                }
                using var typeface=SKTypeface.FromFile(destination)??throw new IOException("This file is not a compatible TrueType or OpenType font.");
                if(typeface.GlyphCount<1) throw new IOException("The font has no usable glyphs.");
                string hash; using(var stream=File.OpenRead(destination)) hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
                string path=System.IO.Path.Combine(FontDirectory,hash+System.IO.Path.GetExtension(name).ToLowerInvariant());
                token.ThrowIfCancellationRequested();
                File.Move(destination,path,true); return (File:new LocalFontFile(path,name),Family:typeface.FamilyName);
            },token);
            if(destroyed||token.IsCancellationRequested) return;
            var catalog=ImportedFonts().Where(f=>!f.OriginalName.Equals(name,StringComparison.OrdinalIgnoreCase)).Append(imported.File).ToArray();
            preferences.SetString("drawingFonts",JsonSerializer.Serialize(catalog));
            if(destroyed) return;
            var before=canvas.Renderer;
            if(before!=null)
            {
                status.Text="Applying drawing font…";
                await importGate.WaitAsync(token); SceneRenderer replacement; DrawingPreview? preview=null;
                try { replacement=await Task.Run(()=> { var next=new SceneRenderer(before.Scene,DrawingFontFiles()); try { preview=CreateDrawingPreview(next); } catch(Exception) { } return next; },token); }
                finally { importGate.Release(); }
                if(destroyed||canvas.Renderer!=before) { replacement.Dispose(); return; }
                ClearDrawingSearch();
                var center=canvas.Camera.Center; double zoom=canvas.Camera.PixelsPerUnit;
                canvas.SetScene(replacement); canvas.Camera.Center=center; canvas.Camera.Zoom(zoom/canvas.Camera.PixelsPerUnit,new(canvas.Camera.Width/2,canvas.Camera.Height/2)); canvas.InvalidateDrawing();
                if(preview!=null&&recents.Find(DocumentIdentity(fileKey)) is { } recent) _=SavePreview(recent.Id,preview);
            }
            status.Text=$"Font ready · {imported.Family}"; UpdateDrawingNotice(); ShowFonts();
        }
        catch(OperationCanceledException) { }
        catch(Exception e)
        {
            if(!destroyed) ShowDialog(new AlertDialog.Builder(this)!.SetTitle("Font import failed")!.SetMessage(e is OutOfMemoryException or Java.Lang.OutOfMemoryError?"There is not enough memory to apply this font. Try a smaller font or drawing.":e.Message)!.SetPositiveButton("OK",(_,_)=>{}));
        }
        finally { if(temp!=null) try { File.Delete(temp); } catch(IOException ex) { global::Android.Util.Log.Warn("BhuSurvey","Font temporary file cleanup: "+ex.Message); } }
    }
    private void ShowFonts()
    {
        var panel=Panel();
        panel.SetPadding(Dp(16),Dp(20),Dp(16),Dp(24));
        var renderer=canvas.Renderer;
        int missing=renderer?.FontResolutions.Count(r=>r.Missing)??0;
        var summary=InformationCard(missing>0?"Font attention needed":"Ready offline",missing>0?$"{missing} missing or unsupported":"Kruti Dev 010 is included",
            "Original text and style associations are preserved. Matching Kruti Dev 010 references use the bundled font.");
        AddSection(panel,summary);
        if(renderer?.Scene.PreservePaintOrder==true)AddSection(panel,Text("PDF glyph outlines keep their original appearance without installed fonts. References on the off TextData layer are retained for inspection; they do not replace those outlines.",13,theme.Muted));
        AddSection(panel,FilledButton("Import TTF / OTF Font",()=> { ClosePage(); PickFont(); }));
        if(renderer!=null)
        {
            panel.AddView(SectionHeading("Active in drawing",$"{renderer.FontResolutions.Count(r=>!r.Missing)} available"));
            var list=new LinearLayout(this) { Orientation=Orientation.Vertical };
            foreach(var resolution in renderer.FontResolutions.OrderByDescending(r=>r.Missing).ThenBy(r=>r.Reference.DisplayName))
            {
                var f=resolution.Reference;
                string state=f.IsShx?"Unsupported · SHX":resolution.Suppressed?"Missing · text withheld":resolution.Missing?"Missing · approximate preview":resolution.Source+" · "+resolution.Family;
                var row=Card(18); row.AddView(Text(f.DisplayName,18,heading:true));
                void FontDetail(string label,string value)
                {
                    row.AddView(Text(label,12,theme.Muted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(14) });
                    var text=Text(string.IsNullOrWhiteSpace(value)?"Not specified":value,14); text.SetTextIsSelectable(true);
                    row.AddView(text,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(4) });
                }
                FontDetail("Drawing style",f.StyleName); FontDetail("Original font file",f.FileName);
                var availability=Text(state,13,resolution.Missing?theme.Error:theme.IsDark?theme.SuccessText:accent);
                availability.Background=Shape(resolution.Missing?theme.ErrorSurface:theme.SuccessSurface,12);
                availability.SetPadding(Dp(12),Dp(10),Dp(12),Dp(10));
                row.AddView(availability,new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(16) });
                if(resolution.Missing) row.AddView(Text(f.IsShx?"This renderer cannot decode SHX glyphs. The original reference is retained.":resolution.Suppressed?"Marked boxes preserve text positions until you import the original font.":"Import the original font to replace the approximate preview.",13,theme.Muted),new LinearLayout.LayoutParams(-1,-2) { TopMargin=Dp(10) });
                AddSection(list,row,12);
            }
            panel.AddView(list);
            AddSection(panel,Text($"{renderer.Scene.TextReferences.Length:N0} text references inspected across model space and block definitions. Font families come from drawing references, not the style’s display name.",13,theme.Muted));
        }
        else
        {
            var imported=ImportedFonts();
            if(imported.Length>0)
            {
                panel.AddView(SectionHeading("Imported on this device"));
                foreach(var file in imported) AddSection(panel,InformationCard("Font file",file.OriginalName),12);
            }
        }
        AddSection(panel,InformationCard("Text preservation","Original encoding stays intact","Kruti Dev and other legacy fonts are never converted to Unicode. Other styles keep their own font associations."));
        AddSection(panel,InformationCard("Supported formats","TrueType & compatible OpenType","SHX and Big Font references are retained, with visible placeholders when unsupported. Availability includes styles in blocks and paper layouts. Only import fonts you are permitted to use."));
        OpenPage("Drawing Fonts","Original font & Devanagari text rendering",panel,FilledButton("Done",ClosePage));
    }
}

