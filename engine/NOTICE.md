# Offline engine attribution and corresponding source

This is an independent Android adaptation, not an official ConvertCAD release.

- ConvertCAD by abdelhaouari-AE, commit `c6a457a432b8f0d91c4e5e742064ded1f4f721b7`: AGPL-3.0-only. Geometry reconstruction, unit conversion and scan processing were adapted to TypeScript in the standalone foundation and integrated here. See `LICENSE` and `../licenses/ConvertCAD-AGPL-3.0.txt`.
- MuPDF 1.28.6 by Artifex Software: AGPL-3.0-or-later (commercial licensing is separately offered by Artifex). The app uses the official unmodified npm WASM package pinned by integrity in `package-lock.json`. Full matching C and third-party source is included in `third_party/mupdf`, tag `1.28.6`, commit `da5f5eb890d7b3fb76903160b5f7f48ba1301492`. Recursive submodule revisions are in `MUPDF-SUBMODULES.txt`.
- `@tarikjabiri/dxf` 2.10.1: MIT; copyright and permission text in `../licenses/DxfWriter-MIT.txt`.
- ACadSharp 3.8.67: existing BhuSurvey MIT-licensed reader/writer. Its license remains in `../licenses`.

The adapted engine and new integration code are provided under AGPL-3.0-only; dependencies retain their original licenses and notices. Distribution of this combined application requires complying with the applicable AGPL source and license obligations. Do not treat this as a permissively licensed proprietary converter. The source archive accompanying the evaluation APK contains the app, engine, build scripts, tests and corresponding MuPDF source. Existing fonts and third-party components retain their notices; no additional distribution rights are granted for them by this notice.

The Android runtime does not bundle Python, PySide6, OpenCV, OCR/ONNX, or LibreDWG. LibreDWG was evaluated in the standalone foundation; BhuSurvey writes genuine binary DWG through its existing ACadSharp dependency.

## Rebuild

`npm ci`, `npm test`, and `npm run build` in this directory rebuild the local extraction worker and copy the pinned MuPDF release assets into the Android project. Then build the Android project as described in `../docs/PDF-CONVERTER.md`. A fresh development machine needs dependency downloads; the installed app does not.

To rebuild MuPDF itself, use Linux/WSL, Emscripten SDK, GNU make, a C build environment and Node.js. The included upstream script selects Emscripten 4.0.8:

```sh
cd third_party/mupdf/platform/wasm
npm install
EMSDK=/path/to/emsdk npm run prepack
```

See that directory's `BUILDING.md` and `tools/build.sh` for exact flags. Copy generated `dist` files into this engine's `node_modules/mupdf/dist`, then run `npm run build` here. `npm ci` restores the original pinned package. This Windows delivery uses the official npm binary; a custom WASM rebuild was not performed.

Modified APKs can be built with the normal Android toolchain and installed on developer-enabled devices. The test APK uses the existing development signing key; signing credentials are not distributed. A different signing key cannot update an existing app installation in place. Export drawings before uninstalling. No hardware authorization key is needed to build or install modified versions.

Upstream sources: [ConvertCAD](https://github.com/abdelhaouari-AE/ConvertCAD), [MuPDF](https://github.com/ArtifexSoftware/mupdf/tree/1.28.6/platform/wasm), [DXF writer](https://github.com/dxfjs/writer), [ACadSharp](https://github.com/DomCR/ACadSharp).
