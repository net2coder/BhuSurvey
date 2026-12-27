# Offline Plot Report (PDF)

Version 1.9.0 (24) added a genuine vector PDF report to the CAD Viewer. The first
floating dock button is now **Plot Report (PDF)**, using `picture_as_pdf` with
the existing 48 dp button and dock layout. Home and Drawings Hub navigation,
HTML/CSV reports, measurement settings and entitlements remain available.

Version 1.9.1 (25) follows the user's supplied single-page Hindi survey form:
centered Hindi title/English subtitle, land-record fields, boundary-neighbor
details and measurement summary at left, a proportionate plot diagram at right,
and surveyor/signature space below. Missing personal/land-record information stays
blank. The sample's values and ownership information are not inserted into real
reports. Geometry, scale, calibration and north checks are unchanged.

## Workflow

1. Open the source drawing and confirm its units/calibration.
2. Select a plot with Automatic Area Measurement, finish a closed manual
   boundary, find a plot number, or view a saved plot on its source drawing.
3. Tap the PDF dock button. While measurement controls are active, use
   **Measurement details → Plot Report (PDF)**. Multi-plot details and distance
   closure details also provide a PDF action for their designated region.
4. Use **Report details (optional)** to enter mauza, thana, raiyat/father, report,
   khata/jamabandi, recorded area in decimals, boundary neighbors, and surveyor
   contact details. These apply to this report only; they do not change measured
   areas or become verified source data. Overlong entries are rejected instead of
   silently cutting off names. The signature space stays blank for signing.
5. Preview every generated page, pinch/pan or fit the page, edit the filename,
   and save, share, open externally or print. Generation is cancellable by
   returning to the drawing and runs off the UI thread.

For saved allocations, view the original plot on its drawing and tap inside a
portion. Tapping it again restores the full plot selection. A PDF for an
allocated saved record follows its stored parent links to the original plot.
The selected piece remains in its original CAD position inside that plot.
Reports never combine all retained multi-plot measurements.

## Geometry and measurements

- `AreaDetector` retains its directed analytic edges alongside its existing
  display rings. This does not change boundary detection, snapping or area math.
- `ReportRegion` copies the selection, validates closure, topology and area
  agreement, and calculates area/perimeter using CAD coordinates. Straight
  boundaries use the existing NTS validation. Curves use the existing analytic
  arrangement and conic integrals; ellipse lengths use error-controlled numeric
  integration of analytic speed, never display chords.
- Parent selection uses recorded parents or explicit closed source boundaries.
  Closed rings are considered together to preserve excluded holes. Incompatible
  parents, broken saved lineage, invalid containment and uncertified geometry
  fail with an explanation. Neighboring plots are never unioned to invent a parent.
- Drawing inches-per-unit and calibration are applied once. Reports use ft and
  ft², retain doubles internally and round only printed values. Selected plus
  remaining area is checked against the whole area.
- Up to 16 side lengths fit on the first page. Longer boundaries continue at
  19 rows/page, without truncating measurements or shrinking them beyond
  readability. Ordinary full/partial reports are one page. Dense diagrams limit
  colliding dimension labels, not geometry or the complete dimension list.
- PDF geometry is drawn with Skia paths/conics and embedded text. Report
  generation does not alter source CAD entities or write back to the DWG.
- Noto Sans Devanagari and HarfBuzz provide proper Unicode Hindi shaping.
  Positioned text retains cluster/ActualText data for compatible PDF readers.
  Copying/extracting complex Hindi conjuncts remains reader-dependent even when
  the visible PDF is correct. Existing CAD fonts, text entities and viewer
  typography are unchanged.
- Selected and remaining-area labels occupy their respective regions. Display
  polygons are used only for label placement; all measurements remain analytic.

## Orientation

The PDF never takes the viewer camera as its orientation. Model-space GEODATA
north is used only when its provenance is established, the up vector is +Z,
there is no mesh warp and directions agree. DXF values must actually occur in
the source. Otherwise drawing +Y points up, the arrow is marked **+Y**, and the
report explicitly says that geographic north has not been verified. The diagram
uses a uniform fit; it is not rotated to fill the page. Its printed scale applies
at 100% A4 size, not after printer scaling.

## Local files and resources

Generated PDFs use unique names in the existing app cache. The existing Android
PDF renderer supplies one bounded preview page at a time. Android's document
picker chooses the saved location; no new drawings/storage folder is created.
An export refuses a destination unless it is confirmed empty, so an existing
report is not truncated. Failed new exports attempt to remove their incomplete
document. Share grants are read-only and limited to a single generated file.
The print adapter renders requested pages as PDF rather than printing preview
bitmaps. Native generation finishes before bytes are copied to the printer
stream, so stream failures are handled outside Skia's native callbacks.
Cached share copies expire after two days on subsequent preview cleanup;
Android can also evict cache files. Saved exports are not deleted by this cleanup.

## Limits and validation

- A set of lines does not necessarily encode which enclosed face is a historical
  parent plot. When a partial selection's parent cannot be established, select
  its original saved plot/allocated portion. An ordinary verified automatic face
  is a full plot unless explicit parent evidence establishes a subdivision.
- Existing curved allocations marked approximate are refused for exact PDF
  reports. Old saved curves without analytic edges must be reselected from the
  drawing. General NURBS and uncertified intersecting ellipses retain the existing
  area engine's restrictions. Reports support up to 20,000 analytic sides.
- Plot numbers are taken from the designated saved record or a unique visible
  numeric identifier within the parent. An ambiguous/missing number is reported
  as **अज्ञात** in the diagram, with an empty form field. Reports do not invent
  owners, survey data or north.
- Automated coverage is in `PlotReportTests`: area/perimeter, unit/calibration
  scaling, large coordinates, holes/concavity, curved containment, ellipse
  integration, parent ambiguity/lineage, north provenance, immutable selection,
  cancellation, dense pagination, real vector PDFs and print page ranges.
- Full, partial, curved and concave sample PDFs are rendered with Poppler and
  visually inspected. Native Android results and remaining acceptance work are
  recorded in `TEST-RESULTS.md`; desktop tests alone do not prove every device,
  document provider or printer combination.

To reproduce sample PDFs, set `BHUSURVEY_REPORT_AUDIT` to a local output directory
and run `dotnet test tests/BhuSurvey.Tests --filter FullyQualifiedName~PlotReportTests`.

For the real DWG fixture, run
`dotnet run --project tools/BhuSurvey.Smoke -- --plot-report-proof`.
The existing emulator harness is extended by
`tools/Device-PlotReport.ps1`: run its Setup, Partial, Full and Profiles stages
in that order with the evaluation APK installed on an emulator. It preserves
app data and uses no physical device or share recipient.
