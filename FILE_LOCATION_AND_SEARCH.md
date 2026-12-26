# File locations, plot search and bundled Hindi fonts — 1.2.2

## Find a drawing

Open uses Android's system picker and starts from the last successfully granted
document location where the provider supports it. It reads the file's signature
to distinguish DWG, text DXF and binary DXF. A provider's numeric name, missing
extension or wrong extension does not determine which parser runs. The corrected
name is used inside BhuSurvey; the source file is never renamed or modified.

Home and All Drawings show the saved location. Library search accepts filenames,
formats, folders and document links. Drawing options show a selectable full
location and **Copy file location**. A document provider without a local path is
identified by its authority; BhuSurvey does not invent a physical filename.

Paths are identity hints, not storage permissions. Access remains through the
granted content URI. Primary-storage aliases are normalized without changing
filename case, Unicode or literal percent signs. Multiple granted links to the
same location are retained, with persistent readable grants preferred on reopen.
Distinct copies in different folders remain separate, even when their names or
bytes are identical. No storage scanning or broad storage permission is added.

If a drawing has moved or lost access, use **Locate drawing**. The selected file
must have the same SHA-256 content fingerprint before its previous workspace is
reconnected. Successful reconnection preserves the recent record ID, camera,
measurements and layer state. A different file opens separately and keeps the
old recent entry. If the original drawing's contents changed, its old geometric
workspace is deliberately not applied to the changed file.

## Search inside a DWG / DXF

Use the search icon at the upper right of the canvas, **Drawing Tools → Find
plot / khesra**, or the equivalent option under Field Toolkit → Find Plot.

- **Exact number** distinguishes `42`, `142`, `42/1`, `42A` and `42.5`.
- English and Devanagari digits match, as do spaces around subplot separators.
- **Text contains** searches the actual displayed annotation text, including
  stored legacy character sequences. It does not transliterate Hindi.
- MTEXT formatting values are excluded; inline text runs are joined in order.
- TEXT, MTEXT, attributes, constant definitions and flattened nested block
  instances are included where the parser supplies rendered text geometry.
- Hidden layers are excluded by default. Including them shows an explicit
  reveal action; choosing a hidden result reveals its entity and ancestor layers.
- Selecting a result zooms to and outlines its rendered text bounds. Previous
  and Next cycle through matches. Closing search removes the outline.
- Results paginate in groups of 40; matching annotations beyond the first page
  are retained and navigable. Numeric lookup uses an index built with the scene.

Search locates drawing annotations. It does not infer a cadastral boundary,
extract numbers from raster images/outlines, or search unsupported geometry or
paper-space content not rendered by the current model-space viewer. Saved plot
records have their own search on the Find Plot page.

## Kruti Dev 010

The original authorized 57,588-byte font is included in the APK and copied to
private font storage automatically. No font download or initial user import is
needed. Its real internal family must match; a renamed Latin font cannot satisfy
a Kruti reference. Font selection remains per style and inline run. English,
DevLys, other Kruti families and SHX are not reassigned to Kruti Dev 010.

Original text, filenames and family references stay unchanged in the scene.
Digit/whitespace normalization exists only in the search index. See
`FONT_COMPATIBILITY.md` and `licenses/KrutiDev010-NOTICE.txt` for provenance,
authorization and the earlier focused CAD glyph comparison.

## Build and checks

Use `scripts/Build.ps1 -Configuration Release -Phone` for the ARM64 phone APK,
or omit `-Phone` for ARM64+x64. Both use the existing signing identity. Run
`dotnet test tests/BhuSurvey.Tests`, then `scripts/Verify-Package.ps1 -Apk <apk>`.
The normal Android project automatically includes the font asset and notice.

`tools/BhuSurvey.Smoke --search-fixture` writes the synthetic plot-search DXF.
`--search-proof <drawing>` reports index and font-resolution checks.
`tools/Device-LocationSearch.ps1` exercises search, font availability and a moved
synthetic document on the emulator without clearing application data.
