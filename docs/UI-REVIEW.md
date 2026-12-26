# BhuSurvey 1.5.0 UI and workflow review

This revision preserves the native Android interface, forest/lime palettes, bundled typefaces, local CAD engine and existing storage locations. It changes shared presentation and navigation behavior. It does not deploy an online service or introduce paid access to offline tools.

## Implementation findings and fixes

| Finding | Implemented correction |
| --- | --- |
| Keyboard and display cutouts were absent from the activity's inset calculation | Combine system-bar, cutout and IME insets, enable resize behavior, and dismiss the currently focused editor's keyboard when leaving a page |
| Fixed-height text buttons could clip enlarged labels | Text buttons wrap and grow above a 48 dp minimum; small icon controls and switches have at least 48 dp touch dimensions |
| Selectable read-only values inherited action-sized minimum heights | Keep text selection available without forcing paragraph/value rows to button height |
| Forms, home content and navigation stretched across tablet windows | Bound form and navigation widths; home uses two columns and the toolkit uses a two-column grid when space permits |
| Measurement controls could cover most of a short drawing window | Place controls beside the canvas in wide/short windows; constrain and scroll the control region on narrow windows |
| Fit could place drawing labels beneath the snap/search overlays in short windows | Reserve the top overlay region when fitting drawing bounds |
| Sheets could leave their actions outside short windows | Scroll the complete custom sheet, including its actions; remeasure dialog width on rotation using current window metrics |
| Fixed-height converter previews could occupy the whole landscape scroll viewport | Bound PDF and CAD preview height to both the window and the actual scroll viewport, leaving space to scroll outside the pan/zoom canvas |
| Rejecting a new PDF left the previous preview visible without explaining which file remained selected | Explicitly report that the new file was rejected and the previous PDF remains selected |
| The saved-result action captured an old file and was missing after some fresh conversions | Bind the action to the current draft, show it after a verified save, and hide it while processing or after selecting a new PDF |
| Repeated bottom-tab selection stacked duplicate pages | Active-tab selection is idempotent; switching tabs replaces the top-level page stack |
| A successfully opened drawing could remain hidden behind the initiating tool page | Close the old page stack after successful loading, then show the actual viewer |
| Boundary selection stopped after selecting a file or confirming its units | Resume the pending selection after loading/unit confirmation; picker or unit cancellation clears it |
| Late online responses could update pages the user had left | Link service requests and downloads to their owning page's cancellation token; guard callbacks after cancellation |
| Successive configuration changes could replace a pending drawing restore with an empty home state | Preserve the incoming document, camera, points and tool state until the restored renderer is ready |
| Opening Notifications without a configured service immediately redirected elsewhere | Keep the local notification screen visible with an explanatory state and an explicit account/connection action |
| Frozen button descriptions could announce an obsolete label or unit | Text buttons expose their current text; icon-only actions retain explicit descriptions; measurement results announce the current value |
| Settings advertised version 1.2.4 and server-based PDF conversion | Read the installed package version and describe actual offline conversion |

Reflow uses existing view instances and available window measurements. Rotation does not rebuild forms just to change their layout. The canvas continues to use its existing coalescing render worker and original geometry coordinates.

## Review inventory

The source review included every native UI file in `src/BhuSurvey.Android/UI`, activity navigation/lifecycle, manifest and theme resources. The following groups distinguish the live surfaces from the preserved illustrative HTML references.

| Screen / component group | Review scope |
| --- | --- |
| Home, continue-working preview, recents, library/search/filter and file actions | Adaptive content width, two-column home, accessible actions, picker and return navigation |
| CAD canvas, toolbar, layers and snap settings | Portrait/landscape sizing, scrollable controls, layer/snap state, pan/fit and existing renderer |
| Distance, area, manual corners, measurement details and reference scale | Units, action visibility, results, undo/reset/finish, calibration dialog and field-selection handoff |
| Drawing units, fonts/import, diagnostics, properties and metadata subpages | Form/dialog overflow, font scaling, original geometry/font/metadata behavior |
| Field toolkit, calculator, save/edit plot, saved-plot library and Find Plot | Navigation, keyboard access, calculation, record persistence and search |
| Division, named shares, required-area cuts, side selection, allocations and reports | Existing geometry operations, cancellation, result navigation and system export |
| PDF selection, metadata/preview, naming, progress/cancellation, saved preview and notes | Real offline conversion contract, adaptive preview sizing, duplicate-safe storage and viewer return |
| Service setup, catalogue/categories, product/plan details and verification | Shared form/card behavior, explicit empty/error states, request lifetime |
| Sign-in/register, verification/reset/change-password and account/usage | Shared editor/button behavior, navigation and cancellation; service regression tests |
| Checkout, order/payment status, downloads/offline resource and entitlements | Existing real service contracts, cancellation and local file behavior; service regression tests |
| Notifications, help, capabilities, privacy, onboarding, licenses and design gallery | Reachability, return paths, shared scrolling and truthful service availability |
| Original design-reference WebViews | Read-only illustrative assets remain separate from live features; network/script restrictions retained |

## Device configuration matrix

Actual app UI was exercised on the API 36 Android emulator. Size/density overrides emulate different window classes on the same virtual device; they are not six physical devices.

| Configuration | Logical full-display size | Density | Font scale | Theme |
| --- | --- | --- | --- | --- |
| Compact phone | 320 × 568 dp | 480 dpi | 1.0 | Light |
| Standard phone | about 393 × 873 dp | 440 dpi | 1.0 | Light |
| Phone landscape | 952 × 427 dp | 480 dpi | 1.0 | Light |
| Tablet portrait | 800 × 1280 dp | 320 dpi | 1.0 | Light |
| Tablet landscape | 1280 × 800 dp | 320 dpi | 1.0 | Dark |
| Narrow phone, large text | 320 × 710 dp | 480 dpi | 1.5 | Dark |

All six configurations passed active-tab navigation, the actual 126 × 48 inch = 42 ft² calculator flow, settings/snap sheet traversal, and reachable controls. The crash buffer was clear. Keyboard and rotation screenshots supplement this matrix. The app receives less usable space after safe insets than the display dimensions above.

## Verification and limits

- 191 core/parser/rendering/conversion tests passed.
- 28 JavaScript offline-engine tests passed.
- 10 isolated service tests passed, including account/payment/access behavior.
- Release compilation passed without warnings or errors.
- The actual 42 ft² DWG boundary was selected through Plot Calculator, saved and divided into two 21 ft² parts. A 12 ft² cut retained a 30 ft² remainder; named 1:2 shares produced 10 and 20 ft². The exported CSV was pulled from Android storage and its values inspected. Both saved records were found through search.
- Layers, units, measurement/undo/reset/finish, reference-distance entry/cancellation, fonts, diagnostics, all five metadata subpages, notifications, help, capabilities, privacy, service validation, design inventory, onboarding, library search and locate-picker cancellation were exercised on the emulator.
- A real measurement and its open drawing survived successive size/density/theme changes to tablet dark mode and back to phone light mode after fixing pending restoration.
- Airplane-mode PDF checks passed: a two-page vector PDF produced 200 editable entities, a scan produced 1,190 traced entities, renaming and duplicate suffixes worked, Recent Drawings updated, and the saved DWG opened in the existing viewer. Cancelling actual 100-page scan processing returned to retry; a malformed PDF failed without a success result; the last valid selection survived restart/theme change.
- The final release build also passed invalid-replacement messaging, hiding the old saved-result action, reopening a fresh result after Back, landscape preview/notes/Fit, and Open Drawing. These checks used a real two-page conversion in airplane mode.
- Save a DWG copy exported a genuine `AC1015` file through Android's picker. The exported bytes were pulled back and parsed as 200 CAD model entities (382 renderer primitives after curve/polyline expansion); the original app-owned file still opened. The final Android crash buffer was empty.
- Eight representative light/dark foreground-background pairs measured 5.60:1 or higher, including secondary text, actions and errors. This is a palette check, not a substitute for screen-reader/device accessibility testing.
- Synthetic 100,000-line and 100,000-circle DWGs loaded, panned repeatedly and fitted without an Android crash. Enlarged-text settings remained usable; a landscape calculation completed with both corner-cutout emulation and three-button navigation active.
- Logs and selected synthetic screenshots are saved under `artifacts/ui-audit-*`; repeatable device checks are in `tools/Device-UiAudit.ps1`, `Device-UiFlows.ps1`, `Device-UiScreens.ps1`, `Device-UiRestore.ps1`, `Device-UiConverter.ps1`, `Device-UiConverterLayout.ps1`, `Device-UiExport.ps1` and `Device-UiStress.ps1`.

### Large-drawing performance observations

Android `gfxinfo` and `meminfo` were captured after six scripted pans per public synthetic drawing at 1280 × 2856 pixels. These are diagnostic observations from a host-driven emulator, not physical-device benchmarks or smoothness acceptance thresholds. The line run overlapped host compilation.

| Drawing | Frames / Android-reported jank | Median / 95th-percentile frame | Process PSS after pans |
| --- | --- | --- | --- |
| 100,000 lines | 234 / 24.36% | 32 / 77 ms | 390 MiB |
| 100,000 circles | 279 / 10.04% | 29 / 46 ms | 487 MiB |

The files remain operable, but these results do not establish consistently smooth rendering or low-memory stability on supported phones. Representative ARM64 performance profiling remains a release acceptance item.

Physical phones/tablets, older supported Android releases, TalkBack traversal by a screen-reader user, fold hinges and production merchant/email infrastructure are not certified by these emulator checks. No production endpoint or merchant credentials are configured for live purchase verification. Payment/entitlement test results use the isolated existing service suite, not a real charge. Existing rendering/conversion limitations remain documented in `PDF-CONVERTER.md` and the drawing diagnostics.

The adaptive and inset work follows Android's [view-based adaptive layout guidance](https://developer.android.com/develop/ui/views/layout/responsive-adaptive-design-with-views), [cutout guidance](https://developer.android.com/develop/ui/views/layout/display-cutout), and [keyboard guidance](https://developer.android.com/develop/ui/views/layout/sw-keyboard).
