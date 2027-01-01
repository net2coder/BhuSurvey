# BhuSurvey 1.10.0 subscription rules

| Plan | Price | Duration | Plot PDF reports | PDF to DWG | Map discount | Account |
|---|---:|---|---:|---|---:|---|
| Day Pass | ₹50 | 24 hours from captured payment | 3 | No | None | Temporary anonymous account; no signup |
| Weekly Pass | ₹100 | 7 days from captured payment | 25 | Yes | None | Verified account |
| Professional | ₹250 | Monthly paid billing period | Unlimited | Yes | 50% on maps | Verified account |

Day/Weekly are one-time purchases. Professional renews monthly, with a provider mandate of up to 120 cycles. The checkout discloses this limit. Cancel renewal in Subscription details; already-paid access remains until its end. A new mandate is needed after the maximum cycles.

Existing drawing viewing, editing, measurements, boundary selection/division, fonts and HTML/CSV field exports remain available without these plans. Only generating a plot PDF or starting a PDF-to-DWG conversion checks the relevant entitlement. Selecting and previewing a PDF, viewing saved drawings/reports and renaming/sharing local files do not require a new purchase. Updating optional details on the same generated report does not use another report allowance.

## Payment and service implementation

`supabase/functions/bhusurvey-api/subscriptions.ts` owns billing API orchestration. `subscription-logic.ts` defines approved plans and verifies paid invoices. `subscriptions.sql` adds separate membership, charge and report-lease records. Existing resource bundles, orders and private file storage remain compatible.

All writes and entitlement RPCs are service-role only with RLS. Verified Auth users must also have a live session. Anonymous Auth users may buy Day only. Prices are server-owned. A database trigger applies the Professional map discount at order creation in integer paise, rounding half-paise up. Downloaded resources remain local after entitlement expiry.

Payment links verify exact reference, amount, currency and captured payment. Monthly access requires a matching paid invoice, captured payment, subscription identity and billing dates; authorization or `subscription.activated` alone cannot grant access. Partial refunds revoke the affected period. Refunded charge records cannot be restored by a delayed successful-payment event. Current paid access takes priority over a future-dated invoice.

Checkout creation is serialized per account. Retries reuse a pending purchase, including after an uncertain provider response; reconciliation looks up its immutable reference before another checkout can be created. If reconciliation cannot confirm an outcome, the app requests support rather than issuing another chargeable request. Account deletion cancels recurring mandates first and fails without deleting the account if that cannot be confirmed.

## Offline allowances

After verified payment/restore, Android caches the allowance encrypted with its existing Android Keystore mechanism and binds it to the account, installation and paid period. No drawings are uploaded.

Finite allowances are reserved to the first device (3 or 25). Another device receives zero report credits for that period; restoring the same installation returns its original reservation and subtracts locally consumed credits. This prevents resetting quota by restoring. Clearing app data/reinstalling creates a new device identifier and cannot recover finite credits automatically; support must resolve recovery. Guest accounts also cannot be recovered after signout or clearing app data.

Report generation reserves a credit immediately before writing. Handled failures/cancellation refund that reservation once. A process crash after reservation conservatively consumes a credit. Preview/save/share/print reuse the generated report and do not spend further credits.

The clock uses server time anchored to Android monotonic elapsed time, plus a persisted high-water mark. Clock rollback or device reboot requires one online verification before new paid operations. No online call occurs for each offline report or conversion. Expiry remains enforced locally. A refund/revocation made while the device is offline takes effect on the next successful refresh or at cached expiry; instantaneous offline revocation is impossible. This cache is not DRM against rooted devices or modified/older app builds.

## Operator setup still required

The new API and schema are deployed to `pkstbcehcvblposryejg`; live purchases remain disabled until configured:

1. Add `RAZORPAY_KEY_ID`, `RAZORPAY_KEY_SECRET`, `RAZORPAY_WEBHOOK_SECRET` and `RAZORPAY_PROFESSIONAL_PLAN_ID` as Supabase Edge Function secrets. The provider plan must be monthly, interval 1, ₹250 (25000 paise), INR. Test and live environments must use matching keys and plans.
2. Point Razorpay webhooks at the existing `bhusurvey-api/webhooks/razorpay` endpoint. Include payment-link paid/cancelled/expired, subscription charged/cancelled/completed/halted and refund events. The handler verifies the raw webhook signature and re-fetches provider evidence.
3. Enable anonymous sign-ins in Supabase Auth for no-signup Day Passes. Configure server rate limits and monitor anonymous-account creation. The current native anonymous flow does not integrate a CAPTCHA challenge; if CAPTCHA is required, add its native verification flow before opening guest checkout.
4. Configure production SMTP for verified-account signup and recovery, plus operator terms/privacy/support URLs. Publish approved maps and provenance to populate Map Shop.
5. Run merchant test-mode checks for payment, renewal, cancel, refund, missing-webhook restore and interrupted checkout before enabling live sales. No real charge, renewal, email delivery or paid unlock has been claimed as tested in this change.

Official provider contracts: [subscription APIs](https://razorpay.com/docs/api/payments/subscriptions), [invoice fields](https://github.com/razorpay/razorpay-node/blob/master/documents/subscription.md#fetch-all-invoices-for-a-subscription), [Supabase anonymous accounts](https://supabase.com/docs/guides/auth/auth-anonymous).

## Validation

- App tests: `dotnet test tests/BhuSurvey.Tests --no-restore -c Release`.
- Service tests: `node --test supabase/tests/*.test.mjs`.
- Schema checks: `supabase/tests/subscriptions.sql` uses transaction-only fixtures and rolls them back, including a service-role allowance query.
- All function source files and `deno.json` must be deployed together. For a new project apply `schema.sql`, then `subscriptions.sql`. Existing projects use recorded migrations; do not rerun bootstrap scripts.
