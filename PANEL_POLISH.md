# BhuSurvey 1.2.3 — information panels and motion

The measurement and font screenshots supplied by the owner guide this refinement. The existing forest/mint/light and forest/lime/dark design, local drawing data and CAD rendering pipeline are retained.

## Visible changes

- Measurement details separate the current segment, chain total, signed dX/dY and angle. Inches use up to three decimal places; angle uses up to two. Feet/inches retain the existing nearest-1/16-inch formatting. **Show full precision** reveals selectable original values. Only strings are rounded; geometry, calibration and stored doubles are unchanged.
- Area details use the same hierarchy and retain **Save plot**, boundary information, reference scale and exact values.
- Drawing Fonts separates each original style into its own card, with distinct style/file labels and readable source or missing-font status. Bundled Kruti Dev 010 remains automatic and offline; imported files and original text encoding are preserved.
- Drawing properties and nested source metadata use the shared page layout. Source values and limitations are retained.
- Sheets have 20 dp horizontal insets, spaced headers, a 48 dp close target, a bounded scrolling body and a fixed Done/action row. Their height is constrained during measurement, avoiding a resize after the first frame.
- Pages have a separate footer surface and additional scroll-end space. Section headings wrap at narrow widths or enlarged font settings; information rows stack instead of squeezing values into narrow columns.

## Motion

- Pages enter with a 24 dp horizontal translation/fade over 280 ms; Back reverses that transition over 180 ms.
- Sheets use a short vertical translation/fade with a decelerating entrance and accelerating exit. Android manages their window animation duration.
- Measurement/loading reveals use a 12 dp vertical translation/fade over 240 ms.
- Cancelled page transitions are completed and detached safely before another navigation starts. Repeated Back is ignored during the short closing transition, and departing controls cannot trigger a second action.
- Android's disabled-animation setting bypasses custom page/reveal animations and sheet window animations. Existing system-bar contrast handling remains in place.

The app adds no animation dependency, networking, permissions or font conversion for these changes.

## Build and verification

```powershell
$env:NUGET_CERT_REVOCATION_MODE='offline'
D:/BhuSurvey/tools/dotnet/dotnet.exe test tests/BhuSurvey.Tests --nologo
./scripts/Build.ps1 -Configuration Release -Phone
./scripts/Verify-Package.ps1 -Apk artifacts/BhuSurvey-Phone-ARM64-Release.apk
./scripts/Build.ps1 -Configuration Release
./scripts/Verify-Package.ps1 -Apk artifacts/BhuSurvey-Release.apk
```

The tests include the supplied screenshot's decimal values, negative-zero suppression, rounding carry and preservation of the measured doubles. Run Android builds sequentially; do not edit project source while a multi-ABI build is running. Device evidence is saved under `artifacts/panel-polish-*`. Physical Samsung A54 testing remains outstanding.
