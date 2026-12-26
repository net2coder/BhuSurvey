using System.Text.Json;
using Android.Content;
using Android.Graphics;
using Android.Views;
using BhuSurvey.Android.Services;
using BhuSurvey.Android.UI;
using BhuSurvey.Core.Conversion;
using BhuSurvey.Core.Units;
using BhuSurvey.Parser;
using BhuSurvey.Rendering;
namespace BhuSurvey.Android;
public partial class MainActivity
{
    private const int PdfPickerRequest = 106;
    private const int ConvertedCopyRequest = 107;
    private View? converterPage, convertedPage;
    private CancellationTokenSource? conversionRequest;
    private ConversionDraft? conversionDraft;
    private Bitmap? conversionBitmap;
    private ImageView? conversionImage;
    private DrawingView? convertedCanvas;
    private TextView? conversionStatus, conversionMetadata;
    private ProgressBar? conversionProgress;
    private Button? conversionButton, conversionBrowse, conversionCancel, conversionSaved;
    private EditText? conversionName;
    private IPdfConversionEngine? activeConversionEngine;
    private bool converterBusy;
    private string PdfSourcePath => PdfSourceFor(conversionDraft?.RequestId);
    private string PdfSourceFor(string? id) => System.IO.Path.Combine(CacheDir!.AbsolutePath, "converter-source-" + (Guid.TryParseExact(id, "N", out _) ? id : "empty") + ".pdf");
    // Reuse the existing app-owned converted-drawings root. Legacy subfolders
    // and their raster attachments remain intact and readable by the DWG viewer.
    private string ConvertedDrawingsFolder => System.IO.Path.Combine(FilesDir!.AbsolutePath, "pdf-imports");
    private void SaveConversionDraft() => preferences.SetString("converter.draft", JsonSerializer.Serialize(conversionDraft));
    private void ReadConversionDraft()
    {
        try { conversionDraft = JsonSerializer.Deserialize<ConversionDraft>(preferences.GetString("converter.draft", "null")); }
        catch (JsonException) { conversionDraft = null; }
    }
    private async Task RecoverConvertedDrawingLibrary()
    {
        // Recover a committed download if the OS stopped the process between the
        // atomic move and the Recent Drawings preference update. Legacy session
        // directories are deliberately excluded.
        string folder=ConvertedDrawingsFolder;
        var known=IndexedConversionPaths();
        var token=serviceLifetime.Token;
        List<(string Path,DateTime Modified)> candidates;
        try
        {
            candidates=await Task.Run(()=>
            {
                var found=new List<(string Path,DateTime Modified)>();
                if(!Directory.Exists(folder)) return found;
                foreach(string path in Directory.EnumerateFiles(folder,"*.dwg",SearchOption.TopDirectoryOnly))
                {
                    token.ThrowIfCancellationRequested();
                    if(known.Contains(path)) continue;
                    try { DrawingSaveStore.CheckDwgHeader(path); found.Add((path,File.GetLastWriteTimeUtc(path))); }
                    catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { }
                }
                return found;
            },token);
        }
        catch(OperationCanceledException) { return; }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) { global::Android.Util.Log.Warn("BhuSurvey","Drawing recovery could not read the library: "+ex.Message); return; }
        if(destroyed) return;
        bool changed = false;
        // Merge with the current UI-owned state: a conversion may have finished
        // while the background directory scan was running.
        var indexed = IndexedConversionPaths();
        var locations=recents.Items.SelectMany(r=>r.Locations).ToHashSet(StringComparer.Ordinal);
        foreach (var (path,modified) in candidates)
        {
            try
            {
                string uri = global::Android.Net.Uri.FromFile(new Java.IO.File(path))!.ToString()!;
                if (indexed.Contains(path)) continue;
                if (locations.Contains(uri)) { indexed.Add(path); continue; }
                sourcePaths[uri] = path; string identity = DocumentIdentity(uri);
                recents.Open(identity, uri, System.IO.Path.GetFileName(path), modified); locations.Add(uri);
                recents.SetSourcePath(identity, path); indexed.Add(path); changed = true;
            }
            catch (IOException) { }
        }
        if (changed) { PersistRecents(); if(homeVisible) RenderHome(); }
        preferences.SetString("converter.indexed", JsonSerializer.Serialize(indexed));
    }
    private HashSet<string> IndexedConversionPaths()
    {
        try { return JsonSerializer.Deserialize<HashSet<string>>(preferences.GetString("converter.indexed", "[]")) ?? []; }
        catch (JsonException) { return []; }
    }
    private bool IsPdf(global::Android.Net.Uri uri, string name)
    {
        if (name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) return true;
        if (name.EndsWith(".dwg", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".dxf", StringComparison.OrdinalIgnoreCase)) return false;
        try { return ContentResolver!.GetType(uri) == "application/pdf"; } catch { return false; }
    }
    private void ShowPdfConverter() => ShowPdfConverterScreen(true);
    private void ShowPdfConverterScreen(bool restorePreview)
    {
        if (converterPage != null) return;
        ReadConversionDraft();
        var panel = FieldPanel();
        var intro = Card(18, theme.Soft);
        intro.AddView(Text("PDF to DWG", 20, heading: true));
        intro.AddView(Text("Select a PDF drawing and choose its DWG filename. All pages are included. Drawing unit: feet (ft).", 12, theme.Muted), new LinearLayout.LayoutParams(-1, -2) { TopMargin = Dp(10) });
        panel.AddView(intro);
        panel.AddView(Text("Conversion runs entirely on this device. PDFs are not uploaded. Coordinates use PDF paper size in feet; original survey scale is not inferred.", 12, theme.Muted), new LinearLayout.LayoutParams(-1, -2) { TopMargin = Dp(16) });
        conversionBrowse = Button("Browse PDF files", PickConversionPdf);
        SetIcon(conversionBrowse, "Open"); panel.AddView(conversionBrowse, new LinearLayout.LayoutParams(-1, Dp(52)) { TopMargin = Dp(16) });
        conversionMetadata = Text("No PDF selected", 13, heading: true); panel.AddView(conversionMetadata, new LinearLayout.LayoutParams(-1, -2) { TopMargin = Dp(16) });
        conversionImage = new ImageView(this) { ContentDescription = "Selected PDF preview, first page", Visibility = ViewStates.Gone, Background = Shape(theme.Soft, 12) };
        conversionImage.SetScaleType(ImageView.ScaleType.FitCenter);
        var pdfPreview=new AdaptivePreviewFrame(this,280); pdfPreview.AddView(conversionImage,new FrameLayout.LayoutParams(-1,-1));
        panel.AddView(pdfPreview, new LinearLayout.LayoutParams(-1, -2) { TopMargin = Dp(12) });
        conversionName = FieldInput(panel, "DWG filename", conversionDraft?.OutputName ?? "");
        conversionName.TextSize = 14;
        conversionName.Hint = "Original PDF filename";
        conversionName.TextChanged += (_, _) => { if (conversionDraft != null && !converterBusy) { conversionDraft = conversionDraft with { OutputName = conversionName.Text ?? "" }; SaveConversionDraft(); } UpdateConversionButton(); };
        panel.AddView(Text(".dwg is added automatically. Duplicate names get a numbered suffix. Files are saved in your existing app drawings folder.", 12, theme.Muted), new LinearLayout.LayoutParams(-1, -2) { TopMargin = Dp(8) });
        conversionStatus = ServiceStatus(panel, "Choose a PDF to preview it on this device.");
        conversionStatus.TextSize = 12;
        conversionProgress = new ProgressBar(this, null, global::Android.Resource.Attribute.ProgressBarStyleHorizontal) { Max = 100, Visibility = ViewStates.Gone };
        panel.AddView(conversionProgress, new LinearLayout.LayoutParams(-1, Dp(6)));
        conversionCancel = Button("Cancel conversion", () => conversionRequest?.Cancel()); conversionCancel.Visibility = ViewStates.Gone;
        panel.AddView(conversionCancel, new LinearLayout.LayoutParams(-1, Dp(48)) { TopMargin = Dp(8) });
        conversionSaved = Button("View saved drawing", () =>
        {
            if (conversionDraft?.SavedPath is {} saved) _ = ShowSavedConversion(saved);
        });
        panel.AddView(conversionSaved, new LinearLayout.LayoutParams(-1, -2) { TopMargin = Dp(10) });
        conversionButton = FilledButton("Convert to DWG", () => _ = ConvertPdf());
        OpenPage("PDF to DWG Converter", "PDF preview · drawing unit ft", panel, conversionButton);
        converterPage = pageStack.Peek(); UpdateConversionButton();
        if (restorePreview && conversionDraft != null && File.Exists(PdfSourcePath)) _ = RestorePdfPreview();
        else if (conversionDraft != null) conversionStatus.Text = "The cached PDF is no longer available. Browse to select it again.";
    }
    private void UpdateConversionButton()
    {
        if (conversionButton == null) return;
        conversionButton.Enabled = !converterBusy && conversionDraft != null && conversionDraft.SavedPath == null && File.Exists(PdfSourcePath) && !string.IsNullOrWhiteSpace(conversionName?.Text);
        conversionButton.Alpha = conversionButton.Enabled ? 1 : .45f;
        conversionButton.Text = "Convert to DWG";
        if (conversionBrowse != null) conversionBrowse.Enabled = !converterBusy;
        if (conversionName != null) conversionName.Enabled = !converterBusy && conversionDraft?.SavedPath == null;
        if (conversionSaved != null)
            conversionSaved.Visibility = !converterBusy && conversionDraft?.SavedPath is {} saved && IsSavedConversion(saved) ? ViewStates.Visible : ViewStates.Gone;
    }
    private void SetConversionBusy(bool busy)
    {
        converterBusy = busy;
        if (conversionProgress != null) { conversionProgress.Visibility = busy ? ViewStates.Visible : ViewStates.Gone; conversionProgress.Indeterminate = true; }
        if (conversionCancel != null) conversionCancel.Visibility = busy ? ViewStates.Visible : ViewStates.Gone;
        UpdateConversionButton();
    }
    private void PickConversionPdf()
    {
        if (converterBusy) return;
        var intent = new Intent(Intent.ActionOpenDocument); intent.SetType("application/pdf"); intent.AddCategory(Intent.CategoryOpenable);
        intent.PutExtra(Intent.ExtraLocalOnly, true); intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.GrantPersistableUriPermission);
        try { StartActivityForResult(intent, PdfPickerRequest); } catch (ActivityNotFoundException) { if (conversionStatus != null) conversionStatus.Text = "No file picker is available on this device."; }
    }
    private async Task SelectConversionPdf(global::Android.Net.Uri uri, string? name = null)
    {
        ShowPdfConverterScreen(false);
        if (converterBusy) return;
        SetConversionBusy(true);
        using var request = CancellationTokenSource.CreateLinkedTokenSource(serviceLifetime.Token); conversionRequest = request;
        string temporary = System.IO.Path.Combine(CacheDir!.AbsolutePath, "converter-" + Guid.NewGuid().ToString("N") + ".pdf");
        try
        {
            conversionStatus!.Text = "Reading PDF and preparing preview…";
            var selected = await Task.Run(async () =>
            {
                string selectedName = Core.Library.DocumentLocation.LeafName(name ?? DocumentName(uri));
                using var input = ContentResolver!.OpenInputStream(uri) ?? throw new IOException("The selected PDF could not be opened. Select a local copy.");
                await PdfPreview.Copy(input, temporary, request.Token);
                return (Name: selectedName, Preview: PdfPreview.Render(temporary, request.Token));
            }, request.Token);
            if (destroyed || request.IsCancellationRequested || converterPage == null || conversionRequest != request) { selected.Preview.Bitmap.Dispose(); return; }
            string previousSource = PdfSourcePath;
            var nextDraft = new ConversionDraft(uri.ToString()!, selected.Name, selected.Preview.Size, selected.Preview.Pages, DrawingSaveStore.SafeBaseName(selected.Name), Guid.NewGuid().ToString("N"));
            // A new source never overwrites the bytes belonging to an older job.
            // Process death before preference persistence leaves the older draft valid.
            try { File.Move(temporary, PdfSourceFor(nextDraft.RequestId), false); } catch { selected.Preview.Bitmap.Dispose(); throw; }
            conversionDraft = nextDraft;
            conversionName!.Text = conversionDraft.OutputName; SaveConversionDraft(); DisplayPdfPreview(selected.Preview);
            TryRemoveConversionTemp(previousSource);
            conversionStatus!.Text = "Ready to convert all pages offline. No internet connection is needed.";
        }
        catch (OperationCanceledException) { if (!destroyed && converterPage != null && conversionRequest == request) conversionStatus!.Text = "PDF selection cancelled. Your previous selection is unchanged."; }
        catch (Exception ex) { if (!destroyed && converterPage != null && conversionRequest == request) conversionStatus!.Text = "The new file was not selected. " + PdfFailure(ex) + (conversionDraft != null ? " Your previous PDF is still selected." : ""); }
        finally { TryRemoveConversionTemp(temporary); if (conversionRequest == request) { if (!destroyed && converterPage != null) SetConversionBusy(false); conversionRequest = null; } }
    }
    private async Task RestorePdfPreview()
    {
        if (converterBusy) return;
        SetConversionBusy(true);
        using var request = CancellationTokenSource.CreateLinkedTokenSource(serviceLifetime.Token); conversionRequest = request;
        try
        {
            var result = await Task.Run(() => PdfPreview.Render(PdfSourcePath, request.Token), request.Token);
            if (destroyed || request.IsCancellationRequested || converterPage == null || conversionRequest != request) result.Bitmap.Dispose(); else DisplayPdfPreview(result);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!destroyed && converterPage != null && conversionRequest == request) { conversionStatus!.Text = PdfFailure(ex); TryRemoveConversionTemp(PdfSourcePath); } }
        finally { if (conversionRequest == request) { if (!destroyed && converterPage != null) SetConversionBusy(false); conversionRequest = null; } }
    }
    private void DisplayPdfPreview(PdfPreviewResult preview)
    {
        conversionImage!.SetImageDrawable(null); conversionBitmap?.Dispose(); conversionBitmap = preview.Bitmap;
        conversionImage.SetImageBitmap(conversionBitmap); conversionImage.Visibility = ViewStates.Visible;
        string size = preview.Size < 1024 * 1024 ? $"{preview.Size / 1024d:N1} KB" : $"{preview.Size / 1024d / 1024d:N2} MB";
        conversionMetadata!.Text = $"{conversionDraft!.SourceName}\n{size} · {preview.Pages} {(preview.Pages == 1 ? "page" : "pages")}\nPreview: first page · All pages included";
    }
    private async Task ConvertPdf()
    {
        if (converterBusy || conversionDraft == null || conversionDraft.SavedPath != null) return;
        conversionDraft = conversionDraft with { OutputName = DrawingSaveStore.SafeBaseName(conversionName!.Text ?? conversionDraft.SourceName) }; SaveConversionDraft();
        SetConversionBusy(true);
        using var request = CancellationTokenSource.CreateLinkedTokenSource(serviceLifetime.Token); conversionRequest = request;
        string? staging = null;
        try
        {
            Directory.CreateDirectory(ConvertedDrawingsFolder);
            staging = System.IO.Path.Combine(ConvertedDrawingsFolder, ".conversion-" + Guid.NewGuid().ToString("N") + ".partial");
            var progress = new Progress<ConversionProgress>(p =>
            {
                if (destroyed || converterPage == null || request.IsCancellationRequested || conversionRequest != request) return;
                conversionStatus!.Text = p.Stage + (p.Fraction is {} fraction ? $" · {fraction:P0}" : "…");
                conversionProgress!.Indeterminate = p.Fraction == null;
                if (p.Fraction is {} value) conversionProgress.Progress = (int)(value * 100);
            });
            using var engine = new OfflinePdfEngine(this, pageHost); activeConversionEngine = engine;
            var report = await engine.Convert(new(PdfSourcePath, staging), progress, request.Token);
            request.Token.ThrowIfCancellationRequested();
            conversionStatus!.Text = "Checking drawing compatibility…"; conversionProgress!.Indeterminate = true;
            var verified = await ValidateConvertedDrawing(staging, request.Token);
            request.Token.ThrowIfCancellationRequested();
            string saved = DrawingSaveStore.Commit(staging, ConvertedDrawingsFolder, conversionDraft.OutputName);
            conversionDraft = conversionDraft with { SavedPath = saved, Report = report }; SaveConversionDraft();
            RegisterConvertedDrawing(saved, verified.Fingerprint, verified.Preview);
            try { await File.WriteAllTextAsync(saved + ".conversion.json", JsonSerializer.Serialize(report)); } catch (IOException) { Hint("Drawing saved. Conversion notes could not be stored."); }
            if (!destroyed && converterPage != null && conversionRequest == request)
            {
                conversionStatus.Text = $"Saved {System.IO.Path.GetFileName(saved)}. Available in Recent Drawings.";
                await ShowSavedConversion(saved);
            }
        }
        catch (OperationCanceledException) { if (!destroyed && converterPage != null && conversionRequest == request) conversionStatus!.Text = "Conversion cancelled. No new drawing was saved. You can retry offline."; }
        catch (Exception ex) { if (!destroyed && converterPage != null && conversionRequest == request) conversionStatus!.Text = PdfFailure(ex); }
        finally
        {
            activeConversionEngine = null;
            if (staging != null) TryRemoveConversionTemp(staging);
            if (conversionRequest == request) { if (!destroyed && converterPage != null) SetConversionBusy(false); conversionRequest = null; }
        }
    }
    private async Task<(string Fingerprint, DrawingPreview Preview)> ValidateConvertedDrawing(string path, CancellationToken token)
    {
        return await Task.Run(async () =>
        {
            await importGate.WaitAsync(token);
            try
            {
                var scene = ConvertedDrawingValidator.Load(path, token);
                using var renderer = new SceneRenderer(scene, DrawingFontFiles());
                var preview = CreateDrawingPreview(renderer);
                using var input = File.OpenRead(path);
                string fingerprint = "sha256:" + System.Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(input, token));
                return (fingerprint, preview);
            }
            finally { importGate.Release(); }
        }, token);
    }
    private void RegisterConvertedDrawing(string path, string fingerprint, DrawingPreview preview)
    {
        string uri = global::Android.Net.Uri.FromFile(new Java.IO.File(path))!.ToString()!;
        sourcePaths[uri] = path; string identity = DocumentIdentity(uri);
        var recent = recents.Open(identity, uri, System.IO.Path.GetFileName(path), DateTimeOffset.UtcNow);
        recents.SetSourcePath(identity, path); recents.SetFingerprint(identity, fingerprint); PersistRecents();
        var indexed = IndexedConversionPaths(); indexed.Add(path); preferences.SetString("converter.indexed", JsonSerializer.Serialize(indexed));
        preferences.SaveFile(fingerprint, new DrawingMeasurementSettings("ft", 12, 1, true, "Offline PDF conversion · feet"));
        _ = SavePreview(recent.Id, preview); RenderHome();
    }
    private bool IsSavedConversion(string path) => System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path)) == System.IO.Path.GetFullPath(ConvertedDrawingsFolder) && File.Exists(path) && path.EndsWith(".dwg", StringComparison.OrdinalIgnoreCase);
    private async Task ShowSavedConversion(string path)
    {
        if (!IsSavedConversion(path)) { Hint("The saved drawing is no longer available."); return; }
        if (convertedPage != null) return;
        var panel = FieldPanel();
        panel.AddView(Text(System.IO.Path.GetFileName(path), 20, heading: true));
        panel.AddView(Text($"Saved in your app drawings folder · {new FileInfo(path).Length / 1024d / 1024d:N2} MB · feet (ft)", 12, theme.Muted), new LinearLayout.LayoutParams(-1, -2) { TopMargin = Dp(8) });
        var label = ServiceStatus(panel, "Preparing converted drawing preview…");
        label.TextSize = 12;
        var view = new DrawingView(this) { Dark = preferences.GetBool("darkCanvas", false) };
        convertedCanvas = view; var drawingPreview=new AdaptivePreviewFrame(this,360); drawingPreview.AddView(view,new FrameLayout.LayoutParams(-1,-1));
        panel.AddView(drawingPreview, new LinearLayout.LayoutParams(-1, -2));
        panel.AddView(Text("Pinch to zoom and drag to pan. Open Drawing to use the existing offline drawing tools.", 12, theme.Muted), new LinearLayout.LayoutParams(-1, -2) { TopMargin = Dp(12) });
        FieldAction(panel, "Fit drawing", view.Fit);
        FieldAction(panel, "Conversion notes", () => ShowConversionNotes(path));
        FieldAction(panel, "Save a DWG copy", () =>
        {
            // Use the existing SAF export pattern; the app-owned original stays
            // in the drawings folder and remains the Recent Drawings target.
            preferences.SetString("converter.export", path);
            var intent = new Intent(Intent.ActionCreateDocument);
            intent.AddCategory(Intent.CategoryOpenable); intent.SetType("image/vnd.dwg");
            intent.PutExtra(Intent.ExtraTitle, System.IO.Path.GetFileName(path));
            try { StartActivityForResult(intent, ConvertedCopyRequest); }
            catch (ActivityNotFoundException) { Hint("No file picker is available on this device."); }
        });
        var open = FilledButton("Open Drawing", () => { CloseAllPages(); _ = OpenUri(global::Android.Net.Uri.FromFile(new Java.IO.File(path))!); });
        OpenPage("Converted Drawing", "Saved · available offline", panel, open); convertedPage = pageStack.Peek();
        var page = convertedPage;
        try
        {
            var renderer = await Task.Run(async () =>
            {
                await importGate.WaitAsync(serviceLifetime.Token);
                try { return new SceneRenderer(CadFileLoader.Load(path, serviceLifetime.Token), DrawingFontFiles()); }
                finally { importGate.Release(); }
            }, serviceLifetime.Token);
            if (destroyed || convertedPage != page) { renderer.Dispose(); return; }
            view.SetScene(renderer); label.Text = "Converted drawing preview";
        }
        catch (Exception ex) { if (!destroyed && convertedPage == page) label.Text = "Preview could not be loaded. " + PdfFailure(ex); }
    }
    private async Task SaveConvertedCopy(global::Android.Net.Uri uri)
    {
        try
        {
            string path = preferences.GetString("converter.export");
            if (!IsSavedConversion(path)) throw new IOException("The saved drawing is no longer available.");
            using var source = File.OpenRead(path);
            using var output = ContentResolver!.OpenOutputStream(uri, "wt") ?? throw new IOException("The chosen location could not create a DWG copy.");
            await source.CopyToAsync(output, serviceLifetime.Token);
            if (!destroyed) Hint("DWG copy saved");
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { if (!destroyed) Hint(PdfFailure(ex)); }
        finally { preferences.SetString("converter.export", ""); }
    }
    private void ShowConversionNotes(string path)
    {
        try
        {
            ConversionReport? report = conversionDraft?.SavedPath == path ? conversionDraft.Report : null;
            if (report == null && File.Exists(path + ".conversion.json")) report = JsonSerializer.Deserialize<ConversionReport>(File.ReadAllText(path + ".conversion.json"));
            if (report == null) { Hint("Conversion notes are unavailable for this drawing."); return; }
            var panel = FieldPanel();
            panel.AddView(Text($"{report.Pages} pages · {report.Entities:N0} editable entities", 16, heading: true));
            panel.AddView(Text("Converted locally · feet (ft)\n" + (report.Raster ? "Includes approximate scan tracing." : "Extracted PDF vector geometry."), 12, theme.Muted));
            panel.AddView(Text(string.Join("\n\n", report.Warnings), 12, theme.Muted), new LinearLayout.LayoutParams(-1, -2) { TopMargin = Dp(16) });
            OpenPage("Conversion notes", System.IO.Path.GetFileName(path), panel);
        }
        catch (Exception ex) when (ex is IOException or JsonException) { Hint("Conversion notes could not be read."); }
    }
    private static string PdfFailure(Exception ex) => ex switch
    {
        IOException or DrawingReadException or InvalidOperationException => ex.Message,
        Java.Lang.SecurityException => "This PDF is password protected or access was denied. Choose an unlocked local PDF.",
        OutOfMemoryException or Java.Lang.OutOfMemoryError => "There is not enough memory to preview this file. Close other apps or select a smaller PDF.",
        _ => "This PDF could not be converted. Try an unlocked PDF or a smaller document."
    };
    private static void TryRemoveConversionTemp(string path) { try { File.Delete(path); } catch (IOException) { } }
    private void ConverterPageClosed(View page)
    {
        if (page == convertedPage)
        {
            convertedPage = null;
            // ClosePage still traverses/animates the native children after this
            // hook. Detach before disposing the managed DrawingView peer.
            if (convertedCanvas?.Parent is ViewGroup parent) parent.RemoveView(convertedCanvas);
            convertedCanvas?.Dispose(); convertedCanvas = null;
        }
        if (page != converterPage) return;
        converterPage = null; conversionRequest?.Cancel(); converterBusy = false;
        conversionImage?.SetImageDrawable(null); conversionBitmap?.Dispose(); conversionBitmap = null;
        conversionImage = null; conversionName = null; conversionStatus = conversionMetadata = null;
        conversionButton = conversionBrowse = conversionCancel = conversionSaved = null; conversionProgress = null;
    }
    private void DisposeConverter()
    {
        conversionRequest?.Cancel(); activeConversionEngine?.Dispose(); activeConversionEngine = null;
        if (converterPage != null) ConverterPageClosed(converterPage);
        if (convertedPage != null) ConverterPageClosed(convertedPage);
    }
}
