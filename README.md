# SmartformQR 0.3.1 — Desktop GUI

Windows x64 portable graphical QR reader. Based on the original 0.2.0 Windows GUI engine, with bilingual layout, corrected spacing and offline Base64 decoding. No console application is included or required for end users.

## End users

Extract the **complete built Windows ZIP** and double-click `SmartformQR.Modern.exe`. The original self-contained .NET runtime is reused. `SmartformQR.Legacy.exe` is the unchanged original GUI for fallback. Keep all files together. Do not run source ZIPs as applications.

## Development and automatic Windows build

GitHub Actions → Build Windows GUI produces the compiled GUI overlay. A complete package requires the original slim baseline named `SmartformQR-0.2.0-windows-x64-slim.zip` as an asset of release tag `v0.2.0`. Publish that asset, then run the workflow (or publish the release to trigger it). The runner builds the GUI, runs Base64 tests, assembles the original runtime and engine, checks Windows GUI subsystem, runs a window initialization smoke test and enforces ZIP size strictly below 100,000,000 bytes. The binary release asset is not yet present in this repository.

The original ZIP includes no QrTool.exe. Older console instructions do not apply. A developer can also run Build-Windows.ps1 with the slim baseline, but this is not an end-user installation requirement.

## Features

- Auto scan after successful file selection; no Read QR button. Original scan/cancel handlers retained.
- Fix fixed-size table overflow; detach inherited controls before restyling.
- Synthetic Windows layout and auto-scan smoke test in CI.

- Bilingual title, headers, actions and known status messages; Direct and Recovery are displayed without changing the underlying result.
- Responsive cards, spacing, wrapped buttons and vertical scroll fallback for high-DPI or smaller screens.
- Offline Base64/Base64URL from selected QR or manual input; charset, line mode, live decode, copy and save.
- Original QR/PDF scan, cancellation and export handlers retained.

## Package policy

Original 107,181,049 bytes; slim baseline 81,909,845 bytes. Debug symbols and unverified example image omitted; libraries and notices retained. Final size must be measured by the build, not inferred from the baseline. Keep customer documents and QR payloads out of public GitHub.

## Limitations

This is a compatibility overlay on the original compiled application, not a merge into the original Codex source (not supplied). The Windows build and runtime regression tests must pass before a stable release. Native dialogs inherited from the original may retain Indonesian wording. See DEPENDENCIES.md.
