# Application audit — 1.9.3 (27)

Completed 1 January 2027; automated/device checks ran on 30 December 2026, with
final exported-PDF inspection on 1 January. This maintenance pass preserves the existing native interface,
CAD geometry, optional measurement settings, offline engine and account/store
model. It does not add a server endpoint or bypass payment entitlements.

## Findings and fixes

| Area | Verified issue | Change |
|---|---|---|
| Compact Distance dock | Starting manual area selection and then switching to Distance could leave Finish disabled. | Finish eligibility follows the active tool. Reproduced on 1.9.2 and verified on the updated APK. |
| Compact result summary | A retained area result made an empty Distance summary do nothing. | The summary checks the active measurement mode before opening details or expanding controls. |
| Measurement precision | Extreme positive units/calibration could underflow real segments to zero during conversion, point placement, movement or removal. | Reject out-of-range operations without changing points, previous scale, segment values or revision. No rounding or geometry simplification is introduced. |
| Unit/calibration persistence | UI preferences changed before the measurement chain accepted a new conversion. Invalid saved scale values could reach startup measurement state. | Validate before persisting; recover invalid stored settings through the existing source-unit/confirmation rules. |
| Saved plot integrity | A JSON `null` library was treated as empty; null/incomplete records and invalid scales could fail later in field screens. | Validate records and allocations before reading or writing. Corrupt originals remain intact and produce a recoverable error, rather than silently losing records. |
| File export | CSV/DWG copies performed provider work on the UI thread. Success could be reported before stream disposal; PDF cleanup also marked completion before stream close. | One background export helper copies, flushes and closes before success; rejects unconfirmed/nonempty destinations and removes an incomplete new document when possible. Picker cancellation clears pending state. |
| Converted preview | Loading a saved converted drawing used the activity lifetime even after leaving its preview. | Use the preview page cancellation token; dispose results that arrive after closing. |
| Plot division | Worker closures read mutable division options and late callbacks could update a closed page. | Snapshot calculation options, link page cancellation and ignore callbacks after that page closes. Existing cancellation remains supported. |
| Font import | Activity cancellation did not propagate through font copy/renderer preparation; memory errors were excluded from the recovery handler. | Cancel outstanding work on activity destruction, report memory failure and guard temporary-file cleanup. |
| Recent drawings | A slower availability check for an older selection could replace a newer selection. | Use the existing drawing-request generation to discard stale results. |
| Regression tooling | Older device scripts assumed the expanded measurement panel and a removed Open toolbar action. CSV checks only clicked Save. | Follow the current compact dock/home flow and verify the actual exported CSV values. |

The previous plot-number visibility and report-icon fixes remain intact. No font,
dependency, native library or asset was removed without reference evidence. The
targeted unused-code analyzer reports no removable candidates in its scope. The
duplicated export implementations were consolidated; there is no UI redesign.

## Automated validation

- **332 application tests pass**, including 11 new numeric-range, corrupt-store
  and saved-settings regressions. The compact dock and numeric-underflow
  failures were reproduced before applying their fixes.
- **10 account/payment service tests pass** against an isolated test database.
  These verify the included service contracts, not a live merchant checkout.
- **32 offline conversion engine tests pass** and TypeScript checking passes.
- Targeted C# analyzers for unused imports/members/parameters pass.
- **14 release-page model tests pass**, including preserving the latest
  downloadable release while a newer source version remains unpublished.
- Real DWGs generated from the vector, scan and multi-page fixtures pass exact
  managed read-back. LibreDWG 0.15 independently decodes all **1,718 entities**
  and **18,244 numeric values**. Its JSON output differs by at most
  **5.11 × 10⁻¹⁵ ft**, within the 10⁻¹² ft comparison tolerance. This verifies
  encoding fidelity to extracted/traced geometry, not the accuracy of a scan
  relative to a real survey or its unknown original scale.

The local 100,000-line desktop smoke benchmark measured 19.33 ms median full
rendering, 1.49 ms median cached panning (one cache rebuild), and 0.0046 ms median
snapping. These are samples from a shared workstation, not before/after speed
improvements or phone performance guarantees. Renderer algorithms and geometry
precision were not changed in this pass.

The API 36 emulator also opened and panned actual 100,000-line and 100,000-circle
DWGs without a recorded crash. Android frame statistics still show **39.13%** and
**32.86%** janky frames respectively (median **36/38 ms**, p95 **69/77 ms**).
The line-drawing memory sample was about **523 MiB PSS**; a snapshot does not
establish a leak or prove its absence. These results do not meet a smooth-60-fps
claim. Physical-device profiling of large drawings remains necessary; no
before/after mobile performance improvement is claimed.

## Evidence and reproduction

The final APK passes the six-profile responsive sweep: 320 dp and 393 dp phones,
phone landscape, 800 dp tablet portrait/landscape, and a 320 dp phone with 150%
system text. Both themes are included. Calculations, settings, scrolling and
back navigation remain reachable, with an empty Android crash buffer. Selected
screenshots were also inspected for clipping and overlap.

Real vector and scanned PDF conversions run in airplane mode. Renaming,
duplicate-name suffixes, Recent Drawings, invalid replacement recovery, preview
reopening and landscape controls pass. The saved DWG copy opens in the app,
ACadSharp and LibreDWG; all 236 model entities and 1,726 checked numeric values
match the extracted vector fixture within the independent reader's tolerance.

The initial stress-cancellation script timed out while acquiring the changing
accessibility tree. Direct inspection found an enabled Cancel button; using it
returned to retry without a saved result. Back cancellation also passes. The
harness now exercises Back without depending on an idle tree or a particular
parent page after activity recreation. Failed harness logs are retained alongside
the recheck evidence; they are not counted as app crashes.

Saved-plot workflows verify equal division (42 ft² → 21/21), a required-area cut
(12 ft² with a 30 ft² remainder), named shares (10/20), local search and CSV export.
The CSV preserves the remainder as `30.000000000000007`, not a rounded replacement.
The new export assertion uses a 10⁻¹² ft² tolerance for this floating-point cut;
the app's stored/exported values are unchanged and every row remains marked
non-approximate. The original overly strict test failure is retained in the log.

The installed app generated and exported the synthetic plot 356 report twice
through Android's document picker. The separate duplicate-name files have
identical SHA-256 hashes and each contains one A4 page (595 × 842 pt). The
exported page was rendered with Poppler and visually inspected: the Hindi form,
50 × 80 ft geometry, 4,000 ft² area, 260 ft perimeter, side lengths and footer
are intact. Report actions remain reachable in landscape and return to the
current drawing. PDF text extraction still has reader-dependent gaps in some
Hindi ligatures, as already documented; visual rendering and numeric values
were verified separately. No printer or external recipient was used.

The remaining screen sweep imported a real TTF into an active drawing and
checked fonts, diagnostics, all five metadata pages, notifications, help,
privacy, invalid service-URL validation, onboarding, library search and file
location-picker cancellation. Large-text settings and the landscape calculator
also remained reachable with three-button navigation and an emulated corner
cutout. Their Android crash buffers are empty. Reachability checks do not
certify live payment, external sharing or printer integrations.

Logs and screenshots are stored locally under `artifacts/app-audit-*` and
`artifacts/app-audit-device/`. Test result files are in each test project's
`TestResults` directory. Only synthetic/public fixtures are used for this audit.
Device scripts address the owned emulator with `adb -e`, preserve app data and
do not send shared files to a recipient.

```powershell
dotnet test tests/BhuSurvey.Tests
dotnet test tests/BhuSurvey.Server.Tests
# From engine/: npm test; npm run typecheck
./scripts/Build.ps1 -Configuration Release -NoRestore
./scripts/Verify-Package.ps1 -Apk artifacts/BhuSurvey-Release.apk
./tools/Device-AppAudit.ps1
./tools/Device-UiAudit.ps1
./tools/Device-AppAuditReport.ps1
./tools/Device-AppAuditScreens.ps1
```

The device harness requires the API 36 emulator and the synthetic fixtures used
by its companion scripts. `Device-AppAudit.ps1 -RegressionOnly` isolates the two
compact-tool failures.

## Acceptance limits

This is a development-signed evaluation build. This pass does not certify every
physical phone, external document provider, printer or third-party CAD reader.
No production service endpoint, merchant credentials or live entitlement purchase
is configured. Exact customer DWGs from the screenshots were not available to
retest; generated fixtures reproduce the reported text-rendering condition.
Exports refuse destinations whose provider cannot confirm that they are empty;
this protects existing files but requires another destination/provider in that
case. Additional provider implementations remain an acceptance-test item.

Raster tracing remains an interpretation of pixels, not survey-grade source
geometry. Unsupported or ambiguous CAD boundaries continue to return explicit
limits rather than guessed measurements. Existing scan, font and geometry
limitations are documented in [KNOWN-LIMITATIONS](../KNOWN-LIMITATIONS.md).
