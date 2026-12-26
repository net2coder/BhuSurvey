# Repository and version history

The source repository is [net2coder/BhuSurvey](https://github.com/net2coder/BhuSurvey).
The `main` branch starts with the completed **1.8.0** application, Android version
code **22**. The annotated tag `v1.8.0` identifies this first Git baseline.
Earlier versions described in the documentation predate this repository; their
history has not been reconstructed as commits or tags.

## Source layout

The repository root is the native application workspace, containing
`BhuSurvey.sln`, `src`, `tests`, `engine`, `server`, `scripts`, `tools` and the
project documentation. The existing optional account/store server is included;
there is no deployed conversion backend.

The matching MuPDF source is vendored in `engine/third_party/mupdf`, including
the source of its upstream submodules. No Git submodule checkout is required.
Keep the licenses, upstream revision records and [engine notice](../engine/NOTICE.md)
with this source. Existing third-party sources retain their own licenses.

Vendored `.gitattributes` rules are adapted for this nested repository: macro
definitions live at the root, text uses LF line endings for portable builds,
and archive exclusions/substitutions are disabled so tagged source downloads
contain the complete converter source. Each original attribute file is retained
beside it as `.gitattributes.upstream`. Upstream program code is unchanged.

Build outputs, device screenshots/logs, local source snapshots, runtime data,
development-machine settings and signing credentials are excluded from Git.
The checked-in Android converter assets are required for the offline app and
remain versioned. Published application code in this baseline matches the
validated 1.8.0 source; the repository setup only changes Git configuration,
upstream attribute metadata and documentation. See [the test report](../TEST-RESULTS.md)
for validation and limits.

## Future changes

1. Create a descriptive branch from an up-to-date `main` for each change.
2. Commit the relevant source, tests and documentation together; review the diff
   before pushing. Preserve all unrelated local work.
3. Run the checks appropriate to the change and record the result. Build and
   test an Android package when application code or resources change.
4. Merge reviewed changes into `main`. For a new application version, update
   `ApplicationDisplayVersion` and increase `ApplicationVersion` in
   `src/BhuSurvey.Android/BhuSurvey.Android.csproj` before building its package.
5. Create an annotated `vMAJOR.MINOR.PATCH` tag on the exact tested commit and
   push that tag. Published tags identify fixed versions and must not be moved.

GitHub provides source downloads for each tag. APKs and packaged source archives
can be attached to a GitHub Release instead of committing binaries to the source
history. Include their SHA-256 checksums and distinguish development-signed
evaluation builds from distribution builds. Keep signing keys outside Git.

For example, to inspect the baseline in a separate checkout:

```powershell
git clone https://github.com/net2coder/BhuSurvey.git
cd BhuSurvey
git switch --detach v1.8.0
```

Follow the [build instructions](../README.md#build-from-source) to restore the
development dependencies and build. A fresh clone does not contain previous
local APKs, device captures or externally supplied survey drawings.
