# BhuSurvey 1.5.1 source cleanup

23 December 2026. This pass preserves the native interface, local CAD tools,
survey calculations, offline converter, file formats, and account entitlements.
The comparison baseline was built from the current source before cleanup; it
already included the preceding precision and performance changes.

## Removed and consolidated

- 51 compiler/analyzer-verified unused imports across application, service,
  tests and smoke tools. Added targeted unused-member/import diagnostics and
  TypeScript unused-local/parameter checks.
- The unreferenced `SheetLayout` class and `ShowUpcomingFeatures` forwarding
  method. Sheets continue to use the existing bounded scrolling layout.
- Two write-only activity fields (`loadingProgress`, `viewedProduct`). The
  actual progress view remains in the layout; product screens retain their
  local product references.
- The unused `FilledButton` color argument and its 17 call-site arguments,
  13 empty button listeners, and an unused private renderer argument.
  Existing action handlers, disabled/loading states and native dialog handling
  remain intact.
- Three unused TypeScript desktop data models (`PageInfo`, `DocumentInfo`,
  `Conversion`) and two unused math exports (`angle`, `bezier`). Required
  MuPDF callback argument positions are retained and explicitly marked unused.
- Duplicate path, text and raster drawing bodies now share renderer helpers.
  Original stroke widths, coordinates, ordering, colors and precision remain.
- Replaced the per-entity paint-order dictionary with batch order values and
  text/raster order lists allocated only for ordered scenes. Ordinary CAD
  scenes no longer retain a dictionary entry for every entity.
- Replaced repeated CSS prefixes in all 80 light/dark reference stylesheets
  with two local shared files. Expansion reproduces the original bytes and
  cascade order exactly, verified against pre-cleanup SHA-256 values.
- Removed the obsolete zero-permission `Verify-Offline.ps1` audit, superseded
  by the current privacy audit. Both source-packaging entry points now use
  one exclusion/licensing policy, removing the legacy packaging implementation.
- Device tests use a configurable evidence directory and the independently
  verified current converter fixture counts. This prevents overwriting prior
  evidence and testing an outdated APK or approximate-geometry expectation.
  Tap automation waits for an enabled control when Android briefly returns
  an empty accessibility snapshot during a transition/progress update.

## Deliberately retained

No dependency was safely removable. ACadSharp/CSMath, NetTopologySuite,
SkiaSharp and its Android bindings, MuPDF and the DXF writer all have active
runtime uses. Server identity, SQLite and mail packages also remain required.
Development compiler/bundler/test packages remain necessary for reproducible
builds. No new package was added.

All fonts, icons, XML resources, reference screens, converter WebView assets,
WASM, ARM64 and x86-64 libraries remain available. Reflection-based CAD
metadata, JSON models, JavaScript-exported bridge methods, conditional Android
code, security checks, error diagnostics, licenses and corresponding upstream
source were preserved. Trimming was not enabled: reflection/native bindings
must not be removed based on a simple text-reference search. Existing tests
and historical evidence were retained.

## Measurements

| Measure | Before | After |
|---|---:|---:|
| Signed universal APK | 58,634,263 bytes | 58,450,099 bytes |
| Uncompressed packaged assets | 14,196,599 bytes | 13,404,218 bytes |
| Compressed packaged assets | 6,015,719 bytes | 5,832,336 bytes |
| Native libraries / ABIs | 22 / ARM64 + x86-64 | unchanged |
| Renderer construction allocation, 100,000 paths | 10,852,464 bytes | about 2,406,488 bytes |
| Renderer retained managed memory, same scene | 4,476,488 bytes | 96,192 bytes |

APK reduction: **184,164 bytes (0.31%)**. Duplicate asset reduction:
**792,381 bytes**. Most APK space is required .NET/native/PDF runtime content,
so deleting unused imports alone does not produce a large APK reduction.

The allocation probe loads the pre-cleanup renderer under a separate namespace
and compares it with the current renderer in the same process and scene. Five
alternating trials, with collection before retained-memory measurements, show
about **8.1 MiB less allocation and 4.2 MiB less retained managed memory**.
This is renderer-owned managed memory, not total Android PSS or native Skia
pixel memory. Probe source and results are in `artifacts/cleanup-allocation-probe`
and `artifacts/cleanup-renderer-allocation.log`.

Desktop full-frame medians stayed approximately 10.4–10.5 ms for 100,000 lines
and 40.0–40.1 ms for 100,000 circles. Cached-pan and snapping timings remain
similar. Whole-process heap samples without collection varied substantially
with collection timing; they are not presented as a memory improvement.
Five Android process-cold, filesystem-warm launches measured 1,532 ms before
and 1,424 ms after at the median. These emulator samples are not an isolated
startup benchmark and do not establish a universal startup improvement.

Android whole-process PSS was mixed: 547,376 → 575,921 KiB after the line
workload and 675,835 → 659,385 KiB after the circle workload. These samples
include native surfaces, cached previews and uncollected allocations; they do
**not** establish an overall app-memory reduction. The reproducible memory
claim above is limited to renderer construction and retained managed objects.

## Validation

- Release build: zero warnings/errors, version 1.5.1 (19).
- 218 .NET application tests, 32 converter tests and 10 service tests pass.
- Strict worker TypeScript check and unused-code analyzer checks pass.
- New pixel comparison checks mixed ordered paths, raster images, text and
  translucent fills against sequential drawing of the same primitives.
- All 80 reference routes and 82 CSS files resolve locally; expanded CSS
  matches every original stylesheet byte-for-byte.
- Signature, 16 KB ZIP/ELF alignment, both ABIs and permission/privacy audit pass.
- Real vector, scan and multipage fixtures write binary AC1015 DWG and pass
  exact managed read-back. Independent LibreDWG 0.15 verifies 1,718 entities
  and 18,244 numeric values; maximum JSON-decoding difference is
  5.11e-15 feet (1e-12-foot comparison tolerance).
- Six phone/tablet emulator configurations pass navigation, real calculations
  and sheet traversal. Field tools, CSV export, viewer controls, configuration
  restoration and 100,000-entity workloads pass.
- Airplane-mode vector/scan conversion, cancellation, invalid-file recovery,
  rename/collision handling, Recent Drawings, saved preview and viewer handoff
  pass. The actual Android SAF-exported DWG independently decodes as 236 model
  entities in feet; exporting leaves the app-owned original usable.
- Both extracted style families render correctly in light/dark reference
  screens on-device. Drawing-notice dismissal survives rotation without
  removing access to its diagnostic details or CAD controls.
- The earlier clip-nesting PDF warning remains recoverable: two genuine
  entities save and open, with the diagnostic retained in Conversion Notes.
  Final Android crash checks are clear.

Emulator workflow results are recorded separately in the cleanup device logs
and the current section of `TEST-RESULTS.md`. Physical low-end/ARM devices,
commercial AutoCAD/BricsCAD and live merchant transactions are outside this
validation run. Existing source-data limitations, including scanned-image
approximation and unknown original PDF model scale, remain unchanged.
