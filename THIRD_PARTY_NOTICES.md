# Third-party notices

BhuSurvey's name, parcel icon and field-sketch drawing were created for this project. The 1.1.0 interface follows the user's supplied screen designs.

* **ACadSharp 3.8.67**, MIT — https://github.com/DomCR/ACadSharp . See `licenses/ACadSharp-MIT.txt`.
* **ConvertCAD adaptation**, AGPL-3.0-only — https://github.com/abdelhaouari-AE/ConvertCAD . See `licenses/ConvertCAD-AGPL-3.0.txt` and `engine/NOTICE.md` for the pinned revision and source obligations.
* **MuPDF 1.28.6**, AGPL-3.0-or-later — https://github.com/ArtifexSoftware/mupdf . Official local WebAssembly build; matching full source is included in `engine/third_party/mupdf`. See `licenses/MuPDF-AGPL-3.0.txt`.
* **@tarikjabiri/dxf 2.10.1**, MIT — https://github.com/dxfjs/writer . Intermediate CAD interchange writer; see `licenses/DxfWriter-MIT.txt`. ACadSharp writes the final binary DWG. Android PdfRenderer supplies only the source preview. PdfPig is retired and is not bundled.
* **NetTopologySuite 2.6.0**, BSD 3-Clause — https://github.com/NetTopologySuite/NetTopologySuite . See `licenses/NetTopologySuite.txt`. Used for validated polygon clipping and subdivision.
* **ASP.NET Core Identity / Entity Framework Core SQLite 10.0.16**, MIT — https://github.com/dotnet/aspnetcore and https://github.com/dotnet/efcore . Server only; see the .NET notices and restored NuGet metadata.
* **MailKit 4.18.2 / MimeKit**, MIT — https://github.com/jstedfast/MailKit and https://github.com/jstedfast/MimeKit . Server only; see `licenses/MailKit-MIT.txt` and `licenses/MimeKit-MIT.txt`.
* **BouncyCastle.Cryptography 2.7.0**, MIT — https://github.com/bcgit/bc-csharp . Server transitive dependency; see `licenses/BouncyCastle-MIT.txt`.
* **SkiaSharp / SkiaSharp.Views / native assets 3.119.4**, MIT wrapper with native Skia third-party notices — https://github.com/mono/SkiaSharp . See `licenses/SkiaSharp-MIT.txt` and `licenses/Skia-Native-Notices.txt`.
* **SkiaSharp.HarfBuzz 3.119.4 / HarfBuzzSharp 8.3.1.5**, MIT wrappers; native HarfBuzz under its Old MIT license — https://github.com/mono/SkiaSharp and https://github.com/harfbuzz/harfbuzz . Used only to shape report text. See `licenses/SkiaSharp-MIT.txt` and `licenses/HarfBuzz-NOTICES.txt`.
* **Noto Sans Devanagari**, SIL Open Font License 1.1 — https://github.com/google/fonts/tree/main/ofl/notosansdevanagari . Bundled for Unicode Hindi report forms; existing CAD font choices are unchanged. See `licenses/NotoSansDevanagari-OFL.txt`.
* **Barlow and Barlow Condensed**, SIL Open Font License 1.1 — https://github.com/jpt/barlow . See `licenses/Barlow-OFL.txt`; the same notice accompanies the font assets in the Android project.
* **Schibsted Grotesk**, SIL Open Font License 1.1 — https://github.com/schibsted/schibsted-grotesk . See `licenses/schibstedgrotesk-OFL.txt`.
* **Reddit Sans**, SIL Open Font License 1.1 — https://github.com/reddit/redditsans . See `licenses/redditsans-OFL.txt`.
* **Spline Sans Mono**, SIL Open Font License 1.1 — https://github.com/SorkinType/SplineSansMono . See `licenses/splinesansmono-OFL.txt`.
* **Material Symbols**, Apache License 2.0 — https://github.com/google/material-design-icons . The app bundles a glyph subset. See `licenses/MaterialSymbols-Apache.txt`.
* **.NET / .NET for Android runtime**, Microsoft and contributors, MIT and bundled third-party notices — https://github.com/dotnet/android and https://github.com/dotnet/runtime . See `licenses/DotNet-MIT.txt` and `licenses/DotNet-Notices.txt`.
* **xUnit and Microsoft.NET.Test.Sdk** are development/test dependencies only and are not part of the Android application.

NuGet package metadata is authoritative for transitive component versions and license terms. The project restores the packages normally and does not repackage their source repositories.

Kruti Dev 010 is bundled under the user's explicit permission to redistribute the supplied font in this application. That permission does not grant a general redistribution license to unrelated projects. Additional compatible fonts can be imported through Android's document picker. Original drawing text and font associations are retained.
