# BhuSurvey

**[Download the latest app and browse release notes](https://net2coder.github.io/BhuSurvey/)**
— the release page is generated from this repository. See [local preview and publishing](website/README.md).

Source and version history: [net2coder/BhuSurvey](https://github.com/net2coder/BhuSurvey).
The first Git baseline is tagged `v1.8.0`; see [the versioning guide](docs/VERSIONING.md)
for the repository layout, release tags and future updates.

The **1.10.0 development build** applies the supplied Home, Map Shop, Developer & Help,
subscription light/dark/tablet and verified-unlocked screen designs. It adds the
approved Day (₹50), Weekly (₹100) and recurring Professional (₹250/month) rules,
with device-bound offline report allowances and server-applied map discounts.
See [plan rules and operator setup](docs/SUBSCRIPTIONS.md). Billing APIs and schema
are deployed; merchant credentials, guest Auth and production payment testing
are still required before selling subscriptions.

The **1.9.4 development build** connects optional accounts and the store to the
`bhusurvey` Supabase project. Supabase Auth, the protected Edge Function API,
private storage and database schema are integrated with the existing screens.
Local CAD work and PDF conversion remain offline. See
[Supabase setup and launch requirements](supabase/README.md). The live catalogue
starts empty; operator SMTP, merchant credentials and approved resources are
still required before a public launch.

The **1.9.3 development build** fixes compact measurement transitions, rejects
out-of-range scales without altering measurements, validates saved plot records,
and improves export integrity and background-work cancellation. Existing plot
number visibility and the corrected Plot Report icon are preserved. See
[the application audit](docs/APPLICATION-AUDIT.md) for fixes and validation limits.

The app includes an offline **Plot Report (PDF)** action in the
CAD dock: full plots or selected portions shown within their original plot, CAD
measurements, north-up diagrams, preview, rename, save, share and print. Reports now
use the supplied single-page Hindi survey-form layout, with optional land-record,
boundary-neighbor and surveyor fields. See the
[report guide](docs/PLOT-REPORT-PDF.md) for selection, accuracy checks and limits.
Published downloads remain identified by their own release tags.

Version 1.8.1 improves the viewer's text hierarchy: smaller adaptive plot numbers, larger semibold in-plot area values, and collision-aware placement that respects visible boundaries and existing text. Source drawing data and measurement calculations remain unchanged. See [the viewer text guide](docs/VIEWER-TEXT-HIERARCHY.md).

Version 1.8.0 makes the drawing viewer more compact: expandable measurement controls, on-segment distance labels, interior single-plot area labels, and straight-edge lengths/lettered corners. Wide layouts give the full canvas back when controls collapse. Existing themes, measurement precision and independent advanced settings are preserved. See [the compact viewer guide](docs/COMPACT-DRAWING-VIEWER.md).

Version 1.7.0 adds **Multi-Plot Area Detection** to the existing Automatic Area Measurement tool, off by default under Settings → Advanced Settings. Selected plots retain independent colors and interior area labels; tap a selected plot to remove it, or use Clear All. The option is independent of Auto Area on Closure and saved subdivisions. See [the multi-plot guide](docs/MULTI-PLOT-AREA-DETECTION.md).

Version 1.6.0 adds **Auto Area on Closure** to Distance Measurement, off by default under Settings → Advanced Settings. Explicitly closed measured regions retain independent area labels, fills and perimeters. See [the feature guide](docs/AUTO-AREA-ON-CLOSURE.md).

Version 1.5.1 includes a genuine **offline PDF to DWG Converter** in the existing Field / Survey toolkit. MuPDF/ConvertCAD-derived extraction and scan tracing run on-device; ACadSharp writes and verifies binary DWG. The flow includes PDF preview, renaming, progress/cancellation, safe saving, Recent Drawings and the existing CAD viewer. All pages are included and units are fixed to feet. No conversion backend is implemented. See [the implementation guide](docs/PDF-CONVERTER.md), [limitations](KNOWN-LIMITATIONS.md), and [AGPL notices](engine/NOTICE.md).

The 1.5.1 cleanup removes verified dead code, shares duplicated assets and rendering logic, and reduces renderer allocations while preserving existing features. See [the cleanup measurements and validation](docs/SOURCE-CLEANUP.md).

A native Android DWG/DXF viewer with offline field tools and optional online account/store services. C# / .NET 10 for Android, ACadSharp, and SkiaSharp. Android 8.0 (API 26) or newer; ARM64 phones and x64 emulators.

The interface implements the supplied light and Obsidian & Lime dark designs, with Schibsted Grotesk, Reddit Sans and Spline Sans Mono. Light mode uses white headers, cards and navigation, dark text, forest-green actions and mint highlights. Dark mode uses neutral charcoal surfaces, hairline borders and lime actions. System dark mode controls the interface. The canvas initially follows the system theme; an explicitly saved dark/light canvas choice is preserved independently.

Version 1.5.0 also adapts forms, sheets, home/tool grids and viewer controls to narrow phones, landscape and tablets, improves keyboard/cutout handling and accessibility, and repairs tool-to-viewer navigation. See the [UI review and device matrix](docs/UI-REVIEW.md) for changes and verification limits.

## Install and try

Use `artifacts/BhuSurvey-1.10.0-Release.apk` for the current Android build. The old 1.3.x PDF conversion engine and reference-scaling flow are retired. Previously saved drawings remain readable. Historical A54/converter reports below do not validate this new offline engine; current scope and validation limits are in [PDF-CONVERTER](docs/PDF-CONVERTER.md).

The current interface retains the supplied 40-screen dark design across the live app: obsidian headers, charcoal cards and sheets, lime actions, readable font statuses and a deep charcoal drafting sheet. Drawing previews have separate light/dark renders. The full source-design gallery uses the supplied dark variants when appropriate. See [dark-theme mapping](DARK_THEME.md), [panel and motion changes](PANEL_POLISH.md), the [current feature mapping](FEATURE_IMPLEMENTATION.md) and [validation record](VALIDATION.md). File recognition, saved locations, plot/khesra search, bundled Kruti Dev 010, source-unit detection, calibration and field/service tools remain available. The old ARM64 release was phone-tested on a Samsung A54; the new offline engine requires its own physical-phone validation. The build script can also produce a universal ARM64/x64 APK for Android Studio emulators; both configurations share the app ID and signing identity.

Plot Calculator, Part-Wise Plotting, Reports, Find Plot and Bantwara now operate on saved local boundaries. Divide into equal areas, named shares, or a requested area from a side picked on the canvas. Reports export as HTML/CSV through SAF. Perpendicular snapping is available from the last placed point to a straight segment.

Accounts, verified-email sign-in/reset, catalogue search, resource details, payment links, owned downloads, resource-bundle plans, offers and notifications connect to the deployed Supabase service by default. The included ASP.NET Core service remains available as a custom-server option. **SMTP, merchant credentials, operator policies, saleable catalogue and approved prices still require operator configuration.** The store starts empty; see [Supabase setup and launch requirements](supabase/README.md) or [self-hosted server setup](server/README.md). Local CAD work requires no connection. Original screen references remain available under Help as clearly labelled illustrations.

Kruti Dev 010 is preinstalled and loads offline for matching CAD styles, including the supplied Dumri drawing. Its original character sequence is preserved; no Unicode conversion occurs. Other missing fonts can be imported through **⋮ → Drawing fonts → Import TTF / OTF Font**. Font inclusion relies on the project owner’s express bundling authorization; see `licenses/KrutiDev010-NOTICE.txt`. See [the font inspection and CAD comparison](FONT_COMPATIBILITY.md).

Use the canvas search icon to find a plot/khesra number within the current drawing, then navigate highlighted matches with Previous/Next. Recents now show file locations and support reconnection after a move. See [file location and search workflows](FILE_LOCATION_AND_SEARCH.md).

Install the phone package on a connected USB debugging device:

```powershell
adb -d install -r artifacts/BhuSurvey-1.10.0-Release.apk
adb -d shell am start -n app.bhusurvey.viewer/.MainActivity
```

This APK is signed with the local development key, including when built in Release configuration. Use your own protected signing key for distribution. No signing credentials are included in the source.

If the phone says only **App not installed**, connect it by USB, enable USB debugging, approve its debugging prompt, then run `./scripts/Diagnose-Install.ps1`. This records Android's actual installation error, model, Android/API version, CPU architectures, free space and APK checksum in `artifacts/phone-install-diagnostic.txt`. It attempts an update and preserves existing app data. The final A54 Release package has passed physical-phone installation; a generic failure on another package alone does not establish its cause. If the phone explicitly names Auto Blocker, follow [Samsung's explanation of that restriction](https://www.samsung.com/us/support/answer/ANS10003636/); it is separate from APK compatibility.

Choose **Explore the field sketch** for an included, original drawing, and confirm **Kadi** when asked for its unspecified units. The short reference line along the bottom is 15.909090909 drawing units. With kadi selected it measures **10' 6"**, or **15.909 kadi**.

## Controls

* **Home** opens on launch. **Open Drawing** uses the system picker. Tap the featured card or any recent row to reopen directly. **All Drawings** and the search icon show all drawings previously opened in BhuSurvey, sorted by last opened; this is not a device-wide storage scanner. Search matches filenames and DWG/DXF format. The first launch has a genuine empty state and an optional field sketch.
* The **home icon** in the drawing header returns to the launcher. Back closes a current tool first, then returns home. Home scroll position is retained. Reopening restores camera, layer visibility and bounded measurement/tool state when the file content is unchanged. Units/calibration stay in their existing per-content settings. A drawing already in memory resumes immediately; the recent-row menu's **Open drawing** reloads it from the provider when needed.
* Long-press the featured card, or use a recent/library row's overflow menu, for **Locate drawing** and **Remove from recents**. Removing history never deletes the source. Locate reconnects saved workspace data only if the selected file's content fingerprint matches; a different drawing opens separately. Missing/deleted files and lost provider access show an unavailable state and retry/locate actions. Permissions from the system picker are retained when supported by the provider.
* **Open** uses Android's Storage Access Framework with local documents requested. Files can also arrive through **Open with** from a file manager. The reader works from a temporary private copy that is removed after import. The loading panel reports reading/preparing/rendering stages and provides **Cancel import**; no estimated percentage is shown.
* Drag to pan, pinch to zoom, double tap to fit. The **Fit** button is available in all tool modes.
* **Layers** provides swatches, individual visibility, Show all and Hide all. Original off/frozen layer states are respected on import, including parent insert layers.
* **Measure → Distance** starts a chain. Hold and move your finger: the crosshair sits 56 dp above it, with a magnifier at the top. Release to place a point. Two fingers still navigate. Undo removes the last point; Reset clears the chain; **Finish** leaves the result on the drawing; **Cancel** clears it. Tap the result for full precision and chain details.
* **Measure → Area [AUTO]**: tap directly inside a closed plot. The selected face is highlighted, and nested enclosed holes are subtracted. Drag/pinch still navigate. If the boundary cannot be verified, select **Select corners manually**, place at least three snapped corners in order, then **Close plot**. Manual boundaries use straight segments. Crossing, repeated or degenerate polygons are rejected.
* The area unit control offers kadi², ft², m², in², mm² and custom unit². Single-plot mode initially follows the drawing unit; Multi-Plot starts in ft² with an independent display-unit choice. Unit/calibration changes recompute the same geometry; the calibration factor is squared for area. The single-plot card rounds to two decimal places; precise details expose the full stored double-precision value. Display formatting never feeds back into calculations. The collapse arrow preserves the current points/result.
* **Snap** toggles OSNAP. Hold it for settings. Square: endpoint; triangle: midpoint; circle: center; X: intersection; diamond: nearest on line. The target radius is 20 Android logical pixels (dp), independent of display density. Semantic targets take priority over nearest-on-line within that radius. Hidden layers cannot snap.
* **⋮ → Reference scale** displays calibration, reference selection/Redo, and Reset to 1.0. Pick two points and enter their real distance. Geometry is never rescaled.
* Tap the **unit in the header**, or **⋮ → Drawing units**, to set the drawing unit, including custom inches per unit. Explicit INSUNITS is applied automatically; ambiguous or unspecified units require confirmation before measuring. Confirmed choices are remembered by a local SHA-256 content fingerprint. The same drawing keeps units/calibration across file managers, renames and identical copies. A changed file gets fresh settings.
* **⋮** also contains drawing fonts/import, canvas background, settings and **Drawing details & diagnostics**, whose **Drawing properties** button exposes full source metadata. Parser messages and geometry counts appear only in diagnostics. Missing fonts have an actionable banner. Tap the canvas snap badge or hold **Snap** for snap-type settings. Settings include line thickness (0.5–4×). Perpendicular snapping uses the last placed point and an in-segment foot; it does not snap to a line extension.

Automatic area supports flattened block geometry, linear polylines, lines, analytic circular arcs, isolated affine ellipses and line/ellipse intersections. Duplicate and partially overlapping edges are split and deduplicated. It does not close drawing gaps. Unsupported spline boundaries, ambiguous tangencies/open interior edges, uncertified ellipse/ellipse intersections and excessive topology produce a fallback, never a guessed area. See [the UI and area engineering notes](UI_UX_REFINEMENT.md).

## Units and calibration

| Drawing unit | Inches per drawing unit |
|---|---:|
| kadi — explicit preset | 7.92 |
| ft | 12 |
| in | 1 |
| mm | 1 / 25.4 |
| m | 1000 / 25.4 |
| custom | Any valid positive value up to 10¹² |

`inches = drawingDistance × inchesPerUnit × calibrationFactor`

Measurements, dX, dY and chain totals are stored in inches. The angle is counterclockwise from drawing +X, in degrees. Changing units or calibration recomputes the existing chain from its unchanged world points.

The formatter rounds the **total** to a sixteenth of an inch before splitting into feet/inches, so carry works. 11 15/16 inches remains 11 15/16; 11 31/32 inches rounds to 1' 0". Fractions are reduced. The kadi value beside every measurement is physical inches / 7.92, regardless of drawing units.

Accepted examples: `10'6"`, `10' 6 1/2"`, `10.5'`, `126` (plain inches), `25 kadi`. Unicode prime marks and common fraction characters are accepted. Invalid, nonfinite, zero-denominator and ambiguous inputs show a validation error. Calibration requires a positive distance and distinct points.

For calibration, `adjustment = realInches / currentMeasuredInches`, then `newFactor = oldFactor × adjustment`. Multiplying by the old factor is necessary when doing Redo; treating the adjustment as an absolute factor would incorrectly compound repeated calibrations. Reset sets the absolute factor to 1.

## Build from source

Prerequisites: .NET SDK **10.0.100** (or compatible 10.0 patch), Android workload, JDK 21, Android SDK Platform 36 and Android build tools. The SDK is selected by `global.json`. Initial SDK/package downloads require a development-machine connection; local CAD work does not. Online services require a configured connection.

```powershell
dotnet workload install android --version 10.0.100
dotnet restore BhuSurvey.sln
./scripts/Build.ps1 -Configuration Release -Install
./scripts/Build.ps1 -Configuration Release -Phone
```

Release packaging clears generated Release `bin`/`obj` folders in the five native projects to prevent stale per-ABI managed assemblies. `-Phone` uses the standard `--runtime android-arm64` build. Final APKs are copied into `artifacts`; original drawings and imported user fonts are never packaged.

The script detects this workspace's `../tools/dotnet/dotnet.exe`, otherwise uses `dotnet` on PATH. It accepts `-AndroidSdkDirectory` and `-JavaSdkDirectory`; defaults are the usual Windows Android Studio locations. Without `-Install` it only builds/copies the APK. `-Install` targets the emulator; `-Phone -Install` targets a USB debugging phone. `-Phone` builds ARM64 only. `-NoRestore` is available after dependencies have been restored for the selected architectures. Builds use a single MSBuild node to limit memory use beside Android Studio and the emulator.

Equivalent explicit build:

```powershell
dotnet build src/BhuSurvey.Android/BhuSurvey.Android.csproj -c Release `
  -p:AndroidSdkDirectory="$env:LOCALAPPDATA/Android/Sdk" `
  '-p:JavaSdkDirectory=C:/Program Files/Android/Android Studio/jbr'
```

For a distribution build, supply the standard .NET Android signing properties through a private local MSBuild file or secure environment-backed build pipeline: `AndroidKeyStore`, `AndroidSigningKeyStore`, `AndroidSigningKeyAlias`, `AndroidSigningKeyPass`, `AndroidSigningStorePass`. Keep the keystore and passwords outside this repository.

Trimming and AOT are disabled deliberately because ACadSharp uses reflection. Managed JNI registration is selected explicitly (`AndroidEnableMarshalMethods=false`) after a native callback registration failure was reproduced with incremental multi-ABI builds. The default Release includes ARM64 and x64; the phone Release removes the unused emulator libraries. The live CAD interface is native Android. Archived design references use Android's installed WebView with local intercepted assets, JavaScript and network loading disabled; no extra browser runtime is bundled.

## Packages

| Project | Direct NuGet packages |
|---|---|
| Core | NetTopologySuite 2.6.0 |
| Server | Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.16, Microsoft.EntityFrameworkCore.Sqlite 10.0.16, MailKit 4.18.2 |
| Server tests | Microsoft.AspNetCore.Mvc.Testing 10.0.16 |
| Parser | [ACadSharp 3.8.67](https://www.nuget.org/packages/ACadSharp/3.8.67) |
| Rendering | [SkiaSharp 3.119.4](https://www.nuget.org/packages/SkiaSharp/3.119.4) |
| Android | [SkiaSharp.Views 3.119.4](https://www.nuget.org/packages/SkiaSharp.Views/3.119.4) |
| Tests only | Microsoft.NET.Test.Sdk 17.12.0, xunit 2.9.3, xunit.runner.visualstudio 2.8.2 |

`SkiaSharp.Views.Android` is the namespace and Android assembly in **SkiaSharp.Views**; it is not the NuGet package ID for this version. Its Android native assets and view dependencies restore transitively. ACadSharp's packaged dependencies restore through NuGet. No ACadSharp.Formats package is included.

## Project structure

```text
BhuSurvey.sln
global.json
Directory.Build.props
src/
  BhuSurvey.Core/
    BhuSurvey.Core.csproj
    Geometry/Geometry.cs            double precision geometry and OCS transforms
    Geometry/Conic.cs               analytic arcs/ellipses, bounds, intersections
    Scene/DrawingScene.cs           flattened paths/text, layers, bounds
    Scene/SourceDrawingMetadata.cs  source header/layout/style/coordinate metadata snapshot
    Scene/DrawingText.cs            raw text, font/style metadata and structured reader diagnostics
    Scene/SpatialIndex.cs           immutable bounding volume tree
    Tools/Viewport.cs               camera, fit, focal-point zoom
    Tools/SnapIndex.cs              semantic anchors and indexed intersections
    Tools/MeasurementChain.cs       inches, dX/dY, angles, chain total
    Tools/AreaDetector.cs           analytic arrangement, closed faces, holes, manual validation
    Field/PlotWork.cs               validated directional/side-area subdivision and HTML/CSV reports
    Field/PlotStore.cs              atomic local saved-plot persistence
    Tools/CalibrationService.cs     absolute reference scale
    Units/UnitService.cs            parse, convert, sixteenth-inch formatting
    Units/DrawingUnitDetection.cs  INSUNITS mapping, conflicts and unit confirmation
    Units/DrawingMeasurementSettings.cs  local conversion provenance, independent calibration
    Units/AreaUnits.cs              squared unit/calibration conversion, precise area display
    Library/RecentDrawings.cs       access history, document identities and saved workspaces
  BhuSurvey.Parser/
    BhuSurvey.Parser.csproj
    CadFileLoader.cs                DWG header checks and local ACadSharp readers
    SceneBuilder.cs                 entities, blocks, dimensions, layer inheritance
    CadTextParser.cs                scoped MTEXT display runs; no legacy encoding conversion
    ImportEvidence.cs              DXF presence scan, verified DWG Template metadata
    SourceMetadataCapture.cs        source settings and context/coordinate inventory
    DrawingMetadata.cs              STYLE, annotation, block/attribute and dictionary inventory
  BhuSurvey.Rendering/
    BhuSurvey.Rendering.csproj
    SceneRenderer.cs               spatial/style Skia path caches and culling
    NavigationCache.cs             overscanned gesture image
    DrawingFonts.cs                 bundled/imported/device font resolution and metric caches
    TextLayout.cs                   cached glyph layout, attachment, spacing and text bounds
  BhuSurvey.Contracts/             shared account/catalogue/order DTOs
  BhuSurvey.Android/
    BhuSurvey.Android.csproj
    MainActivity.cs                native UI, SAF, Open with, import lifecycle
    Properties/AndroidManifest.xml
    Services/LocalPreferences.cs    global and per-document preferences
    UI/DrawingView.cs              Skia canvas, native gesture compositor, loupe
    UI/RasterSceneWorker.cs        coalesced background drawing/cache/loupe rasterization
    UI/Panels.cs                   layers, settings, reader notes
    UI/DesignSystem.cs             supplied light/dark tokens and icon rendering
    UI/MaterialIcons.cs            small offline Material Symbols subset
    UI/EmeraldComponents.cs        cards, pills, switches, page host and bottom navigation
    UI/FieldTools.cs               plot calculator, save/find, Bantwara, reports and division overlays
    UI/StoreScreens.cs             connected account, catalogue, checkout and verified downloads
    UI/SupportScreens.cs           onboarding, help, privacy, notifications and capabilities
    Services/StoreClient.cs         scoped HTTP API client and checksum-verified local downloads
    Services/TokenVault.cs          AES-GCM tokens with Android Keystore
    Services/NotificationUpdates.cs opt-in periodic account update job
    UI/DesignPreviews.cs           archived references, restricted local WebView
    UI/Components.cs               shared controls, sheets, motion and Android Back handling
    UI/HomeScreen.cs               featured preview, recent rows, recycled/searchable library and recovery
    UI/MeasurementPanel.cs
    UI/DrawingPropertiesPanel.cs   optional source information and paged inventories
    UI/UnitsPanel.cs
    UI/CalibrationPanel.cs
    UI/FontsPanel.cs                local TTF/OTF import and missing-font report
    Resources/drawable/ic_launcher.xml
    Resources/values/styles.xml
    Resources/values-night/styles.xml
    Resources/values-v31/styles.xml
    Resources/values-night-v31/styles.xml
    Resources/font/barlow.ttf
    Assets/Field-sketch.dxf
    Assets/Barlow-Regular.ttf
    Assets/BarlowCondensed-SemiBold.ttf
    Assets/Barlow-OFL.txt
    Assets/SchibstedGrotesk.ttf
    Assets/RedditSans.ttf
    Assets/SplineSansMono.ttf
    Assets/MaterialSymbols.ttf
    Assets/design/                 40 static reference screens and catalogue
server/BhuSurvey.Server/          Identity/SQLite, operator catalogue, Razorpay, owned download API
tests/BhuSurvey.Server.Tests/      isolated account/access/payment integration tests
tests/BhuSurvey.Tests/
  MetadataTests.cs                 source units, presence, conflicts, plots, contexts and font availability
  BhuSurvey.Tests.csproj
  GeometryTests.cs
  EntityCoverageTests.cs
  TextCompatibilityTests.cs
  ReaderCompatibilityTests.cs
  SnapTests.cs
  MeasurementTests.cs
  UnitTests.cs
  CalibrationTests.cs
  ConicTests.cs
  AreaTests.cs
  RecentDrawingTests.cs
tools/BhuSurvey.Smoke/
  BhuSurvey.Smoke.csproj
  Program.cs                       real-file read and desktop render checks
  Benchmark.cs                     reproducible 100,000-entity workload
  InspectDrawing.cs                source styles, raw text and reader before/after inspection
  FontProof.cs                     supplied-file/font verification and CAD-camera comparison
  TextFixture.cs                   mixed-font, formatting and nested-block fixture
  AreaProof.cs                     public area fixture and real-DWG area survey
scripts/Build.ps1
scripts/New-Sample.ps1
scripts/Verify-Privacy.ps1
scripts/Verify-Package.ps1         signatures, ZIP/ELF alignment, ABIs and permission/privacy audit
scripts/Diagnose-Install.ps1       physical-phone install with exact error logging
scripts/Package-Source.ps1
tools/Device-Smoke.ps1              integration check for the documented emulator
tools/Device-Features.ps1           calculator, shares, area-from-side, persistence/find and compact theme checks
tools/Device-FeaturesRelease.ps1    final 1.2.0 ARM64 APK and supplied DWG/font regression
tools/Device-Redesign.ps1           current native UI, source units, measurement and calibration regression
tools/Device-Redesign-Interaction.ps1  gestures, layers, font import and compact layouts
tools/Device-DesignPreviews.ps1     archived original references in Android WebView
tools/Device-PreviewNavigation.ps1  local links, Android Back and accessibility restoration
tools/Device-Release-Smoke.ps1      exact final ARM64 package and supplied DWG verification
tools/Prepare-DesignAssets.cjs      optional compiler for the supplied HTML designs
tools/Test-DesignAssets.cjs         offline/responsive checks for all 40 packaged references
tools/Device-Home.ps1               recent-file persistence, search, moved-file recovery and small-screen checks
tools/Device-Home-Resume.ps1        Open-with aliases, retained layers, theme recreation and home scroll position
tools/Device-Polish.ps1             two-mode workflow, area, calibration, units, themes and diagnostics
tools/Device-Navigation.ps1         layers, pixel comparisons, pinch, fit, OSNAP and chain
tools/Device-Fonts.ps1              SAF font import, family resolution and restart persistence
tools/Device-Metadata.ps1           automatic units, CAD distances/areas, ambiguity and overrides
tools/Cad-Metadata-Reference.ps1    AutoCAD-authored unit fixtures and independent DIST/AREA readings
tools/BhuSurvey.Smoke/MetadataProof.cs  metadata fixtures and CAD-reference comparison
tools/Cad-Font-Reference.ps1         local AutoCAD reference PNG from a private DWG copy
tools/DeviceGestures.java            development-only shell touch injector; not in APK
tools/Performance-Device.ps1        device navigation checks for both 100k workloads
licenses/
artifacts/                         APK, validation logs, screenshots, benchmark data
README.md
VALIDATION.md
FONT_COMPATIBILITY.md
UI_UX_REFINEMENT.md
HOME_SCREEN.md
DRAWING_METADATA.md
REDESIGN_IMPLEMENTATION.md
THIRD_PARTY_NOTICES.md
```

The dependency flow is **ACadSharp parser → portable scene/index → Skia renderer → interaction tools → Android UI**. Unit and geometry code has no Android dependency.

## Tests and performance harness

```powershell
dotnet test tests/BhuSurvey.Tests
dotnet run --project tools/BhuSurvey.Smoke -- --area-fixture
dotnet run --project tools/BhuSurvey.Smoke -- --area-proof artifacts/Area-workflow.dxf
dotnet run -c Release --project tools/BhuSurvey.Smoke -- path/to/example.dwg path/to/example.dxf
dotnet run -c Release --project tools/BhuSurvey.Smoke -- --benchmark --write-data
dotnet run -c Release --project tools/BhuSurvey.Smoke -- --benchmark --circles --write-data
./scripts/Verify-Privacy.ps1
./scripts/Verify-Package.ps1 -Apk artifacts/BhuSurvey-Phone-ARM64-Release.apk
./tools/Device-Redesign.ps1
./tools/Device-DesignPreviews.ps1
```

The redesign device harness uses the AutoCAD fixtures generated and documented in `DRAWING_METADATA.md`. Earlier `Device-Polish`, `Device-Home` and `Device-Navigation` scripts are historical drivers with coordinates/labels for the previous UI. The benchmark creates 100,000 separate line entities (or circles with `--circles`), and measures scene/index construction, full and simplified rendering, cached navigation and snap queries. `--write-data` also produces real DWG/DXF files for device checks. The smoke tool writes PNGs for development verification. The new PDF converter previews a selected PDF locally and awaits a future backend; it does not create PDF reports or canvas-image exports. `scripts/New-Sample.ps1` regenerates and canonicalizes the bundled original sample.

See `VALIDATION.md` for staged checks, exact measured results and remaining device-validation limits.

Full scene redraws, gesture-cache refreshes and magnifier rasterization run on one background worker. Pending requests coalesce to the latest camera state. The UI thread handles touch coordinates and transforms the uploaded bitmap; it paints only lightweight tool overlays. Completed frames are checked against the current drawing/style revision, and renderer disposal waits until active work finishes. This removes geometry rasterization from the touch path without changing measurement geometry.

## Local data and optional services

The manifest requests INTERNET for the user-authorized online scope, ACCESS_NETWORK_STATE for scheduled-job connectivity, and POST_NOTIFICATIONS for optional account updates. No broad storage, ads, analytics, Firebase, Play Integrity or billing SDK is included. PDF-to-DWG import is now supported at the user's request; archive handling remains excluded. Android backup is disabled. Local PDF/CAD imports, fonts, metadata, measurements and plot calculations stay on-device; the app has no drawing-upload endpoint.

Accounts send email/password over HTTPS to the configured server. The server stores password hashes, purchases, access rights and notifications. Android stores only encrypted authentication tokens, using Android Keystore. Checkout opens the provider-hosted page; the app never receives banking credentials. Device notifications are opt-in and use periodic Android jobs, not Firebase push. Release builds reject HTTP server addresses.

SAF grants document-specific access. Source drawings are not modified. Recent history, imported fonts, settings and saved plots are private local data. Downloaded store resources are retained privately for offline use and verified by size and SHA-256 before opening. Exported reports/copies remain at the document location chosen by the user. Source files and user-exported files survive app uninstall; private app data does not.

Original design references use a restricted WebView with JavaScript, network loads and file/content access disabled; packaged assets are intercepted locally. No catalogue, prices, credentials or transactions shown in those archived references are used by the live service screens.

## Supported drawing scope

Lines, 2D/3D polyline projections, LWPOLYLINE bulges, arcs, circles, ellipses, approximated splines, text/MText, hatch boundaries, nested inserts/arrays and dimension display geometry are rendered in model-space XY. Layer colors/visibility/lineweights and BYLAYER/BYBLOCK inheritance are applied. Double coordinates and local render origins preserve precision in georeferenced drawings.

The bundled reader supports DWG headers AC1014, AC1015, AC1018, AC1021, AC1024, AC1027 and AC1032 (R14 through the 2018-format family). Unknown versions and unreadable files produce a friendly message. DXF compatibility follows the bundled ACadSharp reader. Check file notes: a successful import can still contain unsupported entities.

This is a 2D viewer: paper-space layouts, 3D solids, custom proxy graphics and external reference resolution are outside this build. Hatch fills/patterns are shown as outlines. TTF/OTF fonts use their own glyphs and metrics; missing legacy fonts are never substituted. SHX/Big Font references are retained with explicit unsupported placeholders; other missing ordinary fonts have labelled approximate previews. Advanced MTEXT paragraph/stack formatting, columns, vertical text and complete MLeader geometry remain limitations, reported in drawing notes. See [font compatibility](FONT_COMPATIBILITY.md). Arcs/ellipses use compact analytic geometry and cubic display paths; splines use polygonal approximations. Curve endpoint/midpoint/center anchors and line/conic intersections use the underlying double precision geometry. General ellipse-pair intersections use a numerical solver; spline intersections use the approximation. Nearest-on-line applies to straight segments. Dense intersection sets have a precompute budget and a bounded local fallback (up to 96 nearby visible edges), disclosed in drawing notes.

Large-drawing performance depends on visible complexity and device memory, not just entity count. The 100k benchmarks cover separate line and circle workloads; they are not guarantees for 100k complex splines, heavily nested blocks or text. Emulator checks still show frame drops, and physical-phone smoothness has not been verified. Import is cancellable between parsing/index phases; ACadSharp's synchronous reader itself cannot be interrupted mid-read. A 512 MB input-file limit is enforced, but decoded geometry can use more memory than the source file.
