# AOSF QR Reader 1.0.0 — release candidate

A Windows 10/11 x64 graphical app and C# 7.3 / .NET Framework 4.8 library. QR imaging, BCH, Reed–Solomon, QR matrix decoding and PDF writing are implemented in this repository. No ZXing, OpenCV, Aspose or PDFium packages. PDF rendering uses the Windows built-in Windows.Data.Pdf API and first-party Microsoft.Windows.SDK.Contracts 10.0.26100.1; .NET and System.Drawing are platform facilities. This is not a from-scratch PDF interpreter or guaranteed binary-compatible replacement for every original public API member.

## Use
Extract the CI desktop ZIP, open QrReader.exe, select a PDF or image and scan automatically. Select any result to see decoded payload and original bytes. Base64 tab supports Base64URL and explicit charsets. Export QR PDF generates one verified symbol per page and renders and rescans the actual output before saving; Export Form creates a static raster copy, replaces recovered symbols in their detected quadrilateral when sufficient space exists, then opens the actual generated PDF and compares per-page QR counts, payload bytes and approximate positions. It refuses overwrite, changed sources, XFA markers and verification failures. Original remains unchanged.

## Build
Windows with .NET Framework 4.8 Developer Pack and .NET SDK:
dotnet build aosf-pure/src/Aosf.QrReader.Desktop/Aosf.QrReader.Desktop.csproj -c Release
CI runs detector, integrated decoder and document smoke tests and GUI startup; package <100 MB.

## Limitations
Synthetic testing does not prove all 30 QR in colleague PDFs. Dynamic XFA may require flattening in Acrobat; simple marker checks do not detect every XFA variant. Static PDF removes searchable text, forms, annotations as interactive elements, and signatures. Only successfully detected and decoded QR are eligible; undetected QR may remain. Safe replacement refuses insufficient room. Detection limits: 500 pages, 128 MB source, 15 MP/page, 100 detections/image; severe distortions or unsupported QR modes may fail. Source documents and real payloads are not committed. Common original APIs (QrFileReader, QrDecoder, QrCode, QrPayload and result properties) are exposed as a source compatibility facade. Finder points are approximations and Pass values differ; existing applications should be rebuilt and regression-tested. Production acceptance requires local byte-for-byte regression and visual form comparison. No claim of deployment approval.
