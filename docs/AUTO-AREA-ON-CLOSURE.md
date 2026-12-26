# Auto Area on Closure

Version 1.6.0 adds an optional Distance Measurement capability at
**Settings → Advanced Settings → Auto Area on Closure**. It is **off by default**
and uses its own persisted preference, `measurement.autoAreaOnClosure`.

## Workflow

- Off: the original segment/chain display remains. No closure tracker,
  topology validation, label-placement work or measurement snap index runs.
- On: measure consecutive points in Distance. The existing snap switch and
  snap-kind filters also control temporary measurement-point/edge targets.
  Return to an earlier point or straight measured edge to close a region.
  No inferred last edge is added to an open path.
- Each valid closed excursion retains a colored fill and inside label.
  Continue along a connector to measure another region. Regions are separate
  measurements, not a union or subtraction of overlapping plots.
- Current segment/chain distance remains visible. The compact summary adds
  the latest area in ft² and its perimeter in ft. Tap the measurement value
  for every region and full-precision values.
- **Measurement details → Edit measurement points** provides original CAD
  X/Y coordinates, Previous/Next point, Apply point and Remove point. Edits
  and Undo recompute dependent regions; Reset clears the session. Moving a
  closure endpoint away from its matching boundary opens that region.
- Disabling immediately clears automatic highlighting/labels but retains the
  distance chain. Re-enabling reconstructs regions from it. Finish retains
  the measurement overlay. Restored points regenerate regions after a
  configuration change or workspace restoration.

## Geometry and performance

Calculations use double CAD coordinates and the existing compensated straight
polygon area verifier. Closure allows four representable coordinate steps at
the endpoint magnitude, independently of pixels, zoom, density or units. It
does not bridge drafting gaps. A screen-radius snap selects an exact target;
screen distance is never used for area/perimeter calculation.

Existing NetTopologySuite validates loops and supplies an interior label
anchor for concave regions. Crossings, self-touching, overlapping/backtracking
edges and degenerate loops are rejected with a message. Previously valid
regions remain. Measured paths are straight segments: a CAD curve beneath the
path does not silently turn its chord into an arc measurement.

Feet/ft² output respects confirmed drawing units and reference calibration
(squared for area). Source coordinates and DWG entities are never modified.
Display rounding does not affect stored calculations. Pan/zoom transforms
world-space overlays without recalculating area. Measurement snap indexes are
cached until the chain changes. No network or server is used.

Labels shrink to fit their verified interior clearance. Narrow/distant regions
may require zooming, or Measurement details, to read the labels comfortably.

## Independence and validation

The new preference does not change Area · Auto, manual area, saved plot
subdivision/highlights, snap preferences, units or entitlements. This checkout
does not contain separate switches named Multi-Plot Area Detection or Show
Subdivided Areas, nor a prior Advanced Settings screen. The new sheet is
reached through existing Settings; unrelated features were not added/relabeled.

See the current `TEST-RESULTS.md` section and `artifacts/closure-*.log` for
geometry, build, package and emulator checks. Device tests use a synthetic
feet-based DXF and the actual native tool in airplane mode; no measurements
are injected into the app.
