# Application and PDF converter limitations

Version 1.10.0 introduces the approved optional subscription rules. Live sales
remain disabled until the operator configures Razorpay and the monthly provider
plan; no-signup Day Passes also require Supabase anonymous sign-in. Real payment,
renewal, refund and paid-unlock acceptance testing remains outstanding. The
catalogue stays empty until approved maps are published. See
[subscription setup and offline-access limits](docs/SUBSCRIPTIONS.md), including
first-device report allowances, guest account recovery limits and online time
verification after reboot. Existing offline CAD tools remain available.

Plot Report (PDF), added in 1.9.0, requires verified closed geometry and confirmed
drawing units/calibration. Partial reports require an identifiable original
parent. Approximate allocations, missing saved-parent links, unsupported curves
and uncertified intersections are refused. Without established planar GEODATA
north, drawing +Y is used and geographic north is explicitly unverified.
See [report limits and workflow](docs/PLOT-REPORT-PDF.md) and the
[1.9.0 validation results](TEST-RESULTS.md). Physical-device/printer acceptance
remains outstanding; the delivered APK is development-signed.

The 1.9.1 Hindi survey form fits ordinary reports on one page. More than 16
boundary sides require continuation pages to retain every readable measurement.
Optional ownership/land-record fields are user-entered, not verified or inferred
from the drawing. Complex Hindi text extraction varies by PDF reader; visual
rendering and numeric measurements are checked independently.

See [performance and accuracy validation](docs/PERFORMANCE-ACCURACY.md) and [version-specific test results](TEST-RESULTS.md) for tested behavior and remaining device validation.
The 1.9.3 audit's 100,000-entity emulator panning checks still show substantial
frame drops (33–39% janky frames). Large-drawing smoothness and memory use require
physical-device profiling; see the [application audit](docs/APPLICATION-AUDIT.md).

- Conversion is genuine and local: MuPDF/ConvertCAD extraction and scan tracing, then ACadSharp binary R2000 DWG writing. No backend is involved.
- Feet describe PDF paper dimensions, not inferred survey/model scale or geographic coordinates. The existing viewer reference-scale tool calibrates measurements after import; it does not rescale DWG geometry.
- Scanned geometry is approximate; scan text is traced, not OCR. Default CAD fonts may change editable text widths/symbols. Fills become outlines. PDF clipping, gradients, transparency and tiling are not fully reconstructed. Mixed pages can omit raster images with warnings.
- All pages are converted into adjacent page-numbered layers. Blank/unsupported pages retain their spacing and produce a warning; an entirely empty/unsupported document fails explicitly. No page/unit/scale configuration is exposed.
- Limits: 80 MB PDF, 1,000 pages, 250,000 total entities, 3-megapixel scan render, 256 MB intermediate DXF, ten-minute foreground deadline. Device memory can impose lower practical limits. Android System WebView must support module workers and WebAssembly.
- Back/activity destruction cancels conversion. Selection/name survive, but conversion must be restarted. Cached PDFs can be evicted by Android.
- Existing converted-drawings storage, recents and viewer are reused. Old PdfPig source re-extraction/scaling workflow is retired; existing saved DWGs and legacy raster attachments remain readable.
- Existing CAD tools remain available; this adds no general-purpose DWG geometry editor, SHX rendering or 3D-solid editing.
- Read-back verifies the actual BhuSurvey viewer. Third-party CAD fidelity and physical ARM64 performance require representative device/application testing; no claim of universal AutoCAD compatibility is made.
- Conversion retains MuPDF's extracted numeric values; it cannot recover precision, model scale or topology absent from that extraction/source. Bézier paths are preserved as cubic splines instead of being fitted to circles. This intentionally changes entity counts/types from older converter outputs.
- Planar measurements use model-space XY. General NURBS still use the existing tessellated display path; clamped four-control cubic splines now render directly. Approximate display chords are excluded from intersection/nearest snaps and automatic area boundaries. Automatic area detection can therefore decline unsupported curved boundaries; manually chosen straight edges do not recover their true curved area.
- Dense intersection networks retain the existing bounded local snap search (up to 96 candidate edges after the build budget is exceeded). General ellipse/ellipse snapping uses numeric roots; automatic areas conservatively reject unverified ellipse intersections. These are not completeness guarantees for arbitrary CAD topology.
- Skia and Android ultimately rasterize through floating-point screen coordinates. Source geometry and measurement calculations retain doubles, but finite numeric representation and screen resolution remain limits. Temporary bitmap transforms while waiting for a worker frame do not change stored geometry or measurements.
- AGPL obligations apply to the integrated ConvertCAD/MuPDF code. Corresponding source and notices accompany this build. No converter billing gate or server entitlement enforcement is implemented in offline Phase 1.

See [implementation and build guide](docs/PDF-CONVERTER.md).
