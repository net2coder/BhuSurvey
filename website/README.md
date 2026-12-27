# BhuSurvey release page

A download and change-history page with a static fallback and live release refresh.
Application code is unchanged.
Uses the app's Schibsted Grotesk/Spline Sans Mono fonts and its existing icon.
The viewer image is an actual 1.8.1 emulator capture of synthetic survey geometry.
The image is explicitly versioned; it must not be presented as a newer app capture.

## Local preview

Node 22 or later is required; no npm dependencies are needed.

```powershell
node --test scripts/site/model.test.mjs
node scripts/site/build.mjs
node scripts/site/preview.mjs
```

Open http://127.0.0.1:4178/BhuSurvey/. For networks with a configured proxy,
Node 24+ supports `node --use-env-proxy scripts/site/build.mjs`.
For a private repository, supply `GITHUB_TOKEN` in the build environment with
read access. Never store tokens in the website, generated JSON, or source tree.
`--offline` skips build-time release lookup. The browser still attempts the public
release refresh; without a connection it retains the generated snapshot.

## Content and updates

- App version/build: `src/BhuSurvey.Android/BhuSurvey.Android.csproj`.
- Release history, dates, build numbers and test counts: `TEST-RESULTS.md`.
- APK checksum: the selected GitHub asset's SHA-256 digest. It never reuses a
  checksum from another version or from notes for a differently packaged build.
- Change summaries: matching version paragraphs from `README.md`.
- Download availability: published GitHub Release assets with the exact version
  name. Drafts and incomplete uploads are excluded. Evaluation prereleases are
  included; the download is clearly described as development-signed.
- Version-specific releases and the `historical-builds` release are supported.
  The archive holds original APKs and matching source ZIPs from before Git
  history began; its tag identifies the catalog, not the historical app source.
- New release versions are merged even when they are not in the site's built
  notes yet. The latest download is chosen by numeric version, not upload order.
  An unpublished newer source commit cannot hide the latest downloadable APK.
- Descriptive project information is reviewed copy with direct documentation links.

The build writes `artifacts/site/index.html`, `data.json` and static assets. The
version selector updates the APK, source, size, checksum and notes together;
`?version=1.9.0` links directly to a chosen version. Every history entry also has
its own download link, including when JavaScript is disabled.

The browser checks the public GitHub Releases API on opening the page, on manual
Refresh, or when returning to a tab after five minutes. There is no polling loop
and no token in browser code. Pagination includes older releases beyond the
first 100. A timeout, offline state or API rate limit retains the static snapshot
and shows an explicit status. A successful refresh removes stale/deleted assets.
Only uploaded assets at the exact repository/tag/filename URL are accepted.
Shared build/browser logic lives in `website/releases.mjs`. There are no trackers
or external font requests.

## GitHub Pages

Enable **Settings > Pages > Source: GitHub Actions**. The workflow in
`.github/workflows/pages.yml` rebuilds on relevant main-branch changes and
published/edited/deleted releases, and can be dispatched manually. It always
checks out `main`. Release events complete a lightweight notification job;
`refresh-release-page.yml` then dispatches the Pages workflow on `main`. That
listener also handles older tags containing the original workflow. This keeps
the Pages environment's main-branch deployment restriction intact and prevents
an old release from deploying old website code. Dispatch-triggered runs do not
trigger another refresh, so there is no loop. The intended project
URL is https://net2coder.github.io/BhuSurvey/.

Private repository Pages hosting depends on the account's GitHub plan. A public
Pages site does not make private Release assets publicly downloadable; readers
still need repository access. Do not silently change repository visibility or
publish private source/assets to a different host. If publicly distributing the
APK, retain its corresponding source and license notices alongside it.

For future versions:

1. Increment the app version, update validation notes, and test the APK.
2. Commit and push the source; create a new `vVERSION` tag at that exact commit.
3. Create a **draft** GitHub Release for that tag and upload
   `BhuSurvey-VERSION-Release.apk`, `BhuSurvey-VERSION-Source.zip` and checksums.
   Include `Build: NUMBER` and `Min SDK: NUMBER` lines in the release notes for
   immediate metadata before the site's next deployment.
4. Publish the release after all uploads finish. Evaluation releases may remain
   marked prerelease. The website lists them automatically and Pages rebuilds.

A local commit or APK build alone cannot publish a downloadable binary. No
website rebuild is needed for its live list once the GitHub Release is published.
Do not move existing tags. APK/source archives stay in Releases, not in Git.

## Version-selector validation (27 December 2026)

- Fourteen Node tests cover numeric ordering, releases absent from local notes,
  archived source/APK matching, removed assets, draft/incomplete uploads, checksum
  isolation, escaping, pagination and API failure. Browser startup and selector
  interaction are also checked directly.
- Existing viewer screenshots remain explicitly labeled v1.8.1; they are not
  presented as captures of newer reports or features.
- Browser checks cover 320, 390, 768 and 1280 px layouts without horizontal
  overflow, both themes, version selection, search/empty/reset states, keyboard
  disclosure controls and checksum copying. Live refresh is verified against
  the public repository. The APKs themselves are unchanged by this website fix.

## Design

This is a release reference page, not an application redesign. It carries the
app's charcoal/lime palette, restrained type and utilitarian layout. Variation
5, motion 2, density 5: motion only acknowledges controls; version history is the
main content. Mobile collapses explicitly to one column, with keyboard focus,
native disclosures, reduced-motion support and a complete light theme.

## Website validation (26 December 2026)

- Five Node tests pass for version metadata, history, escaping, unavailable
  releases and safe download URLs; browser JavaScript passes syntax checking.
- Tested 320, 390, 768 and 1280 px viewports without horizontal overflow.
  Fonts and the viewer image load; the tested page reports no browser warnings
  or errors. Both color themes, search/empty/reset states, release disclosures,
  installation disclosure and checksum copying were checked with keyboard input.
- The public APK download responds successfully with its expected byte count.
  Existing app tests and field validation are reported separately, with their
  original scope, in `TEST-RESULTS.md`.
