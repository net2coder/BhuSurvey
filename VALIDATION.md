# BhuSurvey validation record

Validation dates: 8–14 December 2026. This record distinguishes executed checks from coverage that still needs a physical device or a broader drawing corpus.

## 1.2.4 supplied Obsidian & Lime dark theme

All **40 supplied dark HTML screens** were captured and visually reviewed against the design-system document. Their compiled offline references pass checks at **320, 390 and 600 px**, with local fonts, disabled forms, mapped navigation and **zero external requests** (`dark-theme-design-compile.log`, `dark-theme-design-tests.log`). The gallery keeps its illustrative-reference label and selects the new dark assets through the local Android WebView asset handler.

The **178-test core/parser/renderer suite passes** (`dark-theme-unit-tests.log`). The existing layer/cache test now verifies the exact new dark paper and unchanged light paper, and identifies antialiased red linework by channel contrast instead of the old background-dependent absolute brightness threshold. No measurement, parser or font-encoding behavior was changed.

The exact ARM64 APK installs as an update on the Android Studio API 36 emulator with saved data retained. **33 native assertions** cover the supplied header/surface/text colors, Home and a newly rendered dark thumbnail, library, measurement/details, layers, snap options, diagnostics/properties, Field Toolkit, calculator, reports, unconfigured service setup, white light-theme chrome, and **320 dp with 1.3 font scale**. The AutoCAD-authored feet fixture still measures **10′ 6″**. The screenshot harness initially assumed every page contained a card; it was corrected to also recognize the specified low/raised surfaces on forms, and the remaining checks passed (`dark-theme-device-tests.log`, `dark-theme-device-tests-continued.log`). These were harness assumptions, not app crashes.

The universal APK installs as an update using native x64. **10 final assertions** cover its ABI, bundled Kruti Dev 010 association, font and plot-search screen colors, local dark-reference WebView loading with credential inputs disabled, short-landscape Done visibility, and no Android crash (`dark-theme-final-checks.log`, `dark-theme-final-crash.log`). Screenshots were visually compared with the supplied references. The emulator is left at its normal 1280×2856 resolution and font scale 1.0 with the new dark theme visible.

The key foreground/background combinations all exceed 4.5:1 contrast; metadata on the raised surface is **6.93:1** and the primary action is **9.67:1** (`dark-theme-contrast.txt`). Both Release builds finish with **zero warnings and errors**, and signature, API/ABI, 16 KB alignment and permission audits pass. No new permission or online dependency was added. Phone APK: **27,539,846 bytes**, SHA-256 `FB86A46B09933150C8C2179BB9F5C000EAD711AE9304978316E7CF5352B01DB3`. Universal APK: **53,771,532 bytes**, SHA-256 `F15FAC21001F70766D2054BD4282C7F98E642D6CDF3C5F727B8B983B22E90768`.

See [dark theme implementation and screen mapping](DARK_THEME.md). Physical A54 installation, appearance and frame timing remain unverified. These checks do not claim production catalogue/payment setup or new SHX support.

## 1.2.3 information panels and transitions

The **178-test core/parser/renderer suite passes** (`panel-polish-tests.log`). Nine additional cases cover readable decimal values from the supplied screenshot, rounding carry, negative-zero suppression and retaining the original measurement doubles. These UI changes do not modify source geometry, calibration, font resolution or online services.

The measurement, font, tools, properties and nested source-metadata screens were visually inspected on the API 36 Android Studio emulator. Checks covered normal 426 dp width, 320 dp width with 1.3 font scale, light and dark themes, scrolling to font availability and full-precision values, fixed action rows, and returning through nested metadata pages. The generated area fixture still reports **2,300.00 kadi² with one excluded hole**, and its **Save plot** action opens the working local plot editor without saving a test record.

The exact final ARM64 APK installs as an update with application data retained. Its final measurement/readout/font-navigation walkthrough passes three assertions (`panel-polish-final-device-tests.log`). The universal APK also installs as an update using the emulator's native x64 ABI. Recorded animation checks and Android's disabled-animation setting are tested separately from the drawing renderer. The initial software-GPU/ARM-translation trace is diagnostic only and is not a phone frame-rate result.

The hardware-accelerated x64 pass verifies page/sheet open/back transitions, disabled animations, the fixed action in a short landscape window, and an empty Android crash log (**four assertions**, `panel-polish-motion-tests.log`). Video frames were visually inspected. During that short screen-recording workload, Android reports a 17 ms median frame time with 11 janky frames out of 39; this does **not** establish a sustained 60 fps result. Timing on the physical A54 remains outstanding. The emulator was restored to 1280×2856, density 480, font scale 1.0 and animation scales 1.

Both Release builds succeed with **zero warnings and errors**. Signature, API/ABI, permission and 16 KB ZIP/ELF alignment checks pass (`panel-polish-package-audit.txt`, `panel-polish-universal-audit.txt`). Phone APK: **27,147,098 bytes**, SHA-256 `B113BD80ACB0B03CE7618C7FF4EC353ED886760A8D9CE2BD5DD7EAA3491C289D`. Universal APK: **53,378,784 bytes**, SHA-256 `B3DC3D8B2C2D02F0E30CD562439CBB58F5439967A86FEDD7F53C30CD5ECB02A7`.

Physical Samsung A54 installation and animation timing remain unverified. See [panel changes and build instructions](PANEL_POLISH.md).

## 1.2.2 file recognition, plot/khesra search and bundled font

The **169-test core/parser/renderer suite passes** (`location-search-tests.log`). New coverage includes Android path aliases, preserving filename case/Unicode/percent signs, old-history duplicate migration, separate copies, URI fallback retention, fingerprint-checked reconnection, content-based DWG/DXF recognition, metadata extraction from an extensionless DXF, exact/subplot/Devanagari-number search, excluding MTEXT formatting values, attributes, nested insert instances, hidden parent layers, pagination and verified Kruti family resolution. No server logic changed in this release.

The supplied **Dumri_kalan-55-1.dwg** imports 67,608 primitives and indexes 1,924 annotations. Exact number 42 returns five matches; desktop lookup took about 1.3 ms in the recorded run (`location-search-desktop.log`). All matching Kruti references resolve to the bundled family. The original source hash remains `8BDCEDA1AE69F9EEA795EBFF08ED05F40E5DDBD668B6A8B5A48F564E1416005C`. The font proof again verifies all 1,924 model-space Standard references without changing raw text (`location-search-font-proof.log`). The prior independent CAD glyph comparison remains documented in `FONT_COMPATIBILITY.md`; it was not repeated against a newly opened CAD application in this patch.

Android Studio's API 36 emulator runs the ARM64 phone package through its native bridge. Device checks cover exact 42 versus 142/42/1, previous/next navigation, explicitly including and revealing a hidden block layer, bundled K010 and inline Kruti references, selectable saved locations, a moved synthetic file, restoring its layer workspace, avoiding duplicate recents, searching by folder and opening an extensionless DXF. See `location-search-device-tests.log` and the continued recovery checks in `location-search-recovery-tests.log`. The harness was corrected to read the layer checkbox's accessibility description and to browse directly to the extensionless fixture: Android's provider search omitted that unindexed filename. These were harness/provider issues, not bypasses of Android document permissions.

The supplied DWG was reopened on the phone build in airplane mode. All five 42 labels were found and navigated, the fonts panel confirmed **Bundled · Kruti Dev 010**, and history retained one entry (`location-search-final-device-tests.log`). Synthetic-fixture screenshots visibly show मेरा नाम from the stored `esjk uke` alongside unchanged English/numerals. Light and dark screens and a 320 dp viewport at 1.3 font scale were inspected. A clipped Previous button found in the compact view now reads Prev while retaining its full accessibility label. Final delivery checks after that label correction are recorded separately in `location-search-delivery-tests.log`.

Both Release variants build with zero warnings/errors and pass APK signing, API/ABI, 16 KB ZIP/native ELF alignment and the existing permission/network-scope audit (`location-search-phone-build.log`, `location-search-universal-build.log`, `location-search-package-audit.txt`, `location-search-universal-audit.txt`). Font provenance and the owner's express bundling authorization are in `licenses/KrutiDev010-NOTICE.txt`. The core file/search/font flows add no network requests or broad storage permission. The private DWG and its screenshots are excluded from the distributable source archive.

Physical Samsung A54 installation and rendering remain unverified; only the emulator was connected. Search locates supported model-space text annotations, not text outlines, raster labels or unrendered paper-space objects. Reconnection requires identical source bytes; changed drawings do not receive stale geometry-dependent workspace state.

## 1.2.1 light-mode refinement

The current release is **1.2.1 (9)**. Light-mode headers, navigation and system surfaces are white, paired with dark foregrounds. Primary actions use forest green with white text; hero cards and selected controls use mint. Home/library, field tools, calculator, plot records, division, reports, store/resource pages, account, notifications and drawing controls share these tokens. The independent canvas background and source drawing colors are preserved. Compact home banners use a chevron to leave room for text at enlarged font sizes.

The initial connected-service emulator walkthrough passes **19 assertions**, including white system chrome, a snapped **10′ 6″** CAD reference, retaining that measurement across dark-theme recreation, 320 dp / 1.3 font scale and an empty crash log. Light and dark screenshots were visually inspected. Store/account data comes from the existing local development server and its fictional catalogue/account; no production service was contacted. See `light-theme-device-tests.log` and `light-theme-*.png`.

The ARM64 Release walkthrough passes **17 assertions**, adding the actual Divide Plot/Bantwara page and the disconnected service-setup screen. It repeats the CAD distance, theme recreation, narrow-screen and crash checks (`light-theme-phone-device-tests.log`). Inspection caught white status icons on a light dimmed backdrop when a floating sheet was open. Light-mode dialogs now draw the subtle backdrop in the activity, avoiding Android's forced white status icons for system dim layers, and explicitly apply matching system-bar appearance. The compact banner no longer overlaps its trailing action.

The **exact final ARM64 phone APK** passes **10 smoke assertions** after the backdrop fix: installed version/ABI, actual status-icon pixel contrast on home/settings/measurement/layers in light mode and home/settings in dark mode, the saved 10′ 6″ measurement after updating, and an empty Android crash log. See `light-theme-final-device-tests.log`, `light-theme-final-*.png` and `light-theme-final-crash.log`. It installs as an update without clearing app data on the Android Studio API 36 emulator's ARM64 bridge. Phone APK: **27,101,751 bytes**, SHA-256 `3ED67151D25360FD23B05C1C0054A03C5974F252BD0FEB562180C9F5F949EB81`.

Both final Release builds complete with **zero warnings/errors**. Their signatures, API/ABI metadata and 16 KB ZIP/ELF alignment pass (`light-theme-phone-package-audit.txt`, `light-theme-package-audit.txt`). They retain the existing signing identity and permissions. Universal ARM64+x64 APK: **53,317,053 bytes**, SHA-256 `2B8FC7D9FB1361B4BDA36CAFC6ED7688FFED35BF6A659C5D1183DA1D5193B735`.

Parser, geometry, font resolution, measurement calculations and backend code are unchanged in this theme patch. The full core/server suites below are historical 1.2.0 results, not new test runs for 1.2.1. Physical Samsung A54 testing remains unverified.

## 1.2.0 field tools and optional services (previous release)

The previous release is **1.2.0 (8)**. See `FEATURE_IMPLEMENTATION.md` for the live feature mapping and `server/README.md` for setup. Both ARM64 and universal Android Release builds succeed with zero compiler warnings/errors. The server publishes successfully as an ASP.NET Core 10 application.

**137 core tests and 10 server tests pass.** Core coverage includes units, metadata, font associations, snapping, area geometry, equal/directional/side-area subdivision, holes, disconnected pieces, large coordinates, explicit curved-edge approximation, persistence and safe HTML/CSV reports. Server tests use isolated SQLite databases and test payment/email adapters. They exercise email verification/reset/revocation, ownership, price/currency checks, captured/refunded payments, idempotent checkout, webhook signatures, missing configuration, bundle membership and expiry. No real payment was taken or external email sent.

The Android feature regression passes **9 checks**: 126 × 48 inches gives 42 ft²; equal division gives 21 + 21 ft²; requested area gives 12 + 30 ft²; the saved remainder divided into named 1:2 shares gives 10 + 20 ft²; parent/child records survive process restart and Find Plot retrieves both; controls remain reachable at 320 dp / 1.3 font scale in dark mode; no Android crash. A separate device run picked the starting side directly on the canvas. HTML and CSV reports were exported through the actual system picker. Logs/screenshots are `features-device-tests.log`, `features-shares-final.png`, `features-side-picker.png`, `features-required-area.png` and `field-report-device.*`.

Local-server device checks exercised registration, development email confirmation, sign-in, free-resource acquisition, checksum-verified download, opening the downloaded DXF, actual plan contents/access and notifications. Notification permission and a forced scheduled fetch produced the real Resource added event. The initial connectivity-permission crash was fixed by declaring ACCESS_NETWORK_STATE; subsequent checks have empty crash logs. The test catalogue contains only the app's original field sketch, not the private Dumri drawing. See `features-service-device-tests.log` and its listed screenshots.

The **exact final ARM64 phone APK** installs and runs on the Android Studio API 36 emulator's native bridge. Seven final smoke checks confirm version 1.2.0, ARM64 execution, supplied DWG opening, snap switch behavior, imported Kruti Dev 010 resolution, **67,608 geometry items**, and retained unsupported-object diagnostics without missing dictionary entries. Hindi is visibly rendered using the imported legacy font. The DWG is unchanged and the font is not redistributed. Evidence: `features-phone-smoke-tests.log`, `features-dumri-final.png`, `features-dumri-fonts-final.png`; final crash and renderer logs are empty.

Both APKs retain the existing signing identity, support API 26+, target API 36, and pass signature/16 KB ZIP and ELF alignment audits. Permissions are exactly INTERNET, ACCESS_NETWORK_STATE and POST_NOTIFICATIONS. No broad storage, ad/analytics/Firebase/billing SDK was added. Phone APK: **27,097,655 bytes**, SHA-256 `AF828D12BBB4B979D0CCF4EB450222C89C7544D76527F070E5EBDCEC5DACFBB8`. Universal APK: **53,317,053 bytes**, SHA-256 `C3F20B83E1EB6C85DF59EE9E58C6514376076AACAA2A8C7BD889650DA3B831B8`.

Production hosting, SMTP delivery, merchant configuration, provider test-mode end-to-end checkout, approved policies/catalogue/prices and physical Samsung A54 checks remain unverified. Bundles are fixed-term purchases with manual renewal; notifications use periodic Android jobs rather than realtime push. Docker configuration is supplied but no Docker image was built. Earlier performance/CAD-reference results below remain historical evidence; this release does not claim a new physical-device benchmark.

## 1.1.0 supplied UI redesign

The historical UI release is **1.1.0 (7)**. See `REDESIGN_IMPLEMENTATION.md` for the complete mapping of the 40 supplied references. Ten live CAD screen references are integrated with native Android controls; thirty future-service references are explicitly labelled upcoming previews. The plotting modules, backend, accounts and commerce are not implemented by this UI release.

The phone and universal Release builds pass with zero compiler warnings/errors. The existing **120 core tests pass**. All **40 packaged HTML references** pass offline browser checks at 320, 390 and 600-pixel widths, with local font loading, valid mapped navigation, disabled credential inputs, no executable markup and zero external requests; both light and dark captures are retained.

The ARM64 phone package installs and runs on the API 36 Android Studio emulator. Real AutoCAD feet/metre/millimetre files retain automatic source units, snapped distances, area 42 in their respective square units, original precision and viewport ratio. Distance chaining, Undo, collapse/resume, layer visibility, snap-option rows, recent-file search, reference calibration to 10′ 6″ and measurement restoration after dark-theme recreation were exercised in the redesigned controls. Logs: `redesign-device-tests.log` and `redesign-panel-tests.log`. The first run exposed a label-only switch hit target; the entire setting row now toggles its switch.

Both APKs retain the existing signing identity, target API 36, support API 26+, and pass APK signature, 16 KB ZIP/ELF alignment and zero-permission audits. No imported Kruti Dev font is redistributed. Physical Samsung A54 installation/performance remains unverified.

The final universal APK also passes rendered-pixel checks for pan, pinch, double-tap fit, layer hide/show restoration and canvas background changes (`redesign-navigation-tests.log`, `redesign-interaction-tests.log`). Real SAF font import resolves Kruti Dev 010; visual inspection confirms Hindi and English in the mixed-text fixture. Compact home, library, measurement, settings and snap layouts were inspected at **320 dp / 1.3 font scale**. The accessibility check uses UIAutomator's compressed tree because its default uncompressed mode deliberately includes accessibility-hidden underlying views; only the visible preview remains in the accessibility tree, and closing restores Home.

All **30 upcoming screens** open through the shipped native gallery, render in Android WebView, expose no enabled credential/payment inputs and close back to the gallery and live Home (`redesign-preview-device-tests.log`, 61 assertions). The Android crash log for this run is empty. Screenshots are retained in `artifacts/redesign-device-previews`. These are design previews with illustrative data, not evidence of functioning account, purchase, download or plotting services.

Three additional navigation checks verify a local Store-to-geography link, Android Back through preview history, and accessibility restoration on close (`redesign-preview-navigation-tests.log`).

The exact final **ARM64 phone APK** installs and runs on the emulator's native bridge as version **1.1.0 (7)** (`redesign-phone-install.log`). Seven final smoke assertions verify its ABI/version, supplied Dumri DWG opening, the actual endpoint switch state, retained Kruti Dev 010 resolution, **67,608 supported geometry items**, and diagnostics that distinguish unsupported objects from resolved dictionary entries (`redesign-phone-smoke-tests.log`). The font assertion scrolls the real catalogue to the Standard style; it does not infer availability from the first visible rows. The supplied DWG checksum remains `8BDCEDA1AE69F9EEA795EBFF08ED05F40E5DDBD668B6A8B5A48F564E1416005C`. Final crash and BhuSurvey renderer-error logs are empty.

Final ARM64 phone APK: **26,642,522 bytes**, SHA-256 `A2E63C707166A94510C672D8ACB12F05A86F0FBE0A1549CC7D94161C4D8DFF6F`. Final ARM64+x64 APK: **52,407,264 bytes**, SHA-256 `308108C43FDBE282F12517C4DADF460AD16BB754BE47F32D84EAE645CFCB06E4`. See `redesign-phone-package-audit.txt` and `redesign-package-audit.txt`.

## 1.0.5 drawing metadata and source units

Release **1.0.5 (6)** introduced the source snapshot documented in `DRAWING_METADATA.md`: DXF presence scan, verified DWG Template extraction, automatic unit selection, explicit ambiguity handling and font support limits.

**120 unit tests pass** (`metadata-unit-tests.log`), including 19 new metadata cases. AutoCAD 2027 independently saved feet, metre and millimetre DWGs and reported their distance, area and viewport ratio. The viewer agrees on all three, including **10′ 6″** for the 10.5-unit feet reference, area **42** in each original square unit, and viewport ratio **0.01** (`metadata-cad-proof.json`). The source geometry remains unchanged at large coordinates and after camera/measurement conversion changes.

**20 emulator metadata checks pass** (`metadata-device-tests.log`): automatic feet/metre/mm imports, snapped distance and area results, original precision/viewport provenance in Properties, no preselected units for unitless/conflicting files, view-only measurement gating, persistent explicit choices, and original metadata retained after an override. The run uses SAF with airplane mode enabled. Final ARM64 package regression results are recorded separately below.

The independent LibreCAD libdxfrw dimension sample reads as millimetres (88 supported primitives). The ACadSharp geolocation sample retains its WORLD-LM-CONIC/WGS84 XML and 12 mesh points. Unsupported/unexposed metadata is identified, and no CRS or physical conversion is inferred from geolocation, plot or annotation settings.

The supplied Dumri DWG declares INSUNITS 1, LUNITS 3, LUPREC 0, MEASUREMENT 0. Its original SHA-256 remains `8BDCEDA1AE69F9EEA795EBFF08ED05F40E5DDBD668B6A8B5A48F564E1416005C`. The local Kruti proof again verifies 67,608 primitives, four layers and 1,924 model-space Standard text references (`metadata-font-proof.log`). The repeat documented red-mask glyph comparison is 93.81% IoU against the existing AutoCAD reference region; the prior 94.39% used a different threshold. No font/text geometry algorithm or encoding conversion was introduced.

A desktop cold import of the 100,000-line DWG, including metadata and snap-index construction, took **3,238 ms** in this run (`metadata-import-profile.json`), with approximately 260 MiB managed memory before collection. This is not a new Android frame-rate or physical-phone benchmark. The existing rendering cache and gesture path remain intact.

The **same 20 metadata checks pass on the exact final ARM64 phone APK** (`metadata-phone-device-tests.log`). It installs as `arm64-v8a`, version 1.0.5 (6), on the Android Studio API 36 emulator through its ARM64 native bridge. The physical Samsung A54 has not been tested.

The final phone APK also passes **15 measurement/UI checks** (`metadata-polish-tests.log`) and **three DWG/font checks** (`metadata-font-tests.log`), for **38 Android workflow assertions** in this release. These cover the 10′ 6″ calibrated reference, distance chain/undo, analytic area and hole subtraction, squared conversion, manual boundaries, layers, theme restoration, separate diagnostics, Kruti Dev family resolution and font persistence after restart. The area test initially encountered a correctly restored manual boundary; the test harness now resets the measurement before its automatic-area section. The first five distance checks and the remaining ten checks all passed on the same final APK. Final Android crash and renderer-error logs are empty (`metadata-final-crash.log`, `metadata-final-renderer.log`).

Both final Release builds complete with zero warnings/errors. Package audits verify v2/v3 signatures, 16 KB ZIP/ELF alignment, the expected ABIs and zero compiled permissions; application sources contain no network/service API references. Final phone APK: **25,819,331 bytes**, SHA-256 `9E82EBDC3A52E1EC4AD83ECF2ED3CAAF791E5C5B6C08CEF1611AEA823C6854AB`. Final universal APK: **51,571,785 bytes**, SHA-256 `77723DFE63159BF62667009B235D1668AEDE3BD5F1B0ADFECEB5112CD9F62743`. See `metadata-phone-install.log`, `metadata-phone-package-audit.txt` and `metadata-package-audit.txt`.

## 1.0.4 home and recent drawings (previous release)

The previous release was **1.0.4 (5)**. It adds a real local launcher with cached drawing previews, recent-file ordering and search, document-URI access retention, workspace restoration and moved/deleted-file recovery. `HOME_SCREEN.md` describes supported behavior and limits.

**101 unit tests pass** (`home-unit-tests.log`): the previous 95 plus six recent-library tests covering identity, ordering, rename metadata, serialization, unavailable state, invalid input, granted local URI aliases and source-independent removal.

**12 home checks pass** (`home-device-tests.log`), covering restart persistence, one-tap measurement restoration, recent ordering and duplicate prevention, search/no-results, deletion from history without deleting the source, unavailable documents, reconnecting identical moved bytes and the 320 dp layout at 1.3 font scale. Light and dark screenshots were visually inspected. The final measurement regression also passes **15 checks** (`home-polish-regression.log`), including the 10' 6" calibrated reference, distance chain, analytic area with a hole, circle area, manual fallback, layers and theme recreation. The last startup fix prevents a saved Home screen from replaying an old Open-with intent on theme recreation; final lifecycle results are recorded in `home-resume-tests.log`.

Both Release variants build with zero warnings/errors. `home-package-audit.txt` and `home-phone-package-audit.txt` record final SHA-256 checksums, APK signatures, 16 KB ZIP/ELF alignment, Android API/ABI metadata, zero compiled permissions and the source networking audit. APKs keep the existing development signing key. The phone build is ARM64 only; the universal build also includes x64. Tests run on the Android Studio Pixel 9 Pro API 36 emulator; ARM64 uses its native bridge. **The physical Samsung A54 is not connected and has not been verified.**

The private Dumri DWG remains unchanged: SHA-256 `8BDCEDA1AE69F9EEA795EBFF08ED05F40E5DDBD668B6A8B5A48F564E1416005C`. Parser/text layout code is unchanged by the launcher. Original font references and legacy encoding remain intact; preview generation uses the existing renderer. No font is newly bundled.

**Six final lifecycle checks pass** (`home-resume-tests.log`) on the exact final phone APK: a cold Open-with content URI, remaining on Home during system-theme recreation, hidden layers after reopening, home scroll restoration, library search, and a single recent entry when the same local file is opened through SAF and MediaStore. The durable picker URI is retained instead of being replaced by the temporary Open-with grant. Provider-private or virtual documents without local path metadata use provider identity.

Final phone APK: **25,790,659 bytes**, SHA-256 `CE5B76278E20A60A26FA48C853829FD128B228D0B0381797CE2EAEB20CB18790`. Final ARM64+x64 APK: **51,518,537 bytes**, SHA-256 `DBCED41BEA2F3C2A58A349878A0419D0324654BF971D36E356FA036E90C99610`. The phone APK was installed as `arm64-v8a`; see `home-phone-install.log`. The device driver waits/retries across Android's launch transition before touching freshly exposed accessibility nodes.

**Three DWG/font checks pass** on the final phone APK (`home-font-tests.log`): optional view-style dictionaries resolve, the supplied drawing uses the imported Kruti Dev 010 family, and the font remains resolved after process restart. This reruns import/resolution; the independent CAD glyph comparison from the font work remains documented in `FONT_COMPATIBILITY.md`. The final Android crash and BhuSurvey renderer-error logs are empty.

## 1.0.3 workspace and area update (previous release)

The previous build was **1.0.3 (4)**. Both Release variants built with zero warnings/errors. Its phone APK was **25,774,275 bytes**, SHA-256 `9343EFCABF6B0FF53F009E829A2857789D36062483FCE570EC8465748A6D5007`; the ARM64+x64 APK was **51,485,769 bytes**, SHA-256 `5867AAF43FF9FC03603001A00A72F931E4BAE76E51B8F858FCE8256CCB4CD918`. Both passed APK v2/v3 signature validation, 16 KB ZIP/ELF alignment, ABI/API checks and the zero-permission/offline-source audit (`ui-package-audit.txt`, `ui-phone-package-audit.txt`). The existing development signing key was retained.

**95 unit tests pass** (`ui-unit-tests.log`): the previous 68 plus 27 area tests. New coverage includes closed polylines, independent edges, intersections, duplicate/partial overlaps, gaps, nested holes, dangling interior branches, inherited hidden layers, exact circle/arc/lens areas, affine ellipses, large coordinates, transformed nested-block bulges, unsupported spline rejection, manual polygon validation, cancellation and squared unit/calibration conversion.

The public `Area-workflow.dxf` fixture returns the expected 2,300, 100, 3,600, `400π`, and 600 square drawing units for its five enclosed probes; the sixth probe is in the deliberately open boundary and correctly fails. On the supplied 67,608-item DWG, desktop arrangement preparation took 3,723 ms; 93 of 345 grid probes yielded verified regions, 61 found no closed boundary and 191 encountered open/ambiguous interior geometry. These counts are query outcomes, not a completeness or accuracy certification of every plot. The broad probe set took 59.9 seconds, including large surrounding frames with many nested regions. An initial selected region on the Android emulator completed in approximately 3.1 seconds including UI polling. Detection remains off the UI thread and offers cancellation.

The **15-check Android workflow** passed (`ui-device-polish.log`): exactly two modes; fresh calibration to 10′ 6″ with 15.909 kadi; a 21′ 0″ chain and undo; active measurement across theme recreation; automatic hole subtraction and squared feet conversion; analytic circle area; rejection of an open boundary; manual fallback yielding 2,400 kadi²; manual result across theme recreation; show/hide all layers; diagnostics present in their sheet and absent from the primary workspace. The final error log for that run is empty.

The exact final **ARM64 phone APK** installed successfully with `primaryCpuAbi=arm64-v8a` on the emulator bridge (`ui-phone-install.log`). All **10 navigation checks** passed on that package (`ui-device-navigation.log`): layer toggles and rendered-pixel restoration, pan, two-pointer pinch, double-tap fit, endpoint OSNAP/loupe and the distance chain. The final package sizes/hashes above identify the tested outputs.

All **three font workflow checks** also passed on the final phone APK (`ui-device-fonts.log`): optional dictionary targets resolve, the imported family is Kruti Dev 010, and import persists after process restart. The mixed-font fixture visibly renders `esjk uke` as मेरा नाम, preserves English/numerals, inline font changes and nested/rotated/oblique text (`ui-text-compatibility.png`). The desktop proof again verified 67,608 primitives, four layers and 1,924 model-space Standard references (`ui-font-proof.log`). The original DWG SHA-256 is unchanged. Final Android crash and renderer logs are empty (`ui-final-crash.log`, `ui-final-renderer.log`).

Visual checks include a 1280×2856 Pixel 9 Pro emulator, both system themes, both canvas backgrounds, and a 320 dp-wide viewport with font scale 1.3. A clipped mode tab found during the narrow-screen audit was corrected by adjusting its internal spacing. The supplied DWG's imported Kruti Dev text remains visible in the viewer; the font parser/resolver/layout pipeline was not rewritten.

Additional executed checks confirmed Android Back closes the measurement panel while retaining the drawing, cancelling a 100k-entity import retains the previous document, and the 2,300 kadi² plot remains measurable against the light canvas. No physical-phone performance claim is inferred from these emulator results.

See [UI_UX_REFINEMENT.md](UI_UX_REFINEMENT.md) for the audit, UI architecture, exact area method and conservative fallback limits. The following sections preserve the prior releases' evidence. Physical Samsung A54 installation/performance remains unverified; emulator ARM64 translation is not equivalent to a physical-device test.

## 1.0.2 font compatibility update

See [FONT_COMPATIBILITY.md](FONT_COMPATIBILITY.md) for the supplied DWG inventory, original font path/hash, independent reader-warning root cause, and AutoCAD comparison. The original DWG hash is unchanged. Both missing dictionary warnings resolve; two genuine unsupported-metadata notices remain. Geometry stays at 67,608 items and four layers.

The updated suite has **68 passing tests**, including raw legacy preservation, scoped fonts, missing-font rejection, nested text, attributes and embedded MTEXT, generated dimension fonts, MLeader text, alignment and an actually missing dictionary target (`artifacts/final-font-tests.log`). The original eight Android workflow assertions and ten navigation assertions passed after the font renderer change (`device-font-regression.log`, `device-font-navigation.log`). The font-specific emulator workflow verifies SAF font import, family resolution and persistence (`device-fonts.log`). Local font files are excluded from both APKs and the source archive.

The mixed-font DXF fixture was also opened in the final universal APK: `esjk uke` visibly renders **मेरा नाम**, English/numerals retain bundled Barlow, an inline Kruti override returns to English afterward, and rotated/oblique/nested text retains its font (`text-compatibility-android.png`, `text-compatibility-fonts.xml`). The supplied DWG was reopened afterward. Final Android crash and renderer-error logs were empty.

AutoCAD 2027 and BhuSurvey's Skia renderer were compared at the same camera on real drawing entity 72EF. Glyph-mask intersection-over-union was 94.39%, with vertical edges equal and horizontal edges within one pixel. Android also rendered the supplied DWG with the imported Kruti Dev font in airplane mode. This is focused compatibility evidence, not exhaustive certification of all CAD typography. Advanced MTEXT commands and complete MLeader geometry remain documented limitations.

The following sections retain the 1.0.1 baseline evidence and historical package sizes. Current 1.0.2 package validation is recorded in `font-package-audit.txt` and `font-phone-package-audit.txt`.

A final ARM64 incremental-package check caught an obsolete ABI-specific `BhuSurvey.Rendering.dll` (16,896 bytes) being copied into the APK instead of the new 41,472-byte assembly. The build script now uses `--runtime android-arm64`, with the correct RID output directory, and clears only generated Release folders in the four native projects before packaging. The rebuilt phone APK passed install, DWG opening, font import and restart persistence on the emulator's ARM64 bridge. The universal package was also rebuilt from fresh outputs. The failed intermediate package is not delivered. Both final packages pass signature, ZIP/ELF alignment and zero-permission audits; the ARM64 bridge test does not substitute for physical A54 verification.

## Build and environment

* .NET SDK 10.0.100; stable Android workload set 10.0.100 / Android pack 36.1.2; JDK 21; Android SDK 36.
* Release APK: `artifacts/BhuSurvey-Release.apk`, package `app.bhusurvey.viewer`, version **1.0.1 (2)**. ARM64 and x64 native libraries; minimum API 26, target API 36.
* Phone APK: `artifacts/BhuSurvey-Phone-ARM64-Release.apk`, ARM64 only, **25,663,618 bytes**, compared with **51,313,672 bytes** for the dual-architecture APK. Both use the same existing signing certificate; updates preserve preferences.
* Release build completed with **zero warnings and zero errors**. See `artifacts/build-release.log`.
* Both APK v2/v3 signatures, 16 KB ZIP alignment, and ELF load-segment alignment were verified. All 22 native libraries in the dual-architecture APK and all 11 in the phone APK pass. See `artifacts/package-audit.txt` and `phone-package-audit.txt`. These are development-key-signed APKs, not distribution-key releases.
* Device execution: Pixel 9 Pro emulator, API 36, 1280 × 2856, density 480. Both SwiftShader and host graphics were checked. The emulator stayed in airplane mode.

## Staged delivery checks

| Stage | Executed validation |
|---|---|
| 1 — Open/render/navigation | Android build and launch; original sample DXF rendered; real DWG/DXF reader round trips; block transforms and zoom focal-point/fit tests. Screenshots: `stage1-welcome.png`, `stage1-drawing.png`. |
| 2 — Layers/background | Android build and run; layer list, hidden geometry, light canvas. Screenshots: `stage2-layers.png`, `stage2-hidden.png`, `stage2-light.png`. |
| 3 — OSNAP | Android build and run; endpoint placement, offset crosshair and loupe visible on device; hidden-layer filtering, semantic snap priorities, pixel tolerance and no fake circle endpoints covered by tests. Screenshot: `stage3-loupe.png`. |
| 4 — Measure | Android build and run; two reference endpoints produce 126 inches, dX 126, dY 0, angle 0; chain and undo tests. Screenshot: `stage4-measure.png`. |
| 5 — Units | Android build and run; default kadi displays 10' 6" and 15.909 kadi. Parser/formatter tests cover accepted syntax, invalid input, negatives, sixteenth-inch carry and 10,000 deterministic round trips. Screenshot: `stage5-measure.png`. |
| 6 — Calibration | Android build and run; deliberately selected Feet, measured the known reference, entered 126 inches and obtained ×0.66 and 10' 6". Repeated calibration/reset and unchanged geometry are covered. Screenshot: `stage6-calibrated.png`. |
| 7 — Performance/settings/polish | Release build/install; spatial/style batches, culling, compact analytic curves and native cached-image gestures; real 100k files; unit/background/calibration persistence; Android system-theme restoration; file-manager Open with; compiled permission/signature audits. |

The final automated suite has **57 passed, zero failed, zero skipped** (`artifacts/final-tests.log`). It includes randomized spatial queries, duplicate bounds, unsupported/truncated DWG messages, nested transforms, all requested entity families, dimension geometry, layers, renderer/cache invalidation, circle/line and ellipse/ellipse intersections, calibration, units and measurements.

## Final Android workflow

`tools/Device-Smoke.ps1` automates the documented emulator size. All eight assertions passed (`artifacts/device-smoke.log`):

1. Reference reads **10' 6" · 15.909 kadi** after calibration.
2. Absolute scale is **0.66** when Feet was intentionally chosen for the kadi sample.
3. Drawing unit survives a force-stop and restart.
4. Calibration survives a force-stop and restart.
5. Canvas background preference survives a restart.
6. Changing the Android system theme recreates the activity and restores the drawing/calibration.
7. Identical drawing bytes retain units through a different document URI.
8. Identical drawing bytes retain calibration through the system picker.

Version 1.0.1 also passed all **10 navigation assertions** in `tools/Device-Navigation.ps1` (`artifacts/device-navigation.log`): Hide all/Show all checkbox states, visible geometry removal and pixel-exact restoration, one-finger pan, double-tap fit, an injected two-pointer pinch, exact fit restoration after pinch, endpoint OSNAP measurement, and a two-segment **21' 0"** chain total. The magnifier and endpoint marker were visually inspected in `check-endpoint-loupe.png`. The final run's Android crash buffer and renderer error log were empty.

The restarted emulator initially lacked the test DXF and opened the system picker's Recent screen. The test harness now provisions its own reference file and navigates to Downloads when needed. This was a test setup failure; the file opened successfully after provisioning.

The final kadi measurement is shown in `artifacts/release-kadi-measure.png`; calibrated state in `release-calibrated.png`; system dark mode in `release-system-dark.png`. The file-manager chooser successfully launched BhuSurvey with a local DXF and its URI grant. SAF loaded real DWG/DXF files; the app rejected invalid/inaccessible inputs with a dialog.

A release-only native callback registration failure appeared after an incremental multi-ABI build. It was reproduced, fixed by explicitly using managed JNI registration, and followed by a clean Release build, cold starts, file-manager launch, another incremental build/install, and the complete workflow above. The failed intermediate APK is not the delivered APK.

## Performance evidence

Desktop CPU Skia, 1080 × 1800 render target, .NET 10, deterministic 100,000-entity drawings:

| Metric | 100k lines | 100k circles |
|---|---:|---:|
| Scene/index creation | 999 ms | 637 ms |
| Skia geometry cache | 106 ms | 261 ms |
| Full redraw median | 16.73 ms | 66.57 ms |
| Cached gesture median (CPU resampling) | 7.71 ms | 5.58 ms |
| Cached gesture p95 (CPU resampling) | 10.26 ms | 9.23 ms |
| Snap query median | 0.0011 ms | 0.0007 ms |
| Managed memory observed by harness | 67 MiB | 157 MiB |

See `artifacts/performance-desktop.json` and `performance-desktop-circles.json`. Measurements include the benchmark process's retained managed objects; they are not total Android RAM. The dense files are real ACadSharp-written DWG and DXF, not a mocked parser result. The benchmark excludes file decoding from its scene-creation measurement.

On 9 December, the original rendering path and the new background-worker path were compared using host graphics (NVIDIA RTX 3050 Laptop GPU) and four 1.2-second pan gestures per drawing:

| Android workload / renderer | Rendered frames | Missed deadlines | Frame-latency median / p95 |
|---|---:|---:|---:|
| 100k lines / previous | 290 | 7 (2.41%) | 22 / 32 ms |
| 100k lines / background worker | 292 | 12 (4.11%) | 21 / 34 ms |
| 100k circles / previous | 269 | 17 (6.32%) | 22 / 57 ms |
| 100k circles / background worker | 291 | 11 (3.78%) | 22 / 32 ms |

The paired reports are `emulator-recheck-performance-before.log` and `emulator-recheck-performance-worker.log`; detailed updated frame reports are `performance-android-final-lines.txt` and `performance-android-final-circles.txt`. The automated driver is `tools/Performance-Device.ps1`. It reopens the reference drawing afterward and verifies 10' 6" / 15.909 kadi again. The curve workload's p95 improved; the line workload was roughly unchanged and its missed-deadline count increased slightly. This is not an across-the-board frame-rate improvement claim. Earlier emulator runs varied considerably with graphics backend and system memory pressure. An earlier line import reached the units dialog by the first 7.5-second observation; a circle import was observed ready by 13.23 seconds. Both are coarse UI observations, not precise decode timings.

In 1.0.1, full-detail redraws, cache refreshes and magnifier rasterization run on one background worker. Pending requests coalesce; stale drawing/style revisions are rejected, and renderer disposal waits for active work. During a gesture, Android transforms an uploaded overscanned image through native view properties; moving beyond its bounds or substantially changing zoom schedules a refresh without rasterizing geometry on the UI thread. The gesture image uses 70% resolution, capped at four million pixels. Text and some small detail are omitted while navigating; curved outlines are simplified in the gesture cache. Layer/background/thickness changes invalidate the cache. Large imports release the no-longer-needed CAD document graph on the import worker before interaction begins. A bounded intersection precompute budget prevents pathological quadratic preprocessing, with a local fallback reported in drawing notes.

These measurements demonstrate working large-file navigation, not a blanket 60 FPS guarantee. Physical Android phones, thermal throttling, very large text/spline-heavy files and long field sessions still need device testing. No physical phone was available in this workspace.

## Offline and package audit

`scripts/Verify-Offline.ps1` inspects the **compiled APK**, not just the source XML. It reports **zero requested Android permissions**, including no INTERNET or broad storage. The C# source scan contains no networking/service API references. APK asset inspection confirms the bundled fonts, sample and license notices. Android backup is disabled; no network/service SDK is referenced by the application projects.

See `artifacts/offline-audit.txt` for the delivered APK SHA-256 and `apk-signature.txt` for signature checks. The APK contains a general .NET/Skia runtime; unused library APIs do not represent app features. There is no user-facing PDF/export/archive support and no calls to remote services.

## Samsung A54 installation status

The user reported **App not installed** on a Samsung A54 running One UI 9.0 with the earlier `BhuSurvey-Release.apk`. That generic message has not established a cause. No physical phone is connected, and the user chose to try the new APK first. The new ARM64 phone package passes signature, ABI, ZIP/ELF alignment and permission audits.

The **exact ARM64 phone APK** was then installed successfully on the Pixel emulator using its ARM64 native bridge (`primaryCpuAbi=arm64-v8a`, `libndk_translation.so`). It launched, opened the sample, and measured **10' 6" / 15.909 kadi**. Its crash buffer was empty. See `phone-apk-emulator-test.log` and `phone-apk-emulator.png`. This validates the delivered phone artifact under emulation, not Samsung firmware or physical-phone performance.

`scripts/Diagnose-Install.ps1` can capture the exact Android installer error on a connected phone without uninstalling the existing app or deleting preferences. Installation on the user's A54 remains unconfirmed.

## Drawing compatibility limits

Real-file smoke checks cover a canonical sample DXF, an AutoCAD 2018 arc DWG, a 2004 polyline DWG, and a mixed 2D DWG. Reader notes exposed unsupported non-graphical view-style records and an unsupported SHAPE entity instead of silently claiming complete fidelity. See `artifacts/parser-smoke-final.jsonl` and its PNGs.

Model-space XY is supported. Paper-space layouts, 3D solids, custom proxies and external reference loading are not rendered. Hatch outlines are rendered, not pattern fills. Complex MText/SHX typography is approximated. Splines and their intersections use a polygonal approximation; general ellipse-pair intersections use a numerical solver. These limits, the 512 MB input cap and deferred dense intersections are also described in the README and/or drawing notes.


