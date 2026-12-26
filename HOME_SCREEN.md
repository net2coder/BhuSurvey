# Home screen — 1.0.4

The launcher follows BhuSurvey's existing Barlow/graphite/amber design. Its hierarchy is the parcel logo and application name, a persistent Open Drawing action, a featured last-opened drawing, up to four other recents, then All Drawings. There are no promotional cards or invented projects. Both system themes and larger text are supported. The drawing workspace keeps its own background setting.

## Data and access

`Core/Library/RecentDrawings.cs` owns ordered local history. Records contain a stable cache ID, provider document identity, last working URI, display name, last-opened UTC timestamp, availability and optional workspace. Document-provider authority plus document ID deduplicates equivalent SAF routes. Different document IDs with identical filenames or contents remain distinct. Opening updates access time, not modification time. Failed imports do not become recent records.

`Android/UI/HomeScreen.cs` uses the existing SharedPreferences adapter. The library includes every retained record; native ListView rows are recycled and filtered by filename or format. It never enumerates the device's storage. SAF grants are retained on selection; Open-with grants may be transient, so a later launch can require locating the file with the picker. Availability checks run off the UI thread for displayed records. Opening queries the provider's current display name. Removed records do not delete source files.

For granted local files, the app also compares optional `/storage/` path metadata reported by its already-open file descriptor. It never opens that path directly or uses it to bypass the provider. This unifies a file manager's URI and the picker's URI for the same local drawing without merging separate copies. Virtual documents and private provider caches retain their provider identity. A transient Open-with URI does not replace an existing durable picker grant. Android's [URI conversion API](https://developer.android.com/reference/android/provider/MediaStore#getMediaUri(android.content.Context,%20android.net.Uri)) is provider-specific; the app does not assume all providers expose interchangeable URIs.

Locate uses the system picker. Identical bytes reconnect the saved workspace to the new URI and retire the stale record. If bytes differ, the selected drawing opens separately and the old record remains. An unchanged in-memory drawing resumes immediately; the row options allow reloading the provider's version. Cloud-backed providers cannot be made available offline by BhuSurvey: the document must already be accessible locally.

## Preview and workspace

The existing Skia renderer generates a genuine fitted preview on the import worker before renderer ownership passes to the drawing view. Previews use the resolved drawing fonts and a consistent dark canvas. They are cached privately as 720×360 PNGs and decoded asynchronously with two concurrent workers; recycled rows reject stale decode results. No placeholder art represents a drawing. A missing cache entry is explicitly labelled Preview unavailable. Font import refreshes the current drawing's preview.

Home retains the live workspace and its scroll position. On pause, navigation and Android state saving, the catalog records the camera, hidden layer names, distance points and tool snapshot. A content fingerprint prevents restoring measurements against changed geometry. Persistent measurement points are bounded to 2,000; automatic-area highlights are retained only up to 2,000 outline points by the existing tool snapshot. Larger highlights must be selected again. Units and reference scale retain their existing per-content storage. Original DWG/DXF bytes and text encoding remain untouched.

The cached image is a fitted drawing overview, not a replacement drawing or an export feature. It can show missing-font placeholders if the required font has not been imported. It is not evidence that every CAD feature was interpreted. Existing diagnostic and font controls remain in the workspace and settings.

## Verification

`RecentDrawingTests.cs` covers ordering/rename updates, document identity, serialization, invalid input/workspaces, unavailable status and removal. `tools/Device-Home.ps1` exercises the launcher, persisted measurement state, search, duplicate prevention, source-preserving removal, deleted/moved-file recovery, dark mode and 320 dp layout. It only deletes its own `Home-Test-*` fixture. Release evidence is recorded separately in `VALIDATION.md`.
