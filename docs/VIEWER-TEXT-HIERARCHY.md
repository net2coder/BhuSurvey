# Viewer text hierarchy — 1.9.2

The CAD Viewer renders parcel identifiers more quietly and automatic area values
more prominently. Drawing entities, search bounds, snapping, topology, coordinate
precision, unit detection and calibration remain unchanged.

## Plot numbers

Short standalone numeric identifiers, including Unicode digits, subdivision
numbers such as `42/1`, and suffixes such as `655X`, use compact rendering. The
actual glyph height is capped at **10.5 dp**, including inline font sizing and
rotated text. Smaller source labels are reduced proportionally, with a **6 dp**
readability floor. Only labels whose original glyph height is already below
6 dp are omitted at overview scale; compact styling cannot itself make an
otherwise readable number disappear. All original numbers remain searchable.

The original glyphs, font, colors, text center and orientation are retained.
Cached nearby drawing-edge clearance reduces text size where useful but cannot
hide a readable identifier. Its conservative circular guard previously hid
labels near a line even when neighboring plot numbers remained visible. Source
text that is itself placed across a boundary stays anchored to its original
location; the viewer does not relocate it or change the DWG. A reusable
screen-space collision grid suppresses overlapping numeric labels in stable
source order. Non-numeric annotations retain their source rendering. The viewer
policy is separate from the original renderer used for other previews/exports.

DWG text does not always identify parcel-number semantics. Bare numeric TEXT,
MTEXT and attribute entities matching this conservative pattern receive the same
display treatment; numbers embedded in notes or unit-bearing dimension strings
do not. Dense or badly positioned source text may require zooming or the existing
search to inspect individual identifiers.

## Automatic area labels

Area values use **14–20 dp semibold** text, with a separate smaller unit line.
The existing region index is retained for multi-plot/closure measurements. Values
are compactly formatted for the canvas; precise values remain in measurement
details. Display rounding never feeds back into any calculation.

A cached layout checks rectangular label footprints against the displayed plot
boundary, concave notches, holes, visible CAD text and earlier measurement
labels. This replaces the overly restrictive small circle around the old anchor.
Placement favors the plot interior near its center, avoids the original plot
number and can relocate within the visible part of a panned plot. Font size
adapts to available space. If even a readable 14 dp label cannot fit, it remains
hidden until zoomed in; the result remains available in the existing result strip.

Labels follow the CAD-to-screen transform while panning and zooming. Their
background and foreground follow the existing canvas/region colors. Plot fills,
boundaries, floating dock, navigation and tools retain their existing styling.
The same presentation is used by single-plot, multi-plot and distance-closure area
overlays without changing their independent settings or default-off behavior.

## Performance and validation

Plot metadata is prepared once with the renderer. Area placement and text
obstacles are reused until scale, drawing revision or caption changes. Layout
data is released when its measurement or drawing is closed. Navigation caches
include display density in their invalidation key. Area fonts and paints are
reused on the UI thread; geometry rasterization stays on the existing worker.

Regenerate the synthetic binary DWG fixture and desktop benchmark with:

```powershell
dotnet run --project tools/BhuSurvey.Smoke -- --viewer-label-proof
```

This also writes `Boundary-labels.dwg`, with 411 and 421 deliberately near a
boundary and 422 farther from an edge. The regression tests exercise zoom in/out,
rotation, display density, navigation caching and unchanged search results.
`tools/Device-LabelVisibility.ps1` checks the report action and those labels on
phone/tablet emulator profiles after installing the current APK. The Plot Report
button uses the bundled document glyph; the icon-font test verifies every mapped
icon against the actual font to prevent fallback characters on Android.

The fixture's concave plot measures **33,950 ft²** and its neighboring rectangle
**14,000 ft²**. `tools/Device-ViewerLabels.ps1` exercises single/multi measurement,
display configurations, navigation and restoring single-plot mode on an emulator.
See [the validation report](../TEST-RESULTS.md) for results and their limits.
