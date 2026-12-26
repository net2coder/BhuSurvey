# Offline PDF to DWG — BhuSurvey 1.5.0

Phase 1 runs the actual conversion entirely on Android. No conversion service, login, payment or internet connection is required. No server converter is implemented or deployed.

Version 1.5.0 adapts preview heights and shared forms to short and wide windows while retaining the offline engine and smaller text. See [UI review](UI-REVIEW.md).

The source-only optimization pass on 23 December 2026 preserves extracted Bézier controls, distinct strokes and scan direction changes, and adds exact numeric DWG read-back checks. No updated Android package has been built or installed. See [performance and accuracy validation](PERFORMANCE-ACCURACY.md).

Version 1.4.2 reduces converter heading, body, filename and notes text sizes while retaining Android font scaling and existing control dimensions.

Version 1.4.1 fixes recoverable MuPDF warnings being mistaken for engine-load failures. In particular, `invalid marked content sequence / clip nesting` is retained in Conversion Notes while valid extracted geometry continues through the normal DWG write/read checks. The parser can repair the PDF's nesting order, but affected clipping still needs visual review. Uncaught worker/JavaScript exceptions, unreadable PDFs, empty geometry, resource failures and DWG validation errors still fail conversion. PDF diagnostics are deduplicated and bounded; console severity alone is never treated as a conversion result.

## User flow

Open **Field → PDF to DWG Converter**. Use Android's document picker to choose a local PDF (or open a PDF with BhuSurvey). The app displays its actual first-page preview, filename, copied size and page count. All pages are included, with feet (ft) fixed as the drawing unit. There are no page, unit or scale selectors.

The default output name is the PDF basename. Edit it before pressing **Convert to DWG**. Progress reports actual page extraction, CAD preparation and DWG verification; cancellation never commits a partial result. Errors remain on the same screen for retry. A successful conversion automatically saves a real binary R2000 DWG, updates Recent Drawings, and opens an actual CAD preview with zoom, pan, Fit, conversion notes and **Open Drawing**. **Save a DWG copy** exports through the system picker without changing the app-owned original. Open Drawing enters the existing offline workspace and its available tools; this feature does not introduce a general-purpose CAD editor.

Coordinates preserve the PDF's paper dimensions: 864 PDF points = one foot. PDF export usually discards model units, scale and geographic coordinates. The converter does not invent them. Use the existing viewer reference-scale tool when the real distance is known. This changes measurement calibration; it does not rescale the exported geometry.

## Conversion architecture

`PDF → local MuPDF WASM worker → ConvertCAD-derived geometry/scan processing → intermediate DXF → ACadSharp binary DWG writer → actual viewer read-back → atomic save`

- `engine/src/pdf.ts`: MuPDF display-list and structured-text extraction. Editable polylines, original extracted cubic controls as SPLINE entities, and TEXT. No fitted-circle reconstruction, near-duplicate stroke removal or nearby-arc merging. Fills become outlines. Original font metrics, clipping and all PDF effects are not reconstructed; warnings accompany affected results.
- `engine/src/raster.ts`: bounded raster rendering, thresholding, skeletonization and path tracing. Only intermediate pixel centers on the same straight run are omitted; turns, short strokes and open endpoints are retained. A trace closes only when it returns to its starting pixel. Nonconvergent thinning fails explicitly. Scan text becomes geometry, not OCR text. Mixed pages with any vector geometry retain vectors and warn about omitted raster images.
- `engine/src/document.ts`: processes every page, preserves proportions, places pages left-to-right on page-numbered layers with a half-inch paper gap. No fitted-to-screen geometry is exported.
- `Services/OfflinePdfEngine.cs`: private, transparent 1-pixel WebView used only for computation. Trusted assets and the selected PDF are served from a virtual HTTPS origin. All other requests receive a local error; network loads, file access and content access are blocked. The native screen is unchanged. A worker keeps extraction off the UI thread; DXF is transferred in bounded chunks.
- `Parser/OfflineDwgWriter.cs`: completes CAD dictionaries, writes genuine AC1015 DWG, reopens it, verifies entity types, layers, counts, feet and supported geometric values (including spline controls/knots/weights), then parses with the existing viewer. Changed numeric geometry fails instead of being committed. DXF bytes are never renamed to DWG.
- `Core/Conversion/IPdfConversionEngine` (in `OfflineConversionContracts.cs`): request, progress, result and cancellation contract. `PdfConverterPanel` owns selection, storage and navigation independently of conversion.

LibreDWG was evaluated in the standalone foundation. This integration uses ACadSharp, already used by BhuSurvey, for genuine DWG generation and viewer compatibility. LibreDWG independently read the earlier Android-exported scanned sample (1,190 entities). In the current source validation it also reads the more detailed scan (1,476 entities), vector plan (236) and multipage fixture (6), with independent coordinate checks. Representative AutoCAD testing remains separate from this format check and the app's own read-back.

## Storage and lifecycle

Only verified outputs are atomically moved into the existing **`FilesDir/pdf-imports/`** folder. Duplicate names get numbered suffixes; case-insensitive checks and no-overwrite moves protect existing drawings. A JSON conversion report is stored beside the DWG. The DWG is standalone and needs no PDF/image attachments. Existing legacy subfolders and their attachments remain readable.

Source and intermediate data use the existing app cache. Selecting another PDF removes the previous cached source after the replacement succeeds. Selection and output name persist in preferences. Back/activity destruction cancels foreground conversion; restart it if interrupted. A completed drawing remains available offline after process restart. Recovery indexes a committed file if Android stopped the app before recents persistence. Removed recent entries are not resurrected. Android may evict cached PDFs; reselect them if necessary.

## Limits and fidelity

Input: 80 MB, 1,000 pages. Total editable entities: 250,000. Scan rendering: at most about 3 megapixels (up to 300 dpi). DXF transfer: 256 MB. PDF preview: 1,600 pixels on the longest side. Foreground conversion timeout: ten minutes. These caps prevent unbounded work; they do not guarantee every device can process a file at the limits. Memory errors and WebView process termination fail without publishing a partial drawing. Password-protected PDFs require an unlocked copy.

Scans are approximate and cannot recover the original CAD topology or accuracy. Text uses CAD default fonts; symbols and widths require review. Clipping, transparency, gradients, tiling patterns and mixed raster/vector pages may differ from the PDF. Empty/unsupported pages retain their page spacing and are identified in the notes. A document without any editable geometry fails explicitly. Review conversion notes and compare representative drawings before survey use. AutoCAD and other third-party application fidelity has not been certified.

## Build and tests

Prerequisites: Node.js compatible with the pinned Vite release, .NET 10 Android workload, Android SDK and JDK 21. The source ZIP includes generated engine assets and MuPDF corresponding source; package-lock pins JavaScript dependencies.

```powershell
cd engine
npm ci
npm test
npm run typecheck
npm run build
cd ..
dotnet test tests/BhuSurvey.Tests/BhuSurvey.Tests.csproj
./scripts/Build.ps1 -Configuration Release
./scripts/Verify-Package.ps1
```

`engine/tests/document.test.ts` converts actual synthetic PDFs. `OfflineConversionTests.cs` verifies their DXFs through real binary DWG write/read, geometry coordinates, units, cancellation and safe saving. Device tests must use the Release APK, verify conversion in airplane mode, and open the result in the actual viewer. See TEST-RESULTS.md for measured results and remaining coverage.

## Licensing and future replacement

ConvertCAD-derived engine code is AGPL-3.0-only; MuPDF 1.28.6 is AGPL-3.0-or-later. License texts are bundled in the app's existing Open-source licenses screen. See `engine/NOTICE.md` for attribution, pinned sources, rebuild instructions and distribution obligations. The accompanying source archive is part of this test delivery. This integration is not a permissively licensed closed-source converter.

Phase 2 can supply another `IPdfConversionEngine` that returns a verified staged DWG and conversion report. Keep selection, local previews, atomic saving, recents and viewer code unchanged. The future API will need secure authentication, account entitlement enforcement, job ownership and retry policy. The existing account/store system is untouched; offline Phase 1 does not perform network-dependent entitlement checks or fabricate purchases.
