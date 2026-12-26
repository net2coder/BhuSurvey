# Physical Samsung A54 validation

16 December 2026. Device: Samsung SM-A546E, Android 17/API 37, One UI 9; ARM64, 1080 × 2340 with the owner's 411 dpi setting. Existing app data was preserved. The final package uses Release configuration, is not debuggable, and retains the project's signing identity for in-place updates.

## Final package

- `artifacts/BhuSurvey-1.3.0-A54-Release.apk`, version 1.3.0/code 13, ARM64, 29,456,857 bytes.
- SHA-256 `95E8B7223F87302AF9D90DDB132604353F1E1E6D3A716D128AFB47415532C56C`.
- The installed base.apk was pulled and compared byte-for-byte by SHA-256.
- Signature v2/v3, 16 KB ZIP alignment and all 11 native-library ELF alignments pass.
- Minimum API 26, target API 36. Existing optional service permissions remain; no broad storage permission was added.

## Observed checks

| Workflow | Physical-phone result |
| --- | --- |
| Update | Both packages install over existing data; final installed package is Release |
| Real PDF | Preserved `helmpur56=2.PDF` converts to 18,784 entities and reaches mandatory reference scaling; its real distance is left unset |
| Known vector PDF | A=(0.5,0.5), B=(2.5,0.5), endpoint snapping; target 10.5 ft applies factor 5.25 to geometry |
| Normal measurement | Known two-inch source span displays 10′ 6″, 15.909 kadi, dX 10′ 6″, dY zero, angle zero |
| Export/readback | System folder picker exports genuine AC1032 DWG; LibreDWG confirms feet units and 10.5-foot LINE with fixed anchor; original PDF hash is unchanged |
| Scanned PDF | Positioned raster underlay reaches reference scaling |
| Open with | Android Files offers BhuSurvey; selected PDF arrives without a second file-selection step |
| Invalid PDF | Precise cross-reference error; source preserved; app remains alive |
| Survey DWG | All 67,608 scene geometry items retained; original Kruti Dev filename/Standard style resolves to bundled font |
| Layers/navigation | Layer toggle restored to original state; pan and Fit work |
| Plot search | Exact 42 search finds two visible labels, reports a third on a hidden layer, and Next moves to the nested-block result |
| Restart | Cold restart retains recent drawings and PDF history; real source PDF reopens at its pending reference stage |
| Crash audit | No native/Java crash entries in the Release session; recorded exit was the intentional force-stop for restart testing |

## Failure found and delivery decision

The Debug build repeatedly crashed in `libmonosgen-2.0.so` on a .NET worker while resuming the real PDF. That is an observed native runtime failure; a specific upstream root cause has not been proven. The same code built as non-debug ARM64 Release completed the same source and all checks above. The Release APK is the phone delivery. Do not treat the previous emulator-tested Debug APK as validated on ARM64 phones.

The release build completed with zero warnings/errors. The existing 202 core/app tests passed in the feature-validation run; the 10 backend tests were additionally executed for this delivery. Optional live accounts/payments remain unconfigured and were not exercised against production services.

## Performance and limits

A short Android gfxinfo sample during the 67,608-item survey's pan/Fit check recorded 123 frames, median 5 ms, 95th percentile 9 ms and 7 deadline misses (5.69%). These numbers describe this sampled UI workload, not background import time, all drawings, or a universal 60 fps guarantee. The process survived the workflow without an unexpected restart.

The user's phone network settings and system theme were left unchanged. Offline behavior was separately tested on the emulator; PDF extraction contains no network client. Full PDF/font fidelity, every phone/Android release, production service deployment, AutoCAD and BricsCAD compatibility remain outside these checks. See `KNOWN-LIMITATIONS.md`.

Synthetic test files are in the phone's `Download/BhuSurvey-Checks` folder. The source package includes synthetic evidence only; the private survey and real source PDF are not redistributed. `tools/Device-A54Helpers.ps1` routes helpers to an explicitly selected physical device and never falls back to an emulator. Build/install scripts prefer the chosen Android SDK's adb.
