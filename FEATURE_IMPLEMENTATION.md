# BhuSurvey 1.2.0 — field tools and connected services

This release implements the formerly upcoming field and service workflows. The 1.1.0 APK/source are preserved separately. Existing source geometry, metadata, unit confirmation, calibration, imported-font associations and recent drawings are retained.

The current **1.2.1** patch keeps these features and refines the light theme: white surfaces, forest-green primary actions, mint selections and dark text across the shared native screens. Details and emulator evidence are in `VALIDATION.md`.

## Field work

Open **Field** from home, or **Field Toolkit** from drawing tools.

| Feature | Working behavior |
|---|---|
| Plot Calculator | Rectangle/triangle calculations from real lengths; select a closed CAD boundary or manually placed corners; save coordinates and unit/calibration snapshot |
| Part-Wise Plotting | Equal-area division, directional shares, or required area starting at a selected outer side; keep the remainder and work on any resulting part |
| Bantwara | Named positive shares for 2–50 beneficiaries; retain disconnected pieces |
| Reports | Saved-plot library, area/scale/notes, allocation diagram and coordinates; HTML/CSV export through SAF |
| Find Plot | Search saved names and visible drawing annotations; open records or locate text |
| Perpendicular snap | In-segment foot from the last measurement point; respects visible layers |

Subdivision uses NetTopologySuite clipping, binary area cuts and double coordinates translated to a local origin. Rings and holes are validated. Results must conserve area and meet requested shares. A concave plot may produce disconnected pieces. Required-area cuts need a supporting outer side; an internal concave edge is rejected. Directions are counterclockwise from +X, with perpendicular cut lines.

Curved outlines require explicit approximation approval. Reports retain the original whole-plot area and mark tessellated divisions as approximate, including saved children. Area conversion squares the physical unit/calibration factor. Source coordinates are never rescaled. Saved plots retain their measurement settings even if the drawing's current settings later change.

## Supplied design flows and live integration

| Reference / flow | Live implementation |
|---|---|
| Home, library, both canvas docks, layers/loading, drawing tools, settings, snaps, fonts, diagnostics | Existing native CAD screens; added Field routes and perpendicular snap |
| Developer/help, field capabilities, terms | Native help, actual capabilities, app privacy behavior and configured operator policies |
| Onboarding, field preview, premium introduction | Three-step native introduction and optional-service explanation; replay from Help |
| Sign in, create account | Verified-email Identity registration and bearer sign-in; Android stores no passwords |
| Verify code, reset password | Email confirmation link/resend and emailed reset code; verification follows Identity's supported API |
| Account/usage | Active resources, recent orders, password change, device/all-device sign-out and account deletion |
| Plans, one-time offer, unlocked | Configured fixed-term resource bundles, offer expiry and server-confirmed access |
| Store home, location search, village/maps catalogues | Live operator catalogue searchable by title/location and category; empty catalogues stay empty |
| Resource card, map details | Actual description, location, filename, size, price and bundle contents; downloaded CAD opens in the viewer |
| Verification record | Operator provenance plus actual SHA-256/size; integrity does not establish cadastral/legal certification |
| Checkout/payment | Review server price, provider-hosted browser checkout, explicit status refresh; server verification grants access |
| Download/import, My Downloads | Authorized download, size/hash verification, cancellation, private offline storage, open CAD, SAF save-copy and removal |
| Report catalogue/preview | Operator HTML/CSV resources and actual local plot reports; no PDF |
| Bantwara catalogue/preview | Operator resources plus local allocation, calculations and overlays |
| Notifications, push layout | Real account events/read state, Android permission and opt-in periodic jobs; approximately hourly, subject to Android scheduling |

The 40 original HTML references remain in Help, labelled **Original design reference** with illustrative data. They are separate from live forms. Native screens reuse the supplied forest/lime palette, three local fonts, cards, large controls, navigation and light/dark tokens. Identity verification, Android system forms and provider checkout follow their real APIs.

Plans are one-time resource-bundle purchases with a fixed duration and manual renewal. There is no recurring billing or offline DRM; downloaded files remain local after expiry. Local CAD tools are not paywalled. Notifications use periodic jobs, not Firebase or realtime push.

## Service and data boundaries

The included ASP.NET Core/SQLite service is self-hosted and single-instance. See [configuration and deployment](server/README.md).

- Release endpoints require HTTPS. Debug alone accepts loopback HTTP for local emulator work. API redirects are disabled.
- Android tokens use AES-GCM with a nonexportable Keystore key and separate vaults per origin.
- Accounts require email confirmation, password policy/lockout, rate limits and security-stamp checks. Reset/sign-out-all revoke sessions.
- Orders use server prices and idempotent request IDs. Razorpay status, captured amount/currency/reference and refunds are checked server-to-server. Webhooks authenticate the raw body with HMAC.
- Catalogue management is a private operator CLI. Resource IDs/files are immutable. Downloads check ownership or active bundle membership.
- Local drawings, fonts and saved plots are not uploaded. Permissions are INTERNET, ACCESS_NETWORK_STATE and opt-in POST_NOTIFICATIONS. Broad storage, ads, analytics, Firebase, PDF and archives remain excluded.
- Source packaging excludes service databases/outboxes, keys, secrets and private imported drawings/fonts.

## Validation and launch boundary

Tests cover geometry, units, source metadata, font association, snapping, subdivision, persistence, reports and isolated account/payment/access behavior. Device checks exercise real field operations and local-server registration, email confirmation, sign-in, free acquisition, verified download, CAD import and notifications. See [executed validation](VALIDATION.md).

There is no production deployment, real merchant account, saleable Mouza catalogue or approved pricing. SMTP and Razorpay merchant/test-mode checkout require operator credentials/infrastructure. The local test catalogue uses only BhuSurvey's original field sketch. The private Dumri drawing and Kruti Dev font are not published or redistributed. Physical Samsung A54 installation/performance remains unverified.
