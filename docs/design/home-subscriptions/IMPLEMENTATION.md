# Supplied screen designs — native implementation

The seven HTML files in this directory are the user's supplied references, extracted without redesigning them. They document the visual direction; the Android app uses native views, not a web wrapper.

| Reference | Native implementation |
|---|---|
| Drawings Hub | Compact open/PDF actions, actual last-opened preview, recent drawings, calculator and boundary/division shortcuts |
| Developer & Help | Supplied portrait, developer identity, website/GitHub/email/share actions, expandable existing help |
| Map Shop | Search and category controls, adaptive resource grid, actual prices and provenance, existing library/download workflow |
| Subscriptions light/dark | Featured Professional plan, Day/Weekly cards, comparison table, restore and verified checkout |
| Subscriptions tablet | Intro/comparison beside the plan column, adapting to font scale and available width |
| Field Pro Unlocked | Real cached entitlement, remaining reports, PDF conversion eligibility and plan-specific map discount |

Schibsted Grotesk, Reddit Sans and Spline Sans Mono remain bundled locally. Existing green/dark/light tokens, navigation, CAD canvas and measurement styling remain intact. Native vector icon fallbacks cover new symbols without relying on missing font glyphs.

Reference content is adapted to actual functionality: TTF/OTF rather than unsupported SHX, the installed version rather than a fixed mock version, no fabricated map thumbnails or resources, and no guaranteed support response time. Plot Drawer opens the existing saved-boundary/division flow. It does not claim to create geometry from arbitrary side lengths.

Purchases use the rules explicitly approved by the user. The unlocked screen only appears after a verified server allowance. Merchant configuration errors and empty catalogues remain visible, rather than displaying fictional successful purchases.
