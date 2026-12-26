# Drawing metadata and measurement units — 1.0.5

Imports now distinguish the source drawing, the flattened model-space scene, local measurement choices, camera/display settings, and paper-space/plot settings. The source file is opened read-only and is never saved or rewritten. Fit and pinch gestures change only the camera. Block transforms are applied once as stored; INSUNITS does not introduce another block rescaling step.

## Automatic units

An explicit, supported INSUNITS value selects the initial conversion automatically. All 24 physical INSUNITS codes are mapped, including the separate US survey definitions. Feet, metres and millimetres are not inferred from apparent geometry size. MEASUREMENT selects the imperial/metric pattern convention; DIMLFAC, DIMSCALE, viewport ratios, plot scales and geolocation transforms are never used as the drawing unit.

Missing, unitless, malformed, duplicate or unsupported INSUNITS requires confirmation. Conflicting nonzero model-space block units, or an inch-based engineering/architectural LUNITS display paired with a different physical INSUNITS unit, also require confirmation. Child-block units may differ legitimately and do not make the entire drawing ambiguous. This is a metadata consistency check, not an attempt to deduce a real-world scale from annotation strings.

The units sheet has no selected radio button for an unconfirmed drawing. **View only** permits navigation but leaves the header at **UNITS?**. Measure and Reference scale ask for confirmation before displaying physical results. Kadi remains an explicit preset (7.92 inches); it is no longer silently assigned to unspecified files.

Confirmed per-file choices and calibration survive updates, renames and identical copies through the existing content fingerprint. Earlier releases only wrote unit preferences after an explicit unit/calibration action; existing records are retained and labelled **Saved choice (earlier version)**. The source declaration remains visible even when a saved choice differs. Selecting a unit retains existing calibration; **Reference scale → Reset to 1.0** clears it. Automatic source units have provenance **Source INSUNITS**; explicit overrides are **User confirmed**.

Distance = drawing distance × inches per unit × calibration. Area uses the square of that conversion. Geometry and source precision are never rounded. Feet/inches display still rounds to 1/16 inch, while the details sheet exposes double precision. Measurements are in the drawing's XY plane; this is not a 3D distance or geodesic survey engine.

## Extracted information

`DrawingScene.Source` contains the import snapshot. Existing `TextStyles`, `AnnotationStyles`, `TextReferences`, raw `DrawingText`, dictionaries and diagnostics remain separate.

| Source | Retained information |
|---|---|
| Header | INSUNITS, LUNITS/LUPREC, AUNITS/AUPREC, angle direction/base, insertion bases, extents, UCS axes/origins/names, dimension and global/entity/paper linetype scales, format/version/codepage |
| DXF | Original header values, including additional variables such as CANNOSCALE when actually present; original group values for layouts, viewports, block records, styles, linetypes, layers, UCS, scales and GEODATA |
| Layouts | Associated block, paper units/dimensions, plot numerator/denominator, standard scale, plot flags, margins/origins and exposed layout/UCS fields |
| Viewports | Handle/layout association, paper height, model view height, verified height ratio, annotation scale reference when exposed |
| Annotation | Scale definitions, exposed context objects, owner handles and context dictionary links, annotative extended data, MLeader annotation flag |
| Styles | Dimension style values and text-style references; original font references and raw text/inline formatting remain intact |
| Linetypes/layers | Pattern segments, shape/text/style references, segment scales/offsets, layer settings and per-entity linetype overrides |
| Blocks | Definition units/base point; insertion position, X/Y/Z scales, rotation, normal and array row/column settings |
| Coordinates | Named UCS definitions and available GEODATA, including coordinate-system XML, design/reference points, horizontal/vertical units and scale, north/up vectors and mesh points/faces |

The viewport ratio is **paper height / model view height** (DXF 41 / 45), in paper units per model unit. Plot scale and viewport scale are preserved independently, with no assumption that paper and model units match. Coordinates are not reprojected.

## Presence and limitations

ACadSharp initializes some missing properties with constructor defaults. A streaming ASCII/binary DXF presence scan prevents those defaults from becoming declared source units, precision or metadata. Missing header fields stay absent. Decoded DXF object properties are restricted to group codes present in that record; original group values remain available for inspection. Text entity decoding remains ACadSharp's job, using the drawing codepage; this scan never modifies the stored text.

DWG header fields use ACadSharp's decoder with version checks. Its optional Template section is checked independently through a narrow adapter to the pinned **3.8.67** reader, so a default metric value cannot masquerade as original MEASUREMENT. The adapter is tested on generated DWGs and AutoCAD DWGs; if unavailable after a dependency change it reports metadata unavailable. Pre-2004 DWG Template presence is not verified. Some DWG CANNOSCALE, proprietary/proxy contexts and unsupported object data remain unavailable and are disclosed instead of fabricated.

Paper layouts and plotting metadata are retained but not rendered. The app remains a top-view model-space viewer. Annotation contexts are inspected; this does not add full annotative representation switching. Linetype definitions and scales are retained, while this renderer still uses continuous strokes. Unknown metadata is reported separately from supported geometry. There is no drawing save/export or PDF feature.

## Optional Properties panel and fonts

Open **⋮ → Drawing properties** for source units, active measurement conversion/provenance, precision, viewport ratios, layer/style counts and coordinate availability. Detailed inventories are paged to avoid allocating thousands of native controls. The primary canvas remains uncluttered. Reader diagnostics are accessible inside this panel.

All text and annotation styles are included in font availability, including styles outside rendered model space. TTF and compatible OTF use their own glyphs. Kruti Dev/DevLys retain their legacy character sequence and exact style associations; no Unicode conversion runs during import. Missing ordinary fonts remain visibly labelled approximate previews. Missing legacy fonts and unsupported **SHX/Big Font** references show placeholders. Skia cannot decode SHX: importing a similarly named TTF does not silently satisfy a SHX reference. Import the permitted original TTF/OTF through Drawing fonts. No commercial font was added to the package.

## Reproduction and evidence

```powershell
dotnet test tests/BhuSurvey.Tests
dotnet run --project tools/BhuSurvey.Smoke -- --metadata-fixtures
# Requires an installed/licensed AutoCAD Core Console; operates only on generated fixtures:
./tools/Cad-Metadata-Reference.ps1
dotnet run --project tools/BhuSurvey.Smoke -- --metadata-proof artifacts/metadata-fixtures
./tools/Device-Metadata.ps1
dotnet run --project tools/BhuSurvey.Smoke -- --metadata 'path/to/drawing.dwg'
```

The generated rectangle is 10.5 × 4 drawing units. AutoCAD 2027 reports distance 10.5, area 42 and viewport ratio 0.01 in each saved DWG. BhuSurvey agrees:

| Original units | Physical length (inches) | Physical area (square inches) | Area in original units |
|---|---:|---:|---:|
| Feet | 126 (10′ 6″) | 6048 | 42 ft² |
| Metres | 413.38582677165357 | 65100.1302002604 | 42 m² |
| Millimetres | 0.41338582677165353 | 0.0651001302002604 | 42 mm² |

`metadata-cad-proof.json` includes the independent CAD readings. Unit tests exercise ASCII and binary DXF, DWG, large coordinates, raw precision, absent/duplicate/conflicting metadata, saved overrides, calibration independence, plot and annotation ratios, block transforms, geolocation/context ownership and missing/SHX fonts.

The actual supplied Dumri drawing declares **INSUNITS 1 (inches), LUNITS 3 (engineering), LUPREC 0 and MEASUREMENT 0**. It retains 67,608 primitives, four layers and its Kruti associations. Its three layouts contain no drawing viewport entities. Existing user conversion/calibration remains independent of this declaration. No coordinate system is invented for this drawing.

Additional corpus checks used the [LibreCAD dimension sample](https://github.com/LibreCAD/LibreCAD/blob/5cb41b6868194f20578c61a8eef293ae840d4688/librecad/res/dxf/dim_sample.dxf), authored with libdxfrw (INSUNITS 4, 88 supported primitives), and the [ACadSharp geolocation DWG](https://github.com/DomCR/ACadSharp/blob/66e5ca98e93ee7de7a68ef661d64d8acc01a16e7/samples/geolocation/geoloc.dwg), whose WORLD-LM-CONIC/WGS84 coordinate definition and 12 mesh points are extracted. These external fixtures are development-only and are not bundled in the app or source archive. These checks are not a claim of compatibility with every CAD application or every proprietary object.

The local Kruti font proof was rerun against the unchanged supplied DWG. A repeat comparison with the existing AutoCAD reference region gives 93.81% red-glyph intersection-over-union using RGB thresholds R>150, G<100, B<100; antialiasing differs. The earlier 94.39% comparison used a different mask. This is a one-region reference, supported by the nested/inline/mixed-font regression tests, rather than a claim of pixel identity for every annotation.

Reader API references: [DWG Template decoding](https://github.com/DomCR/ACadSharp/blob/66e5ca98e93ee7de7a68ef661d64d8acc01a16e7/src/ACadSharp/IO/DwgReader.cs), [header definitions](https://github.com/DomCR/ACadSharp/blob/66e5ca98e93ee7de7a68ef661d64d8acc01a16e7/src/ACadSharp/Header/CadHeader.cs), [viewport definitions](https://github.com/DomCR/ACadSharp/blob/66e5ca98e93ee7de7a68ef661d64d8acc01a16e7/src/ACadSharp/Entities/Viewport.cs).
