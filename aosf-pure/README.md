# Aosf pure QR development — Phase 4

Independent from SmartformQR. This directory contains the Phase 2/3 QR matrix decoder, BCH, GF(256) Reed-Solomon, segment parser, original C# payload-format implementation, QR-only PDF exporter, and Phase 4 image detector with an integrated ImageReader. .NET Framework 4.8 / C# 7.3. No third-party runtime packages. Standard numerical QR parameter tables from qrcode reference tables; reference fixtures are synthetic. No original colleague binaries, customer documents or real payloads are committed.

Build on Windows with .NET Framework 4.8 Developer Pack:
```powershell
dotnet run --project aosf-pure/tests/Detector.Smoke/Detector.Smoke.csproj -c Release
dotnet run --project aosf-pure/tests/Imaging.Smoke/Imaging.Smoke.csproj -c Release
```

ImageReader accepts grayscale arrays or System.Drawing.Bitmap. ImageDetector performs global Otsu and adaptive threshold, finder cross-check, dimension estimates, affine sampling and limited bottom-right alignment correction. The actual decoder validates candidates with BCH and Reed-Solomon. Duplicate payloads at distinct locations are retained. Raw bytes remain available. QR-only static PDF export verifies reconstructed matrices before writing; it never overwrites existing output. It does not copy original PDF pages.

CI tests synthetic v1 and v22, a corrected codeword, identical payloads at distinct positions, rotation, blank, cancellation, Base64 and PDF structure. The downloadable development package includes a larger fixture set; this repo has selected synthetic fixtures only. Exact AOSF v19 metadata repair is opt-in. Full perspective, timing-run correction, all-alignment grid, original PDF read/repair/export and 30-symbol AOSF regression remain pending. Severe damaged images are not guaranteed. No claim of production readiness or original API replacement.

## Phase 5 — recovery geometry

Added timing-run dimension candidates, four-point projective fitting, multi-alignment residual interpolation (inverse-distance weighting, not the exact original bilinear implementation), and source pixel quadrilateral corners. Original v19 metadata 0x13005 is handled only with explicit opt-in and successful RS/payload decode. Method classification distinguishes Direct and Recovery. Synthetic projective and v19 tests are in CI. Limits: finder detection, extreme warps and dense pages remain bounded; corners approximate the symbol boundary, not a guarantee of safe document replacement. Original PDF integration and regression on actual documents remain future phases.

Recovery fallback: when the bottom-right alignment cannot be localized, the multi-alignment fit starts from the affine estimate; the legacy bilocal strategy remains a fallback. A successful alternate dimension is marked Recovery.
