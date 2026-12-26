using System.Text.Json;
using Android.Webkit;
using Android.Views;
using BhuSurvey.Core.Conversion;
using BhuSurvey.Parser;
using Java.Interop;

namespace BhuSurvey.Android.Services;

/// <summary>Local MuPDF/ConvertCAD worker + existing ACadSharp binary DWG writer.
/// The private WebView hosts computation only; all visible UI remains native.</summary>
internal sealed class OfflinePdfEngine(Activity activity, ViewGroup host) : IPdfConversionEngine
{
    private WebView? web;
    private Bridge? bridge;
    private readonly string origin = "https://appassets.androidplatform.net";
    private readonly string nonce = Guid.NewGuid().ToString("N");
    private readonly TaskCompletionSource<ConversionReport> completed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private bool disposed;

    public async Task<ConversionReport> Convert(ConversionRequest request, IProgress<ConversionProgress>? progress, CancellationToken token)
    {
        if (disposed || web != null) throw new InvalidOperationException("This conversion engine is already in use.");
        if (new FileInfo(request.SourcePath).Length > ConversionLimits.MaximumPdfBytes) throw new IOException("Select a PDF no larger than 80 MB.");
        string dxf = System.IO.Path.Combine(activity.CacheDir!.AbsolutePath, "converter-" + nonce + ".dxf");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(10));
        using var registration = timeout.Token.Register(() => completed.TrySetCanceled(timeout.Token));
        try
        {
            bridge = new Bridge(this, dxf, progress, timeout.Token);
            web = new WebView(activity) { Alpha = 0, ImportantForAccessibility = ImportantForAccessibility.NoHideDescendants };
            web.Settings.JavaScriptEnabled = true;
            web.Settings.AllowFileAccess = false; web.Settings.AllowContentAccess = false;
            web.Settings.DomStorageEnabled = false; web.Settings.CacheMode = CacheModes.NoCache;
            web.Settings.BlockNetworkLoads = true;
            web.Settings.MixedContentMode = MixedContentHandling.NeverAllow;
            web.SetWebViewClient(new LocalAssets(activity, request.SourcePath, origin, nonce, completed));
            web.SetWebChromeClient(new EngineConsole());
            web.AddJavascriptInterface(bridge, "NativePdf");
            host.AddView(web, new ViewGroup.LayoutParams(1, 1));
            progress?.Report(new("Starting offline PDF engine"));
            web.LoadUrl(origin + "/converter/index.html");
            ConversionReport report;
            try { report = await completed.Task; }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { throw new IOException("Local conversion exceeded ten minutes. Use a smaller PDF and try again."); }
            timeout.Token.ThrowIfCancellationRequested();
            progress?.Report(new("Writing and verifying DWG"));
            await Task.Run(() => OfflineDwgWriter.Write(dxf, request.DwgPath, report.Entities, timeout.Token), timeout.Token);
            return report;
        }
        finally
        {
            Dispose();
            try { File.Delete(dxf); } catch (IOException) { }
        }
    }
    public void Dispose()
    {
        if (disposed) return; disposed = true;
        completed.TrySetCanceled(); bridge?.Close();
        if (web != null)
        {
            web.StopLoading(); web.RemoveJavascriptInterface("NativePdf");
            host.RemoveView(web); web.Destroy(); web.Dispose(); web = null;
        }
        bridge?.Dispose(); bridge = null;
    }
    private void Ready()
    {
        activity.RunOnUiThread(() =>
        {
            if (disposed || web == null) return;
            string url = JsonSerializer.Serialize(origin + "/converter/input/" + nonce);
            web.EvaluateJavascript("window.runConversion(" + url + ")", null);
        });
    }
    private sealed class EngineConsole : WebChromeClient
    {
        public override bool OnConsoleMessage(ConsoleMessage? message)
        {
            // Console severity is not a job result: MuPDF/Emscripten also use
            // stderr for recoverable PDF warnings and WASM loading fallbacks.
            // Actual failures arrive via host/worker error handlers, Bridge.Fail,
            // resource/renderer failure callbacks, or the conversion timeout.
            if (message != null && (message.InvokeMessageLevel() == ConsoleMessage.MessageLevel.Error || message.InvokeMessageLevel() == ConsoleMessage.MessageLevel.Warning))
            {
                string diagnostic = message.Message() ?? "PDF engine diagnostic";
                global::Android.Util.Log.Warn("BhuSurvey.Pdf", diagnostic.Length > 1500 ? diagnostic[..1500] : diagnostic);
            }
            return true;
        }
    }
    private sealed class Bridge(OfflinePdfEngine owner, string path, IProgress<ConversionProgress>? progress, CancellationToken token) : Java.Lang.Object
    {
        private readonly object gate = new();
        private FileStream? output;
        private long total;
        private bool closed;
        [JavascriptInterface, Export("ready")] public void Ready() => owner.Ready();
        [JavascriptInterface, Export("progress")] public void Progress(string stage, double fraction)
        { if (!token.IsCancellationRequested && double.IsFinite(fraction)) progress?.Report(new(stage, Math.Clamp(fraction, 0, 1))); }
        [JavascriptInterface, Export("begin")] public bool Begin()
        {
            try { lock (gate) { token.ThrowIfCancellationRequested(); if (closed || output != null) throw new IOException("The drawing stream is unavailable."); output = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None); return true; } }
            catch (Exception ex) { owner.completed.TrySetException(ex); return false; }
        }
        [JavascriptInterface, Export("append")] public bool Append(string data)
        {
            try { lock (gate)
            {
                token.ThrowIfCancellationRequested();
                if (closed || output == null || data.Length > 50000) throw new IOException("Invalid drawing data.");
                var bytes = System.Convert.FromBase64String(data); total += bytes.Length;
                if (total > ConversionLimits.MaximumDxfBytes) throw new IOException("The extracted geometry is too large.");
                output.Write(bytes); return true;
            } }
            catch (Exception ex) { owner.completed.TrySetException(ex); return false; }
        }
        [JavascriptInterface, Export("complete")] public void Complete(string reportJson)
        {
            try
            {
                lock (gate)
                {
                    token.ThrowIfCancellationRequested();
                    if (closed || output == null || total == 0 || reportJson.Length > 1024 * 1024) throw new IOException("Incomplete drawing data.");
                    output.Flush(true); output.Dispose(); output = null; closed = true;
                    var report = JsonSerializer.Deserialize<ConversionReport>(reportJson, Json) ?? throw new IOException("Invalid conversion report.");
                    owner.completed.TrySetResult(report);
                }
            }
            catch (Exception ex) { owner.completed.TrySetException(ex); }
        }
        [JavascriptInterface, Export("fail")] public void Fail(string message)
        { owner.completed.TrySetException(new IOException(message == "PASSWORD_REQUIRED" ? "This PDF needs a password. Select an unlocked copy." : message.Length > 1500 ? message[..1500] : message)); }
        public void Close() { lock (gate) { closed = true; output?.Dispose(); output = null; } }
    }
    private sealed class LocalAssets(Activity activity, string source, string origin, string nonce, TaskCompletionSource<ConversionReport> completed) : WebViewClient
    {
        private WebResourceResponse Respond(string url)
        {
            if (url == origin + "/converter/input/" + nonce) return new("application/pdf", null, File.OpenRead(source));
            string prefix = origin + "/converter/";
            string name = url.StartsWith(prefix, StringComparison.Ordinal) ? url[prefix.Length..] : "";
            if (name is "index.html" or "host.js" or "local-worker.js" or "mupdf.js" or "mupdf-wasm.js" or "mupdf-wasm.wasm")
            {
                string mime = name.EndsWith(".wasm") ? "application/wasm" : name.EndsWith(".html") ? "text/html" : "text/javascript";
                return new(mime, name.EndsWith(".wasm") ? null : "utf-8", activity.Assets!.Open("converter/" + name));
            }
            // Answer unknown URLs locally: no conversion request reaches a network.
            return new("text/plain", "utf-8", 404, "Not Found", new Dictionary<string, string>(), new MemoryStream());
        }
        public override WebResourceResponse? ShouldInterceptRequest(WebView? view, IWebResourceRequest? request)
        {
            try { return Respond(request?.Url?.ToString() ?? ""); }
            catch (Exception ex) { completed.TrySetException(new IOException("A local conversion asset could not be read.", ex)); return new("text/plain", "utf-8", new MemoryStream()); }
        }
        public override bool ShouldOverrideUrlLoading(WebView? view, IWebResourceRequest? request) => request?.Url?.ToString() != origin + "/converter/index.html";
        public override void OnReceivedError(WebView? view, IWebResourceRequest? request, WebResourceError? error)
        { completed.TrySetException(new IOException("The local PDF engine could not start. Update Android System WebView and try again.")); }
        public override bool OnRenderProcessGone(WebView? view, RenderProcessGoneDetail? detail)
        { completed.TrySetException(new IOException("Android stopped the local PDF engine. Free memory or use a smaller PDF.")); return true; }
    }
}
