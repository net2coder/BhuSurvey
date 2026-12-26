# Multi-Plot Area Detection

BhuSurvey 1.7.0 adds **Settings → Advanced Settings → Multi-Plot Area Detection**.
It is **off by default**, with its own `measurement.multiPlotAreaDetection`
preference. It enhances **Measure → Area · Auto**.

## Use

- With the option off, only the most recently detected plot is highlighted.
  The original single-plot units, controls and calculation path are preserved.
- Enable it to retain verified plots as you tap additional boundaries. An
  existing single selection is adopted when possible. Areas are labeled inside
  their plots, in **ft² by default**, with a stable color and plot number.
- Tap a measured plot again to deselect it. Other plots keep their colors and
  measurements. Reselecting a plot restores its color within the session.
- **Clear All** replaces the inactive undo/reset icons in the Area · Auto
  measurement panel. It clears the selected plots and their optional result
  cache. No permanent canvas controls are added.
- Tap the measurement value to open precise plot details. Previous/Next plot,
  Remove this plot and the existing Save plot flow are available there. Details
  are paginated so large sessions do not create hundreds of controls at once.
- A failed new pick leaves earlier selections intact and offers the existing
  manual-corner fallback. Resetting manual entry returns to the retained plots.
- Finish/collapse, pan, zoom and switching tools retain the current selections.
  Area highlights are hidden while using unrelated measurement/field modes.
- Disable the option to retain only the latest selected plot and restore the
  original single-plot behavior. Additional selections and caches are released.
  Re-enabling starts from that single plot, not the cleared collection.

## Accuracy and caching

Both modes use the existing automatic boundary detector. Lines, analytic arcs,
circles and supported ellipses keep their original area calculation and exact
containment tests. Display tessellation is never used to calculate plot area or
decide which plot was tapped. Shared edges, concave faces and excluded holes
follow the same verification rules as single-plot measurement. Unsupported,
open or ambiguous geometry still fails conservatively.

Only the enabled option caches successful detections by face identity within a
single detector. Retapping avoids recomputing areas, outlines and label anchors.
Geometry/layer invalidation clears retained results; new drawings get a fresh
detector. Closing the activity releases the session. Compact selection seeds
and colors use the existing workspace persistence; restoration re-detects the
plots against the current drawing instead of trusting old boundary geometry.
The existing file fingerprint guards restoration from a different document.

Full-precision CAD areas remain in doubles. Units and reference calibration are
applied for display, with calibration squared for areas. Multi-plot unit choices
do not overwrite the original single-plot unit choice. DWG/DXF entities are
never modified, and no network service is involved.

## Labels and independent tools

Label anchors are computed once in local coordinates, checked against the true
analytic region, and given an interior clearance that excludes holes. Curve
chord-error margins keep labels inside curved edges. Placement prefers space
away from existing drawing text. The canvas transforms anchors during gestures;
it does not recalculate areas on each frame.

Fill is subtle and translucent. Colors adapt to dark/light canvas contrast.
Labels scale within their clearance and hide below a readable size; zoom in or
use precise details for small/narrow plots. This avoids forcing labels outside
boundaries or over neighboring plots. Dense existing annotations can limit the
available label space; the underlying geometry and measurements are preserved.

**Auto Area on Closure** keeps its independent setting, distance chain, colors
and calculations. Saved plot subdivisions and field tools retain their existing
behavior. This checkout still has no separate toggle named **Show Subdivided
Areas**; this feature does not introduce or change one.

See `TEST-RESULTS.md` and the `multiplot-*` validation artifacts for the completed
test results and device limitations.
