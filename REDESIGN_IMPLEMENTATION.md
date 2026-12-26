# Emerald Field CAD redesign

This is the historical **1.1.0 UI implementation record**. Release 1.2.0 replaces the upcoming-only feature routes with working field tools and optional connected services. See [the current feature mapping](FEATURE_IMPLEMENTATION.md). The original HTML gallery is retained solely as a labelled design archive.

## Authority and scope

The supplied `stitch_bhusurvey_premium_ui_redesign.zip` contains 40 HTML screens and `bhusurvey_design_system.md`, not a PDF. All 40 screens were rendered at the specified 390 × 884 viewport and visually inspected before modifying the application. The original inputs and full-page renders are retained in `../design-reference`.

The user explicitly expanded the intended product to include online/commercial flows, then clarified that the plotting modules and services have not been built and are upcoming. Existing CAD functionality remains live. Future account, catalogue, purchase, report and subdivision screens are labelled as upcoming design previews; they must not collect credentials, invent verification, claim payment success, lock existing tools or pretend a backend exists. Online services are not activated by this UI update.

## Architecture audit

The production application is `src/BhuSurvey.Android`, a native .NET Android Activity split into UI partials. ACadSharp parsing, immutable source metadata, Skia rendering, spatial snapping, physical measurements and calibration remain separate projects/services. `izCAD` and `ReferenceCAD` are unrelated web reference projects and are not modified. No existing Plot Calculator, Part-Wise Plotting, Reports, Find Plot, Bantwara, account or commerce backend was found.

Reusable native components: design tokens, locally bundled display/body/mono fonts, round icon buttons, pill navigation, card/list rows, switches and bottom sheets. The existing SAF/file, recent-library, workspace-restoration and measurement handlers remain the integration points. Future design previews use packaged, offline reference HTML with external scripts/network requests removed, no credential entry, and explicit upcoming state. They are separated from the native live CAD canvas.

## Complete screen map

| Reference | Integration |
|---|---|
| bhusurvey_drawings_hub | Native HomeScreen: real recent drawings, previews, open action, store/account navigation |
| bhusurvey_all_drawings_search | Native library: real filename/format search, availability filters and SAF |
| cad_canvas_floating_dock_collapsed | Native DrawingView, forest header and floating tool dock |
| cad_canvas_floating_dock_expanded_measure | Existing distance/area controller in floating native result card |
| cad_canvas_contextual_loading_layers | Real import stage text and cancellable progress; live layer switches |
| bhusurvey_drawing_tools | Native bottom sheet connected to units, calibration, fonts, settings and properties |
| bhusurvey_settings_preferences | Native persisted canvas, thickness and snap controls |
| bhusurvey_object_snap_options | Existing five supported snap modes; perpendicular explicitly upcoming |
| bhusurvey_drawing_fonts_shx | Live font catalogue/import; retain TTF/OTF support and honest unsupported SHX status |
| bhusurvey_drawing_diagnostics | Real source metadata, geometry/layer counts and warnings |
| bhusurvey_developer_help | Help/reference preview and navigation to capabilities, licences and future screens |
| bhusurvey_field_capabilities | Capabilities preview, with unsupported/new capabilities labelled upcoming |
| bhusurvey_terms_conditions | Reference layout preview; actual local-data behavior documented separately |
| bhusurvey_notifications | Upcoming service preview; no invented live events |
| bhusurvey_push_notification_layout | System-notification concept preview, not a replacement lock screen |
| bhusurvey_onboarding | Optional onboarding design preview; never gates opening a drawing |
| bhusurvey_onboarding_field_preview | Optional field workflow design preview |
| bhusurvey_premium_onboarding | Upcoming service introduction preview |
| bhusurvey_sign_in | Upcoming account form; credential entry/submission disabled |
| bhusurvey_create_account | Upcoming account form; credential entry/submission disabled |
| bhusurvey_reset_password | Upcoming recovery form; no email/code sent |
| bhusurvey_verify_code | Upcoming recovery preview; no false verification |
| bhusurvey_user_account_usage | Upcoming account/usage design preview; illustrative data identified |
| bhusurvey_field_pro_plans | Upcoming plan comparison; no checkout or feature gating |
| bhusurvey_one_time_offer | Upcoming offer design preview; no active trial or charge |
| bhusurvey_field_pro_unlocked | Future entitlement-state design preview; no entitlement granted |
| mouza_store_home | Upcoming store preview with real navigation between reference screens |
| mouza_store_location_search | Upcoming geography directory preview |
| mouza_store_dumri_kalan | Upcoming village catalogue preview; not linked to the private local DWG |
| mouza_store_maps_catalogue | Upcoming maps catalogue preview |
| mouza_store_resource_product_card | Upcoming product/options preview |
| mouza_store_map_preview_details | Upcoming product inspection preview; illustration is not measured geometry |
| mouza_store_verification_record | Upcoming verification layout; sample claims explicitly identified as illustrative |
| mouza_store_checkout_payment | Upcoming checkout preview; payment inputs/actions disabled |
| mouza_store_download_import | Upcoming download state preview; no simulated live transfer |
| mouza_store_my_downloads | Upcoming resource-library preview; existing local drawings remain in All Drawings |
| mouza_store_report_layouts | Upcoming report-template catalogue |
| mouza_store_report_preview | Upcoming report-layout preview; no report generation/PDF export |
| mouza_store_bantwara_layouts | Upcoming subdivision-template catalogue |
| mouza_store_bantwara_preview | Upcoming subdivision-layout preview; no partition calculation |

## Intentional technical differences

- Drawing contents, names, units, counts, font availability and measurement results come from real files, not the example values in the design.
- Missing fonts are never labelled loaded. The design's SHX and perpendicular snap examples cannot be represented as working capabilities of the current renderer.
- Unavailable future services are explicitly labelled. Their supplied example prices, identities and verification data are design illustrations, not active offers or records.
- Android system bars, keyboard, touch targets, font scaling and scrollable sheets adapt to the device. The light reference palette also receives a coordinated dark system theme.
- Import progress remains indeterminate where the reader does not expose a real percentage.

## Implemented components

`UI/DesignSystem.cs` defines the supplied forest/lime/mint palette and coordinated dark colors. `UI/EmeraldComponents.cs` provides the shared cards, font hierarchy, touch targets, switches, bottom sheets, full-page navigation and pill dock. `UI/MaterialIcons.cs` uses the locally bundled Material Symbols subset. The exact three UI font families and their licences are bundled; CAD font resolution remains separate.

The canvas retains the existing render worker, gesture cache and spatial indexes. The floating measurement card reserves fit space through a camera viewport inset; it does not rescale source coordinates. Source units, reference calibration, full-precision results and font warnings are connected to the original handlers. Narrow screens and enlarged text use compact tab/dock treatments while retaining accessible action names.

`UI/DesignPreviews.cs` lazily creates the upcoming-screen viewer and manages its history. Local HTML/CSS assets are precompiled from all supplied references. JavaScript, network loads, file/content access, credential fields and transaction submission are disabled. Each preview has a permanent native upcoming/illustrative-data banner. Accessibility focus is restricted to the visible surface and returns to the native screen when the preview closes.

## Executed validation

- Both Release variants build with **zero warnings and zero errors**, version **1.1.0 (7)**. Package audits verify signatures, 16 KB ZIP/ELF alignment, API 26+ / target 36, expected architectures and zero requested permissions.
- **120 core tests pass**, including unit formatting/parsing, calibration, metadata, snapping, geometry and area behavior.
- All **40 packaged references** pass browser checks at widths 320, 390 and 600, with local fonts, mapped links, disabled input, no executable markup and **zero external requests**. Light and dark captures were inspected.
- All **30 upcoming screens** also pass an Android gallery-to-preview-to-gallery round trip with no enabled credential/payment inputs. The run returns to live Home with an empty Android crash log.
- Android Studio API 36 emulator checks cover AutoCAD-authored feet/metres/millimetres, snapped distance, area **42** in the correct square unit, source precision and viewport ratio, chaining, Undo, collapse/resume, layers, snap controls, recent-file search and reference calibration to **10′ 6″**.
- Rendered-pixel checks confirm pan, pinch, double-tap fit, hide/show layers and canvas background changes. The 320 dp layout with font scale 1.3 retains readable measurement actions. System dark-theme recreation retains measurements.
- Real SAF import resolves **Kruti Dev 010** in the redesigned font page. The mixed-text drawing visibly retains Hindi, ordinary English/numerals, inline font changes and transformed block text. The source text is not converted to Unicode, and the private font is not bundled.
- The exact final ARM64 APK installs on the emulator bridge and reopens the supplied Dumri drawing with **67,608 supported geometry items** and its imported Kruti Dev 010 association intact. Final crash and renderer-error logs are empty. Its source-file checksum is unchanged.

Detailed evidence and package identities are recorded in `VALIDATION.md`. The physical Samsung A54 has not been connected; emulator results do not establish physical-phone performance or installation success. Online services and the upcoming plotting/report workflows remain future implementation work.
