> Historical 1.3.1 report. This local converter was removed in 1.4.0; see [the current feature](PDF-CONVERTER.md). The instructions below do not apply to the current app.

# PDF vector conversion correction — 1.3.1

The previous converter wrote DWG entities but hid them behind a rendered page image whenever ordinary multiple fills or clipping appeared. That produced the raster-only result the user reported. Passing a DWG signature check was insufficient validation.

## Corrected behavior

- A custom PdfPig painting-stream processor handles nested Form XObjects, transforms, crop/clip intersections, fills, strokes and glyphs in source order.
- Vector pages produce visible LINE, LWPOLYLINE, SPLINE, CIRCLE and HATCH geometry. No full-page PNG is generated as a substitute. Android PdfRenderer now supplies only the small source thumbnail.
- Embedded glyph programs become filled CAD outlines. This preserves the visual Hindi glyphs even when PDF character codes have custom/non-Unicode mappings. Original extracted values and font references remain separately on an off `TextData` layer. They are not advertised as reliably searchable text.
- Fill winding and holes are normalized, white knockout fills stay white in light mode, normal transparency is retained, and the renderer preserves painting order. Outlined glyphs do not attract boundary snaps.
- An app marker inside the DWG retains filled-vector rendering when the exported file is reopened without its import session. Ordinary DWG hatch-outline behavior is unchanged.
- Old cached imports rebuild automatically from their saved source PDF. Reference points, active calibration and calibration undo are preserved. A failed/cancelled rebuild leaves existing drawing files usable. The old DWGs are backed up privately; obsolete full-page PNGs are not exported.
- Image-only PDFs are explicitly labeled **IMAGE REFERENCE · NO VECTOR GEOMETRY**. They retain source images; this release does not implement raster tracing or OCR.

## Validation performed on 18 December 2026

Builds: version **1.3.1**, code **14**, Release/non-debug. Both universal and ARM64 builds completed with zero warnings/errors. The ARM64 package passed signature, ZIP 16 KB alignment and all 11 native ELF alignment checks. No broad storage permission was added; optional account/store networking is unchanged and the converter remains local.

Automated suite: **207 passed, 0 failed, 0 skipped**, including **29 PDF cases**. New assertions cover multiple fills inside nested forms, real endpoint snapping, zero raster entities for vector pages, clipping (including empty clips), nonzero fill interiors, late white knockouts, paint-order overlap, embedded glyph outlines, standalone exported-DWG reopening, cache upgrades, calibration undo and cancellation without overwriting output.

The user's real vector map was inspected against a Poppler rendering. It contains no embedded images. Desktop conversion produced:

| Entity | Count |
| --- | ---: |
| HATCH | 6,458 |
| LWPOLYLINE | 9,192 |
| LINE | 2,153 |
| SPLINE | 988 |
| CIRCLE | 23 |
| Retained TEXT | 4,614 |
| IMAGE | **0** |

All 18,814 geometry entities are on visible layers; only the retained text behind outlined glyphs is on the off metadata layer. LibreDWG 0.15 independently reopened the 5.66 MB AC1032 drawing successfully. A real-map endpoint resolved with zero coordinate delta, and a selected native LINE became exactly **10.5 feet** after test calibration. This test does not establish the map's authoritative survey scale.

Android Studio Pixel 9 Pro emulator (API 36): updated in place to Release 1.3.1, imported the actual PDF through the system picker, inspected the complete map and a 6.3× pinch zoom, and placed a reference point on its geometry. Hindi parcel numbers and labels remained sharp. Android still reports a font without an available outline/local typeface for some ordinary text; missing-font warnings remain explicit. The desktop and Android system fonts are not identical, so fallback TEXT/outlines counts can differ.

The nested-form/multiple-fill regression PDF was then imported through the Android picker. Touch selection snapped exactly to A=(0.5,0.5), B=(2.5,0.5), yielding 2 paper inches. Applying **10.5 ft** and using the normal Measure tool displayed **10′ 6″**, **126 in**, dX **126 in**, dY **0 in**, angle **0°**. Evidence: `artifacts/converter-device-measurement.txt`, `converter-measure-final.png`. An older pending import also rebuilt on launch and retained its reference points. No crash was observed in these checks.

**Physical A54 retest is not completed:** the phone was not present in `adb devices` during this revision. The earlier 1.3.0 A54 report is historical, not proof for 1.3.1. No phone data was cleared or uninstalled.

Private map/PDF files and screenshots stay outside the source package. Synthetic fixtures, test logs and measurement screenshots are included.

## Delivery and use

- A54/ARM64: `artifacts/BhuSurvey-1.3.1-ARM64-Release.apk`
- Emulator/universal: `artifacts/BhuSurvey-1.3.1-Universal-Release.apk`
- Source: `artifacts/BhuSurvey-1.3.1-Source.zip`
- Checksums: `artifacts/BhuSurvey-1.3.1-SHA256SUMS.txt`

Install over the previous version. Reopen the original PDF or use **Settings → PDF Imports → Open/Resume**; a previous cached conversion is rebuilt automatically. An old DWG exported before this fix is a separate file and must be exported again from the rebuilt import.

See `PDFIMPORT.md` for build/run commands and `../KNOWN-LIMITATIONS.md` for supported-subset limitations. Raster tracing, shading, complex masks/blends, perfect unembedded-font matching and recovery of the source CAD model's exact numerical precision are not claimed.
