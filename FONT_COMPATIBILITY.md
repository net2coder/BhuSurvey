# Font compatibility and reader retention — 1.0.2

The viewer preserves source strings and resolves the actual font. It does not convert Kruti Dev to Unicode, rewrite a drawing, download fonts, or follow file paths contained in a drawing. Kruti Dev 010 is ready offline without a first-run import. Import other permitted TTF/OTF files through **⋮ → Drawing fonts → Import font**. The font is copied into app-private storage; its original filename is kept in local preferences. Reopening the app retains the import. Importing while a drawing is open rebuilds its text cache and retains the camera, units, measurements and calibration.

## Supplied drawing inspection

Inspected `E:\E-Napi\Dumri_kalan-55-1.dwg` locally. SHA-256: `8BDCEDA1AE69F9EEA795EBFF08ED05F40E5DDBD668B6A8B5A48F564E1416005C`.

| Text style | Font filename | ACAD XData family | MTEXT definitions |
|---|---|---|---:|
| Standard | krutidev-010-hindi-font-download.ttf | Kruti Dev 010 | 1,924 |
| Annotative | arial.ttf | Arial | 0 |
| PDF ArialMT | arial.ttf | Arial | 32 |
| PDF DevLys-050 | arial.ttf | Arial | 1,918 |
| PDF DevLys-010 | arial.ttf | Arial | 1 |
| PDF Arial-ItalicMT | arial.ttf | Arial | 2 |

The 1,924 `Standard` entities are in model space. The other 1,953 MTEXT definitions are in block `dumri_kalan-55-1`. The drawing's style names containing “DevLys” actually reference Arial; the viewer preserves that association. It does not infer a font from a style's arbitrary name. No inline font overrides, TEXT, ATTRIB, ATTDEF, dimension text instances or MLeader text instances were found in this drawing's text inventory. Separate fixtures exercise those code paths. All 3,877 text references, their decimal entity handles, raw strings and block membership are in the locally generated `artifacts/dumri-font-inventory.json`. Rendered text additionally records transformed axes, height, rotation, attachment and spacing.

The exact requested font was found at `C:\Users\ASUS\AppData\Local\Microsoft\Windows\Fonts\krutidev-010-hindi-font-download.ttf` (57,588 bytes). Its internal family is **Kruti Dev 010**, SHA-256 `AE22159585C7CD0C47F763E12701396A979D9945CC594999056097D7E7AB88E4`. Starting with 1.2.2, the exact binary is bundled as `Assets/KrutiDev010.ttf`, based on the project owner’s express confirmation of permission to include it in the APK. The source distribution retains it as a required build asset with `licenses/KrutiDev010-NOTICE.txt`; that notice does not grant additional third-party rights. The font metadata itself supplies no redistribution-license text.

## Rendering changes

- `DrawingText.RawValue` and original font references remain unchanged. Display runs interpret CAD escapes and scoped MTEXT controls separately. Unescaped braces remain MTEXT control characters as in AutoCAD; escaped braces are rendered as glyphs. This matters for legacy text containing brace code points.
- Filename matching accepts Windows paths, case and punctuation variations; family matching reads ACAD extended data and imported font metadata. Bundled fonts take priority, followed by imported files, then exact device families. Missing Kruti Dev/DevLys fonts produce marked placeholders and a named missing-font report. Ordinary missing fonts produce an explicitly labelled approximate preview.
- Version 1.0.5 inventories all source text/annotation styles for availability, including unused and paper-space styles. SHX/Big Font references are explicitly unsupported and withheld; a similarly named TTF never silently replaces them. See `DRAWING_METADATA.md` for metadata preservation and the repeat glyph proof.
- Skia loads TTF/OTF directly and receives original display code points without Hindi conversion, Unicode normalization or shaping/reordering. Each font/size and glyph run is cached. Import retires the old cache through the existing raster worker.
- Text uses glyph metrics and transformed axes for height, width factor, rotation, oblique angle and mirroring. MTEXT supports font overrides, height/width/tracking/color overrides, underline/overline/strike, paragraph breaks, wrapping, line-spacing factors and attachment. TEXT supports alignment and fit/aligned endpoints. Constant attribute definitions and attribute instances retain their own styles. Dimension display geometry and MLeader text retain their text fonts.
- Advanced MTEXT paragraph/stack commands and columns/vertical writing are reported when unsupported, with raw content retained. MLeader arrowhead/landing/block-content geometry remains incomplete and is reported. No claim of complete AutoCAD layout compatibility is made for those features.

## Reader warnings: independent fix

ACadSharp 3.8.67 (`66e5ca98e93ee7de7a68ef661d64d8acc01a16e7`) recognizes the DWG classes but has no dedicated implementation for `ACDBDETAILVIEWSTYLE` or `ACDBSECTIONVIEWSTYLE`. Its object reader creates unknown non-graphical objects containing common metadata. `CadDocumentBuilder.TryGetCadObject` rejects them by default because `KeepUnknownNonGraphicalObjects` defaults to false. The dictionary builder consequently reports references to existing objects as missing.

Enabling the library's retention option resolves the actual references:

| Dictionary (decimal handle) | Key | Target | Class |
|---|---|---|---|
| ACAD_DETAILVIEWSTYLE (427) | Imperial24 | 428 | ACDBDETAILVIEWSTYLE |
| ACAD_SECTIONVIEWSTYLE (424) | Imperial24 | 426 | ACDBSECTIONVIEWSTYLE |

The scene retains class, C++ class, object handle, owner, dictionary key and available XData. The library does **not** expose these unsupported classes' private binary payload. BhuSurvey does not fabricate layouts or claim lossless reserialization; it leaves the original source bytes untouched and provides no drawing-save/export pipeline. The two genuine unsupported-metadata notices remain visible. The two false missing-entry warnings disappear. Real missing references remain diagnostics and have a regression test. Geometry remains **67,608 items / 4 layers** before and after.

## Reproduce

From the project directory, using the repository's local dotnet executable when appropriate:

```powershell
dotnet test tests/BhuSurvey.Tests
dotnet run --project tools/BhuSurvey.Smoke -- --inspect 'E:\E-Napi\Dumri_kalan-55-1.dwg'
.\tools\Cad-Font-Reference.ps1 -Drawing 'E:\E-Napi\Dumri_kalan-55-1.dwg' -Font 'C:\Users\ASUS\AppData\Local\Microsoft\Windows\Fonts\krutidev-010-hindi-font-download.ttf'
dotnet run --project tools/BhuSurvey.Smoke -- --font-proof 'E:\E-Napi\Dumri_kalan-55-1.dwg' 'C:\Users\ASUS\AppData\Local\Microsoft\Windows\Fonts\krutidev-010-hindi-font-download.ttf'
dotnet run --project tools/BhuSurvey.Smoke -- --text-fixture
.\tools\Device-Fonts.ps1 -Drawing 'E:\E-Napi\Dumri_kalan-55-1.dwg' -Font 'C:\Users\ASUS\AppData\Local\Microsoft\Windows\Fonts\krutidev-010-hindi-font-download.ttf'
```

Private drawings/fonts and local inspection artifacts are excluded from the source archive. Test helpers use adb only on the development computer; the app still requests zero Android permissions.

The AutoCAD 2027 Core Console opened a private copy with this exact font available beside it, regenerated the drawing, and produced `dumri-autocad-detail.png` at 942×534. `cad-camera.txt` records the view center and height. The Skia renderer used the same camera for `dumri-bhusurvey-detail.png`, entity **72EF (29423 decimal)**. The red glyph silhouettes have **94.39% intersection-over-union**, identical vertical bounds (176–333 px), and horizontal edges within **one pixel**. Different antialiasing explains residual edge variation; this single-region comparison is not a claim of pixel identity across every annotation. Android import and persistence are checked separately.

References: [ACadSharp reader configuration](https://github.com/DomCR/ACadSharp/blob/66e5ca98e93ee7de7a68ef661d64d8acc01a16e7/src/ACadSharp/IO/CadReaderConfiguration.cs), [Autodesk text-height semantics](https://help.autodesk.com/cloudhelp/2018/ENU/AutoCAD-LT-MAC/files/GUID-7BC6132F-BF07-4A49-B8A8-4FCB524EB736.htm), [Autodesk missing-font behavior](https://www.autodesk.com/support/technical/article/caas/sfdcarticles/sfdcarticles/Original-font-types-changing-in-AutoCAD.html). The user-provided [Kruti Dev mapping reference](https://github.com/krutidevtool/krutidev-unicode-mapping) was inspected; no converter or mapping table is used by the app.


## Bundled resolution in 1.2.2

Exact Kruti Dev 010 filename aliases (`Kruti Dev 010.ttf`, `Kruti_Dev_010.TTF`, `KrutiDev010.ttf`, `krutidev-010-hindi-font-download.ttf`, `Kruti010.ttf`, `K010.TTF`) resolve against the font’s internal **Kruti Dev 010** family. Lookup accepts CAD Windows paths and case/punctuation variation. An explicit different family, DevLys, Kruti Dev 011, SHX or a style merely *named* Kruti is not silently reassigned. English and inline font scopes keep their existing associations. The Drawing Fonts screen distinguishes Bundled, Imported, Device and missing sources.

Search normalizes digits and whitespace in a separate lookup index. It never changes source strings or performs Hindi transliteration. Native search rows label legacy matches by plot number/layer instead of displaying legacy bytes through a Latin UI font; the actual annotation is rendered with its CAD font on the canvas.
