# Aosf pure QR development — Phase 4

Independent from the SmartformQR compatibility launcher. No original colleague binaries, documents, payloads, ZXing, OpenCV or PDFium are committed here.

The Phase 4 imaging library is a standalone .NET Framework 4.8 / C# 7.3 component: global Otsu and adaptive threshold, finder-pattern ratio and cross-check, affine grid sampling, candidate dimensions, bottom-right alignment template recovery, multi-symbol spatial deduplication. A matrix validation callback is mandatory. The integrated downloadable Phase 4 source package connects this to Phase 2/3 MatrixDecoder and Reed-Solomon; the full Phase 2/3 core and adapter are not in this repository directory yet.

Build/test on Windows with .NET Framework 4.8 Developer Pack:
```powershell
dotnet run --project aosf-pure/tests/Detector.Smoke/Detector.Smoke.csproj -c Release
```
The smoke test uses an exact known synthetic QR matrix as its validator, not an external QR decoder. It verifies sampling only, not payload correctness. Full perspective, multi-alignment, original PDF read/repair/export and original AOSF regression remain pending. No third-party runtime packages.
