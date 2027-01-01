# BhuSurvey 1.10.0 — Supplied screens and subscription plans — 1 January 2027

Version **1.10.0 (29)** implements the supplied native Drawings Hub, Map Shop,
Developer & Help, subscription and verified Field Pro Unlocked designs.
The approved Day, Weekly and recurring Professional rules are enforced by the
subscription API and account/device-bound offline allowances.

- **352 application tests**, **10 existing server tests** and **22 Edge Function
  tests pass**. Strict TypeScript checking passes. Coverage includes plan prices,
  expiry and quotas, verified payment evidence, refunds, checkout retries,
  cancellation, guest restrictions, map discounts and account deletion guards.
- Database checks in `supabase/tests/subscriptions.sql` passed using rolled-back
  fixtures: first-device quotas, restore, period selection, monotonic refunds,
  service-role access and client denial. No test memberships, charges, report
  leases or QA users remain in the project.
- Live API checks verified the three plan definitions, unavailable-payment and
  unavailable-guest states, unsigned account denial and protected table/RPC
  denial. The deployed Edge Function is version 7; the bundle hash and applied
  migrations are recorded in `supabase/deployment.json`. The project issues scan
  reported no warning or critical issues.
- Emulator UI checks covered 393 dp phones in dark/light themes, a 320 dp phone,
  landscape tablet and 1.5x font scale. Home, catalogue, plan selection,
  comparison, profile/help, scrolling and back navigation were exercised.
  Final compact and enlarged-text checks verified the compact Restore action,
  readable featured plan title and disabled purchase styling.
- Release build completes with **zero warnings and errors**. The APK signature,
  ZIP alignment and 16 KB alignment of all 24 native libraries pass package
  verification. Versioned APK/source files and checksums are in `artifacts`.

Real merchant payments, renewals, refunds, email delivery and paid unlock on a
device are **not end-to-end validated**. Purchases remain disabled because the
Razorpay secrets/recurring plan and anonymous sign-in are not configured.
The unlocked screen is gated by a verified allowance and is never demonstrated
using fabricated purchases. See [subscription setup and limitations](docs/SUBSCRIPTIONS.md).

Earlier validation records follow unchanged.

# BhuSurvey 1.9.4 — Supabase account and store integration — 1 January 2027

Version **1.9.4 (28)** connects optional online services to the `bhusurvey`
Supabase project, preserving existing screens, the custom-server option and
offline CAD/conversion behavior. The Edge Function and protected database
schema are deployed; no operator catalogue or payment credentials are seeded.

- **345 application tests pass**, including 13 Supabase adapter regression
  cases. **9 Edge Function logic/handler tests** and TypeScript checking pass.
- Live endpoint checks verify configuration, the empty catalogue, real Auth
  sign-in/refresh, account access, sign-out revocation, unowned-download denial
  and direct table/RPC denial. An isolated `.invalid` QA account is used without
  sending email. Database fixtures verify order retries, paid-state monotonicity
  and refund finality, then roll back. The isolated QA user, its sessions/data
  and the local credential file were removed after validation.
- The installed release APK passes emulator checks for connection, the empty
  catalogue, real sign-in, account library, notifications navigation and global
  sign-out. Confirmation/reset controls are reachable in portrait/landscape.
  No Android crash was recorded. The harness dismisses Android's password-save
  prompt rather than saving disposable QA credentials.
- Release build: **zero warnings/errors**. Signature, ARM64/x86_64, all 24 native
  libraries' 16 KB ZIP/ELF alignment and existing privacy boundaries pass.
- Supabase advisories show no application-table/RLS issues. Leaked-password
  protection remains disabled and needs operator configuration. Live SMTP,
  merchant checkout/refunds, successful private-file retrieval and
  physical-device acceptance remain unverified without operator inputs.

APK: `artifacts/BhuSurvey-1.9.4-Release.apk`, **60,969,539 bytes**, SHA-256
`F645D4C236C591E3F5832BD52A3986B7A315E7D8FD4341FB3493743695059EED`.
This is a development-signed evaluation build. See
[Supabase integration and launch requirements](supabase/README.md).

# BhuSurvey 1.9.3 — Application reliability audit — 1 January 2027

Version **1.9.3 (27)** fixes compact measurement transitions, numeric-range
validation, saved plot integrity, export completion and cancellation of stale
background work. Existing design, geometry, offline conversion and account/store
entitlements are preserved. See [the audit report](docs/APPLICATION-AUDIT.md).

- **332 application tests pass**, including 11 added regression cases for
  measurement underflow, invalid saved scales and corrupt saved plot records.
- **10 account/payment service tests** and **32 offline engine tests** pass.
  TypeScript and targeted C# unused-code analyzer checks pass.
- Release build: **zero warnings/errors**. Signature, both ABIs, all **24 native
  libraries' 16 KB ZIP/ELF alignment**, permissions and network checks pass.
- Emulator measurement checks reproduce the disabled Finish failure on 1.9.2
  and verify the fix. Distance, snapping, undo, exact 100 ft² area, 40 ft closure,
  concave multi-plot selection, independent advanced settings, layers, reference
  cancellation and invalid-DWG recovery pass with no recorded app crash.
- The final APK passes six phone/tablet layout profiles, both orientations and
  themes, enlarged text, cutout/three-button navigation, font import and the
  offline screen sweep. Real PDF conversion, DWG/CSV/PDF exports and duplicate
  report filenames were checked. The exported one-page Hindi report was
  independently rendered and visually inspected; its 4,000 ft² area and
  260 ft perimeter match the synthetic source.
- The local 100,000-line benchmark records 19.33 ms median full rendering,
  1.49 ms cached panning and 0.0046 ms snapping. This is a workstation sample,
  not a measured speed improvement or a mobile-device guarantee.
- Actual 100,000-entity DWGs open without a recorded emulator crash, but line
  and circle panning still record 39.13% and 32.86% janky frames. Large-drawing
  performance needs physical-device profiling; smooth 60 fps is not established.

Automated/device checks ran on 30 December 2026; final exported-PDF inspection
and packaging completed on 1 January 2027. Details and retained harness-failure
rechecks are in the audit report.

APK: `artifacts/BhuSurvey-1.9.3-Release.apk`, **60,957,251 bytes**, SHA-256
`8A50831A832EBA47DC053FAB9078879B45CF9F0492AEA80DE1E1F3379BE86A09`.
This is **4,096 bytes larger** than 1.9.2 (about 0.0067%); no new runtime
dependency or asset was added. This remains a development-signed evaluation
build. Physical devices, production payments and third-party CAD acceptance
require separate validation. Evidence: `artifacts/app-audit-*`.

# BhuSurvey 1.9.2 — Plot number visibility and report icon — 30 December 2026

Version **1.9.2 (26)** fixes readable plot numbers disappearing near boundaries
at intermediate zoom levels and replaces the missing Plot Report icon glyph
with the bundled document symbol. The rendering change preserves original
text, coordinates, colors, orientation, search and measurement geometry.

- **321 application tests pass**. Five added regression cases reproduce the
  old failures and cover boundary-adjacent numbers, small readable source text,
  rotation/density, zoom in/out, navigation caching and the packaged icon font.
- Compact sizing and edge clearance cannot shrink an otherwise readable source
  label below the existing 6 dp floor. The 10.5 dp cap, true text-overlap handling
  and omission of genuinely tiny overview text remain in place. No source text
  is enlarged or repositioned, and no drawing geometry is changed.
- The generated `Boundary-labels.dwg` displays all **15 primitives**, including
  all three identifiers (411, 421, 422), in both canvas themes. The separate
  concave fixture still calculates **33,950 ft²**.
- The 10,000-plot desktop fixture measures **5.51 ms** median for a compact
  overview and **0.43 ms** when zoomed in, with unchanged measured allocations
  of 28 and 3,156 bytes/frame. These are local smoke measurements, not phone
  performance guarantees; timing differences from previous runs are noise.
- Release build: **zero warnings/errors**. APK signature, ARM64/x86_64 ABIs,
  all **24 native libraries' 16 KB ZIP/ELF alignment**, and existing permission
  and network-boundary checks pass.
- The installed APK passes the offline emulator checks at phone **1280×2856 /
  480 dpi** and tablet **1600×2560 / 320 dpi**, in both orientations and canvas
  themes. Captures show the three numbers and the corrected document icon.
  Search still finds 421, and the dock action generates its real one-page PDF.
  The Android crash buffer is empty. Evidence: `artifacts/label-visibility-device/`.

APK: `artifacts/BhuSurvey-1.9.2-Release.apk`, **60,953,155 bytes**, SHA-256
`E876CC89257324618A178CBCDC9B58030D5197D8BF6037D6403EFFA53A5357F8`.
The package size is unchanged from 1.9.1. This is a development-signed evaluation
build. The exact user DWG shown in the screenshots is not available locally;
regression coverage uses generated DWGs with the same proximity failure.

# BhuSurvey 1.9.1 — Single-page Hindi survey report — 27 December 2026

The report layout now follows the supplied `BhuSurvey_Single_Page_Report.pdf`
reference: Hindi heading, English subtitle, land-record fields, boundary-neighbor
details, measurements beside the shaded plot, and blank signature/stamp space.
The reference file is read-only design input, not a source of drawing geometry
or ownership information. See [the report guide](docs/PLOT-REPORT-PDF.md).

- **316 application tests pass**, including eight new cases for one-page and
  overflow-page boundaries, the bundled Hindi font, optional form data remaining
  independent of measured geometry, and rejection of overlong form entries.
  All existing geometry, calibration, containment and north tests still pass.
- Release build: **zero warnings/errors**. Signature, both ABIs, all **24 native
  libraries' 16 KB ZIP/ELF alignment**, permissions and network checks pass.
- The synthetic reference-shaped plot is **100 × 60 ft**, with a **40 × 60 ft**
  selection: **6,000 ft²** original, **2,400 ft²** selected, **3,600 ft²** remaining
  and **200 ft** selected perimeter. These remain calculated CAD values.
  The separate real binary-DWG fixture retains its **8,000 / 2,000 / 6,000 ft²**
  values in the new template; the sample's numbers are never substituted.
- Ordinary reports up to 16 sides occupy **one A4 page**. Every remaining side
  is retained in readable continuation pages. A 36-side fixture produces three
  pages and keeps sides 1.1 through 1.36. Requested print-page subsets still work.
- Full, partial, curved, concave, filled-form, bilingual and dense reports are
  rendered and visually reviewed. Poppler, MuPDF and native Android PDF preview
  show the Hindi text and vector diagrams correctly. No raster screenshot is
  embedded in these generated PDFs. Hindi shaping retains PDF ActualText data;
  complex-conjunct text extraction is reader-dependent and is not guaranteed to
  reproduce every Unicode sequence exactly. Printed/rendered appearance is the
  validation target, and numeric measurement extraction remains correct.
- Android testing uses airplane mode. Optional mauza, owner, report number and
  surveyor values are entered in the existing-style sheet, applied to a fresh
  PDF, renamed and saved. Export inspection verifies the entered values and
  unchanged measured areas. The share chooser receives the renamed PDF without
  sending it to a recipient. Android print preview and Save as PDF produce a
  single vector page with the updated fields and correct measurements.
- Phone **1280×2856 / 480 dpi** and tablet **1600×2560 / 320 dpi** portrait and
  landscape configurations are checked with the emulator harness. All export
  actions remain reachable and one-page reports disable unnecessary page
  navigation. The optional-details sheet is exercised on the phone.

APK: `artifacts/BhuSurvey-1.9.1-Report-Review.apk`, **60,953,155 bytes**, SHA-256
`F044F0B30C0B66932FB6282BCEC65A7B60BF730715878B7E5BD269F9E206F597`.
The same tested package is saved as `BhuSurvey-1.9.1-Release.apk` and
`BhuSurvey-Release.apk`; the installed emulator package has the identical hash.
The increase over 1.9.0 is **2,384,272 bytes** (approximately 4.07%): the Unicode
Devanagari font and native HarfBuzz shaping support are bundled for offline use.
Their licenses are included. Existing drawing fonts and viewer UI are unchanged.

This remains a **development-signed evaluation build**. Physical-device,
physical-printer and representative field-drawing acceptance remains pending.
Evidence is under `artifacts/report-reference/`. One early audit collision
crashed Android's `uiautomator` command, not BhuSurvey; its log is preserved as
`uiautomator-collision.log`. The final serial run passes every phone/tablet
orientation and records an empty Android crash buffer in `report-crash.log`.

# BhuSurvey 1.9.0 — Offline Plot Report (PDF) — 27 December 2026

Version **1.9.0 (24)** adds full-plot and selected-portion vector PDF reports.
See [PLOT-REPORT-PDF.md](docs/PLOT-REPORT-PDF.md) for selection, geometry,
orientation, storage and supported-boundary rules.

- **308 application tests pass**, including **32 new report cases**. Coverage
  includes exact line/conic area and perimeter, ellipse-length reference values,
  feet/calibration conversion, large coordinates, holes, concavity, source parent
  recovery, saved allocation lineage, invalid geometry, north provenance,
  selection snapshots, cancellation, pagination and print page ranges.
- Release build: **zero warnings/errors**. APK signature, both ABIs, 16 KB
  ZIP/ELF alignment of all 22 native libraries, permissions and network
  constraints pass. No dependency, font asset or network service was added.
- The reproducible binary DWG fixture `Report-reference.dwg` is written and
  loaded through the real importer. Plot 355 has an **8,000 ft²** parent and a
  **2,000 ft²** portion, leaving **6,000 ft²**. Switching the selection to plot
  356 produces a new full-plot report of **4,000 ft²**. Closed-polyline identity
  survives the importer's decomposition into individual edges.
- Full, partial, curved and concave sample PDFs are checked with pypdf and
  rendered with Poppler. All eight pages were visually inspected. The PDFs
  contain vector geometry/text rather than embedded preview images. A separate
  print-range test emits only the requested boundary-dimensions page.
- Native API 36 emulator checks run with **airplane mode enabled**: phone
  **1280×2856 / 480 dpi** and tablet **1600×2560 / 320 dpi**, each in portrait
  and landscape. Preview pagination and every report action remain reachable.
  Native pinch/pan change the preview, and Fit page restores the exact initial
  bitmap placement. Orientation changes retain the preview; changing emulated
  density recreates the activity and requires generating it again.
- Android save/rename produces a valid two-page PDF. Saving the same filename
  again creates a separate numbered copy instead of replacing the first file.
  The share chooser receives the correct renamed PDF; no recipient was selected.
  Android's print preview displays both pages, and **Save as PDF** produces a
  valid two-page vector report with the expected plot number and measurements.
- Real print testing found a native stream crash that desktop tests did not
  expose. PDF generation now finishes in a native-owned buffer before copying
  to the printer stream, with native-backed font data retained through rendering.
  Regression tests cover non-seekable output, a disconnected stream and
  cancellation during generation. The final Android preview/print run records
  **no crash**.

APK: `artifacts/BhuSurvey-1.9.0-PlotReport-Review.apk`, **58,568,883 bytes**,
SHA-256 `0F23589DCEA13AE2D2D5FAE046A089D46246CE737B7F906D07AB8ED55A159C58`.
The identical package is also saved as `BhuSurvey-1.9.0-Release.apk` and
`BhuSurvey-Release.apk`. It is **65,536 bytes larger** than 1.8.1 (about 0.112%).

This is a **development-signed evaluation build**, not a production-signed
release. Physical ARM64 phones/tablets, a physical printer, representative field
DWGs and additional document providers still require acceptance testing.
Unknown north and ambiguous/unsupported parent geometry are reported explicitly;
the app does not invent geographic orientation or approximate report boundaries.
Evidence is in `artifacts/plot-report-audit/`; the reproducible emulator checks
are in `tools/Device-PlotReport.ps1`.

# BhuSurvey 1.8.1 — Viewer text hierarchy — 26 December 2026

Version **1.8.1 (23)** adjusts plot-number and automatic-area presentation in the
existing CAD Viewer. See [VIEWER-TEXT-HIERARCHY.md](docs/VIEWER-TEXT-HIERARCHY.md).
The original text entities, search index, geometry, measurement engine, calibration,
plot highlights, floating dock and entitlements are unchanged.

- **276 application tests pass**, including 17 new cases for numeric identifier
  classification, glyph sizing, density/unit equivalence, orientation/center
  preservation, collision suppression without losing search results, concave and
  holed label footprints, large-coordinate placement, display formatting and
  navigation-cache invalidation.
- Release build: **zero warnings/errors**. Targeted unused-code analyzers exit
  successfully with no reported diagnostics; the formatter emits its existing
  workspace-loading warning. APK signature, both ABIs, 16 KB ZIP/ELF alignment
  of 22 native libraries, permissions and network constraints pass. The installed
  package's SHA-256 matches the delivered APK.
- A synthetic binary DWG measures its concave plot as **33,950 ft²** and its
  neighboring rectangle as **14,000 ft²**. Single/multi selection, native pinch,
  pan, theme recreation and rotation preserve the selected measurements.
  Disabling Multi-Plot restores the last single plot and **14,000 ft²** result.
  No Android crash was recorded. Testing runs with airplane mode enabled.
- API 36 emulator matrix: **1280×2856 / 480 dpi** phone in portrait/landscape,
  **1600×2560 / 320 dpi** tablet in portrait/landscape, and **960×2130 / 480 dpi**
  phone with **150% system text**. Light and dark canvas screenshots are inspected
  for smaller source numbers, larger semibold area values, boundary clearance and
  readable colors. Labels that cannot fit at overview scale reappear on zoom;
  retained measurements remain available through the existing details control.
- Desktop Skia benchmark, **10,000 plots / 20,000 primitives**: overview median
  **15.90 → 6.15 ms/frame**, managed allocation **640,028 → 28 bytes/frame**.
  All geometry remains rendered; unreadably small numeric labels are omitted.
  At 20× zoom, median **0.465 → 0.406 ms/frame**, allocation **3,100 → 3,156
  bytes/frame**. Renderer preparation measured **312 ms** for the dense fixture.
  These compare source-sized and compact text modes on one desktop host, not
  Android frame rate or a guarantee for arbitrary DWGs.

APK: `artifacts/BhuSurvey-1.8.1-Release.apk`, **58,503,347 bytes**, SHA-256
`10B9619831F7D070F9E574384BE5CA8740D2B3D9CE411A2798ED8F514FEBCAED`.
It is **16,384 bytes larger** than 1.8.0 (approximately 0.028%). No dependency,
font asset or network service was added.

This is a development-signed evaluation build. The screenshots supplied for the
request guide the visual changes; their original DWGs were not available for
testing. Physical-device and representative field-drawing acceptance remain
outstanding. Numeric DWG text has no universal parcel-number classification;
short standalone numeric text uses the compact policy, while prose and
unit-bearing dimension strings retain source rendering. Canvas rounding affects
display only; precise measurements remain in details.

# BhuSurvey 1.8.0 — Compact drawing viewer — 26 December 2026

Version **1.8.0 (22)** adds compact, expandable measurement controls and
reference-style measurement annotations while retaining the existing theme and
CAD engine. See [COMPACT-DRAWING-VIEWER.md](docs/COMPACT-DRAWING-VIEWER.md).

- **259 application tests pass.** Two additional cases verify that single-plot
  label placement preserves analytic circle area, stays outside holes, rejects
  open geometry, and does not retain multiple detected faces.
- Release build: **zero warnings/errors**. Targeted unused-code analyzers pass.
  APK signature, 16 KB ZIP/ELF alignment, both existing ABIs and permissions pass.
  No dependency, bundled asset, network service or conversion backend was added.
- Device distance checks verify a **10 ft** segment, **40 ft** chain, **120 in**
  full-precision segment, and undo to **30 ft**. Single selection measures
  **100 ft²**; retained adjacent/concave plots remain **100, 100 and 80 ft²**.
  Expansion/collapse preserves measurements; retapping, Clear All and Cancel
  retain their respective behavior. Manual fallback closes a **100 ft²** square
  through the compact dock.
- API 36 emulator configurations: phone **1280×2856 at 480 dpi**, portrait and
  landscape; tablet **1600×2560 at 320 dpi**, portrait and landscape; narrow phone
  **960×2130 at 480 dpi with 150% text scaling**. Selected area survives rotations
  and theme recreation. Expanded Collapse, Cancel and Finish targets measure at
  least **48 dp** in every tested configuration. Screens were visually inspected.
- The normal compact measurement dock is **52 dp high**, capped at **320 dp**
  wide. The header is **48 dp** instead of 56 dp. Short landscape windows share
  a Search/Fit row, reducing their vertical reservation by **52 dp**. Expanded
  controls use a side panel on wide windows; collapse returns that width to CAD.
  These are measured/layout dimensions, not a device frame-rate benchmark.
- Existing AutoCAD feet, metre and millimetre reference drawings still match
  their recorded coordinates, distances, areas and viewport ratios with the
  current parser/geometry engine (`compact-viewer-cad-reference.json`).
- A binary AutoCAD DWG opens in the native viewer and measures its reference
  **42 ft²** area. The value remains identical after native two-pointer pinch
  and pan. Reference-scale setup can be entered and cancelled without losing
  the previous selection. Final integration produced no Android crash.
- At viewport edges, corner letters/numbers try alternative positions around
  the same CAD point, avoiding clipping and other measurement labels.
- One QA harness issue was corrected: an empty Android crash buffer must be
  written explicitly to create an empty evidence file. No app crash was found.

APK: `artifacts/BhuSurvey-1.8.0-Release.apk`, **58,486,963 bytes**, SHA-256
`9E3F0400A81154701CBF0C6FB69162204FF45902521453C7849F12E030C8BAF8`.
It is **8,192 bytes larger** than 1.7.0 (approximately 0.014%).

This is a development-signed evaluation build. Verification uses synthetic
fixtures and an emulator; physical-device/representative field-drawing acceptance
remains outstanding. Curved areas remain analytic, but curve-length annotations
are not added: display tessellation chords are never presented as true lengths.
Dense labels may hide until zoomed. Full precision remains available in details.

# BhuSurvey 1.7.0 — Multi-Plot Area Detection — 25 December 2026

Version **1.7.0 (21)** adds the independent, default-off advanced option to the
existing Automatic Area Measurement tool. See
[MULTI-PLOT-AREA-DETECTION.md](docs/MULTI-PLOT-AREA-DETECTION.md).

- **257 application tests pass**, including 20 new multi-plot cases/scenarios.
  Coverage includes the uncached default path, shared boundaries, concavity,
  nested holes, true curved containment, analytic curved areas, label clearance,
  drawing-text avoidance, large survey origins, tiny geometry, stable colors,
  duplicate prevention, deselection, clearing, cancellation, parallel detection,
  restored geometry/layer validation, units/calibration, and 500 retained plots.
  The 500-plot case verifies exact areas, reused cached results and round-trip
  restoration; it is not a measured device frame-rate or memory benchmark.
- Final Android release build: zero warnings/errors. Targeted unused-code
  analyzers pass for the affected Android/core files. APK signature, 16 KB
  ZIP/ELF alignment, 22 native libraries across ARM64/x86-64, and the existing
  permissions/privacy checks pass. No dependency or network service was added.
- Native emulator taps with airplane mode enabled verify that the setting starts
  off and single-plot selection replaces its previous highlight. Enabling adopts
  the existing plot. Two adjacent squares and a concave L retain **100, 100 and
  80 ft²**, with distinct stable fills and labels inside their own boundaries.
- Retapping deselects only that plot; reselecting restores its color. Precise
  details provide independent removal. Clear All clears the highlights. Layer
  visibility changes invalidate retained measurements before re-detection.
- Enabling/disabling Multi-Plot leaves Auto Area on Closure independent. Its
  measured **100 ft² / 40 ft** distance boundary survives the toggle. Disabling
  Multi-Plot retains only the most recent single selection. Both disabled
  preferences persist after process restart.
- Real two-pointer pinch and pan change the rendered scale/position; all three
  complete full-precision reports match byte-for-byte before and after gestures.
  Phone 1280×2856 at 480 dpi and tablet 1600×2560 at 320 dpi retain all plots in
  portrait and landscape, including light/dark interface recreation. Screens
  were visually inspected for interior labels, subtle fills and usable controls.
  No Android crash was recorded during these workflows.
- Importing a font replaces the renderer without changing selected highlights,
  colors or full-precision values. A failed new pick still offers manual corner
  entry; resetting that entry restores the retained plots with identical areas.
- Revealing a hidden layer through drawing search invalidates retained areas.
  A previously measured 100 ft² square is then measured as its true **50 ft²**
  face after a hidden divider becomes visible. The corrected DXF fixture also
  passes a host-side geometry check. The UI test explicitly targets the result
  row, avoiding the identically named search-input field.
- The delivery APK was reinstalled and its installed SHA-256 matched the local
  artifact. At **320 dp width and 150% system text scale**, the three retained
  plots survive recreation; Clear All, Cancel and Finish remain inside their
  row, vertically centered, with at least 48 dp touch targets. The action row
  allows content height and disables text-baseline alignment to prevent clipping.
  The default-off setting was restored after testing.

APK: `artifacts/BhuSurvey-1.7.0-Release.apk`, **58,478,771 bytes**, SHA-256
`76783E81AAC675F4BAB6B087103C84FD9B1AF6D08F63635CF4304210B74877A6`.
The package is 16,384 bytes larger than 1.6.0 (about 0.028%). This is a
development-signed evaluation build. Tests used API 36 emulator configurations
and synthetic geometry; physical-device acceptance and representative field
drawings remain outstanding. No physical phone or backend was modified.

---

# BhuSurvey 1.6.0 — Auto Area on Closure — 25 December 2026

Version **1.6.0 (20)** adds the independent, default-off advanced Distance
Measurement option. See [AUTO-AREA-ON-CLOSURE.md](docs/AUTO-AREA-ON-CLOSURE.md)
for use, geometry rules, independence and display limitations.

- **237 application tests pass**, including 19 new closure cases/scenarios.
  Coverage includes default-off behavior, open gaps, concavity/interior labels,
  independent loops, return to a measured edge, crossings/backtracking,
  point moves/removal, undo, reset, large/small coordinates, calibration and
  exact closure snapping across zoom levels. Existing area, survey, parser,
  conversion and rendering tests remain passing.
- Android release build has zero warnings/errors. Targeted unused-code
  analyzers, package signature, 16 KB ZIP/ELF alignment, both ABIs and the
  existing permissions/privacy audit pass.
- Actual emulator workflow in airplane mode: new setting starts off; closing
  a distance chain while off produces no area. Enabling computes the retained
  square as **100 ft² / 40 ft** without switching tools. A second concave
  region retains **80 ft² / 48 ft**, with a separate color and inside label.
- Undo opens only the second region; snapping it closed restores it. Editing
  a corner changes that region to **84 ft²**. Removing a first-region corner
  changes it to **50 ft²** while the second remains 84 ft².
- Phone portrait/landscape and tablet portrait/landscape configurations retain
  both regions; light/dark interface recreation retains the preference and
  measurement data. The test scrolls the existing landscape tool panel to
  reach Fit instead of incorrectly treating an off-screen button as loading.
- Disabling removes automatic area output immediately. Existing Area · Auto
  remains available and returning to Distance does not re-enable the feature.
  The disabled setting persists after process restart. No Android crash was
  recorded during these workflows.
- Reinstalled the final APK and restored the measured workspace: the disabled
  preference persisted and re-enabling recovered both 50 ft² and 84 ft² regions.
  Native two-pointer pinch and pan changed the rendered scale and position on
  the light canvas. The complete full-precision report matched exactly before
  and after gestures: segment, chain, coordinate deltas, angle, both areas and
  both perimeters (34.14213562373095 ft and 50.47213595499958 ft).
  Interior labels and separate fills were visually checked; the final APK
  recorded no Android crash.
- The full closure workflow also passed again on the final APK after an
  emulator snapshot restart removed the synthetic fixture. The test recreated
  its drawing and measurements through the UI; see `closure-device-rerun.log`.

APK: `artifacts/BhuSurvey-1.6.0-Release.apk`, 58,462,387 bytes, SHA-256
`8E72FC421DC2B728F6EA985ED05360DD9F5290F1E3EB231F925BDA7B631B3513`.
This is a development-signed evaluation build. Tests used API 36 emulator
configurations and synthetic drawing geometry; physical-device acceptance
testing remains outstanding. No physical phone or backend was modified.

---

# BhuSurvey 1.5.1 — source cleanup and regression validation — 23 December 2026

Version **1.5.1 (19)** includes the preceding accuracy/performance work and the
current cleanup. The latest request authorized rebuilding, superseding the
earlier source-only hold. Details, removal inventory, comparison methodology
and limitations are in [SOURCE-CLEANUP.md](docs/SOURCE-CLEANUP.md).

- **218 application tests + 32 engine tests + 10 service tests passed**, with
  no failures or skips. Strict worker TypeScript and unused-code checks pass.
- Release build: zero warnings/errors. Signature, 16 KB ZIP/ELF alignment,
  ARM64/x86-64 contents and permissions/privacy checks pass.
- All 80 local design references resolve; 82 CSS files include two extracted
  common stylesheets. Expanded styles match the pre-cleanup bytes exactly.
- Six API 36 emulator profiles passed navigation, real calculator results,
  reachable forms and scrollable sheets: compact/standard phones, landscape,
  portrait/landscape tablets and 150% font scale, across light/dark themes.
- Actual field workflows passed a 42 ft² boundary, 21/21 ft² equal division,
  a 12 ft² cut with 30 ft² remainder and named 10/20 ft² shares. Exported CSV
  bytes retain unrounded results and match these values within 1e-12 ft².
- Viewer layers, units, measurements, undo/reset, fonts, metadata, settings,
  library, onboarding and service-error flows passed. Drawing and measurement
  state survived successive size, density, orientation and theme changes.
- Synthetic 100,000-line and 100,000-circle drawings loaded and remained
  operable under pan/Fit; cutout, three-button navigation and large-text checks
  passed. Whole-process PSS was mixed; see the report rather than interpreting
  renderer-owned memory savings as an overall app-memory reduction.
- Genuine vector/scan/multipage DWGs passed exact managed geometry read-back.
  Independent LibreDWG 0.15 checked **1,718 entities and 18,244 numeric values**;
  maximum JSON round-trip difference was 5.11e-15 feet, below 1e-12 tolerance.
- Final APK in airplane mode: vector conversion (236 entities), scanned
  conversion (1,476 entities), rename, duplicate suffixes, Recent Drawings,
  viewer handoff, actual 100-page-job cancellation, invalid-file recovery,
  restart/theme restoration and landscape saved-preview controls passed.
- Android SAF exported a genuine binary AC1015 DWG. LibreDWG independently
  read its 236 model entities with feet units; the app-owned original still
  opened afterward. No converter success was simulated.
- Both shared-style families rendered in the local reference gallery in light
  and dark themes; screenshots were visually inspected. A genuine missing-font
  drawing notice dismissed without closing the drawing, remained dismissed
  after rotation, and left font details available in Drawing Tools.
- The clip-nesting warning regression passed offline: two real entities,
  recoverable warning retained in Conversion Notes, and saved DWG opened in
  the viewer. No Android crash was recorded in the final checks.

APK: `artifacts/BhuSurvey-1.5.1-Release.apk` (58,450,099 bytes), SHA-256
`230E147E8E8F85A51E4500123FF5A0430981FB4CBD067A3F5583F10EAD2C9904`.
This is a development-signed universal build, not a store publication. No
physical phone was modified and no backend was deployed. Physical ARM/low-end
hardware, older Android versions, TalkBack, commercial CAD applications and
live payment/email services still require separate acceptance testing.

---

# Historical source-only performance and accuracy validation — 23 December 2026

The current optimization pass has **217 passing .NET tests, 32 engine tests and 10 existing service tests**, strict production-worker TypeScript validation and a successful Android Compile-only check. Three new genuine DWGs passed exact managed geometry read-back and independent LibreDWG coordinate comparisons. Cached desktop panning and sample scan processing improved while retaining more geometry. Full measurements, tradeoffs and remaining validation are in [PERFORMANCE-ACCURACY.md](docs/PERFORMANCE-ACCURACY.md).

**At that earlier checkpoint, no updated APK was packaged or installed.** The subsequent 1.5.1 cleanup build above includes these changes. Earlier package/device results below refer to their stated versions. Physical-device performance, memory pressure and commercial CAD validation remain pending.

# BhuSurvey 1.5.0 — responsive UI and workflow review — 21 December 2026

Version code **18** preserves the existing native design and CAD/conversion engines. Shared fixes cover adaptive phone/tablet layouts, scrollable sheets, keyboard/cutout insets, accessible controls, page navigation/request cancellation, tool-to-viewer handoff and drawing restoration during successive configuration changes. Details and the full screen inventory are in [UI-REVIEW](docs/UI-REVIEW.md).

- **191 core tests + 28 offline-engine tests + 10 isolated service tests passed.** No failures or skips.
- Release build: **zero warnings and errors**. APK signature, ZIP alignment and all 22 native libraries' 16 KB ELF alignment passed. Both ARM64 and x86_64 are included, API 26+.
- Six API 36 emulator profiles passed calculator, tab navigation and settings/snap traversal: compact and standard phones, phone landscape, portrait and landscape tablets, and a 320 dp phone at 150% font scale. Light and dark themes were exercised.
- Actual field workflow: 42 ft² boundary; equal halves of 21 ft²; 12 ft² cut with 30 ft² remainder; named shares of 10 and 20 ft²; actual CSV export and saved-plot search. Exported bytes were inspected.
- Viewer/tool checks covered layers, units, measurement controls and disabled states, reference entry/cancellation, fonts, diagnostics and every metadata subpage. Help, privacy, notifications, service URL error state, onboarding, library search and locate-picker cancellation were checked.
- Consecutive size/density/theme changes retained a real drawing and measurement, including an in-progress restore. Phone landscape and dark tablet viewer layouts were visually inspected. Selectable text spacing was rechecked after the shared sizing correction.
- Eight representative theme foreground/background pairs exceeded **4.5:1**, with a minimum of **5.60:1**. Screen-reader traversal remains unverified.
- Airplane-mode conversion: actual two-page vector output (**200 entities**), scanned output (**1,190 traced entities**), rename/duplicate suffixes, Recent Drawings and viewer opening passed. Cancellation during 100-page scan processing, malformed-PDF rejection and restart/theme selection recovery also passed. No successful conversion was simulated.
- Synthetic 100,000-line and 100,000-circle drawings loaded and remained operable through repeated pans and Fit without an Android crash. Large-text settings and landscape calculation with an emulated cutout plus three-button navigation passed.
- Final-release converter checks passed invalid-replacement recovery, hiding a previous result after new selection, reopening the current result after Back, landscape preview/notes/Fit and Open Drawing. A genuine two-page conversion completed offline.
- Save a DWG copy exported a binary `AC1015` DWG through Android SAF. Host read-back confirmed **200 CAD model entities**, with the original still accessible in the app. Final converter/export/restoration checks left the Android crash buffer empty.

Development-signed APK: `artifacts/BhuSurvey-1.5.0-Release.apk`. SHA-256: `3363BD82F7B403CECD6627E4F802F54A6C62468EECDCC512324AACF4BCDF51BD`. Source: `artifacts/BhuSurvey-1.5.0-Source.zip`. Repeatable scripts and selected synthetic evidence are included; private device UI dumps and existing user drawings are excluded.

These are emulator window configurations, not physical-device certifications. Large-drawing frame measurements showed 24.36% jank for lines and 10.04% for circles; the line run overlapped host compilation. See the report for timing and memory details. Consistently smooth rendering, older supported Android releases, physical phones/tablets, TalkBack and production payment/email services need separate acceptance testing. No production merchant was charged and no service was deployed. Existing converter/renderer fidelity limits still apply.

---

# BhuSurvey 1.4.2 — smaller converter text — 20 December 2026

Version code **17** reduces converter headings, descriptions, filenames, status text and Conversion Notes. Existing font families, Android font scaling, button dimensions and conversion behavior are unchanged.

- Release build: **zero warnings, zero errors**. Signature, ZIP alignment, all 22 native libraries' 16 KB alignment, ABI/version and permission audits passed.
- API 36 emulator: converter checked in light and dark themes; saved drawing preview and Conversion Notes remain accessible. No Android crash was recorded.
- Evidence: `artifacts/converter-text-build.log`, `converter-text-package-audit.txt`, `converter-text-device.log`, `offline-text-light.png`, `offline-text-dark.png` and `offline-text-notes.png`.

APK: `artifacts/BhuSurvey-1.4.2-Release.apk`. SHA-256: `96F5325888C59802CA2E81549CF259FBA2DC199F4AB6D8F645CFCE34C7218595`. The engine is unchanged; conversion regression results below are from version 1.4.1.

---

# BhuSurvey 1.4.1 — recoverable PDF warning fix — 20 December 2026

Version code **16** fixes an application error: MuPDF's default stderr stream caused its recoverable `invalid marked content sequence / clip nesting` warning to be classified as an engine-load failure. MuPDF diagnostics now use typed, bounded callbacks and appear in Conversion Notes. Console output is diagnostic only; explicit worker/script failures, resource errors, extraction exceptions and DWG validation still stop the job.

- Reproduced the exact reported failure on the 1.4.0 APK using an actual 661-byte synthetic PDF with out-of-order layer/clip nesting. No mock conversion or private user PDF was used.
- **28 engine tests passed**, including the actual warning-producing PDF, retained warnings, no diagnostic leakage into the next conversion, bounded diagnostics, worker startup/runtime failures, uncaught host errors/rejections, extraction failure and storage failure.
- **191 .NET tests passed**, including genuine DXF-to-DWG write/read verification of the warning-producing PDF's two entities, unchanged coordinates and feet units.
- Release build: **zero warnings, zero errors**. Signature, ZIP alignment, all 22 native libraries' 16 KB alignment, ABI/version and permission audits passed.
- API 36 emulator, airplane mode: the same PDF converted to two real editable entities; the warning appeared in Conversion Notes; the saved DWG opened in the existing viewer in feet. No Android crash was recorded. Observed conversion/preview wait: 7 seconds including UI polling.

APK: `artifacts/BhuSurvey-1.4.1-Release.apk`. SHA-256: `029C5E4CA5BEB6A21CF7913B362DFEE83F6FF31DA9310758BBB6DA488989F5CD`. Evidence: `artifacts/clip-nesting-*.log`, `clip-nesting-package-audit.txt` and `offline-clip-*.png`. Reproduce the Android regression with `tools/Device-ClipWarning.ps1` on the test emulator in airplane mode.

The user's particular PDF was not provided. This verifies the reported warning-handling bug, not complete geometry fidelity for that drawing. Clipping limitations remain visible in Conversion Notes. Physical-phone and AutoCAD validation of this update remain unverified.

---

# Baseline 1.4.0 offline PDF to DWG verification — 20 December 2026

Baseline build: **BhuSurvey 1.4.0**, version code 15. Phase 1 is actual on-device conversion; all older PDFIMPORT reports below are historical.

- **190 .NET tests passed**, zero failures/skips. Real DXF-to-DWG write/read checks compare geometry coordinates, types, text, entity counts and feet units. Tests cover no-overwrite saving, invalid disguised DXF, filename sanitization and cancellation.
- **18 JavaScript engine tests passed**. Actual vector, rotated/multipage and raster PDFs; geometry reconstruction, scan tracing, all-page placement, blank-page handling and worker initialization ordering.
- **Release APK build: zero warnings, zero errors.** ARM64 and x86_64; Android API 26+.
- Package audit passed: signature, ZIP alignment and all 22 native libraries' 16 KB ELF alignment. No broad storage permission, analytics SDK or conversion networking. Existing optional store/account permissions remain.
- API 36 Pixel 9 Pro emulator, existing app data preserved, airplane mode enabled: native PDF picker and actual metadata; renamed two-page PDF conversion (200 entities); real CAD preview; feet confirmed in the existing viewer; Recent Drawings update; duplicate name saved with `(1)` suffix. Latest conversion/preview waits were 5.5 and 3.4 seconds, including UI polling, for the 23.8 KB synthetic plan. These are emulator observations, not phone benchmarks.
- A scanned synthetic PDF completed offline in 4.4 seconds, including UI polling, and reported 1,190 editable traced entities. Scan rendering was approximately 124 dpi within the 3-megapixel limit; text was traced geometry, not OCR.
- The Android-exported scanned DWG was independently decoded by LibreDWG with exit code 0: **779 LINE + 411 LWPOLYLINE = 1,190 entities**, `INSUNITS=2` (feet). The file was exported through Android's system picker and copied from the emulator for this check. This establishes independent DWG readability for that sample, not universal CAD application fidelity.
- Recovery checks passed on the final APK: Back from the saved CAD preview, cancellation during an actual 100-page scan conversion with retry enabled, malformed-PDF rejection, preserving the previous valid selection, process restart and dark theme. The Android crash buffer stayed clear during these checks. The test harness was corrected to replace DocumentsUI's retained search query and wait for restored preview layout before scrolling; these were automation corrections, not simulated app results.

Logs and synthetic screenshots are in `artifacts/offline-*`. Representative physical ARM64 performance and third-party AutoCAD fidelity remain unverified. No production publishing or conversion backend deployment was performed. Source scale is PDF paper feet, not an inferred cadastral/ground scale. See [the guide](docs/PDF-CONVERTER.md) for current limitations and [notices](engine/NOTICE.md) for corresponding source.

Release APK SHA-256: `6ABA27AADC54D1B59C053D4E00F98C39C530C7E5CF2510C81FD5D63E4C69B6EB`. The development-signed package contains ARM64 and x86_64 builds. It has not been installed on the connected physical phone as part of this delivery.

---

# Historical PDFIMPORT verification — 15–16 December 2026

**Superseded for converter behavior by [1.3.1 vector-fix validation](docs/PDF-VECTOR-FIX.md).** The original tests accepted full-page raster fallback and did not establish useful vector conversion for the real map. The historical suite had 207 passing tests, including 29 PDF cases which require visible geometry, correct clip/paint behavior, glyph outlines, endpoint snapping and cache upgrades.

Build: BhuSurvey **1.3.0**, version code **13**, .NET SDK 10.0.100, Android workload 36.1.2. Android Studio Pixel 9 Pro emulator, API 36. The app was updated in place; existing application data was not cleared. Local import checks ran with emulator airplane mode enabled.

## Automated engine tests

`dotnet test tests/BhuSurvey.Tests`: **202 passed, 0 failed, 0 skipped**. This includes 24 PDF/import regression cases plus the existing unit, geometry, parser, search, snap, measurement and field-tool tests. Evidence: `artifacts/pdfimport-all-tests.log`.

Verified cases:

- Vector LINE, connected/closed polylines, recognized CIRCLE, Bezier SPLINE, solid HATCH and positioned font-associated TEXT.
- Scanned, mixed and three-page PDFs; 90/180/270-degree rotation; CropBox; transparency and overlapping image/fill/text fallback reports.
- Actual AC1032 binary output, reopening, layer and INSUNITS retention, adjacent raster attachments and image placement.
- Positive targets in mm/cm/m/in/ft; fixed anchor; circles/arcs/blocks/image axes; fitted TEXT alignment points and unchanged rotation/oblique/width factor.
- Known two-paper-inch line becomes 10.5 drawing feet. Vector comparisons use 1e-8 absolute coordinate tolerance; extracted image placement uses 1e-6.
- Content hash deduplication, source preservation, cancellation/restart, invalid/encrypted input errors, redo and matching geometry/metadata undo.
- Filled PDF regions are isolated from ordinary CAD hatch-outline rendering and its snap edges.

Desktop reference rasterization uses Poppler. Tests render generated scenes for visual inspection. Fixtures are synthetic; no private survey file is included in the source package.

## Android workflow checks

| Check | Observed result |
| --- | --- |
| System Files → PDF → Open with BhuSurvey → Just once | Offered in the Android chooser; receives a temporary content-URI grant; conversion starts without selecting the file again |
| Vector reference | Snapped A=(0.5,0.5), B=(2.5,0.5); current distance 2 paper inches; entered 10.5 ft; saved and opened normal workspace |
| Existing Measure tool | Displays **10′ 6″**, 15.909 kadi, dX 10′ 6″, dY 0, angle 0° |
| Reference interruption | Force-stop after A; relaunch restores A and pending input; B and Apply work |
| Conversion interruption | Force-stop with session `Converting`; relaunch processes all **100 pages** and returns `NeedsReference` in the same hash directory |
| Changed source at the same URI | New Open-with request rechecks source bytes and creates the appropriate new content-addressed import |
| Scanned/mixed/cropped/multipage | Opens reference scaling; scanned image retains aspect ratio; all 3 mixed-size pages recorded; cropped page appearance checked |
| Invalid PDF | Error identifies missing PDF cross-reference data; source remains in import history |
| Redo and undo | Redo 10.5 ft → 21 ft; Restore previous restores 10.5 ft, selected units, reference points and factor |
| Raster calibration | Manual reference set to 6 m; DWG IMAGE insertion and U/V axes uniformly transformed; INSUNITS metres |
| Export | SAF Documents folder receives DWG, image attachments, original PDF and JSON; source PDF SHA-256 unchanged |
| Export recovery | Killed background activity while folder picker was open; recreated activity completed export using saved session ID |
| Responsive/theme | Reference controls checked at 426 dp light and 320 dp dark; all required controls remain accessible; existing canvas-background preference retained |
| Existing DWG regression | Final APK restores all **67,608** primitives in the supplied Dumri drawing; ordinary CAD hatch outlines and their snap edges remain intact |
| Existing fonts and layers | Original `krutidev-010-hindi-font-download.ttf` reference resolves to bundled Kruti Dev 010; drawing-layer visibility toggles off and back on |
| Existing DXF search | Exact plot-number search finds the three 42 labels with saved layer visibility, without matching 142 or 42/1 |

Android screenshots and session snapshots accompany the source package under `artifacts/pdfimport-*`. `tools/Verify-PdfDevice.ps1` checks the exported drawings and interrupted/recovered session evidence; `artifacts/pdfimport-device-checks.log` records its results. The UI actions were driven with adb/UIAutomator through the actual app and Android Files; no app-only test hooks or fabricated drawing objects were used.

## Independent DWG check

LibreDWG 0.15 successfully reads the Android-exported vector and raster drawings independently of ACadSharp. The vector LINE starts at (0.5,0.5,0) and ends at (11,0.5,0), with INSUNITS feet. Raster checks compare the original and calibrated IMAGE insertion/U/V vectors against the stored transform and confirm each IMAGEDEF attachment exists. Readback JSON/logs are included with the evidence. LibreDWG is a development tool and is not shipped in the APK.

## Package checks

The final debug APK contains **arm64-v8a and x86_64**, minimum API 26, target API 36. It installs as an update on the emulator. The build completes with **0 warnings and 0 errors**. `scripts/Verify-Package.ps1` checks the APK v2/v3 signature, ZIP 16 KB alignment, all 446 native ELF load-segment alignments and the permissions/SDK audit. Final APK SHA-256: `C1FAA2A30285424142775D1F18E4E3CAF6FF52031BFCB877AB78DAB01B3950D6`. Evidence: `artifacts/pdfimport-package-audit.txt` and `artifacts/pdfimport-regression-checks.log`.

No broad storage permission was added. Existing user-authorized account/store INTERNET, connectivity and optional notification permissions remain. PDF code contains no network client.

## Verification boundaries

A physical Samsung A54 was subsequently tested with the ARM64 Release package; see the section below. No API 26 device, AutoCAD or BricsCAD runtime was available for these final checks. Full-disk exhaustion and every provider failure were not artificially injected; copy/write/provider failures are caught and surfaced. Tests do not establish complete PDF fidelity, arbitrary font fidelity or CAD-product interoperability. See `KNOWN-LIMITATIONS.md`.

## Physical Samsung A54 — 16 December 2026

The final phone delivery is **BhuSurvey-1.3.0-A54-Release.apk**, ARM64, 29,456,857 bytes. SHA-256: `95E8B7223F87302AF9D90DDB132604353F1E1E6D3A716D128AFB47415532C56C`. It was installed over the existing app on **SM-A546E, Android 17/API 37, One UI 9**. The pulled installed APK matches that checksum. App data, drawings and preferences were retained.

The preceding Debug APK installed but crashed in native Mono while importing the real `helmpur56=2.PDF`. Release successfully processed the same preserved source, then passed vector/scanned PDF import, endpoint selection, 10.5-foot geometry calibration, normal measurement, SAF export, independent LibreDWG readback, invalid-PDF Open-with recovery, restart/history persistence, the 67,608-item survey DWG, bundled Kruti Dev association, layer toggles and DXF plot search. No crash entries occurred during the Release test session. The real PDF remains ready for the owner's reference distance; no scale was invented for it.

The existing 202 app/core tests remain applicable; 10 backend tests were additionally run and passed. A short 123-frame survey pan/Fit sample reported 5 ms median, 9 ms 95th percentile and 7 deadline misses. Android UI frame statistics do not capture all background geometry processing and are not an across-drawing performance guarantee.

Full evidence and verification boundaries: [A54-VALIDATION.md](docs/A54-VALIDATION.md), `artifacts/a54-final-checks.log`, `artifacts/a54-package-audit.txt`, `artifacts/a54-server-tests.log` and the synthetic phone-export sample.
