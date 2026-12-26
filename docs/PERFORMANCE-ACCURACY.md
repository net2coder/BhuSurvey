# Performance and accuracy review — 23 December 2026

Historical status at the end of the performance pass: source changes were validated by desktop tests, benchmarks, independent DWG decoding and Android compilation, with no APK built under the then-active build hold. The subsequent cleanup request authorized rebuilding; these changes are now included in **1.5.1**. See [the cleanup report](SOURCE-CLEANUP.md) for current package and device validation. This report does not certify performance across Android devices or universal CAD interoperability.

## Reviewed paths and changes

| Area | Finding and implemented change |
| --- | --- |
| Startup and UI work | Converted-drawing recovery performed directory enumeration/header reads before UI construction. It now scans on a worker and merges into current recents on the UI thread. Onboarding waits for recovery without blocking UI creation. Report generation/writing runs off the UI thread. Removed the forced blocking generation-2 collection at large-file import. |
| Drawing rendering | Gesture paths discarded three quarters of small-batch entities, skipped vertices, polygonized curves and hid text. Those paths are removed. A single complete path serves stationary and gesture frames. Rational quadratic conics replace cubic ellipse approximations; extracted clamped cubic splines render directly using their controls. |
| Panning and zooming | Navigation images retain viewport pixel density, bounding overscan instead of reducing resolution. Pan reuses pixels; scale changes request a fresh full-geometry cache. Visible bounds use grouped geometry. The raster worker reuses its full-frame surface and transfers a navigation bitmap only when the UI has not accepted that cache version. Rejected-frame recovery is tested. |
| Coordinates and transformations | Circle, ellipse and text axes are transformed as vectors without adding/subtracting large world translations. This avoids loss of small radii/axes at large survey coordinates. Distances use a range-safe double hypotenuse calculation. |
| Measurements and calibration | Distance chains and signed areas use compensated summation. Invalid/overflowing conversion settings cannot replace valid chain state. Calibration solves directly from the reference rather than multiplying through an existing potentially huge factor. Display formatting remains separate from stored values. |
| Snapping and intersections | Small-segment intersection rejection no longer uses an arbitrary unit-sized threshold. Long-line/conic intersections solve on the unit circle instead of a cancellation-prone quadratic discriminant. General spline display chords cannot create false intersection snaps. Analytic conics no longer require display points for indexing. |
| Areas and plot tools | Manual self-intersection validation queries a spatial index while retaining every source vertex. Automatic topology uses representability/extent-based tolerance rather than world-coordinate magnitude times 1e-12, preventing a tested small real gap from closing at coordinates of 1e9. Partition share arithmetic avoids avoidable intermediate overflow; the cut search stops when no finer double position exists. |
| PDF vectors | Removed circle fitting, near-duplicate line filtering and tolerant arc merging. Extracted Bézier control points become cubic DWG SPLINE entities. Short explicit closing segments are retained. Sparse mixed pages preserve available vectors instead of replacing them with a raster trace. |
| Scan conversion | Reused thinning buffers and cached pixel connectivity remove large numbers of temporary arrays. Only identical-direction pixel runs are compacted; turns and two-pixel strokes remain. Closed traces require an actual return to the starting pixel. Thinning that fails to converge is rejected. Scan tracing remains inherently approximate and is labeled accordingly. |
| DWG integrity | Actual binary write/read verifies supported entity geometry, including positions, radii/angles, polyline vertices/bulges/widths, spline controls/knots/weights and text placement. Changed values fail before commit even when counts match. Existing viewer validation remains. |
| File management | Duplicate DWG naming indexes directory entries once instead of enumerating the folder for every suffix; concurrent app commits are serialized. Plot library read/modify/write is serialized, uses streaming JSON and unique temporary files, flushes file contents, then replaces the saved file. Serialization failure preserves the original. |
| Existing flows and entitlements | UI styling, notification dismissal, navigation, storage locations, unit definitions, account/store/purchase logic and modular conversion contracts are retained. Conversion remains local; no backend or new network dependency was introduced. |

## Validation

- **217 .NET tests passed**, including the existing parser/entity, units, text, search, field, measurement, conversion and storage suites. New regressions cover large translations with tiny radii, long-line circle roots, compensated chains, small real gaps, 20,000-vertex manual boundaries, large share values, exact DWG geometry, concurrent storage and rejected render frames. The worker tests use a desktop bitmap/log adapter around the production scheduler; they are not Android/JNI device tests.
- **32 engine tests passed** against actual PDFs and pixel fixtures. The bundled local-worker JavaScript was regenerated from tested source. Earlier and new conversion fixtures remain side by side to test old drawings as well as the new geometry.
- Strict production-worker TypeScript checking passes with the WebWorker environment; `npm run typecheck` makes this repeatable. **10 existing service tests passed**; no backend implementation or deployment was performed.
- Android **Compile target only** succeeded with package generation disabled. No package build/install or device session was run. APK before/after manifests match byte-for-byte.
- Three genuine AC1015 DWGs were generated from the current extracted DXFs and reopened by BhuSurvey with exact numeric checks: vector plan **236 entities**, scan **1,476**, multipage **6**.
- **LibreDWG 0.15 independently decoded all three with SUCCESS**. Source-DXF comparisons checked 18,244 numeric coordinate/height values plus spline knots, entity types/counts and text. Largest difference was about **5.11e-15 feet**, below the 1e-12 comparison tolerance used because LibreDWG JSON prints rounded decimals. This validates the generated samples, not every source PDF or AutoCAD behavior.

Evidence: `artifacts/perf-accuracy-tests.log`, `perf-accuracy-engine.log`, `perf-accuracy-engine-bundle.log`, `perf-accuracy-android-compile.log`, `perf-accuracy-dwg-proof.log`, `perf-accuracy-*-libredwg.log`, `perf-accuracy-independent-verification.json`, and `perf-accuracy-apk-{before,after}.json`.

## Desktop benchmark results

Windows 10.0.26200, .NET 10.0.16, CPU Skia at 1080 × 1800. Each drawing contains 100,000 source entities. These timings are host observations, not Android frame-rate promises. Initial scene/cache timings are single samples; timed frame loops include warm-up. The initial circle baseline overlapped the core test process, so small differences in import/full-render times should not be treated as conclusive speedups.

| Metric | Lines before → after | Circles before → after |
| --- | --- | --- |
| Scene construction | 970.9 → 972.6 ms | 734.8 → 682.6 ms |
| Render-path construction | 195.1 → 163.9 ms | 305.9 → 146.5 ms |
| Full frame median | 10.32 → 10.70 ms | 46.42 → 42.24 ms |
| Cached pan median | 4.28 → 0.91 ms | 4.52 → 0.93 ms |
| Cached pan p95 | 4.79 → 1.27 ms | 5.13 → 1.38 ms |
| Snap query median | 0.0009 → 0.0010 ms | 0.0007 → 0.0007 ms |

Direct gesture geometry now takes approximately the same time as full rendering because it draws all entities and text. Previously faster direct gestures omitted geometry. Normal panning composites the cache. A dense 100,000-circle full frame still takes roughly 42 ms on this host; continuous complex zoom is not guaranteed to maintain 60 fps. That remaining cost is not hidden by lowering fidelity.

Managed-heap snapshots: lines 87.0 → 75.3 MiB, circles 66.9 → 68.0 MiB. These are not peak memory measurements and exclude Skia/Android native allocations. Complete-path storage is smaller, while full-resolution navigation and the reusable surface retain more pixel memory. Device memory profiling is still required.

PDF benchmark: MuPDF WASM under Node v25.2.1, five timed conversions after one warm-up per file, including extraction and DXF generation but **excluding native DWG writing**.

| PDF | Median before → after | Entities before → after | DXF bytes before → after |
| --- | --- | --- | --- |
| Vector plan | 7.13 → 6.00 ms | 200 → 236 | 47,062 → 64,448 |
| Scanned plan | 571.15 → 256.76 ms | 1,190 → 1,476 | 310,324 → 467,722 |
| Multipage geometry | 1.18 → 1.15 ms | 6 → 6 | 4,744 → 5,114 |

The larger outputs are intentional: separate strokes, source cubic controls and additional scan details are retained. Source output is not simplified to meet a speed target.

Evidence: `artifacts/perf-accuracy-{before,after}-{lines,circles}.json` and `perf-accuracy-pdf-benchmark.json`.

## Remaining validation and accuracy limits

Physical low/mid/high-range phones, tablet memory pressure, Android startup/navigation latency, orientation/keyboard stress, battery usage and prolonged gesture sessions must be measured after the user authorizes a new APK. Prior UI/device results describe the earlier package and cannot validate these source changes. Live purchase/subscription transactions and commercial CAD applications were not exercised here.

The app retains its existing planar XY scope, supported CAD entity subset, general-NURBS display tessellation and bounded deferred snap search. Unsupported curves cannot be treated as certified area boundaries. Source PDF precision, missing scale/georeferencing, raster scans, fonts, clipping and PDF effects remain limits; double storage cannot recover missing source information. No new general-purpose DWG editor was added. See [known limitations](../KNOWN-LIMITATIONS.md).

## Reproduction without packaging Android

Run from the repository root (use the installed local dotnet path if it is not on PATH):

```powershell
dotnet test tests/BhuSurvey.Tests -c Release --no-restore
dotnet test tests/BhuSurvey.Server.Tests -c Release --no-restore
dotnet run --project tools/BhuSurvey.Smoke -c Release -- --benchmark
dotnet run --project tools/BhuSurvey.Smoke -c Release -- --benchmark --circles
cd engine
npm test
npm run typecheck
node benchmark.mjs
npm run build # JavaScript assets only; does not build an APK
```

The optional `node benchmark.mjs --compare` uses the preserved pre-change engine sources under `engine/artifacts/performance-before`. `--offline-accuracy-proof` on the smoke tool generates DWGs only when its output paths are unused. Decode those files with LibreDWG JSON output, then run `node tools/Verify-PreciseDwg.mjs` from the repository root. Existing delivery artifacts are intentionally not overwritten or repackaged.
