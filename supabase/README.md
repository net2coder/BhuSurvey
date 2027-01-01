# BhuSurvey on Supabase

Project: `pkstbcehcvblposryejg` (`bhusurvey`, eu-west-1).
The Android app uses `https://pkstbcehcvblposryejg.supabase.co` by default for
optional account/store operations. An explicitly disconnected or custom service
preference is preserved. Reconnect through **Online Services → Test & save
connection** if the app was previously disconnected.

## Architecture

- Android sends account requests directly to Supabase Auth with the project's
  **publishable** key. Access/refresh tokens remain in Android Keystore storage.
- Existing catalogue, account, order and notification contracts use the
  `bhusurvey-api` Edge Function. This keeps the existing native screens and the
  original ASP.NET service option compatible.
- The function verifies the bearer token through Auth and checks its session
  against `auth.sessions`, including confirmed email and revocation. A private,
  narrowly scoped lookup is the only security-definer function. Public wrappers
  and commerce RPCs are callable only by `service_role`.
- All seven application tables have RLS enabled and deny direct anonymous/user
  access. Only the function's server client can write orders or grant access.
- The `bhusurvey-resources` bucket is private. Downloads check current ownership,
  plan expiry and provider payment/refund state, then return a 120-second signed
  Storage URL. Android accepts this redirect only on this project and bucket,
  sends no account credentials to it, and verifies the downloaded size/SHA-256.
- Local drawings, reports, fonts, CAD measurements and PDF-to-DWG conversion
  remain on the device. Signing in does not upload drawings.

`verify_jwt=false` permits public catalogue requests and Razorpay webhooks; the
handler implements authentication itself. Disabling platform verification does
not expose authenticated endpoints without their own checks.

## Deployment and configuration

`schema.sql` is the complete bootstrap schema for a **new** project, not a script
to rerun over an installed database. Hosted schema changes are recorded as
Supabase migrations. Preserve those records when upgrading. Deploy `index.ts`,
`logic.ts`, `subscription-logic.ts`, `subscriptions.ts` and `deno.json` from `functions/bhusurvey-api/` together.

Supabase supplies `SUPABASE_URL`, `SUPABASE_PUBLISHABLE_KEYS` and
`SUPABASE_SECRET_KEYS` to the function. The code supports legacy key environment
variables when modern keys are absent. No secret/service-role key belongs in the
Android app, this repository or GitHub Pages. The public client key can be rotated
by updating `SupabaseConnection.cs` and rebuilding the app.

Configure these **Edge Function secrets** to enable paid checkout:

- `RAZORPAY_KEY_ID`, `RAZORPAY_KEY_SECRET`, `RAZORPAY_WEBHOOK_SECRET`
- `OPERATOR_TERMS_URL`, `OPERATOR_PRIVACY_URL`, `OPERATOR_SUPPORT_EMAIL`

Set the provider's webhook to
`https://pkstbcehcvblposryejg.supabase.co/functions/v1/bhusurvey-api/webhooks/razorpay`.
It verifies the raw-body signature, then fetches current provider state. Client
success messages cannot grant access. Captured amount/currency/reference must
match; refunds cannot be re-granted by an older concurrent response. A failed
payment-link creation can leave a pending order, as with the existing service:
reconcile that order at the provider before initiating another checkout.

## Email and passwords

Email authentication and confirmations are enabled on this project. Before
inviting real users, configure and test custom SMTP in Supabase Auth; the default
mailer restricts recipients and is not a production mail service. Set the Auth
password policy to at least 12 characters with upper/lowercase, digit and symbol
to match the Android UI. Keep confirmation enabled and OTP expiry at most one
hour. The app enforces the password rule on registration/reset/change, but an app
rule alone does not configure Supabase's public Auth API.

The final security advisory scan reports **leaked-password protection disabled**.
Enable it in Auth settings when supported by the project plan; see
[Supabase password protection](https://supabase.com/docs/guides/auth/password-security#password-strength-and-leaked-password-protection).
No application-table/RLS findings were reported. The performance advisor reports
one not-yet-used product foreign-key index on this new empty catalogue; it is
retained for referential integrity checks and future catalogue operations.

The existing account screens accept a code or an **original, unopened** email
verification/recovery link. For a simpler code flow, add `{{ .Token }}` to the
Confirm sign-up and Reset password email templates. Opening a recovery link can
consume it; request another email if needed. The app verifies only links from
this exact project's `/auth/v1/verify` endpoint with the correct action type.
Password recovery and changes revoke sessions globally after updating the
password. No passwords or email codes are persisted by the app.

## Operator catalogue

The catalogue starts empty. Add only operator-approved resources/prices. Upload
DWG/DXF/HTML/CSV files to the private bucket, using immutable paths. Add metadata
to `bhusurvey_products` through an authorized administrator connection: a
32-character lowercase GUID, title/category/location, price in paise, `INR`, file
name, storage path, byte size, SHA-256 and provenance. Publish only after verifying
the file and metadata. Never replace files referenced by existing purchases;
publish a new ID and path instead. No private drawing is imported automatically.

Plans have category `plan`, `plan_days` (1–3650), and 1–100 distinct included
resource IDs. Their files/size fields are empty/zero. Included resources must be
published, non-plan products when purchased. The order snapshots the included
IDs so editing a catalogue plan cannot silently change earlier purchases.
These legacy resource bundles preserve the existing one-time payment/manual renewal model, not recurring
billing. Expiry prevents future retrieval; downloaded files remain usable offline.

## Validation

- `dotnet test tests/BhuSurvey.Tests --no-restore` includes the shared Android
  Auth adapter tests (wire format, password recovery, password-change
  reauthentication, refresh failure and restricted download redirects).
- `node --test supabase/tests/*.test.mjs` verifies payment matching,
  partial/uncaptured payment rejection, refunds, plan access and safe URL rules.
- `tools/Verify-Supabase.ps1` checks the deployed service and direct-data denial.
  Its optional test-identity argument is restricted to isolated `.invalid` QA
  accounts. Test credentials must stay outside source control and be removed
  with the temporary account after testing. This harness sends no email.
- Database transaction tests verify retry idempotence, refund finality,
  paid-state monotonicity, session checks and role permissions, then roll back
  fixtures.
- `tools/Device-Supabase.ps1` checks the installed release APK on an emulator:
  connection, empty catalogue, real sign-in/account access, notifications
  navigation, global sign-out and verification/recovery controls in both
  orientations. It declines Android's password-save prompt for disposable QA
  credentials. These checks passed without an Android crash on 1 January 2027.
  The isolated QA account and local credential file were removed afterwards;
  the deployed catalogue and commerce tables remain empty.

The production catalogue, successful private-file retrieval, SMTP delivery,
real merchant checkout/refunds and physical-device acceptance require operator
inputs and their own end-to-end validation. Empty states and unavailable payments
are reported honestly.

## Subscriptions in 1.10.0

The separately implemented Day, Weekly and recurring Professional subscriptions are documented in [SUBSCRIPTIONS.md](../docs/SUBSCRIPTIONS.md). Apply `subscriptions.sql` after the base schema on a new project. Do not confuse these subscriptions with legacy catalogue resource bundles. New Edge Function deployments must include both subscription TypeScript files.
