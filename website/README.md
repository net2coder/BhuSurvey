# BhuSurvey release page

A static download and change-history page. Application code is unchanged.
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
`--offline` skips release lookup and leaves APK download unavailable; source
links and all locally generated release notes still work.

## Content and updates

- App version/build: `src/BhuSurvey.Android/BhuSurvey.Android.csproj`.
- Release history, dates, test counts and recorded SHA-256: `TEST-RESULTS.md`.
- Change summaries: matching version paragraphs from `README.md`.
- Download availability: published GitHub Release assets with the exact version
  name. Drafts and incomplete uploads are excluded. Evaluation prereleases are
  included; the download is clearly described as development-signed.
- Historical notes without a Git tag link to the report instead of a missing tag.
- Descriptive project information is reviewed copy with direct documentation links.

The build writes `artifacts/site/index.html`, `data.json` and static assets. No
token or client-side GitHub API request is shipped. The page's core content and
downloads work without JavaScript. Search, theme preference and checksum copying
are progressive enhancements. There are no trackers or external font requests.

## GitHub Pages

Enable **Settings > Pages > Source: GitHub Actions**. The workflow in
`.github/workflows/pages.yml` rebuilds on relevant main-branch changes and
published/edited releases, and can be dispatched manually. The intended project
URL is https://net2coder.github.io/BhuSurvey/.

Private repository Pages hosting depends on the account's GitHub plan. A public
Pages site does not make private Release assets publicly downloadable; readers
still need repository access. Do not silently change repository visibility or
publish private source/assets to a different host. If publicly distributing the
APK, retain its corresponding source and license notices alongside it.

Add future APK/source/checksum files to the matching GitHub Release, following
the existing `BhuSurvey-VERSION-Release.apk` and `BhuSurvey-VERSION-Source.zip`
naming. Increment the app version and update the report before publishing.
Do not move existing tags. APK/source archives stay in Releases, not in Git.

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
