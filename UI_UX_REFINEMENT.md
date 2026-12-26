# UI and measurement refinement — 1.0.3

## Audit and design decisions

The existing application was inspected before editing: native `MainActivity`, `DrawingView`/background raster worker, measurement chain, calibration and units panels, layers/settings/notes dialogs, font import, system-theme resources and the original launcher mark. CAD parsing, text layout and the worker-based gesture renderer were retained.

The prior interface had a large brand header, a separate filename/notes row, a permanent status footer, seven equal text-only toolbar buttons, unstyled overflow glyphs and parser notices shown on opening. Measurement had one chain panel with no automatic or manual area workflow.

The refinement uses graphite surfaces, warm neutral light surfaces and one muted amber accent. Barlow remains the interface family; drawing fonts remain independent. `ThemeTokens`, `CadIcon` and shared components define colors, 24-unit vector strokes, 48 dp touch targets, flat rounded surfaces, selection, disabled states and bottom-aligned dialogs. Android 12+ has an explicit branded launch resource. No new UI dependency was added.

The workspace now has a 56 dp header and five labeled tools: Open, Layers, Measure, Snap and Fit. Units are available in the header. Reference scale, fonts, background and settings are in the overflow sheet. Diagnostics are accessible there without interrupting every import. Missing fonts remain actionable; no errors or raw source text are discarded. The canvas is unobscured by floating action buttons.

Distance and Area [AUTO] are the only primary measurement modes. Reset/undo/cancel/finish are contextual; manual corners are a fallback within Area, not a third mode. Area selection is a direct interior tap, while manual corners, distance and calibration use the offset crosshair, snap index and loupe. Buttons are native siblings of the drawing surface, preventing their touches from placing points. Android Back closes an active tool or cancels import before exiting the workspace.

## Area computation

`AreaDetector` consumes a snapshot of visible flattened scene geometry. A bounding-volume tree finds potentially intersecting edges. Analytic lines and conics are split at intersections; collinear partial overlaps and coincident arcs are split at endpoints and deduplicated. A directed half-edge arrangement orders outgoing tangents and traces positive bounded faces. Non-simple cycles and ambiguous tangencies are withheld. The smallest face containing the tap is selected; disconnected nested faces become excluded holes.

For a line, area uses the translated cross product. For an affine conic arc it uses the exact Green's-theorem integral: half of `cross(center-origin, end-start) + cross(axisX, axisY) * sweep`. Containment uses analytic ray intersections. Curve tessellation is only for the visual highlight. No raster flood fill, screen-pixel area or automatic gap closing is used. Original geometry and text remain unchanged.

Numerical endpoint identity uses `max(1e-9, maxCoordinateMagnitude * 1e-12)` drawing units. This is a floating-point tolerance, not a user-scale gap repair. Spatially unrelated geometry is culled during arrangement construction. Area work runs on a cancellable background task, and the completed arrangement is reused until drawing/layer visibility changes. Results from obsolete requests cannot overwrite a new tool/file. Calibration and display-unit changes reuse the raw area and multiply the linear scale twice.

Manual area connects selected corners with straight segments. The implementation rejects insufficient, repeated, self-crossing, overlapping/backtracking or zero-area boundaries. A positive result requires explicit **Close plot**.

### Conservative limits

- General ellipse/ellipse intersections are withheld because the existing numerical snap solver does not certify their topology. Isolated affine ellipses and line/ellipse intersections are supported.
- Spline display approximations cannot establish a certified area. Unsupported curves near a candidate region cause fallback.
- Open interior edges, ambiguous tangencies and invalid topology cause fallback. Annotations constructed from open lines may therefore require hiding their layer before detection.
- There are limits of 180,000 source edges, four million candidate pairs and 400,000 split edges. Exceeding them gives a retry/manual message, never a partial area result.
- Nested closed contours are treated as excluded holes. The result explicitly reports the excluded hole count; a tap inside a hole selects that enclosed region separately.
- Results describe the drawing's XY geometry and chosen unit/scale. They are not a cadastral or legal certification.
- Compact area display uses 12 significant digits; measurement details expose round-trip double precision. Neither formatted value is reused in calculations.
- Ordinary tool selections survive theme recreation. Automatic highlights over 2,000 outline points are reselected after recreation to keep Android saved state bounded. All original drawing geometry remains loaded from the document.

## Loading and motion

File copying/parsing, font resolution and first-frame rendering have distinct truthful stages with an indeterminate indicator and cancellation. ACadSharp's synchronous read finishes before its cancellation checkpoint; cancellation prevents the resulting document from replacing the current view. The previous canvas stays available while loading. Parse/render exceptions remain visible.

Reveals use a 140 ms opacity change and check Android's `ValueAnimator.AreAnimatorsEnabled()`. Native ripple and dialog motion follow platform settings. No frame-by-frame geometry animation, continuous decorative loop, faux percentage, network request or new permission was introduced.

## Reproduce validation

```powershell
dotnet test tests/BhuSurvey.Tests
dotnet run --project tools/BhuSurvey.Smoke -- --area-fixture
dotnet run --project tools/BhuSurvey.Smoke -- --area-proof artifacts/Area-workflow.dxf
./scripts/Build.ps1 -Configuration Release
./tools/Device-Polish.ps1
./tools/Device-Navigation.ps1
./scripts/Verify-Package.ps1 -Apk artifacts/BhuSurvey-Release.apk
```

The Android script targets the documented Pixel 9 Pro emulator, resets its display/font scale and enables airplane mode. The synthetic fixture has a split rectangle, a nested hole, circle, transformed block and open boundary; it contains no private drawing data. `--area-proof <local-DWG>` can inspect a user's local drawing without bundling it. Evidence and physical-device limitations are recorded in `VALIDATION.md`.
