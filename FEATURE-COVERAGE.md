> 1.4.0: the PdfPig importer below is historical. The replacement runs offline using MuPDF/ConvertCAD extraction and scan tracing plus genuine ACadSharp DWG writing. See [current implementation](docs/PDF-CONVERTER.md). Historical fidelity claims below do not describe the new engine.

# PDFIMPORT feature coverage

The December 2026 PDFIMPORT request supersedes the earlier exclusion of PDF import. PDF processing is local; it does not use the optional account/store service.

## Pipeline

`ACTION_VIEW / SAF → private source copy → PdfPig → ACadSharp document → verified DWG → existing scene/Skia canvas → two-point geometry scaling → verified calibrated DWG → normal workspace`

The managed engine is `src/BhuSurvey.PdfImport`. PdfPig 0.1.16 interprets the painting stream; SkiaSharp normalizes fill/clip boundaries; ACadSharp 3.8.67 writes native CAD entities. Android PdfRenderer supplies only the source thumbnail. No full-page screenshot substitutes for vector conversion. Poppler and LibreDWG are development verification tools only.

## Implemented behavior

| Area | Implementation |
| --- | --- |
| Intake | PDF MIME intent filter, content/file URI handling, SAF, private copy before extraction, 512 MB limit |
| Identity | SHA-256 source identity deduplicates imports across different filenames/providers |
| Pages | All pages, dimensions, rotation, vector/text/image classification; page-numbered layers, left-to-right sections separated by 0.5 paper inch |
| Geometry | Lines, closed/connected polylines, exact quadratic/cubic Bezier splines, recognized four-Bezier circles, solid hatches |
| Text | Embedded glyph outlines as native HATCH boundaries; retained extracted values and original fonts on off TextData layer; positioned TEXT with warnings when outlines are unavailable |
| Scans | Original source image as DWG IMAGE/IMAGEDEF; prominent image-only warning; no OCR or tracing claim |
| Mixed | Embedded PNG/JPEG-compatible images with per-pixel U/V vectors, plus vector/text extraction |
| Composition | Nested forms, vector clipping, nonzero/even-odd fills, normal alpha, paint ordering and white knockouts; unsupported shading/blend/mask effects reported without hiding vector geometry |
| DWG | ACadSharp writes AC1032 binary DWG, reopens it, checks entity count, units and local raster references before replacing the final file |
| Reference | Existing world-coordinate canvas, snap/loupe/crosshair, selectable A/B, positive numeric target, mm/cm/m/in/ft, factor preview |
| Transformation | Uniform geometry transform around A; IMAGE axes are scaled as direction vectors; source PDF and unscaled DWG stay intact |
| Workspace | Final DWG uses selected INSUNITS and ordinary unit conversion; existing measurement-only calibration is a separate tool |
| Persistence | Private source PDF, thumbnail, unscaled/scaled drawings, image attachments, JSON import metadata and loss report |
| History | Settings or Drawing Tools → PDF Imports; resume, view details, redo reference, export DWG with image attachments via SAF folder |
| Rendering | Ordered, culled vector batches; DWG app marker preserves filled outlines when reopened outside import history; ordinary CAD keeps hatch outlines/snaps; glyph outlines excluded from boundary snapping |
| Upgrade | Old cached imports rebuilt from saved PDF; reference points, active and previous calibration retained; old DWGs backed up privately; failed/cancelled rebuild leaves existing output intact |

## Coordinate contract

PDF user-space points are normalized by PdfPig's page transforms and mapped at 72 points per paper inch. Zoom only changes the camera. A reference target is normalized to inches for physical conversion, then expressed in the selected output unit. The resulting numeric coordinate multiplier is `targetInSelectedUnit / originalReferenceLength`. All vertices use `A + factor * (P - A)`; A's numeric CAD coordinate stays fixed. INSUNITS changes to the selected output unit. The final measurement calibration multiplier is normally 1.

PDFIMPORT does not infer a map's real-world scale from its paper size or printed labels. The two-point step is required.

## Engine sources and licensing

- [PdfPig source and documentation](https://github.com/UglyToad/PdfPig/tree/v0.1.16)
- [PdfPig image extraction](https://github.com/UglyToad/PdfPig/wiki/Images)
- [ACadSharp reader/writer documentation](https://github.com/DomCR/ACadSharp/blob/master/docs/api/index.md)
- [ACadSharp IMAGE geometry and boundary requirements](https://github.com/DomCR/ACadSharp/blob/master/src/ACadSharp/Entities/CadWipeoutBase.cs)

See `licenses/PdfPig-Apache-2.0.txt`, `TEST-RESULTS.md` and `KNOWN-LIMITATIONS.md` for the exact delivery evidence and limits.
