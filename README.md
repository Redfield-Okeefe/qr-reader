# SmartformQR / QR Reader

**0.3.0 Integrated Preview** — modern bilingual UI and offline Base64 decoder, using the original SmartformQR 0.2.0 Windows x64 QR/PDF engine.

## Build on Windows x64

Install .NET 10 SDK x64. Obtain the original 0.2.0 ZIP or the slim baseline separately. Put the slim ZIP at `baseline/SmartformQR-0.2.0-windows-x64-slim.zip` (the baseline is not committed), or specify the original archive:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Build-Windows.ps1 -Original "C:\path\SmartformQR-0.2.0-windows-x64.zip"
```

For the slim archive at the default path, omit `-Original`. The script runs Base64 smoke tests, publishes the launcher and copies the original application to the legacy folder, omitting debug symbols and the unverified example image.

Run `dist\SmartformQR-0.3.0-preview\SmartformQR.Modern.exe`. Requires .NET 10 Desktop Runtime x64. Original app remains runnable from the legacy folder.

## Features

- Modern three-section layout with consistent buttons and spacing.
- Bilingual labels, methods and known status messages.
- Offline Base64 and Base64URL decoder, manual or selected QR input, encoding selection, per-line and live modes, clipboard and binary export.
- Original QR reading, recovery and SmartForm PDF export handlers reused by the reflection-based compatibility launcher.
- Original QR payload unchanged.

## Package size

Original ZIP: 107,181,049 bytes (102.22 MiB); extracted 294,456,125 bytes. Slim ZIP: 81,909,845 bytes (78.12 MiB). Integrated source + slim baseline ZIP: 81,925,926 bytes (78.13 MiB).

Original archive SHA-256: `a17ac83e6f4d61fd30fda9019649a1a3b05b7500a9e5bbd925b5b7822b553649`

Slim archive SHA-256: `c6cc3912fce5b8f593ce085b8a307e82a245c6052e98c029b843b812a6dfbec6`

The slim archive removes only libSkiaSharp.pdb and contoh.jpg; every retained entry was checked byte-for-byte. Runtime, native libraries and notices remain. Store binary packages as release assets, not Git history. No baseline archive is uploaded by this commit.

## Verification and limitations

Source overlay only, not original Codex engine source. Windows compilation, QR/PDF regression tests, and DPI/UI testing remain pending. Test with synthetic QR fixtures; do not commit customer documents or QR payloads. Base64 is not encryption. See [DEPENDENCIES.md](DEPENDENCIES.md) for third-party notices.

For production, migrate the overlay into the actual Codex source instead of using reflection. Preserve reading, cancellation, saving and export handlers.
