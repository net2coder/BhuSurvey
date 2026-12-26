# BhuSurvey 1.2.4 — supplied Obsidian & Lime dark theme

Source: `stitch_bhusurvey_premium_ui_redesign-darkMode.zip`, containing 40 HTML screens and `bhusurvey_dark_theme_design_system.md`. The supplied design, rather than the former green-tinted dark palette, defines dark appearance. Light-theme colors and source CAD content remain unchanged.

## Implementation

- `UI/DesignSystem.cs` applies the source colors: background **#0B0D0E**, headers **#131618**, cards/docks/sheets **#171B1E**, raised controls **#1E2327**, hairlines **#2A3035**, text **#F2F5F3**, metadata **#A3ADB2** and lime actions **#8AE85C** with **#0B2E1F** foregrounds. Selected controls use that same foreground/background pair.
- Shared native page, sheet, button, tab, switch, field and navigation components carry the theme through Home, All Drawings, CAD tools, measurements, metadata, fonts, field tools, account and store screens. Existing real handlers and data remain connected.
- Schibsted Grotesk, Reddit Sans and Spline Sans Mono remain the locally bundled UI fonts. CAD fonts, including bundled Kruti Dev 010, remain separate. Font availability uses the supplied success/error colors.
- Android night resources cover native controls, dialogs, system bars and splash background. The source's 16 dp card corners, 24 dp headers, pill controls, subtle hairlines and 220 ms dock reveal are applied without removing the previous spacing/accessibility improvements.
- The CAD sheet and loupe share **#0A0C0E**. Only the existing black-on-dark visibility mapping changes to **#E6ECE8**; source layer/entity colors, geometry, encoding and measurements are untouched. New installations follow the system for the initial canvas appearance. An explicit saved canvas choice still takes precedence.
- File import produces separate real light/dark drawing thumbnails. Old light thumbnails are not inverted or shown as white sheets in dark mode; opening the drawing refreshes the dark preview. Thumbnail rendering restores its renderer settings afterward.
- The optional **Original design references** gallery selects the exact supplied dark variants in dark mode. All 40 are compiled to local HTML/CSS with disabled forms, no executable scripts and no network loads. These are clearly labelled references; live screens still use real drawing/account/catalogue information.

## Screen mapping

| Supplied screens | Live implementation |
| --- | --- |
| Drawings hub; all drawings/search | `UI/HomeScreen.cs` |
| Canvas collapsed; expanded measure; loading/layers | `MainActivity.cs`, `UI/DrawingView.cs`, `UI/MeasurementPanel.cs`, `UI/Panels.cs` |
| Drawing tools; settings; snap options | `UI/Components.cs`, `UI/Panels.cs` |
| Drawing fonts; diagnostics | `UI/FontsPanel.cs`, `UI/Panels.cs`, `UI/DrawingPropertiesPanel.cs` |
| Onboarding; field preview; premium onboarding | `UI/SupportScreens.cs` introduction |
| Help; capabilities; terms/privacy | `UI/SupportScreens.cs` |
| Account; sign in; create account; reset password; verify code | `UI/StoreScreens.cs`; existing email confirmation remains authoritative |
| Notifications; push notification layout | `UI/SupportScreens.cs`; OS notification layout remains Android-owned |
| Pro plans; one-time offer; unlocked | Existing service-backed plans/account/entitlement views; no invented offers or entitlements |
| Store home; geography; village; maps catalogue; resource card; map details | `UI/StoreScreens.cs` service-backed catalogue and details |
| Verification record; checkout; download/import; my downloads | `UI/StoreScreens.cs` real records, orders, verified downloads |
| Report layouts/preview; Bantwara layouts/preview | Store catalogue plus live local Reports, Part-Wise Plotting and Bantwara in `UI/FieldTools.cs` |

No new commercial services are provisioned by this visual update. Unconfigured services retain their working setup flow. The reference's nonexistent Material Symbols `spark` glyph uses an equivalent outlined four-point SVG in that reference only.

## Reproduce and validate

Use `scripts/Build.ps1` and `scripts/Verify-Package.ps1` as documented in README. All compiled reference assets are included in the source archive; rebuilding Android does not require Tailwind or internet access for these assets. `tools/Prepare-DarkDesignAssets.cjs` is a development-only compiler for the original extracted ZIP, using a locally cached Tailwind script; `tools/Test-DarkDesignAssets.cjs` checks all 40 at 320, 390 and 600 px, local fonts, navigation and blocked external requests.

Validation evidence is recorded in `VALIDATION.md` and `artifacts/dark-theme-*`. Physical Samsung A54 rendering/performance cannot be established by emulator checks.
