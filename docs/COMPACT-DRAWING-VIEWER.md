# Compact drawing viewer — 1.8.0

The existing BhuSurvey colors, fonts, navigation and CAD tools are retained.
The drawing is the primary surface in both light and dark themes.

## Measuring

- Start Measure to show a compact result strip and a small bottom tool dock.
- Distance labels follow their measured segments. The strip shows the current
  segment and cumulative distance. Tap it for dX, dY, angle and full precision.
- Tap the active mode or the ellipsis to expand the existing measurement controls.
  Distance/Area, units, manual boundary entry, reset, cancel and finish remain
  available. The collapse arrow returns to the compact dock without ending the
  measurement. Android Back collapses the expanded controls before ending a tool.
- Undo is available in the compact distance dock. In Multi-Plot mode the same
  position provides Clear All. The close button finishes the active session;
  Cancel in the expanded panel clears its measurement as before.
- Search and Fit remain accessible during compact measurement. Expand the controls
  for Layers, Snap and Open. Long-press Snap opens the existing snap settings.

## Plot annotations

Single automatic plots now show a subtle fill, an interior area label, and lengths
and lettered vertices on straight boundaries when there is enough screen space.
Area values use the selected display unit; straight boundary lengths are in feet.
Distance segments retain the existing feet-and-inches display. Display rounding
does not change stored coordinates or calculations.

Interior placement comes from the existing analytic boundary detector. Hole and
curve clearance are respected. Curved plot areas remain analytic; tessellated
display chords are **not** labeled as actual curve lengths. Dense/short edges and
labels that cannot fit legibly are hidden until sufficient zoom is available.
On-screen edge labels avoid other measurement labels. Existing CAD text is
considered for interior area placement; avoiding every drawing stroke is not
guaranteed.

Multi-Plot Area Detection and Auto Area on Closure remain independent, off by
default. Retained plots keep their established colors and labels. All overlays
are non-destructive and available offline.

## Responsive behavior

Idle and compact measurement docks are capped at 320 dp. Expanded measurement
controls are capped at 360 dp and use a side panel on wide windows; collapsing
restores the full drawing width. Tool targets remain at least 48 dp. Expanded
content can scroll when larger system fonts or a short window require it.
In short landscape windows Search and Fit share a row to free vertical space.

The viewer header uses one filename line to avoid clipping the former secondary
subtitle at larger text scales. Drawing notices retain their dismiss action.
Fit accounts for visible controls and notices without modifying CAD geometry.

Validation and known limits are recorded in [TEST-RESULTS.md](../TEST-RESULTS.md).
The APK remains development-signed; physical-device acceptance is separate from
emulator testing.
