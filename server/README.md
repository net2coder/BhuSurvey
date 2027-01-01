# BhuSurvey service

Android 1.9.4 uses the deployed [Supabase service](../supabase/README.md) by
default. This ASP.NET implementation remains supported for operators choosing
their own server through Online Services settings.

Self-hosted ASP.NET Core 10 API with SQLite, verified-email Identity accounts, short-lived bearer access tokens, refresh tokens, a catalogue, server-verified Razorpay Payment Links, owned downloads, fixed-term resource bundles and account notifications. The Android field tools continue to work locally without this service.

No merchant account, operator policies, saleable Mouza files or prices are supplied. The database starts empty. Private drawings are never imported into the catalogue automatically. Test payment adapters exist only in the test project; production code cannot mark an order paid from a client assertion.

## Run locally

Use .NET 10 SDK and an up-to-date .NET/ASP.NET Core 10 runtime. The workspace has SDK 10.0.100 and runtime 10.0.16 under `D:/BhuSurvey/tools/dotnet`.

```powershell
cd D:/BhuSurvey/native/server/BhuSurvey.Server
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Storage__Root='D:/BhuSurvey/native/artifacts/local-server'
& D:/BhuSurvey/tools/dotnet/dotnet.exe run --urls http://127.0.0.1:5080
```

Development email is written to `Storage:Root/outbox/*.json`. These files contain confirmation/reset links or codes and must stay private. Open the confirmation URL locally, then sign in. No development outbox is served through HTTP. Production never enables the local outbox.

For an Android **Debug** build, run `adb reverse tcp:5080 tcp:5080`, then set Online services to `http://127.0.0.1:5080`. Only this loopback HTTP endpoint is accepted in Debug. Release clients require HTTPS. Switching the server changes the token-vault namespace; credentials are never sent to a different endpoint.

## Operator configuration

Supply settings with environment variables or .NET user-secrets. Do not commit secrets or bake them into an APK/image.

| Environment variable | Purpose |
|---|---|
| `ASPNETCORE_ENVIRONMENT=Production` | Enforces production startup checks |
| `PublicUrl=https://your-domain` | Canonical confirmation-link origin |
| `AllowedHosts=your-domain` | Explicit host allowlist |
| `Storage__Root=/data` | Persistent private database, resources and data-protection keys |
| `Email__Host`, `Email__Port=587` | SMTP server with required STARTTLS |
| `Email__From`, `Email__Username`, `Email__Password` | Operator-owned email delivery credentials |
| `Payments__KeyId`, `Payments__KeySecret` | Razorpay server credentials; test mode first |
| `Payments__WebhookSecret` | Independent webhook HMAC secret |
| `Operator__TermsUrl`, `Operator__PrivacyUrl` | Published, approved HTTPS policies |
| `Operator__SupportEmail` | Customer support address shown by the app |
| `Kestrel__Endpoints__Https__Url=https://0.0.0.0:8443` | Direct TLS listener |
| `Kestrel__Endpoints__Https__Certificate__Path` | Mounted, operator-owned valid certificate |
| `Kestrel__Endpoints__Https__Certificate__Password` | Certificate secret, when required |

Deploy as a **single service instance** with a persistent SQLite volume. The volume includes data-protection keys required for existing sessions and email tokens. Restrict directory access to the service account, back it up encrypted, and retain the keys when upgrading. The initial schema uses `EnsureCreated`; future schema upgrades require an explicit migration before replacing a deployed database. Do not point development tests at a production data directory.

Direct Kestrel TLS works with the settings above. If adding a reverse proxy, configure trusted forwarded headers and per-client rate limits before enabling it; the application does not blindly trust forwarded headers. The service has no public administrator/upload API. Catalogue management is a local operator CLI.

## Import approved resources

Create a JSON array outside the repository. Each ID is a new 32-character GUID without hyphens. Values below are field descriptions, not a preloaded catalogue:

```json
[
  {
    "id": "operator-generated-guid-without-hyphens",
    "title": "Operator-approved resource title",
    "description": "Content, coverage and use conditions",
    "category": "map",
    "location": "Actual district / village",
    "pricePaise": 0,
    "filePath": "path/to/approved.dwg",
    "verification": "Actual provenance, date and verification limitations",
    "published": false
  }
]
```

Replace the illustrative ID and choose the actual price; zero makes the resource free. File paths are relative to the manifest. `published: true` exposes a resource to catalogue browsing. Categories are `map`, `report`, `bantwara`, or `plan`. Files may be DWG, DXF, HTML or CSV, up to 512 MB. PDF and archives are rejected.

```powershell
dotnet run --project server/BhuSurvey.Server -- --import-catalogue /absolute/path/catalogue.json
```

Run from the server directory or provide its configuration via environment variables. Import computes SHA-256 and copies the file into private storage. IDs and files are immutable; publish a new ID for a new version. This preserves the exact file association for earlier purchases.

A `plan` requires `planDays` (1–3650) and `includedProductIds` (1–100 existing or same-import resource IDs), with no file. It grants those resources for the purchased period. Plans are one-time purchases with manual renewal, not recurring subscriptions. Optional `offerEndsAt` is a Unix timestamp; expired offers cannot be ordered. Local CAD features are not removed when a plan expires. Already downloaded files remain local; this service does not claim offline DRM.

## Payments and access

Subscribe the Razorpay webhook at `https://your-domain/webhooks/razorpay` to Payment Link events. Configure the matching webhook secret. The server validates the exact raw-body HMAC, then fetches current link/payment state directly from Razorpay. It requires the order reference, amount and currency to match and the payment to be captured in full. Browser return URLs and client success claims cannot grant access.

Android opens the provider-hosted checkout URL in the browser and exposes **Refresh payment status** after returning. Paid downloads recheck provider state before release. Refunds remove future download access. A repeated checkout request with the same request ID returns the original order. A network interruption during checkout creation can leave a pending order without a link; reconcile it in the provider dashboard before starting another payment. Production payment acceptance, refunds, tax/invoice requirements, merchant onboarding and provider test-mode end-to-end validation remain operator launch tasks.

## API and tests

Identity: `/auth/register`, `/auth/login`, `/auth/refresh`, `/auth/confirmEmail`, `/auth/resendConfirmationEmail`, `/auth/forgotPassword`, `/auth/resetPassword`, `/auth/manage/info`.

Catalogue: `/api/config`, `/api/catalogue`, `/api/products/{id}`, `/api/products/{id}/contents`. Authenticated: `/api/me`, `/api/orders`, `/api/orders/{id}/refresh`, `/api/resources/{id}/download`, `/api/notifications`, `/api/notifications/{id}/read`, `/api/logout`, `/api/account` (DELETE).

Accounts require confirmed email. Password reset and sign-out-all change the security stamp; every authenticated API request validates it. Access tokens last 15 minutes, refresh tokens 14 days and email tokens 2 hours. Authentication endpoints are rate limited. Android encrypts tokens with an AES-GCM key in Android Keystore and stores no passwords.

```powershell
dotnet test tests/BhuSurvey.Server.Tests
dotnet test tests/BhuSurvey.Tests
```

Tests use isolated temporary SQLite databases, test email sinks and test payment adapters. They cover account verification/revocation, reset, ownership, price mismatch, duplicate checkout, refund access, signatures, missing configuration and plan expiry. Provider credentials and public hosting are not required for these tests.

Implementation references: [ASP.NET Core Identity APIs](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0), [Razorpay Payment Links](https://razorpay.com/docs/api/payments/payment-links/create-standard), [fetch/verify link state](https://razorpay.com/docs/api/payments/payment-links/fetch-id-standard), and [webhook signature validation](https://razorpay.com/docs/webhooks/validate-test).
