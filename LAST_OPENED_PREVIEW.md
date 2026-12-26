# Last Opened preview and layout patch

Scope: only `src/BhuSurvey.Android/UI/HomeScreen.cs` changes application behavior. Theme tokens, typefaces, font sizes, icons, shared components, the recent-drawing list, parser, source geometry and workspace camera are unchanged.

- The preview has an 8dp inset and a width-driven image area. It uses uniform fit-center scaling, never center-crop or stretched axes.
- Format and scale badges occupy their own row so they cannot obscure CAD geometry.
- The filename, opened date and file location share a 16dp left inset, with 4dp between labels. The existing arrow has its own 48dp space. Long filenames use middle ellipsis on one line; the complete name remains in the card's accessibility description and drawing options.
- A separate 1200 x 500 featured thumbnail fits the full visible geometry and laid-out text bounds with a 24px margin. Existing 720 x 360 recent-list thumbnails retain their original rendering.
- Light and dark featured caches use the existing canvas colors. Older installations show their existing preview immediately; opening a drawing regenerates its sharper featured preview. Removing a recent entry also removes its featured caches.
- Tap-to-open and long-press drawing options retain their existing handlers.

Validation evidence is in `artifacts/last-opened-*`: release build logs, package audits, the existing test suite, emulator checks and screenshots. The supplied private Dumri DWG is used on the emulator but is not distributed with the source. A generated wide rectangle/circle DXF checks aspect ratio and edge visibility.

Build with `./scripts/Build.ps1 -Configuration Release -Phone` for ARM64 phones or omit `-Phone` for the universal APK. This narrow patch retains the application's existing version metadata and signing identity, and installs over the previous build without clearing app data. Deliverables are named `BhuSurvey-LastOpened-Phone.apk` and `BhuSurvey-LastOpened-Universal.apk` to distinguish them from the earlier 1.2.4 downloads.

Verified on the Android API 36 emulator: phone ARM64 APK and universal APK both install as updates; the private Dumri DWG renders with its complete sheet border; light/dark and 320dp / 130% font layouts were inspected; card open and long-press options pass. The existing 178 tests pass. Both release builds have zero warnings/errors and pass signing/native-library alignment checks. A rendered 5:1 rectangle measures 5.0046:1 on screen; a circle measures 1.0068:1 (one-pixel antialiasing difference), with all edges inside the preview. No crash entries were recorded.
